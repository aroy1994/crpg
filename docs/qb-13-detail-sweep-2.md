# QB-13 detail sweep 2: UI, animation, sound and the developer switch (non-text)

Done offline from code, data and scene files (no Unity run). Every fix is in one patch script:
`C:\Users\antho\AppData\Local\Temp\claude\s\905254716342\scratchpad\r6\sweep2.js` (`node sweep2.js <repo root> [dry]`; it stops and writes nothing if any target isn't found exactly once). It was applied to a copy of the code and compiled: Crpg.Rules, Data, Game, Unity, UI, Editor, Tests.EditMode and Tests.PlayMode all build with no errors.

Text, dialogue, placeholder text and camera spots were left to the other helpers.

## Fixed (10)

**UI**
1. **Six tooltips that never showed.** `VisualElement.tooltip` only works in the Editor, so these did nothing in the game. They now use hover boxes:
   - the member tab: the name, then hero points, a level-up waiting and "Right-click to talk" in one box (`PartyScreens.MemberTabTip`);
   - the full name on the exploration panel's short names;
   - clothing-tint swatches in creation;
   - the look generator's skin, hair and eye swatches, through a new `UiKit.Tip` that makes one box per screen root;
   - the travel list had a duplicate of the words already shown beside it, so that one was removed.
2. **Hover states where there were none.**
   - Quiet buttons (17 uses: Cancel, Back, the close crosses, the map's tabs, the atlas path) showed no hover at all. They now get a warm wash and brighter text.
   - Portrait cards, member tabs and colour swatches used the default theme's grey. They now get the brass edge the option cards use, and a chosen one keeps its chosen look under the pointer (appended to `crpg.uss`).
3. **One sound for everything pressable.** The click and the hover tick moved into `UiKit.ActOnPress`. Portrait cards, quick-start cards, member tabs, map pins, map legend rows, option cards and swatches were silent before. Swatches now act on the press, like every other button.
4. **Hover boxes that got stuck.** A box stayed up when its element was redrawn under the pointer, because no pointer-leave ever came. `HoverTip` now hides the box when its own element leaves the panel.
5. **The map now plays the open and close window sounds**, like the other windows.

**Sound**
6. **The end screen has music.** `audio.music.victory` was made for "the end screen" but nothing asked for it. `EndPanel` now sets it as the music override and clears it on "Return to Silverdell". Going to the main menu resets it already.
7. **Seven creatures made no sound when hit.** Each now uses an existing cue:
   - compact-miner, hired-sword, town-watchman, ada-moss and hired-captain use `creature-human`, like every other human;
   - hunting-spider uses `creature-crawler`;
   - giant-bat uses `creature-rat`, a squeal.

**Animation and figures**
8. **The town horses never appeared in a release build.** The stable horse and the two at the Grey Company camp had no model, so outside developer mode they were skipped, and in developer mode they were cubes. They now use the imported Meshy horse: rigged, with idle and walk clips and `horse.controller`, about 1.8 m tall, tethered.

**The one developer switch** (the coordinator's added item)
9. **A save that names no scene opened the test grounds, even in a release build.** It now opens Silverdell when the switch is off. `SaveService.SceneFor` does this.
10. **The release test now covers more.**
    - `ReleaseModeTests.AReleaseBuild_KeepsTheOtherDeveloperToolsShut` (PlayMode) covers the travel "unlock every area" option, the F8 senses overlay and the save fallback.
    - `QbDetailSweepTests.EveryWorldLabelInTheStoryScenes_IsDeveloperOnly` (EditMode) reads all 7 story scenes and checks that every floating label carries DevOnly. The old test only checked the opening.

**Tests:** `Tests/EditMode/Game/QbDetailSweepTests.cs` is new, with 7 tests:
- no `.tooltip =` anywhere in the UI code;
- every pressable kind has a visible hover rule;
- `ActOnPress` plays the click and the tick;
- the map sounds and the victory cue are hooked up;
- every human grunts when hit, and the spider and bat have sounds;
- the horses use the Meshy model;
- world labels are developer-only.

`ReleaseModeTests` has one more test. No existing test expectation changed.

## Left, with reason

**Cursors.** There are only four: normal, "use", steal (owned) and door. Talking and looting both show "use". There is nothing for attack or for a spot you can't walk to, and combat never changes the cursor. This needs the cursor set Graphic Design has listed in `docs/art/ui/needs.md` (pointer, talk, use, attack, travel, can't), then a small hook in `PartyScreens.Hover` and in combat targeting.

**UI**
- The exploration activity button (Scout, Search and so on) has no hover box explaining what the activity does. This needs writing, so it belongs to the text session.
- The member tab's new box has three short lines of my own: "◆ N hero points", "▲ Ready to level up" and "Right-click to talk to X". The text helper may want to reword them.

**Figures**
- Goats (Old Dell), the fox and the deer (Dellwood) have no models, so they are skipped in release builds. They need Meshy models. The moths are particles and are fine.
- Seven creatures have no figure and would show as capsules: bewitched-broom, bone-sentry, breach-brood-horror, hollow-banner-hedge-caster, kindle-wisp, pyre-zealot and thornling. None of them is placed in any encounter, so none can appear in this release.

**Sound (for the Sound session)**
- **Creatures with no hit sound, and no existing clip that fits:**
  - the constructs: vigil-armor and vigil-stone-guardian (need a clank or grind), and bewitched-broom;
  - bone-sentry (a rattle), kindle-wisp (a crackle) and thornling (a rustle);
  - the weapon-hit sound still plays for all of them.
- **Combat actions with no sound of their own:**
  - Trip, Shove, Grapple and Escape;
  - Demoralize and Feint;
  - Raise a Shield, Stand and Step;
  - drinking a potion or using an item;
  - a condition being applied, and the start of a turn;
  - spells that do no damage, which get only the general cast sound.
- **Story beats:**
  - Only the Opening uses `<<sfx>>` (blast, and rockfall twice).
  - The waking tremor (`<<shake 0.8 0.3>>`) and the cold bursts (`cold-up`, `cold-rush`) rely on the violet flash's built-in cold sound, or have none.
  - The chapel, the Burnt Mill, the Deep Works, the Breach, the night raid and the end have no staged sounds at all. The Yarn files belong to the text helper, so this is listed rather than changed.
- **Places:**
  - Interiors (17 rooms in `interiors.silverdell.json`) have no ambience field, so a home, the smithy or the bakery keeps the town's outdoor sound.
  - `audio.place.chickens` is still silent (no free CC0 recording; listed in `silent-cues.json`).
  - The Dell graveyard has no music on purpose (see MusicChooser).
  - Only the 5 test voice lines are voiced.

**Developer switch**
- `-perftest`, `-perfsoak`, `-smoketest` and `-soaktest` start without `-dev` in a release build. They are automation started by launch flags and can't be reached from a menu, data or dialogue. The smoke test needs this, because it checks a release build. Left as is; the owner can decide.
- A save whose own scene is `Test_Movement` still opens there. Only a developer-mode save can contain that scene.

**Not verified offline**
- Whether a readable or book makes a sound as it opens (it may come from the pickup foley).
- Which floor sound plays inside Silverdell's rooms.

## Checked and fine

**UI**
- Screens checked under Code/UI: main menu and quick start, creation and respec, the look generator and mirror, the exploration HUD, map, atlas and travel, the character sheet, inventory, stash, merchant and loot, level-up, prepare spells, spellbook, Standing, journal, Encyclopedia, library, hints, how to play, camp, readables, dialogue, the combat HUD, save and load, options, the game menu, credits, the loading screen, place titles, and the end screen.
- All 70 image `url()`s in `crpg.uss` exist on disk.
- Every icon key that `UiIcons` can produce (actions, conditions, items, UI) has its USS class.
- Every map with a picture has its PNG, and all 4 atlas layers exist.
- Buttons made with `UiKit.Button` (and all `crpg-button` variants) already had a hover state.

**Animation**
- 0 Animators without a controller in the 9 game scenes (222 Animators, all on Humanoid or Humanoid_Female).
- All 38 Polytope figures override their prefab's empty controller.
- The Meshy hens and cats are static meshes moved by code. The dog and the dog lying down have controllers.
- Every direct `Animator.Play` is a snap on purpose (a loaded game, out of sight, or a death pose held). Every other switch uses CrossFade, and every transition in `HumanoidControllerBuilder` has a duration.
- **Named NPCs without a FigureAnimator are not a pop risk.** They kneel, pray, sit and work through `NamedLife.Use` and `LifeClipPlayer`, which crossfade (0.3 s) on the scene's own controller. `FigureAnimator.SetPose` is only used for the party at camp. In fights, combatants use separate figures that have a FigureAnimator.
- A creature's `Motion` is optional and the game works it out when it's missing. Every combatant gets `CreatureMotion`.

**Sound**
- All 130 cues have clips except `place.chickens`, which is listed.
- Every story area has ambience. All area surfaces and painted layers map to footstep cues that exist.
- Every cue is used except `music.victory`, now fixed. The spell-impact and voice cues are built from their names at run time.

**Developer switch**: each item checks `DeveloperMode.IsOn`.
- "Test Fight" in the main menu.
- The test sellsword, the Test Grounds, `Dialogue/Test` and the test quest, encounter and flags: all of these are only reachable inside `Test_Movement`, which only the gated Test Fight opens (and now the save fallback is gated too).
- The test dream needs `flag.test-dreams`, which no real game sets.
- The character sheet's Debug block (+XP, respec, JSON export), the Standing debug block, and "Restart (dev)" on a lost fight.
- The movement readout and the system-font control line (`PartyController`), the F7 camera spots, the F8 senses overlay, and "unlock every area" for travel.
- The look generator's not-yet-shown parts, and the animal stand-ins.
- Every floating world label in all 7 story scenes carries DevOnly (0 without it).
- The quick-start builds are a player feature (four ready-made heroes), not a test tool. The other quick-start builds are only used by the perf probes.
- Release test coverage: the main menu, the opening's labels and both Debug blocks were already covered. The camera spots are covered by CameraSpotTests. Now added: travel unlock, F8, the save fallback, and labels in every story scene.
- "Restart (dev)" and the IMGUI readout still have no automated check (they need a lost fight or OnGUI); they were checked by reading the code.
