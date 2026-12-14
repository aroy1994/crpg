# Batch 9b: audio (free sources), the Kokoro voice test, build 0.1.3-audio

**Written by the PM, 2026-12-14. Owner: "get the audio done".** Brought forward from roadmap Batch 12. Runs **after Batch 9** (AA-4 `[x]` or `[!]`) and **before Batch 10**. Tasks AB-1 to AB-4, in order. About 3–5 hours.

**Run rules:** the "Overnight rules" in `docs/systems/overnight-1.md`. "Questions for the owner" in each Result; push after every task; `[!]` and move on if blocked. Batch 9's playtest rules still apply: never touch `C:\Users\antho\CRPG-Playtest\` or the owner's saves, options or logs; close only processes you started. Finish with `docs/batch-9b-summary.md`.

**Decisions this builds (Core - Decisions Log, 2026-12-14):** free sources only; no paid packs; no voice acting in release 1 except the opt-in Kokoro test; AI only voices written lines, never writes them; the Prisoner's true name and the player's name are never voiced.

**How audio works now** (`docs/audio/needs.md`): every sound is a cue, `Assets/_Project/Data/Audio/audio.*.json`, with a list of clips. 38 cues exist; **8 are filled** (music from the Fantasy Tavern and FREE Adventure packs) and **30 are silent**: `audio.music.breach`, `audio.music.dream`, all six `audio.ambience.*`, and every `audio.sfx.*`. Volumes run through `Assets/Resources/Audio/GameMixer.mixer` (Master, Music, Effects, Voice, Ambient).

---

## AB-1 Import the free audio and fill the 30 silent cues

**Sources:**
1. `C:\Users\antho\CRPG-audio-incoming\` (a side session downloaded these on 2026-12-14; each subfolder has a `SOURCE.txt`): Kenney RPG Audio (CC0), artisticdude's RPG Sound Pack (CC0), yd's Dungeon Ambience (CC0), Paul Wortmann's Dark Cavern Ambient (CC0), kindland's Forgotten tomb ambience (CC0). Re-check each `SOURCE.txt` says CC0. If the folder is missing or a pack failed, download it yourself from the URL in this list (pages in `Core - Backlog`, "Audio downloads"), or mark it `[!]`.
2. Two free Unity Asset Store packs the owner added to My Assets: **FREE Fantasy Medieval Combat** (music) and **Medieval Archery Combat - Crossbow, Bow and Arrow Sounds**. Import them through the Package Manager if batch mode allows; if not, list them for the owner and fill from the CC0 packs instead.
3. More CC0 sounds from OpenGameArt or Kenney where a cue has nothing that fits. Check the licence on each page; **CC0 only** (no CC-BY without asking).

**Do:**
- Copy what you use into `Assets/ThirdParty/Audio/<pack>/` (keep pack files unedited; processed copies go in `Assets/_Project/Audio/Processed/`). Add every source to `docs/third-party-assets.md` and the Credits screen (`Credits.cs`), CC0 or not.
- **Fill every silent cue** with the best fit for the description in `docs/audio/needs.md`. Effects get **2–4 variants** each where the packs allow.
  - `audio.music.breach`: Dark Cavern Ambient (the continuous loop), with Forgotten tomb ambience as the second clip.
  - `audio.music.dream`: Forgotten tomb ambience, processed to feel unreal (slower, filtered, reverb) so it differs from the Breach.
  - `audio.sfx.mark-whisper`: if no CC0 whisper fits, make one: a breath or wind sound, reversed, low-passed and given a long cold reverb (ffmpeg or Python). No words.
- **Loudness:** normalise with ffmpeg `loudnorm` per kind (music about −18 LUFS, ambience about −24, effects about −16, peaks below −1 dBTP) so nothing blares. Keep the processed copies, not the originals, in the cues.
- If the cue system has no **random variant pick and small pitch variation** (±5 %) for effects, add both (in data, tested).
- Update `docs/audio/needs.md`: every cue, its clips and source.

**Done when:** no cue is silent (or each still-silent one is listed with why); licences recorded; `MusicSceneTests` and the rest pass.

## AB-2 New cues for an immersive world

Add these cues (data, `audio.*` IDs) and hook them up. Fill each from the same free sources; an empty cue stays silent, never an error.
- **Footsteps by surface:** stone, wood, dirt and mud, for the party and townsfolk, quieter for townsfolk. Surface from the ground's material or a tag on the kit pieces.
- **Places that make sound (3D, positioned):** the forge (hammering), fires and torches (crackle), the river and the Silverrun (water), the market (murmur), the Lucky Strike's door (chatter spills out), the Breach's ward stones (low hum). Use Unity 3D sound with sensible falloff from the game camera's height.
- **Creatures:** rat (squeak, bite), rubble crawler (skitter), ooze, ghosts and ward-wraiths (cold breath, no screams), the Touched (frost crackle), humans (short grunts on hit, from the packs only; no gore sounds).
- **Game events:** quest updated, quest done, level up, hero point spent, loot picked up, book opened and page turned (the Library), a chest, a lock opening, a trap found, rest begins and morning comes, a real door opening and closing (separate from `audio.sfx.door`, which plays on scene change).
- **UI:** hover tick (very quiet), open and close for the Journal, sheet and inventory, an error buzz for "can't do that".

**Done when:** each new cue is data, hooked up and tested; a PlayMode test walks the party across stone, wood and mud and checks three footstep cues fire.

## AB-3 The Kokoro voice test (opt-in, release 1 stays unvoiced)

- Use the samples in `C:\Users\antho\CRPG-audio-incoming\kokoro\samples\` (and `samples.txt`). If they're missing, install Kokoro (Apache 2.0, https://github.com/hexgrad/kokoro) in a virtual environment there and make them: one narration line and one line each from Wren, Tobs, Vance and Rook, taken word for word from the Yarn, never a line with the player's name or the Prisoner's true name.
- Add **an Options toggle "Voiced lines (experimental)", off by default.** When on, those five Yarn lines play their voice clip through the Voice mixer group as the line appears; every other line stays silent. Look clips up by Yarn line ID (`#line:` tags), so later lines can be added as files only.
- Write `Tools/Voice/README.md`: how to regenerate a line with Kokoro (voice name, speed, the command), how to add a line, and the two naming rules.
- **Do not voice anything else.** Full voicing is the owner's decision after he hears this.

**Done when:** with the toggle on, each of the five lines plays its clip in game; off, nothing plays; a test checks both.

## AB-4 Build 0.1.3-audio and summary

- Build **0.1.3-audio** to `C:\Users\antho\CRPG\Builds\` (zip, README, licences, updated Credits). **Never** into the playtest folder.
- Smoke test and built-player tests on a test data folder.
- `docs/batch-9b-summary.md`: what fills each cue, the new cues, licences, what's still thin, how to try the voice test (Options → Voiced lines), and "Questions for the owner".

**Done when:** the build runs, tests pass, the summary is pushed.
