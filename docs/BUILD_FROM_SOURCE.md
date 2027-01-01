# Building Jeepney Rush from source on a new computer

This is the one-page guide to get from this source package to a running game and a Google Play build.
Details for each step are in the linked docs.

## What is in the source package and what is not

**In it:** all game code (`unity/JeepneyRush/Assets/JeepneyRush`), textures, fonts, music, the editor
tools, the tests (`unity/Tests.DotNet`), the Supabase backend (`supabase/`), the docs and the store assets.

**Not in it, on purpose.** Back these up yourself, privately, and never put them in Git or share them:

| Private item | Where it lives on your PC | Why |
|---|---|---|
| Upload keystore (`.keystore` / `.jks`) + its passwords | wherever you saved it | Signs every Play update. **If you lose it you need Play support to reset the upload key.** |
| `Assets/JeepneyRush/Resources/OnlineConfig.asset` | `C:\Users\Lenovo\JeepneyRush` | Supabase URL + publishable key |
| `Assets/JeepneyRush/Resources/MonetizationConfig.asset` | same | Ad network, LevelPlay app key and ad unit ids |
| `ProjectSettings/` folder | same | Version number/code, scripting define symbols, signing settings |
| Supabase secrets (`GOOGLE_SERVICE_ACCOUNT_JSON`, `LEVELPLAY_S2S_KEY`, ...) | Supabase dashboard only | Server-side only, never in the game |

**Easiest full backup:** copy your whole Unity project folder `C:\Users\Lenovo\JeepneyRush` **without its
`Library` and `Temp` folders** (Unity rebuilds those) to a private drive, together with the keystore.
Opening that copy on a new PC skips steps 3–5 below.

## 1. Install

* **Unity Hub** + **Unity 6 (6000.6.10f1)**, or the newest Unity 6 patch, with **Android Build Support**
  (tick *OpenJDK* and *Android SDK & NDK Tools*).
* Optional, for the tests without Unity: **.NET 8 SDK**.
* Optional, for the backend: **Supabase CLI** (or use the Supabase dashboard).

## 2. Open the project

Unity Hub ▸ *Add* ▸ choose the folder `unity/JeepneyRush` ▸ open it with Unity 6.
`Packages/manifest.json` brings in URP, the Input System and the Test Framework.
The first import takes a few minutes.

## 3. Set up the project (once)

Menu **Jeepney Rush ▸ Setup Project**. This creates the player settings (package `ph.jeepneyrush.game`,
portrait, IL2CPP, ARM64, OpenGL ES 3 before Vulkan), URP assets, materials, config assets, scenes and
Build Settings.

## 4. Install the store/ads packages and switch them on

Window ▸ Package Manager ▸ Unity Registry, then add the matching **Scripting Define Symbols**
(Project Settings ▸ Player ▸ Android ▸ Other Settings). Without these the game still compiles and runs:
it uses the built-in test ads and test store.

| Package | Define symbol | Guide |
|---|---|---|
| Ads Mediation (**LevelPlay**) + Unity Ads adapter | `JR_LEVELPLAY` | `docs/MONETIZATION_SETUP.md` §5A |
| **In-App Purchasing 5.x** | `JR_UNITY_IAP` | `docs/MONETIZATION_SETUP.md` |
| Mobile Notifications 2.x | `JR_NOTIFICATIONS` | `docs/ANDROID_BUILD.md` |
| Google Play In-App Update | `JR_PLAY_UPDATES` | `docs/APP_UPDATES.md` |
| Google Play In-App Review | `JR_PLAY_REVIEW` | `docs/APP_UPDATES.md` |

Only if you switch to AdMob: Google Mobile Ads plugin + `JR_ADMOB`, and remove `JR_LEVELPLAY`.

## 5. Fill in the config assets

In `Assets/JeepneyRush/Resources/`:
* **OnlineConfig**: Supabase project URL and the **publishable/anon** key. Never the service_role/secret
  key (the release preflight check refuses it). See `docs/SUPABASE_SETUP.md`.
* **MonetizationConfig**: Ad Network = LevelPlay, App Key `2a9867b7d`; Banner `o5r3lybnen0d8036`,
  Interstitial `40i8bjpuhtz90sqk`, Rewarded `mfys7il7pmiqfy72` (Unity Ads Game ID 800532390).

## 6. Play in the Editor

Open `Assets/JeepneyRush/Scenes/Bootstrap.unity`, set the Game view to a portrait size (e.g. 1080×2400)
and press **Play**. Keyboard: ← → lanes, Space jump, Shift gas, B brake, H horn, Esc pause.

## 7. Build for Android

* Test APK: **Jeepney Rush ▸ Build ▸ Android APK (test install)** – built like the Play release (not a development build), with premium routes and jeepneys locked as on Google Play.
* Google Play:
  1. **Jeepney Rush ▸ Release ▸ Bump Version** (the version code must be higher than the last upload; the
     live version is 1.4.1, code 7).
  2. **Jeepney Rush ▸ Release ▸ Apply Release Player Settings**, then **Run Preflight Check**.
  3. Set the keystore under Player ▸ Publishing Settings (or the environment variables `JR_KEYSTORE`,
     `JR_KEYSTORE_PASS`, `JR_KEY_ALIAS`, `JR_KEY_PASS`).
  4. **Jeepney Rush ▸ Build ▸ Android AAB (release, Google Play)**. Upload the `.aab` and its
     `symbols.zip` to Play Console. Full checklist: `docs/RELEASE.md`.

## 8. Backend (only if you set up a new Supabase project)

Apply `supabase/migrations/*.sql` in order (SQL editor or `supabase db push`), deploy
`supabase/functions/*`, and set the function secrets in the dashboard. See `docs/SUPABASE_SETUP.md` and
`docs/MONETIZATION_SETUP.md`. Your existing project already has all of this.

## Checking the code without Unity

```bash
dotnet build unity/tools/CompileCheck           # all game scripts against Unity's reference assemblies
dotnet build unity/tools/CompileCheckAdapters   # the ads/IAP/notification adapters (JR_* switched on)
dotnet test  unity/Tests.DotNet                 # ~490 logic tests
```
Run `bash unity/tools/fetch-unity-refs.sh` once first: it downloads the Unity reference DLLs the compile checks need.
