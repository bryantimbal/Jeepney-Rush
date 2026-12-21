# Music in Jeepney Rush: sources and licences

All music in the game is original or public domain. The game uses **no commercial recordings and no radio streams**.

| Where | What | Source / licence |
|---|---|---|
| Menu, route music, Patok sound trip, DZJR / JEEP FM / RADYO PASADA stations | Synthesised at load by `MusicComposer` | Original, made for the game |
| KATUTUBO FM 88.8 · FOLK REMIX | `Resources/Music/folk_*.ogg` | Melody: traditional Filipino folk song (public domain). Arrangement, rhythm, harmony and recording: original, made for the game ("Traditional · arr. Jeepney Rush") |
| SARILING TUGTOG | No game music | The player plays their own music app. Sound effects stay on |

## Folk remixes

| File | Song | Style | Length |
|---|---|---|---|
| `folk_bahay_kubo_budots.ogg` | Bahay Kubo (traditional) | Budots | 88 s |
| `folk_leron_leron_acoustic.ogg` | Leron Leron Sinta (traditional) | Acoustic | 86 s |

- Each track is under 90 seconds.
- The recordings are synthesised from scratch by `scripts/music/folk.py` (with `synth.py`, numpy and ffmpeg). No samples or existing recordings were used.
- Leron Leron Sinta: the bridge section is an original melody written for this arrangement.

To rebuild the tracks:

```
cd scripts/music && python3 folk.py
```

Then copy `bahay_kubo_budots.ogg` and `leron_leron_acoustic.ogg` into `Assets/JeepneyRush/Resources/Music/` with the `folk_` prefix.

## Adding a song

1. Use a melody that is genuinely public domain, such as an old traditional song with no known composer.
2. Make a new arrangement. Never copy an existing recording or a modern published arrangement.
3. Add an entry to `Radio.FolkTracks` and put the OGG in `Resources/Music`.
4. `AudioRules` sets the import settings automatically: streaming, Vorbis.

Not allowed:

- commercial songs, even cut under 90 seconds (the length does not make it legal)
- rebroadcasting FM/online radio streams without a written licence from the station

## Sariling tugtog and Android

`PlayerSettings.muteOtherAudioSources` must stay **off**, so Spotify or YouTube Music keeps playing while the game runs.

`Jeepney Rush ▸ Setup ▸ Player Settings` and `Release ▸ Apply Release Player Settings` both set it off.

# Recorded sound effects

| File | What | Source |
|---|---|---|
| `Resources/Audio/jeepney_engine.wav` | Engine / exhaust loop (pitched with the rpm in game) | Cut from "250802_084244_ph_jeepney_sounds" by **kevp888**, Freesound sound 832290 (freesound.org/people/kevp888/sounds/832290/) |
| `Resources/Audio/jeepney_rev.wav` | Rev when GAS is pressed (2.9 s) | 0:01.4–0:04.3 of a jeepney pull-away recording supplied by the owner (file "1491048556283928.mp3"). **Source and licence: CHECK BEFORE RELEASE** – it must be the owner's own recording or licensed for commercial use |
| `Resources/Audio/jeepney_brake.wav` | Brake whistle when stopping (1 s) | Same recording |

**Licence: CHECK BEFORE RELEASE.** It must be CC0 or CC BY (Attribution). With CC BY, the credit line
"Jeepney sounds: kevp888 (freesound.org)" must be shown in the game (e.g. Settings ▸ credits) and on the
store listing or website. A NonCommercial (NC) licence can't be used (the game earns from ads); then
delete the three files and the game goes back to its synthesised engine and brake.

The clips are rebuilt with `python3 scripts/sfx/jeepney_recording.py <recording.mp3> <out_dir>`:
the engine loop is time-warped to one steady pitch (~50.5 Hz firing ≈ 1515 rpm, `EngineAudio.RecordedRpm`)
and crossfaded into a seamless loop; the brake is 7:58.5–7:59.5 of the recording as it is.

All four clips (engine, rev, pull-away, brake) are then cleaned in place with
`python3 scripts/sfx/polish_recordings.py unity/JeepneyRush/Assets/JeepneyRush/Resources/Audio`:
rumble and top hiss filtered, steady background noise (wind, road hiss, far traffic) removed with a
learned noise profile, the hiss between the engine's notes turned down above ~900 Hz, the click after the
brake whistle faded out. Loudness is kept (the brake keeps its whistle level), so the in-game mix is the same.

`Resources/Audio/jeepney_start.wav` (pulling away from a stop, 7.4 s) is 0:01.4–0:08.8 of the owner's pull-away
recording (same file as the rev: first-gear roar, gear change, into second gear; same CHECK BEFORE RELEASE).
While it plays, the engine loop steps back so the engine isn't doubled; BRAKE fades it out.
