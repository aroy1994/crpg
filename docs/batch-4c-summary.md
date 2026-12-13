# Batch 4c summary: story fixes (review round 3)

All 34 fixes from `docs/systems/batch-4c.md` are in, in five pushed tasks (4c-1 to 4c-5). Every fix has a test. The details and the questions for the owner are in each task's Result in `TASKS.md`.

## How the fixes are tested
- **A new headless Yarn runner** (`Tests/EditMode/Game/YarnRun.cs`) plays real Yarn nodes in EditMode. It uses the real `DialogueApi`, functions and commands, and picks options by preference. Most fixes are tested by playing the branch to its end and checking flags, quest states and lines. That's faster and more exact than PlayMode.
- `StoryFixes4c1Tests` to `StoryFixes4c5Tests`: 37, 10, 14, 7 and 13 cases.
- The four Batch 4 playthroughs (`PlaythroughSceneTests`: Thorne/strong/mended, Church/solid/broken, Bank/thin/mended, Blackwood/strong/broken) pass, as do the other story scene tests and the text checks (`DialogueScriptTests`).
- `docs/story/choices-and-flags.md` is rebuilt.

## What changed, in short
- **Branches that broke (4c-1):**
  - Harrow is no longer named at M7 after C1 dealt with him.
  - C1 after M7 follows Harrow's fate (a cell scene, "He's gone. Another day.", or as written).
  - Wren at camp still hears of the sale. Tobin's atonement is an option, not a gate.
  - S3 can't dead-end: the brew can be retried, Rook's offer repeats, and a new herbalist, **Goodwife Agna Pike**, sells wakeroot.
  - Rook's stare is offered once. Tobs's secret plays when he rejoins or is talked to.
  - Companion quests fail when the companion leaves. A bribed Vettel warns Vane.
  - Thorne, Penn, Vane and Rook each have one line after the ending. A Cleared Rook leaves.
- **The Mark (4c-2):**
  - Always accepting on the main path totals 51 (Marked).
  - New Whispered Secrets: Penn, Vane and the council.
  - **Second Chance** (reroll a failed main-quest check) and **Cold Surge** (+1d6 void on a hit, in fights from the Breach on) are built. They share three offers in the release, so Claimed (70) stays out of reach.
  - Void damage no longer harms undead (AoN Remaster).
  - The fragment taken with the Mark's help is hidden from the Vigil.
- **Lore (4c-3):**
  - The Empire, Wren's years, Rook's and Vane's lines.
  - The Church in undyed white with the gold ray, and Kell in the Ashen's red-bordered grey (text and model colors).
  - Elsa and the Greenwardens.
  - Tobs's tags and MERRIWEATHER, and the dead on the chapel list.
  - Thorne's messenger, the leads summary, Vettel's regiment, the Ravensmoor campaign, Fletch, and the lamps for the dead.
  - No firearms anywhere the player reads.
- **Voice (4c-4):** "Inquisitor Rook" everywhere, Rook asks twice in M2, fewer repeats ("Lovely", "rarer than you'd think"), and the Mark's lines in M6.
- **Owner choices (4c-5):**
  - Each extra Vigil preparation lowers the Diplomacy DC by 1, through a new `#dc_less:flag` check tag.
  - Bea Holloway is a sixth proof source.
  - Wren and Vance react at every proof choice.

## New content IDs
- **Flags:** `flag.c1-harrow-escaped`, `flag.c1-after-m7-seen`, `flag.m4-rook-stare-offered`, `flag.s3-wakeroot-bought`, `flag.m2-penn-whispered`, `flag.m4-harrow-whispered`, `flag.m7-mark-listened`, `flag.m6-fragment-hidden`, `flag.mark-boon-offers`, `flag.m6-vigil-extra-preparations`.
- **Banter:** `banter.c1-after-m7`, `banter.tobs-secret-later`.
- **Individual:** `individual.agna-pike`.
- **Yarn function:** `recruited(id)`.
- **Check tag:** `#dc_less:`.

## For the Decisions Log
- Second Chance and Cold Surge share a budget of three offers in the release (PM default reading; see the 4c-2 questions).
- Void damage harms only the living. Undead and void-healing creatures ignore it.
- "Main-quest check" means any check option with a `line:m1_`–`line:m7_` ID.
- Goodwife Agna Pike sells wakeroot for 3 crowns (S3's last resort).
- A Cleared Rook leaves after the ending, and S5 can't start after M7 unless he Watches.
