# Batch 5 summary: polish and look

Batch 5 (U-1 to U-7) ran unattended on 2026-12-12, with Batch 4c (story fixes, `docs/batch-4c-summary.md`) between U-5 and U-6. Every task is pushed, and each one's Result in `TASKS.md` has the details and the questions.

## Owner's to-do list (downloads first)

**Free downloads that would make the biggest difference** (details in `docs/art/needs.md` and `docs/audio/needs.md`):
1. **Combat animations** for the Polytope humanoid rig: melee swings, bow and throw, spellcasting, hit reaction, death, block. Mixamo has all of these (it needs your free Adobe account). Put them in `Assets/ThirdParty/Animations/`.
2. **Sound effects:** weapon hits and misses, a shield block, a bow, spell casts and impacts, a heal, a body fall, coins, a UI click, a door and a cold whisper. Kenney's audio packs (CC0) or a free Asset Store pack would cover most of them.
3. **Ambience loops:** town, tavern, chapel, mine, the Breach, the road.
4. **Music for the Breach and the dreams** (the two music slots still silent).
5. **Animals:** a rigged low-poly rat, bat, centipede and spider.
6. Optional: a lying or wounded pose (Dace Hollin), small heraldry decals.

After importing a pack, list it in `docs/third-party-assets.md` (or ask Claude to wire it).

**Decisions waiting on you:**
- Looks and pronouns for Factor Teague, Nab Fletch, Dace Hollin and the four shopkeepers (they're still markers).
- The main character's body: map character creation to Polytope parts (a code task for a later batch).
- The questions in each Result (U-1 to U-7 and 4c-1 to 4c-5). The ones that change the most:
  - U-1: coin text length.
  - U-4: the NPC looks.
  - 4c-2: the Mark's numbers.
  - 4c-5: what counts as "Vance's reading".
  - U-6: a victory sting.

**Done for you, check when you can:**
- `Assets/Resources/Audio/GameMixer.mixer` (your mixer) is committed. It now has the Music, Effects, Voice and Ambient child groups and five exposed volumes. The Options sliders drive them.

## What changed

| Task | In short |
|---|---|
| U-1 | Coins as pennies, shillings, crowns and sovereigns everywhere. A Talk action for companions. Scrolls in the chapel stores and at Fennick's. The three Devoted moves. Round-2 checks. HUD fixes at 1280×720. |
| U-2 | Reedfolk, dragonblood and duskwalker as world data (not player choices), checked against the Archives. |
| U-3 | Readable mines, Breach and Burnt Mill. Brighter dusk. A hover highlight. A Brightness option. |
| U-4 | Figures for the Vigil, the Touched, the constructs, the human foes and the named NPCs (ghost and frost shaders, Blender models). |
| U-5 | Combat feel: hit flashes, push-backs, sparks, misses, falls, a camera shake on criticals, spell bolts, bursts, cones, lines and heals (Hovl effects). |
| 4c-1 to 4c-5 | The 34 story fixes from review round 3: dead ends, the Mark's numbers and offers, lore, voice, and the owner's choices. |
| U-6 | Audio: music by situation, ambience by area, effect hooks, both music packs wired, the mixer completed. |
| U-7 | Two new playthroughs (a cleric who breaks and atones; a hero who always accepts the Mark), text checks, the Windows build with `-smoketest`. |

## Final checks (U-7)
- **Tests:** EditMode 1377 passed, 1 skipped. PlayMode 104 passed; the 36 skipped are the screenshot runs, which run separately in the editor window.
- **Playthroughs:**
  - The four Batch 4 playthroughs pass: Thorne, the Church, the bank and Blackwood, each with the ward mended or broken, saving and loading in the Breach and after the end.
  - Two new runs (`PlaythroughRunsTests`) play the real Mark scenes in story order.
    - **Always accepting:** the Mark rises in all eight Mark scenes and ends Marked, never Claimed.
    - **A cleric of St. Hilde:** warned twice, cut off at the third bargain, atones with Father Tobin (paying the materials), then mends the ward and finishes the story.
- **Text checks:**
  - No "Vaelthas" anywhere the player can see.
  - No "Pyre" in any display name or line (new test).
  - Townsfolk never say "Vigil" or "ward stone" before M6 (new test; only Father Tobin, the companions, Vance and the Mark may).
  - `docs/story/choices-and-flags.md` is rebuilt.
- **Windows build:** `Builds/Windows/Crpg.exe` (184 MB, 11 scenes). `-smoketest` **passes**: Quick Start, Silverdell, the mine gate, the vermin nest won in round 2, a quicksave, the main menu, then Continue.
  - **Bug found:** the smoke test had been failing since T-4. The mine gate only opens after M2's leads (`flag.m2-leads-done`), and the smoke test skips the story. A conversation also blocked its quicksave.
  - **Fix:** it now sets that flag and closes any open conversation before saving.

## Before and after

"Before" is the start of Batch 5 (taken in U-3 with the old lighting, and the T-9 end screen). "After" is `U7_AfterBatch5`, at 1920×1080.

| | Before | After |
|---|---|---|
| Silverdell | ![](screenshots/U-3-before-3.png) | ![](screenshots/U-7-1.png) |
| A mine fight | ![](screenshots/U-3-before-6.png) | ![](screenshots/U-7-2.png) |
| The Breach | ![](screenshots/U-3-before-7.png) | ![](screenshots/U-7-3.png) |
| The Burnt Mill | ![](screenshots/U-3-before-8.png) | ![](screenshots/U-7-4.png) |
| The end screen | ![](screenshots/T-9-3.png) | ![](screenshots/U-7-5.png) |

The "after" fight still shows capsules for the crawlers and a placeholder body for the main character. Both wait on items at the top of this page: the animal downloads and mapping character creation to Polytope parts.
