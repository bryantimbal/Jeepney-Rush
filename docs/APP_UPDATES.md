# New version on Google Play (app updates)

At the main menu (once per app start) the game checks for a newer version:

1. **Google Play In-App Updates** (recommended – Play itself says whether an update exists):
   * optional update → "MAY BAGONG VERSION!" ▸ **UPDATE** downloads it in the background while
     you play ▸ **I-RESTART** (shown back at the main menu, never mid-ride) installs it;
     **MAMAYA NA** waits 3 days, then the update is offered again.
   * high priority (Play Console *update priority* 4–5) or required (server minimum, below) →
     Play's full-screen update.
2. **Server backup** (editor, plugin not installed, sideloaded APKs): Supabase table
   `jr_app_release` (newest `latest_code`, oldest allowed `min_code`). An older app gets the same
   dialog with **UPDATE** opening the Play Store page. Below `min_code` the dialog can't be closed.

## Setup (once)
1. Download **Google Play In-App Update** for Unity (`com.google.play.appupdate`, from
   <https://developers.google.com/unity/packages#play_in-app_update> – the `.tgz` or `.unitypackage`)
   and add it: Window ▸ Package Manager ▸ **+ ▸ Add package from tarball…** (it also brings
   `com.google.play.common` and the External Dependency Manager; run *Assets ▸ External
   Dependency Manager ▸ Android Resolver ▸ Resolve*).
2. Nothing else in Unity: installing the package (from the **tarball**, so it shows up in Package Manager)
   defines `JR_PLAY_UPDATES` for the game's scripts by itself (`JeepneyRush.asmdef` ▸ Version Defines).
   If you imported the `.unitypackage` into Assets instead, add `JR_PLAY_UPDATES` to Player ▸ Android ▸
   Scripting Define Symbols by hand.
3. Apply the Supabase migration `20261126120000_jr_app_version.sql`.

Without step 1–2 the game still builds and uses the server backup only.

## Every release
1. Build, upload, roll out on Google Play as usual (`docs/RELEASE.md`).
2. **Jeepney Rush ▸ Release ▸ Mark Current Version As Uploaded** – it also copies a line of SQL.
3. When the update is **live** on Google Play, paste that SQL in **Supabase ▸ SQL Editor**:
   ```sql
   update public.jr_app_release set latest_code = 12, latest_name = '1.2.0', message = 'Bagong Ghost Race!' where id = 1;
   ```
   (`message` is shown in the dialog.) Raise `min_code` only when old versions must stop working.

## Testing
In-App Updates only work for an app **installed from Google Play** (use *Internal testing* or
*Internal app sharing*): install version N from Play, upload N+1, open the game. The server
backup can be tested in the Editor: set `latest_code` above Player Settings ▸ Bundle Version Code.

# Ratings: Google Play In-App Review (optional)

After a happy moment (new best score, beating a ghost, a new career star) the game may ask for a
review: at most once every 30 days, only after 5 rides, and never in the session after the app
crashed (`Logic/ReviewPolicy`, `Runtime/Platform/ReviewPrompt.cs`). Settings ▸ **I-RATE ANG
JEEPNEY RUSH** always opens the Play Store page.

* **With the plugin**: Google's own review card appears inside the game (Google decides whether
  it really shows – it is quota-limited, and never shows for apps not installed from Play).
* **Without it**: a small "Salamat, tsuper!" card with **I-RATE SA GOOGLE PLAY** (opens the store
  page) and **MAMAYA NA**.

Setup (once, same way as In-App Update above):
1. Download **Google Play In-App Review** (`com.google.play.review`, the `.tgz`) from
   <https://developers.google.com/unity/packages#play_in-app_review> and add it: Window ▸ Package
   Manager ▸ **+ ▸ Add package from tarball…**, then *Assets ▸ External Dependency Manager ▸ Android
   Resolver ▸ Resolve*.
2. Nothing else in Unity: installing the package from the tarball defines `JR_PLAY_REVIEW` by itself
   (`JeepneyRush.asmdef` ▸ Version Defines) and the game's scripts already reference `Google.Play.Review`.
   If you imported the `.unitypackage` into Assets instead, add `JR_PLAY_REVIEW` to Player ▸ Android ▸
   Scripting Define Symbols by hand.

Testing: like In-App Updates, use *Internal testing* / *Internal app sharing*; with a tester
account the card shows but a submitted review is not published.
