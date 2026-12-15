# Audio
Music and sound effects. Binary files are stored with Git LFS.

- `Processed/`: our own sound files (BB-3), built by `Tools/Audio/process_audio.py` from `Tools/Audio/manifest.json`. Do not edit them by hand: change the manifest and run the script (`Tools/Audio/README.md`).
- `silent-cues.json`: cues that are silent on purpose, each with a reason. `SoundTests` reads it.
- `Resources/AudioLibrary.asset`: the list of imported clips the game looks sounds up in. Rebuild it with **CRPG > Audio > Build Audio Library** after adding or importing clips.
