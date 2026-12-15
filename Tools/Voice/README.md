# Voiced lines: the Kokoro test (BB-3)

Five lines of the game have a computer-made voice, as a test. They play only when the player turns on **Options > Audio > "Voiced lines (experimental)"**. It is off by default and saved with the other options. Everything else in the game stays unvoiced.

## The two naming rules (never break these)
1. **Never voice a line that says the player character's name.** The player types that name; a recording can't say it. Lines with anything filled in at run time (`{...}` in Yarn) can't be voiced at all.
2. **Never voice a line that says the Prisoner's true name.** It is never shown to the player in the first release, and it must never be heard either.

`SoundTests` checks that every voiced line is word for word one line of the Yarn and has nothing filled in at run time. Rule 2 is on whoever adds a line: read the words before recording them.

## The five lines
| Cue | Speaker | Kokoro voice | Yarn file and node |
|---|---|---|---|
| `audio.voice.opening-track` | (narration) | `bm_fable` | `Opening/Opening.yarn`, `Opening_Start` |
| `audio.voice.wren-forty-one-names` | Wren | `bf_emma` | `Companions/C1_Wren.yarn`, `C1_LetGo` |
| `audio.voice.tobs-wall-that-sang` | Tobs | `am_puck` | `Companions/Banter.yarn`, `Banter_TobsVance_Deep` |
| `audio.voice.vance-touching-things` | Vance | `bm_george` | `Companions/Banter.yarn`, `Banter_WrenVance_Breach` |
| `audio.voice.rook-cold-burns` | Inquisitor Rook | `bm_lewis` | `Town/M2.yarn`, `M2_RookQuestions` |

The model is **Kokoro-82M** by hexgrad (Apache License 2.0, https://github.com/hexgrad/kokoro). It is credited on the Credits screen.

## How a line finds its voice
Each voiced line is a data cue (`Assets/_Project/Data/Audio/audio.voice.*.json`, kind `voice`) with three fields besides its clip:
- `yarnLine`: the line's Yarn ID (its `#line:` tag), if the Yarn file gives it one;
- `speaker`: the speaker exactly as the Yarn writes it before the colon (empty for narration);
- `text`: the words, exactly as in the Yarn.

When a line appears, the dialogue panel asks for a cue by the line's ID first. **None of the five lines has a `#line:` tag today**, and the ID Yarn makes up for an untagged line changes when the file is edited, so the five are found by **speaker and words** instead (capital letters, punctuation and spacing don't matter). If someone rewrites a voiced line, the cue stops matching and the line is simply read in silence: an old recording never plays over new words.

If the owner adds `#line:` tags to the Yarn later, put the same tag in the cue's `yarnLine`. The words are still compared, so a rewritten line stays silent until it is recorded again.

## Regenerating the five lines
Kokoro is installed in its own Python environment **outside the repository**, at `C:\Users\antho\CRPG-audio-incoming\kokoro\`:
```
cd C:\Users\antho\CRPG-audio-incoming\kokoro
.venv\Scripts\python.exe make_samples.py
```
That writes `samples\01_narrator.wav` to `05_rook.wav` (24 kHz, mono) and `samples\samples.txt`. Then level them and turn them into the game's .ogg files:
```
"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --python Tools/Audio/process_audio.py -- --manifest Tools/Audio/manifest.json --out Assets/_Project/Audio/Processed --report Tools/Audio/last-run.json --only voice/
```
The voice entries in `Tools/Audio/manifest.json` only set the level (-18 LUFS, peaks under -1 dBFS) and trim silence; the voice itself is not changed. See `Tools/Audio/README.md` for what the levelling does.

## Adding a line
1. Pick a line that obeys both naming rules and has nothing filled in at run time. Copy it word for word from the Yarn.
2. Add it to `LINES` in `make_samples.py` (file name, speaker, Kokoro voice, source file, the words) and run the script.
3. Add a voice entry to `Tools/Audio/manifest.json` (copy one of the five) and run the audio script with `--only voice/`.
4. Add a cue file `Assets/_Project/Data/Audio/audio.voice.<name>.json` (copy one of the five; a cue's ID is permanent once created) with the speaker and the words.
5. In Unity: let the clip import, run **CRPG > Audio > Build Audio Library**, turn the option on and hear the line in place.
6. Update the table above and the count in `SoundTests.VoicedLines_PlayOnlyWhenTheOptionIsOn`.

The owner decides whether the test grows: BB-3 voices these five lines and nothing else.
