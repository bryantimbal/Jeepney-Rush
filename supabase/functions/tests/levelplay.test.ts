// deno test supabase/functions/tests – LevelPlay rewarded callbacks (no network needed).
import { assert, assertEquals } from "jsr:@std/assert@1";
import { levelPlayReward, levelPlaySignature, md5Hex, parseLevelPlay, verifyLevelPlay } from "../_shared/levelplay_ssv.ts";
import { handleLevelPlaySsv } from "../_shared/handlers.ts";

const KEY = "test-private-key";
const UID = "11111111-1111-1111-1111-111111111111";

function url(o: { ts?: string; ev?: string; user?: string; rewards?: string; custom?: string; sig?: string; key?: string }) {
  const ts = o.ts ?? "20261213120000", ev = o.ev ?? "ev-1", user = o.user ?? UID, rewards = o.rewards ?? "1";
  const sig = o.sig ?? levelPlaySignature({ timestamp: ts, eventId: ev, userId: user, rewards }, o.key ?? KEY);
  const q = new URLSearchParams({ appUserId: user, rewards, eventId: ev, timestamp: ts, signature: sig });
  if (o.custom !== undefined) q.set("custom_jr", o.custom);
  return "https://x.supabase.co/functions/v1/levelplay-ssv?" + q.toString();
}

Deno.test("MD5 matches RFC 1321 test vectors", () => {
  assertEquals(md5Hex(""), "d41d8cd98f00b204e9800998ecf8427e");
  assertEquals(md5Hex("abc"), "900150983cd24fb0d6963f7d28e17f72");
  assertEquals(md5Hex("message digest"), "f96b697d7cb7938d525a2f31aaf161d0");
  assertEquals(md5Hex("12345678901234567890123456789012345678901234567890123456789012345678901234567890"), "57edf4a22be3c955ac49da2e2107b67a");
});

Deno.test("LevelPlay: a correctly signed callback verifies; tampering or a wrong key fails", () => {
  const p = parseLevelPlay(url({ custom: `doublecoins:run-1:n1:${UID}` }))!;
  assert(verifyLevelPlay(p, KEY));
  assert(!verifyLevelPlay({ ...p, rewards: "100" }, KEY), "changed reward amount");
  assert(!verifyLevelPlay({ ...p, userId: "22222222-2222-2222-2222-222222222222" }, KEY), "changed user");
  assert(!verifyLevelPlay(p, "other-key"), "wrong key");
  assert(!verifyLevelPlay(p, ""), "no key configured");
  assert(verifyLevelPlay({ ...p, signature: p.signature.toUpperCase() }, KEY), "hex case does not matter");
});

Deno.test("LevelPlay: reward from custom params; player from the signed user id", () => {
  const p = parseLevelPlay(url({ custom: `streakdouble::n2:${UID}` }))!;
  assertEquals(levelPlayReward(p), { user: UID, kind: "streakdouble", ref: null, nonce: "n2" });
  // signed user id isn't ours (no dynamic user id): the game's copy is used
  const q = parseLevelPlay(url({ user: "device-abc", custom: `revive:r1:n3:${UID}` }))!;
  assertEquals(levelPlayReward(q)?.user, UID);
  assertEquals(levelPlayReward(parseLevelPlay(url({ custom: "hack:1:n:" + UID }))!), null, "unknown kind");
  assertEquals(levelPlayReward(parseLevelPlay(url({ custom: "revive:r1::" + UID }))!), null, "no claim id");
  assertEquals(levelPlayReward(parseLevelPlay(url({ user: "device-abc", custom: "revive:r1:n4" }))!), null, "no player");
  assertEquals(parseLevelPlay("https://x/levelplay-ssv?eventId=1"), null, "missing fields");
});

Deno.test("LevelPlay handler: records once, answers eventId:OK, rejects bad signatures", async () => {
  const calls: [string, Record<string, unknown>][] = [];
  const deps = { privateKey: KEY, rpc: async (fn: string, args: Record<string, unknown>) => { calls.push([fn, args]); return { data: { ok: true }, error: null }; } };
  let res = await handleLevelPlaySsv(new Request(url({ ev: "ev-9", custom: `dailybonus::n9:${UID}` })), deps);
  assertEquals(res.status, 200);
  assertEquals(await res.text(), "ev-9:OK");
  assertEquals(calls[0], ["jr_srv_record_levelplay_reward", { p_event: "ev-9", p_user: UID, p_nonce: "n9", p_kind: "dailybonus", p_ref: null }]);
  res = await handleLevelPlaySsv(new Request(url({ custom: `dailybonus::n9:${UID}`, sig: "00" })), deps);
  assertEquals(res.status, 403);
  res = await handleLevelPlaySsv(new Request(url({})), deps); // dashboard "test" call: no custom params
  assertEquals(await res.text(), "ev-1:OK");
  assertEquals(calls.length, 1, "nothing granted for a test call");
  const failing = { privateKey: KEY, rpc: async () => ({ data: null, error: { message: "down" } }) };
  res = await handleLevelPlaySsv(new Request(url({ custom: `dailybonus::n10:${UID}` })), failing);
  assertEquals(res.status, 500, "database down: LevelPlay retries later");
  res = await handleLevelPlaySsv(new Request(url({ custom: `dailybonus::n10:${UID}` })), { ...deps, privateKey: "" });
  assertEquals(res.status, 500, "secret missing");
});
