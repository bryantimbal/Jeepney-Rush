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

None. The jeepney engine, rev, pull-away and brake are all synthesised by the game
(`DieselEngineSynth`, `SoundBank`). The field recordings tried in December 2026 (Freesound kevp888 and
the owner's clips) were removed at the owner's request, so no recording licence or credit is needed.
If `.wav` files are ever put back in `Resources/Audio/` (`jeepney_engine`, `jeepney_rev`, `jeepney_start`),
classic jeepneys will use them again: check their licence first.
