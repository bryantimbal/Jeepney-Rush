// Edge Function: Unity LevelPlay (Unity Ads) rewarded-ad server-to-server callback.
// Set this function's URL as the rewarded S2S callback in the LevelPlay dashboard (docs/MONETIZATION_SETUP.md).
// Deployed with verify_jwt = false (LevelPlay calls it without a user token) – requests are
// authenticated by LevelPlay's signature made with the private key in the secret LEVELPLAY_S2S_KEY.
import { createClient } from "npm:@supabase/supabase-js@2";
import { handleLevelPlaySsv } from "../_shared/handlers.ts";

const admin = createClient(Deno.env.get("SUPABASE_URL")!, Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!, { auth: { persistSession: false } });

Deno.serve((req) =>
  handleLevelPlaySsv(req, {
    privateKey: Deno.env.get("LEVELPLAY_S2S_KEY") ?? "",
    rpc: async (fn, args) => {
      const { data, error } = await admin.rpc(fn, args);
      return { data, error: error ? { message: error.message } : null };
    },
  })
);
