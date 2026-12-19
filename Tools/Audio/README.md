# Audio processing (BB-3)

Every sound file under `Assets/_Project/Audio/Processed/` is built by one script from one list:

- `process_audio.py`: the processor. It runs inside **Blender's Python** (Blender's `aud` module reads and writes the files, numpy does the arithmetic). Nothing else is installed: no ffmpeg, no pip packages.
- `manifest.json`: one entry per output file: which source files, which cuts, filters and layers, and the loudness target.
- `last-run.json`: what the last run measured for every file (length, loudness, peak, size).

## Run it
```
"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --python Tools/Audio/process_audio.py -- --manifest Tools/Audio/manifest.json --out Assets/_Project/Audio/Processed --report Tools/Audio/last-run.json
```
Add `--only sfx/coins` to rebuild only the outputs whose path starts with that text.

The sources are **not in the repository** (see `docs/third-party-assets.md`). The manifest's `roots` say where they are on the owner's laptop: `in` = `C:\Users\antho\CRPG-audio-incoming`, `x` = `C:\Users\antho\CRPG-audio-extra`. Override one with `--root-in <folder>` or `--root-x <folder>`.

## Loudness: what the script really does
- It measures **integrated loudness the way ITU-R BS.1770-4 describes it**: K-weighting (the two standard filters, worked out for the file's sample rate), 400 ms blocks overlapping by 75 %, an absolute gate at -70 LUFS and a relative gate 10 LU under the ungated level. Clips shorter than 400 ms are measured as one block, without gates.
- It then applies **one gain for the whole clip** to reach the target, and if that would push the peaks past -1 dBFS it runs its own small look-ahead limiter, up to a set amount per kind (music and ambience 4 dB, place sounds 6 dB, effects 8 dB, voice 4 dB). If the target still can't be reached under the peak ceiling, the clip is left quieter than the target rather than squashed.
- Peaks are checked as an estimated **true peak** (4 times oversampled).
- The numbers in `last-run.json` are **measured again from the written .ogg file**, not taken from the plan.
- **This is not ffmpeg's `loudnorm`** and not a certified meter. It follows the same standard, so the numbers should be close to what such a meter shows, but nobody has compared them side by side.

Targets: music -18 LUFS, ambience -24, place sounds -24, effects -16 (quiet kinds lower on purpose: footsteps -22, interface -20, hover -26, breaths and grunts -20), voice -18. Short clicks with a long quiet tail often can't reach their target under the peak ceiling; the cue's `volume` in its data file is the place to balance those by ear.

## Adding or changing a sound
1. Put the source in one of the two source folders with a `SOURCE.txt` (title, author, page, licence, date). **CC0 only.**
2. Add or edit the entry in `manifest.json` and run the script.
3. List the new file in the cue's `clips` (`Assets/_Project/Data/Audio/audio.*.json`), let Unity import it, and run **CRPG > Audio > Build Audio Library**.
4. Add the source to `docs/third-party-assets.md` and to the Credits (`Code/UI/Menu/Credits.cs`).

**The loudness check (QB-9).** **CRPG > Audio > Loudness Check** (and the EditMode test `SoundPassTests.Loudness_AcrossTheGame_HasNoOutliersButTheListedOnes`) reads `last-run.json` and each cue's volume, and flags a cue whose clips differ by more than 6 LU, a cue far outside its kind's level, and any music, ambience or place sound that would not sit 6 LU under the quietest voiced line while dialogue ducks it. After re-processing, rerun it. Outliers that are kept on purpose go in `Assets/_Project/Audio/loudness-exceptions.json` with a reason.

**Wired sounds from the staged set (QB-9)** are in `Assets/_Project/Audio/Processed/cc0/`, in plain Git (`docs/storage.md`), and their recipes are in `manifest.json` with `out` paths starting `cc0/`. Their copies in `CRPG-audio-staged\` are left there; `manifest-staged.json` no longer lists them.

## Staged sounds (QB-9, 2026-12-19)
New sounds that no cue plays yet are **not** in `Assets/_Project/Audio/Processed/`, for two reasons: `SoundTests` fails on any processed file that no cue uses, and every `.ogg` in the repository goes to Git LFS (`.gitattributes`), which is nearly full. They are built into a laptop-only folder outside the repository, `C:\Users\antho\CRPG-audio-staged\`.

- `manifest-staged.json`: their entries, in the same format as `manifest.json`.
- `last-run-staged.json`: what the last staged run measured.
- `docs/audio/sound-gaps.md`: which cue each staged file is meant for.

Rebuild them all:
```
"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --python Tools/Audio/process_audio.py -- --manifest Tools/Audio/manifest-staged.json --out C:\Users\antho\CRPG-audio-staged --report Tools/Audio/last-run-staged.json
```

**To put a staged sound in the game:** move its entry from `manifest-staged.json` to `manifest.json`, copy the `.ogg` from `CRPG-audio-staged\<kind>\` to `Assets/_Project/Audio/Processed/<kind>/` (or rebuild it there with `--only <out path>`), then carry on from step 3 of "Adding or changing a sound". The LFS question for those files is in `docs/audio/sound-gaps.md`.

`SoundTests` (EditMode) fails if a cue has no clips and isn't listed with a reason in `Assets/_Project/Audio/silent-cues.json`, if a cue names a processed file that isn't there, or if a processed file is used by no cue.
