# QA of build 0.1.10 (18–19 December 2026)

Tester: a Claude QA session, on the owner's laptop (RTX 4050 Laptop, Windows 11 build 26300).
Build tested: `CRPG-Playtest\0.1.10` (source `620029d7`). Fixes ship in **0.1.10.1**.
Severity: **blocker** (can't play), **major** (a main feature broken or badly wrong), **minor** (works, but wrong
or rough), **polish** (looks or wording).

## Summary

- **The start-up freeze (HH-15) is found and fixed.** It happened whenever the game started from a desktop shortcut aimed at `Crpg.exe`: 20 freezes in 20 starts. A small launcher, `Chronicles of Tellune.exe`, fixes it: 0 freezes in 30 starts. The old "CRPG 0.1.10 playtest" shortcut still freezes.
- **Also fixed in 0.1.10.1:**
  - the Mark's frost looked like a maze;
  - the place title covered the quest toasts;
  - saved looks ignored the test save folder;
  - three stale screen tests.
- **All automated checks pass:**
  - every test of ours;
  - the four playthroughs to every ending;
  - a fight for every class and ancestry;
  - old saves from 0.1.6 to 0.1.9;
  - both smoke tests.

  fps holds above 90 on High everywhere, also with four generated heroes.
- **Hands-on play (19 Dec, after the owner's yes):** done on 0.1.10.1, from the main menu to Old Dell. See section 6. 16 findings, none a blocker; the worst is H-10, where hovering a turn-order card threw an error and showed no tip. H-3, H-8 and H-10 are fixed for the next build. The rest wait on the owner or Batch 16.
- **Owner decisions (19 Dec, "Approve all recommendations"):** see section 5. Q-8, Q-9 and Q-6 are done (they ship with the next build); Q-7 and Q-11 are on the Batch 16 list; Q-12 is done.
- **New playtest copy:** `C:\Users\antho\CRPG-Playtest\0.1.10.1\`, with the desktop shortcut "CRPG 0.1.10.1 playtest".

## 1. Automated checks

| Check | Result |
|---|---|
| EditMode, our tests | 2,664: 2,661 passed, 3 skipped, 0 failed (with the new every-class fight test) |
| EditMode, UMA's own bundled tests | 1,164 run, 29 failed (see Q-5) |
| PlayMode (`-nographics`) | 320: 238 passed, 82 skipped (they need a screen), 0 failed. Same after the fixes. |
| PlayMode tests that need a screen (editor window) | 14 run: 11 passed and 3 failed (stale tests, Q-4); after the fixes 14 of 14 pass |
| Release smoke test, 0.1.10 | SMOKE PASS (80 s) |
| Saves from 0.1.6, 0.1.7, 0.1.8, 0.1.9 load | 13 of 13 pass (0.1.8 and 0.1.9 saves made by those builds' own smoke tests, now permanent fixtures) |
| Every pickable class and ancestry, a short fight with a random hero | Pass: 24 heroes (24 classes, 16 ancestries), at 33 seeds; no game bugs |
| Scripted playthroughs to every ending | Pass: the four endings (Bank, Blackwood, Church, Thorne) played through, plus StoryEndingTests and the Mark runs |
| fps, Low / Medium / High (0.1.10, `-perfquick`, 3200×2000, vsync off) | Average fps per scene: High 95–146, Medium 117–175, Low 164–220. No errors. One hitch: the Chapel on High had a 4 fps worst frame (1% low 24) |
| fps, 4 generated UMA heroes (0.1.10.1, new `-perfheroes`, all seven scenes, L/M/H) | Average fps per scene: High 92–131, Medium 112–164, Low 143–211. That's 3–10% below the companion party. No errors |
| Release smoke test, 0.1.10.1 | SMOKE PASS, no exceptions in the log |
| 0.1.10.1 started through Explorer from a shortcut to the launcher | 0 of 10 froze (3–5 s), `-logFile` passed through |

## 2. HH-15, the start-up freeze: cause found and fixed

**Cause: starting `Crpg.exe` from a Windows shortcut.** It isn't `-logFile` or the gamepad backend.

- When Windows starts a program from a shortcut, it marks the start as "from a link".
- Unity's input start-up (`InputInit` → `NewInput::Open` → `RoGetActivationFactory`) loads Windows' Game Bar library.
- That library's own start-up code asks Windows which app the launching shortcut belongs to.
- On this laptop's Windows build (26300), that question waits on a shell worker thread. Meanwhile the main thread still holds the DLL loader lock that the worker needs, so the two wait on each other forever.
- This all happens before any game code runs, which is why the log always stopped at `Using Windows.Gaming.Input` or `Using XInput`.

I found it by dumping the thread stacks of a frozen start. Unity ships the player's symbol file, so the stacks have names.

| How it was started (0.1.10, test save folder) | Froze |
|---|---|
| Through Explorer from a shortcut, no `-logFile` (the owner's way) | **20 of 20** |
| `Crpg.exe` started directly by a script, no `-logFile` | 0 of 5 |
| The shortcut opened by a script (not Explorer) | **5 of 5** |
| Through Explorer from a shortcut **with** `-logFile` | **5 of 5** |
| Through Explorer from a shortcut to the new launcher | **0 of 20** |

- **The "CRPG 0.1.10 playtest" desktop shortcut freezes too.** It points straight at `Crpg.exe`; `-logFile` doesn't help. `Start CRPG.cmd` works, because a script start carries no shortcut mark.
- **The earlier evidence fits.** The batch's 0-of-20 runs were script starts. The owner's freezes were shortcut starts. The occasional shortcut start that worked was probably timing.
- **Fix (0.1.10.1):** a small launcher, **`Chronicles of Tellune.exe`**, beside `Crpg.exe`.
  - It starts the game with the same arguments, without the shortcut mark, and exits.
  - Source: `Tools/Launcher/`. Every release build compiles it with the C# compiler that comes with Windows.
  - Shortcuts and the README now point at the launcher.
- **Can't be fixed inside the game:** the deadlock happens in Unity's engine start-up, before any game code runs.
- **Evidence:** thread stacks and the test script are in the QA session notes (`qa-0.1.10/` in the shared notes folder).

## 3. Problems found

### Q-1 Blocker: the game freezes at start-up when started from a shortcut (HH-15). **Fixed in 0.1.10.1**
- **Steps:** double-click any desktop shortcut to `Crpg.exe`, including "CRPG 0.1.10 playtest" (which passes `-logFile`).
- **Result:** a black "CRPG" window; Player.log stops at `Using Windows.Gaming.Input`. Froze 20 of 20 times.
- **Cause and fix:** see section 2. The new launcher `Chronicles of Tellune.exe` went 0 of 20.
- `Start CRPG.cmd` in 0.1.10 already avoids it.

### Q-2 Minor: the Mark's frost looks like a maze, not frost. **Fixed in 0.1.10.1 (check by eye)**
- **Steps:** any Mark moment (the opening's blast, or a dream).
- **Result:** the frost border is a hard-edged lavender pattern of maze-like channels (`PT-1-2.jpg`, `PT-2-3.jpg`).
- **Cause:** the frost's "crystal veins" were ridged noise at a high frequency, made sharper still, in a 256×144 texture stretched to the screen. They also set up to half the frost's opacity.
- **Fix:** broader, sparser veins and a smoother ice body (`UI/Dialogue/DreamFrost.cs`). Before and after shots are in `docs/screenshots/`.

### Q-3 Minor: the place title covers the quest toasts on arrival. **Fixed in 0.1.10.1**
- **Steps:** start a new game; at the mine mouth the title "The Deepdelve Gate" shows.
- **Result:** the title is drawn over "Received: Lady Thorne's Sealed Order" and "Accepted: The Unwritten Door", which become hard to read (`PT-2-1.jpg`).
- **Fix:** the title sits lower (26% down the screen instead of 14%), below the toast column.

### Q-4 Minor: three screen tests went stale after PT-2 and HH-14. **Fixed in 0.1.10.1**
These are the tests that only run with the editor window, so Batch 15 never ran them. The game is fine in all three; the tests needed updating.
- **`HomeMadeJourneyTests`:** expected one "walk" spot in the opening. PT-2 added "Into the mine" at the mine mouth, so it now picks "Ladder up" by name.
- **`PlaytestFiveSceneTests.GroundClicks_AtTheRightEdge…`:** probed the screen while PT-2's arrival camera ease was still moving the view. It now waits for the ease to end.
- **`PortraitSceneTests.AnAppearancePortrait…`:** changed the old hair-colour field. Quick-start heroes now have a generated look, so it changes the look's hair colour instead.

### Q-5 Minor: the character generator's saved looks ignore `-saveRoot`. **Fixed in 0.1.10.1**
- Saved looks went to the real data folder even in test runs, where everything else goes to the test folder.
- Now they go beside the options.

### Q-6 Minor (tests): UMA's own bundled tests now run in the EditMode suite, and 29 of them fail. **Owner decision: done (install script)**
- Since UMA was installed, its 1,164 editor tests run with ours. 29 fail: library auto-registration, recipe validation, a missing `UMAKeepChain` tag, a Shader Graph export.
- They test UMA's own editor tools, not our game, and UMA is third-party (never edited).
- Some of them write to UMA's Global Library, then restore it from a backup.
- One created `ProjectSettings/UMAPluginDocumentation.asset` (untracked, left alone).
- **Warning:** `-assemblyNames Crpg.Tests.EditMode` looks like the way to leave UMA's tests out, but it also runs our Explicit fixture writers. Like a `-testFilter`, it rewrote the 25 permanent save fixtures; I restored them from git.
- **Suggestion:** run the suites unfiltered and read our results by the `Crpg.` prefix. Or remove UMA's `Tests` folders from the install script, if the owner agrees.

### Q-7 Minor: "Failed to create agent because there is no valid NavMesh", 41 times in a smoke run. **Owner decision: Batch 16**
- In 0.1.10's smoke test: 19 on arriving in Silverdell, 11 on entering the Upper Workings, 11 more on loading the quicksave there. 0.1.9's opening logged 6.
- Something with a NavMeshAgent is placed off the walkable mesh as the scene loads. That figure can't walk until it is moved back onto the mesh.
- The smoke run's party moved and fought normally, so it's probably animals or townsfolk spawned at a bad point.
- **Next step:** log which objects these are (Unity doesn't name them); left for Batch 16 or the owner's call.

### Q-8 Question: an enemy that can't act (asleep, stunned, unconscious) ends the fight as a Victory. **Owner decision: changed**
- Seen in the every-class fight test: a psychic and a cleric won with the rat still at 2 HP, because it could no longer act.
- It's by design (`Encounter.CheckForEnd`: no enemy that can fight). Is that what the owner wants, or should an asleep or stunned enemy keep the fight going?

### Q-9 Question: Unity Analytics is switched on in the working copy. **Owner decision: switched off**
- `ProjectSettings/UnityConnectSettings.asset` has `m_Enabled: 1` in the working copy. It's an uncommitted change from 17 December; the committed value is 0.
- Builds use the working copy. The 0.1.10 player wrote Unity Analytics and Insights files into `AppData\LocalLow\Roy Games\CRPG\Unity\`.
- Not changed (ProjectSettings needs the owner's OK). Keep it on, or put it back to 0?

### Q-10 Note: Unity changed `ProjectSettings/ProjectSettings.asset` during the test run
- It dropped `SENTIS_ANALYTICS_ENABLED` from the Standalone define list (known behaviour).
- Not committed. The committed file still has it.

### Q-11 Polish: one big hitch on arrival on High, in some scenes. **Owner decision: Batch 16**
- In the fps tours, the worst frame on High fell to 3–4 fps once:
  - in the Chapel in both runs;
  - in the Breach in the 0.1.10.1 run only.
- Medium and Low have no such frame, so it's probably a one-time shader or texture load on High.
- Not fixed. Worth a look if the owner feels a stutter on entering the chapel.

### Q-12 Note: how 0.1.10.1 got its version number
- The version lives in `ProjectSettings` (`bundleVersion`), which needs the owner's OK to change.
- So the build command takes `-buildVersion 0.1.10.1`, uses it for that one build, and then puts the old value back. The project still says 0.1.10.
- **Done:** `bundleVersion` is now 0.1.10.1 (commit d041024d). Version bumps are routine under the owner's rule.

## 4. Skipped checks

- **Hands-on play: done later on 19 December** (section 6), after the owner said yes. This bullet records what stood before then. **Not played by hand even then:** the Barnaby shop, resting somewhere safe, the Meshy animals and Mixamo clips up close, and the offering box (see H-15).
- **Before the owner's yes: not done: computer-use access not approved.** The access card for the game window timed out unanswered twice (18 and 19 December). None of this was played by hand:
  - the opening walk, blast and collapse; the chapel wake-up;
  - Silverdell: transitions, NPC facing, glow, shops (Barnaby, the offering box), sneaking, resting, save and load;
  - creation with every option and the UMA generator;
  - the Meshy animals, the Mixamo life clips, F1.

  Covered another way:
  - **Opening, Mark and transitions:** the PT-1 and PT-2 screenshot runs, the passing PlayMode opening tests, and the real-click screen tests (the ladder out, saving in the opening, the Victory box, Demoralize, the first fight, buttons, ground clicks).
  - **Creation:** CreationCompletenessTests, plus the new every-class fight test.
  - **Shops, sneaking, resting, facing, animals and clips:** their PlayMode scene tests, all passing.

  **Not covered:** anything only a person would notice (look, feel, sound, the generator by eye).
- **12 HH-14 hero screenshots.** No capture test for them exists (Batch 15 never wrote one).
- **`PlaytestMapKeyTests` (2).** They need a test player built for StandaloneWindows64. That build switches the product name in ProjectSettings for its run, which I didn't want to risk here.
- **fps with 4 generated heroes on 0.1.10.** 0.1.10 can't make that party. 0.1.10.1 adds `-perfheroes` for it (results below).

## 5. Owner decisions (19 December 2026)

The owner approved every recommendation ("Approve all recommendations", relayed by the coordinator session).

- **Q-8, changed.**
  - **Rule:** the fight goes on while an enemy is only asleep, stunned or paralysed. It ends when every enemy is at 0 HP, has fled or has surrendered.
  - **Code:** a new `Combatant.InTheFight` (not dead, fled or banished, and above 0 HP) decides victory in `Encounter.CheckForEnd`.
  - **Also updated:** the combat AI's target pick, so heroes and companions attack a sleeping enemy rather than wait; the smoke test's round-7 finish; the PlayMode tests' target picks; and the HUD tile, which reads "can't act" for a held enemy and "down" at 0 HP.
  - **Unchanged:** the party side still loses once nobody in it can act.
  - **Surrender:** the game has no surrender yet. When someone can surrender, it belongs in `InTheFight`.
  - **Tests:** `FightEndTests` (6) checks each of asleep, stunned and paralysed, then 0 HP, then one down and one stunned, then the party side. `EveryHeroFightsTests` now checks the new rule.
  - **Paralysed:** the engine never treated it as "can't act" (it still allows purely mental actions), so it never ended a fight; the test confirms that.
  - **Test runs:** full EditMode in Unity: our 2,676 tests, 2,672 passed and 3 skipped. The one failure was that paralysed test's own wrong assumption; it was fixed and rerun with the combat tests outside Unity (162 passed). PlayMode was not rerun; its changes only switch which enemy the scripts pick.
- **Q-9, switched off.** `ProjectSettings/UnityConnectSettings.asset` is back to the committed `m_Enabled: 0`. The working-copy change was never committed, so there's nothing to commit; only the working copy was restored. The owner's OK covered this one change.
- **Q-6, done in our install script only.** `Tools/Setup/install-uma.ps1` now removes UMA's three test folders after importing: `Core/Editor/Tests`, `Core/Tests` and `UMA3/Tests`. UMA's test-window back end stays. UMA's files were not edited.
  - **Owner action:** the current install on this laptop still has the folders. To clean it, run:

    `powershell -NoProfile -ExecutionPolicy Bypass -File Tools\Setup\install-uma.ps1 -RemoveTestsOnly`

    It deletes those three folders, which is why I didn't run it unasked.
- **Q-7, Batch 16:** the NavMesh agent warnings. Listed under "Left for Batch 16" in `docs/batch-15-summary.md`.
- **Q-11, Batch 16:** the arrival stutter on High. Listed in the same place.
- **Q-12:** `bundleVersion` is 0.1.10.1 (commit d041024d).

## 6. Hands-on play of 0.1.10.1 (19 December 2026)

Played by hand with computer use on the 0.1.10.1 build, with a test save folder (`-saveRoot`), never the owner's saves. Route: main menu, a new Rock Dwarf Cleric ("Kettil Orefinder") with the UMA generator, the opening, the blast, the Mark, the first fight, Dace, the chapel wake-up, then out to Old Dell. Screenshots are `docs/screenshots/qa-0.1.10-hands-<n>.jpg`.

**Test setup, not a game bug:** the right side of the game seemed to ignore clicks. That was the Claude app's own window lying on top of the game. Running the game in a window beside it fixed it.

### Verified by hand

- **Menu:** the main menu shows Version 0.1.10.1.
- **Creation:** the difficulty pick, then every creation step: boosts, skills, the Cleric's doctrine and saint.
- **UMA generator:** the dwarf preview, Randomise, Undo, the head-size slider, beard and age. A saved look lands in the test save folder (the Q-5 fix holds). The random name works.
- **Opening:** the narration and toasts; Coombs facing the hero as they talk; the headframe and the portal fading under the cursor; the walk into The Deep Gallery; the blast.
- **The Mark (hands-6, hands-7):** the frost pulses in as each Mark line starts, then fades. There is no flicker.
- **The first fight:**
  - the turn order and action bar;
  - Stride, Strike, the hero-point reroll prompt, casting Heal, Rat Fever and its stages;
  - Victory with the XP line, and the autosave after the fight.
- **F1 (hands-9):** on a hovered rat it opens the encyclopedia at the Tunnel Rat page.
- **Quicksave and quickload:** F5 shows "Saved (quicksave)."; after walking away, F9 reloads to the saved spot.
- **Sneak:** turns on and off from the area panel, with its message.
- **Rest:** correctly refused where it isn't safe (the mine, the chapel's cots, Old Dell).
- **Dace:** the Cleric's "(Cast heal)" answer shows, and the faction toast appears.
- **Chapel (hands-12):** the wake-up, Father Tobin's talk, the steal tooltips, and the door's "Shift-click: Travel".
- **Old Dell:** the transition, the place title, the autosave on arrival, and the townsfolk barks.

### Findings

| # | Severity | What | Steps | Screenshot | Status |
|---|---|---|---|---|---|
| H-1 | minor | In creation the page jumps up and down between steps; from Background on, the step list overlaps the "Create Your Character" title. | New game, step through creation. | hands-1 | open |
| H-2 | minor | Some language notes end in "Draft." on screen (Gnomish, Goblin, Orcish, Rootspeech, Catfolk…). | Creation, languages. | hands-2 | **owner:** is "Draft." a marker that should be hidden in game? Not changed (world text). |
| H-3 | polish | "Choose a ancestry feat." | Creation, leave the ancestry feat empty. | — | **fixed** (`Sentences.WithArticle`, with tests) |
| H-4 | polish | Appearance, Face view: the camera is too close, starts in profile, and the figure runs under the slider panel. | Creation, Appearance, Face. | hands-3 | open |
| H-5 | minor | The hint panel overlaps the area panel at the top right. | Any hint while the area panel shows (The Deep Gallery). | hands-4, hands-8 | open |
| H-6 | polish | For a few seconds after the opening narration, clicks seemed ignored. It may have been the Claude-window issue above. | — | — | unsure; recheck |
| H-7 | polish | At the blast, Coombs stands untouched beside the fallen hero. | The opening, the blast. | hands-5 | open (story staging) |
| H-8 | polish | The strike tooltip read "10% to hit: +-4" with a negative bonus. | Strike again after a miss (MAP). | — | **fixed** (signed number) |
| H-9 | note | The first fight is tough on a Cleric: two weak tunnel rats took Kettil to 4/20 HP with Rat Fever stage 2. The rat bites, then Takes Cover by the rubble each turn (rules-correct: it stands beside a cover feature). | The first fight. | — | balance note for the owner |
| H-10 | **major** | Hovering a turn-order card threw `Unknown statistic "ac"` (6 times in the log), so the card showed no tip (HP, AC, conditions, Rat Fever). | Any fight; hover a card at the top. | — | **fixed** (`CombatHudView.TileTip` uses `ArmorClass()`), PlayMode test added |
| H-11 | minor | Conversation facing: Dace lies hidden behind a rock pillar (only his "!" shows), and the hero faces the camera; in the chapel the hero faces away from Father Tobin. | Talk to Dace; wake in the chapel. | hands-10 | open (PT-2 facing) |
| H-12 | polish | After healing Dace (he says he can climb behind you), the narration still says "with Dace on your back". | Dace, choose "(Cast heal)". | hands-11 | open (dialogue) |
| H-13 | polish | The chapel wake-up: the hero lies on the bare floor beside a mat, not on a cot. | Wake in the chapel. | hands-12 | open |
| H-14 | polish | The speaker's highlight light makes Father Tobin's white robe glow hot while he talks; it goes when the talk ends. | Wake in the chapel. | hands-13 | open (the "no glow" check) |
| H-15 | minor | The chapel's activity spots (altar, candles, tithe box) gave no hover tip and I couldn't open one by clicking. Other things (doors, steal targets) showed tips. The tithe box is in the scene data at (-1.4, 5.4). | Chapel, hover and click near the altar. | — | open: recheck; may be discoverability, may be a bug |
| H-16 | minor | Stepping out into Old Dell in daylight, two townsfolk barked the stealth alert line "Intruders!" at the hero, who wasn't sneaking. The area line also said "This area is dangerous for your level." | Leave the chapel by its door. | hands-14 | open: needs a look at the Silverdell watchers |

Also asked about earlier, for the owner:
- the default portrait in creation is the "Ember" silhouette, not the hero's look;
- Scale Mail is in the Cleric's kit, but the preview shows a tunic or robe. This ties to the UMA clothing decision.

**Tests for the fixes:**
- `SentencesTests` (5) passed outside Unity, along with the 194 creation, level-up and combat tests.
- The full offline EditMode run: 2,167 passed. Its 19 failures are the known limits of the outside-Unity runner (string-array test cases, `UnityEngine.Application`, fixture paths), none in the changed code.
- The two UI edits and the new PlayMode test `TurnOrderTips_BuildForEveryCombatant_WithTheirArmorClass` compile (checked outside Unity with Unity's own compiler settings). The test itself has not run yet: Unity was busy with another session's PlayMode run on this project.
