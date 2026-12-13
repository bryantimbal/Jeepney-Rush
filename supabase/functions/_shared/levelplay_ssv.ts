// Unity LevelPlay rewarded-ad server-to-server callback.
// Signature (LevelPlay docs): md5(timestamp + eventId + userId + rewards + privateKey), hex.
// Custom parameters (sent by the game as "jr" → custom_jr) are NOT covered by the signature, so the
// server accepts each eventId only once (jr_srv_record_levelplay_reward) and LevelPlay itself is the
// only one who can produce a valid signature (the private key never leaves Supabase secrets).
import { parseCustomData } from "./admob_ssv.ts";

export interface LevelPlayParams {
  timestamp: string;
  eventId: string;
  userId: string;
  rewards: string;
  signature: string;
  custom: string | null; // "kind:ref:nonce:userId"
}

// parameter names vary between dashboard templates: accept the common spellings
const pick = (q: URLSearchParams, names: string[]) => {
  for (const n of names) { const v = q.get(n); if (v !== null && v !== "") return v; }
  return null;
};

export function parseLevelPlay(url: string): LevelPlayParams | null {
  const q = new URL(url).searchParams;
  const timestamp = pick(q, ["timestamp", "ts"]);
  const eventId = pick(q, ["eventId", "event_id", "eventid", "event"]);
  const userId = pick(q, ["appUserId", "applicationUserId", "userId", "user_id", "userid", "user"]) ?? "";
  const rewards = pick(q, ["rewards", "reward", "amount"]) ?? "";
  const signature = pick(q, ["signature", "sig"]);
  if (!timestamp || !eventId || !signature) return null;
  return { timestamp, eventId, userId, rewards, signature, custom: pick(q, ["custom_jr", "jr", "custom_data"]) };
}

export function levelPlaySignature(p: { timestamp: string; eventId: string; userId: string; rewards: string }, privateKey: string): string {
  return md5Hex(p.timestamp + p.eventId + p.userId + p.rewards + privateKey);
}

export function verifyLevelPlay(p: LevelPlayParams, privateKey: string): boolean {
  if (!privateKey) return false;
  const want = levelPlaySignature(p, privateKey);
  const got = p.signature.toLowerCase();
  if (got.length !== want.length) return false;
  let diff = 0;
  for (let i = 0; i < want.length; i++) diff |= want.charCodeAt(i) ^ got.charCodeAt(i);
  return diff === 0;
}

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

/** The reward to record: kind / ref / nonce from the game, the player from the signed user id (or the game's copy). */
export function levelPlayReward(p: LevelPlayParams) {
  const cd = parseCustomData(p.custom);
  if (!cd || !cd.nonce) return null;
  const parts = (p.custom ?? "").split(":");
  const user = UUID.test(p.userId) ? p.userId : UUID.test(parts[3] ?? "") ? parts[3] : null;
  if (!user) return null;
  return { user, kind: cd.kind, ref: cd.ref, nonce: cd.nonce };
}

// ---- MD5 (RFC 1321): WebCrypto has no MD5
export function md5Hex(input: string): string {
  const msg = new TextEncoder().encode(input);
  const len = msg.length;
  const words = new Uint32Array((((len + 8) >> 6) + 1) * 16);
  for (let i = 0; i < len; i++) words[i >> 2] |= msg[i] << ((i % 4) * 8);
  words[len >> 2] |= 0x80 << ((len % 4) * 8);
  words[words.length - 2] = (len * 8) >>> 0;
  words[words.length - 1] = Math.floor((len * 8) / 0x100000000);
  const S = [7, 12, 17, 22, 5, 9, 14, 20, 4, 11, 16, 23, 6, 10, 15, 21];
  const K = new Uint32Array(64);
  for (let i = 0; i < 64; i++) K[i] = Math.floor(Math.abs(Math.sin(i + 1)) * 0x100000000) >>> 0;
  let a0 = 0x67452301, b0 = 0xefcdab89, c0 = 0x98badcfe, d0 = 0x10325476;
  for (let off = 0; off < words.length; off += 16) {
    let a = a0, b = b0, c = c0, d = d0;
    for (let i = 0; i < 64; i++) {
      let f: number, g: number;
      if (i < 16) { f = (b & c) | (~b & d); g = i; }
      else if (i < 32) { f = (d & b) | (~d & c); g = (5 * i + 1) % 16; }
      else if (i < 48) { f = b ^ c ^ d; g = (3 * i + 5) % 16; }
      else { f = c ^ (b | ~d); g = (7 * i) % 16; }
      const tmp = d; d = c; c = b;
      const x = (a + f + K[i] + words[off + g]) >>> 0;
      const s = S[(i >> 4) * 4 + (i % 4)];
      b = (b + ((x << s) | (x >>> (32 - s)))) >>> 0;
      a = tmp;
    }
    a0 = (a0 + a) >>> 0; b0 = (b0 + b) >>> 0; c0 = (c0 + c) >>> 0; d0 = (d0 + d) >>> 0;
  }
  let hex = "";
  for (const v of [a0, b0, c0, d0]) for (let i = 0; i < 4; i++) hex += ((v >>> (i * 8)) & 0xff).toString(16).padStart(2, "0");
  return hex;
}
