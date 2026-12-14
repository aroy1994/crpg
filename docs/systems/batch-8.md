# Batch 8: Round 5 playtest fixes, the Library, animation wiring, build 0.1.2

**Written by the PM, 2026-12-14.** Runs **after Y-1 has merged** both art branches into `main`. Source: "Docs Review (Fable) - Round 5 (Playtest 2)" (the 0.1.1 playtest). Its finding numbers are quoted below as **R5-n**, and every fix you need is written out here, so you don't need the review itself. The owner approved all of the PM's recommendations on 2026-12-14 ("approve all"); they are numbered **D1–D34** (list at the end).

**Run rules:** the "Overnight rules" in `docs/systems/overnight-1.md`: no waiting for an OK, no stopping to ask, "Questions for the owner" in each Result, push after every task, `[!]` and move on if blocked. Finish with `docs/batch-8-summary.md`.

**Order:** Z-1 first: it's the four blockers. Then Z-2 to Z-8 in order.

**For every fix:**
- Reproduce it in the **built player** first where you can, as Batch 7 did. Read `Player.log` if you need it.
- If you can't reproduce something, say so in the Result and fix it defensively only where that's cheap and safe.
- Note on the playtest: the reviewer's clicks were remote (an instant jump-and-press with no mouse movement first). R5-1 and R5-2 may be partly caused by that, and the owner will check both with a real mouse. Fix them so that a jump-and-press works too, because some players use touchpads, tablets or remote tools.

**Tests:** EditMode and PlayMode suites pass after every task. Built-player tests are added where this spec says so. The release build still shows no developer item.

---

## Z-1 Section A: fix before anyone else plays

1. **Buttons that need a double-click (R5-1, R5-16).**
   - Where: hint "Got it", "Save as new", Save/Load "Back", "Load" on a save row, "Rest 8 hours", "Random name".
   - Fix: make every button act on the **first press**, with no hover or focus needed first, like the pause-menu buttons do. The Name box must not steal the press from "Random name".
   - Add a built-player test that clicks each of these once with a press that has no pointer movement before it.
2. **Dead world clicks on the right of the screen (R5-2).**
   - Symptom: outside combat, ground, door and people clicks at roughly the right 30% of the screen are ignored. Buttons there still work.
   - Likely cause: the invisible right-hand panel column (the area box, hints and the combat log) catches the clicks.
   - Fix: empty panel space must let clicks through, so only visible controls take clicks.
   - Test: clicks on the ground at 95% of the screen width, in town and in the mine.
3. **Loading the after-fight autosave restarts the fight (R5-3).**
   - Fix: mark the encounter as beaten **before** the after-fight autosave is written.
   - Test: win a fight, load that autosave, check that the enemies stay dead and the XP is given once.
4. **Finding places in town (R5-4; D1, D17, D18).**
   - Hover names: a name shows when the pointer is over a building's door, an exit, or a person, including NPCs in release builds (D17).
   - Signposts are readable on hover or click.
   - Every journal objective has one line saying where to go, for example "south of the market, down the Ravensmoor road" for the Grey Company camp.
   - Ground that looks walkable but isn't gets a visible edge (fence, rocks or brush) or is made walkable.
   - Keep the compass; there's no map yet (D18). Check that the Outskirts route to the camp can be found by a new player.
5. **Darkness (R5-5; D2).**
   - Dead enemies lie down, or are removed after their death animation; they never stand as if alive.
   - Every enemy that the party has noticed gets an outline or ground ring in darkness.
   - The behind-walls outline (P-2) also shows only for enemies the party has seen (D2).
   - A one-time hint on first entering darkness: "It's dark. Light a torch or cast Light."
   - Keep the rules side as it is: the DC 11 flat check is correct.
6. **An enemy behind the hero can't be clicked (R5-6).** When the pointer is over an enemy's red see-through outline, the click goes to that enemy.
7. **Going into the mine alone (R5-7; D3).**
   - A one-time warning at the mine gate if the party has no companion: "Going in alone?", with a pointer to the Grey Company camp. Going in anyway is allowed.
   - Check that Story difficulty really softens the cutthroats (weak adjustment).
   - Show the dying step before Defeat: the hero is knocked out, dying shows, and hero points can be spent.
   - **Never autosave on a defeat.**
8. **Autosaves (R5-8; D6).**
   - **Five autosave slots per character** (per playthrough), so one game never rolls over another.
   - Migrate the existing shared slots without losing any. Saves are versioned: add a migration and keep the old fixture loading.
   - Take the autosave picture after the new area has drawn, never on a black loading screen.
9. **Click feedback (R5-9).**
   - A small marker where the hero will walk, and a "can't reach" marker when the spot can't be reached.
   - Every "talk" click walks the hero up to the person first; nobody starts a conversation from 25 feet away.
   - Faded trees let clicks through, like faded rocks.

**Done when:** all nine are fixed or listed. The new built-player tests pass: single-press buttons, right-edge clicks, beaten-fight autosave, no autosave on defeat. Screenshots `docs/screenshots/Z-1-1.jpg` (a hover name in town) and `Z-1-2.jpg` (the mine in darkness with outlined enemies).

## Z-2 Combat

1. **Fight start (R5-10):** when a fight starts, show "Combat!" as a short banner and ignore world clicks for about one second, so walking clicks don't spend actions.
2. **Hero-point prompt (R5-11; D4):**
   - Offer it only on saving throws, skill checks, and attack rolls made with no multiple attack penalty; never on attacks at −5 or −10.
   - Say "AC" for attacks, not "DC".
   - A failed flat check is "failure", not "critical failure".
3. **Names (R5-12; D9):** one short display name per creature, the same on turn cards, in the log and in tooltips ("Tunnel Rat 1", "Rubble Crawler"; a weak or elite adjustment shows as a small tag, not in the name). Rename the crawler's poison to match the creature.
4. **Enemy AI (R5-13):** never Stride less than 5 feet.
5. **Out-of-reach Stride (R5-14):** show how far the hero can get along that path with the actions left, and let a second click go there.
6. **Menu habits (R5-15):**
   - The spell menu doesn't reopen after every cast.
   - Esc closes the spell menu first.
   - The Stride tooltip doesn't cover "MAP next".
   - Clicks don't pass through an open Victory box.
   - The action bar shows the real multiple attack penalty for the weapon in hand ("−5", or "−4 agile" only for agile weapons).
7. **Two-click Stride option (D8):** add "Confirm moves with a second click" to Gameplay options, on by default.

**Done when:** all of the above, with an EditMode test for the hero-point rule and one for the AI's minimum Stride.

## Z-3 Character creation and level-up

1. **Unbuilt options (R5-17; D11):**
   - Hide spells that need engine support at creation, on Prepare Spells, and at level-up, as feats are hidden now.
   - Level-up also hides the feats that need engine support.
2. **Starting kit (D12):**
   - A home-made cleric starts with their saint's favored weapon if it's in the item data, otherwise the mace.
   - A **warpriest** also starts with armor and a shield that fit their training. Fact-check the warpriest's armor proficiency on the Archives of Nethys.
3. **Leftovers (R5-18):**
   - Tooltips use the painted skin and sit beside the card, also on the difficulty screen.
   - Bloodline cards get a summary line.
   - Lores are grouped apart from skills.
   - The Spells step doesn't shift the page or overlap the title.
   - The Review page lists the spells chosen.
4. **As built, no change:**
   - the fist needs a free hand (D13);
   - one shared random-name list per ancestry, not split by gender (D14);
   - the saint creed is the first edict (D15).

**Done when:** a warpriest made from scratch has armor, and no unbuilt spell can be picked. Screenshot `Z-3-1.jpg` (the Review page with spells).

## Z-4 Screen, town and dialogue

1. **Hints (R5-19):** clear a hint line when its goal is done or the area changes; show no rat hint with no rat in view.
2. **Night and resting (R5-20; D5, D7):**
   - Keep night, but lift the darkest level so buildings, people and the ground stay readable; the area box shows the true light level.
   - Resting fades out, shows "Eight hours pass." and fades in.
   - **The new-game clock:** the hero wakes in the chapel in the morning, and the day count matches Father Tobin's "asleep three days" (fix the journal's "Day 5").
3. **Indoor lines (R5-21):**
   - Where a character says "sit down" or "sit, if you need to" in the street, change the line to suit standing outdoors. Building interiors come later.
   - A locked door gives a one-line message instead of nothing.
4. **Brunna's gate lines (R5-22):**
   - If the player already has a second lead, she says something like "You've brought me two reasons. The gate's yours." and there is no runner.
   - Keep the runner for when the second lead is found elsewhere.
5. **Question lists (R5-23):**
   - Father Tobin, Master Brack and Lady Thorne return to their question list until the player picks "That's all".
   - Lady Thorne's pay question stays available.
   - Rook gets a dismissal line at the end of the hearing.
6. **Dialogue and journal points (R5-24):**
   - Space takes a lone "Go on." choice.
   - The debts lead adds a journal line with what Brack said.
   - Jem Tarrow either sells something or says he has nothing for the player today.
   - The laundry has someone at it by day.
   - Check Rook's "The only one who did" against carrying Dace up.
   - The Mark gets a portrait (a violet, faceless motif, never a face) and its speaker name shows without brackets: "The Mark".
7. **Scene points (R5-25):**
   - The ladder gets a highlight on hover.
   - Dace isn't left lying on the floor after the player carries him.
   - The hero wakes clear of the chapel wall.
   - Both chapel door slabs work, or there's one door; the exit isn't hidden by the cut-away wall.
   - The hero can't walk into tents.
   - The first mine level gets a dark backdrop at its edges.
   - The rest message in the chapel reads naturally for an infirmary.
8. **Screen points (R5-26):**
   - The save-name box keeps its first typed letter.
   - Time played doesn't count time paused or idle for more than 5 minutes.
   - "Quit" asks "Are you sure?" during a fight or with unsaved progress.
   - A wider mouse-wheel zoom range.
   - Character sheet: "Treat Wounds" fits its button, and pack item names wrap by word.
9. **Market (D21):** two facing rows of stalls with a lane between them. The Diggings stays mud (D20).

**Done when:** all of the above. Screenshots `Z-4-1.jpg` (Silverdell at night, readable) and `Z-4-2.jpg` (the two-row market).

## Z-5 Lore books and the Library

- **Source:** `docs/world/lore-books.md`: 17 texts with IDs `book.*`, places, categories and rewards. **Use the texts as written**; small edits for layout only. They sit alongside the Readables (`readable.*`, R1–R18).
- **Content:** each book is a data file with its permanent ID, category (Book, Letter, Notice, Inscription), place, and any flag it waits on:
  - the Ashen sermon appears only after Rook arrives;
  - the Collegium notice appears only after Vance arrives.
- **In the world:** each text is a clickable object where the table says (a book on a lectern or shelf, a letter in a bedroll, a notice on a board or gate, an inscription on a wall or floor) with a hover name.
- **The Library tab in the Journal:**
  - four sections: Books, Letters, Inscriptions, Notices;
  - lists every text found, including the existing Readables, rereadable any time;
  - kept in the save, which is an additive change.
- **Elder script:** Elder inscriptions show only their description until read with a successful Occultism, Religion or Society check, or help from Father Tobin or Magister Vance. Then the rough rendering shows in italics, marked "(rendered roughly)", as R15 does now.
- **Rewards, each fired once, the first time the text is read:**
  - +1 to Recall Knowledge about the named creatures (`book.saints-primer`, `book.compact-handbook`, `book.elder-watchers`);
  - one new dialogue line each with Wren (`book.soldiers-memoir`) and Osric Penn (`book.fennimore-rules`). Write these two lines in each character's voice (Batch 4's voice notes), Teen, no names of real people. Whether the girl on the well wall was Wren is left to the player.
- **Check:** nothing in the texts or the UI shows the Prisoner's true name, and townsfolk text never says "Vigil" or "ward stone".

**Done when:** all 17 can be found and read, the Library lists them by section, the rewards fire once, and a PlayMode test reads one of each category and saves and loads. Screenshot `Z-5-1.jpg` (the Library tab).

## Z-6 Animation: Mixamo clips and controllers

- **Clips:** the 15 Mixamo clips in `Assets/ThirdParty/Animations/Mixamo/` (and any of the ten more the bot downloaded into `Tools/Mixamo/Animations/`):
  - check each one in Unity: Humanoid import, In Place, no foot drift;
  - commit them;
  - list any that need a re-download. Great Sword Slash needs an In Place copy; the PM will fetch it.
- **One shared humanoid Animator Controller:** idle, walk, run, combat idle, melee attack (by weapon type where clips exist), bow, throw, cast, hit, block, dodge, death, kneel and pray. Driven from the existing movement and combat events; the logic stays out of MonoBehaviours where possible (CLAUDE.md rule 9).
- Put it on the current party, NPC and humanoid-enemy figures, replacing or blending with the free pack's motions where the Mixamo clips are better.
- **Foot slide:** the walk clip moves at about 0.7 m/s and characters move at about 2.2 m/s. Match the clip speed to the move speed:
  - scale playback by speed, and switch to the run clip above a threshold;
  - or set the agent speed to what the clips show.
  - Pick whichever reads better from the game camera, and say which in the Result.
- **Not in this task:** the Meshy characters (the 3D Models chat cleans them first) and creature rigs (separate route).

**Done when:** a fight shows attacks, hits and a death on humanoids, walking doesn't slide at the game camera, and the controller is ready for the Meshy characters (they use the Mixamo skeleton). Screenshots `Z-6-1.jpg` and `Z-6-2.jpg` (a mid-swing frame and a death in combat).

## Z-7 Housekeeping and backup

- **Deletes the owner approved (D30).** Delete these by hand from the laptop, not through git history:
  - ~~the stray `Assets/_Project/Art/Generated/Prefabs/Models/` folder~~ **keep it for now (owner, 2026-12-14, 14:33)**: something still writes to it, so say in the Result what generates it;
  - `Builds/CRPG-0.1.0-win64.zip` and the `Builds/CRPG-0.1.0-win64/` folder;
  - `C:\Users\antho\CRPG\_to_delete\meshy-leftovers\` (only once Y-1 has merged, and only if nothing in it is referenced).
  - Keep the testers' saves.
  - If deletion is blocked, list what's left.
- **Backup script (D34):** `Tools/Backup/backup-art.ps1`. Usage: `backup-art.ps1 -Target E:\CRPG-Backup`.
  - Mirrors every laptop-only folder in `docs/storage.md` with robocopy in mirror-safe mode: copy and update, **never delete from the source**.
  - Also copies the player data folder `%USERPROFILE%\AppData\LocalLow\Roy Games\CRPG\` and the saves in `Documents\CRPG\Saves`.
  - Writes a log, and prints how many files and gigabytes it copied.
  - Add a dry-run switch. Document it in `docs/storage.md`.
  - Don't run it against any drive: the owner will.
- **Repo docs:** the PM pushed a refreshed `docs/backlog.md`; no action. Update `docs/storage.md` with the LFS figure after Y-1.

**Done when:** the deletes are done or listed, and the script runs in dry-run mode against a temp folder.

## Z-8 Build 0.1.2

- Version 0.1.2 (`bundleVersion` only).
- The release zip `ChroniclesOfTellune-TheUnwrittenDoor-0.1.2-win64.zip`.
- On a fresh unzip:
  - the smoke test;
  - `HomeMadeJourneyTests`;
  - Z-1's new built-player tests;
  - the `-perftest` tour (within V-5's bar).
- The release build shows no developer item.
- `docs/batch-8-summary.md`:
  - what changed;
  - the owner's to-do list;
  - a before/after screenshot table;
  - frame rates;
  - "Questions for the owner" gathered from every task.

**Done when:** the zip exists and every check above passes.

---

## Owner answers this batch is built on (approved 2026-12-14, D1–D34)
D1 hover names, signposts and "where" lines now, a map later · D2 outlines only on noticed or seen enemies, plus a light hint · D3 one-time warning at the mine gate · D4 hero points only on saves, skills and attacks with no penalty · D5 lighter night, true light label · D6 five autosaves per character · D7 wake in the morning · D8 option to turn off two-click Stride · D9 one short display name per creature · D10 tutorial initiative as built · D11 hide unbuilt feats and spells everywhere · D12 the saint's favored weapon; warpriest armor · D13 the fist needs a free hand · D14 one shared name list · D15 creed = first edict · D16 Heal on Dace costs a casting · D17 NPC names on hover · D18 compass now · D19 Demoralize languages later · D20 the Diggings stays mud · D21 two market rows · D22 NavMesh build warnings left · D23 a lay sister at the chapel stores; Fennick stays · D24 Marsh and Brann need no portrait · D25 no head pack (Meshy characters and painted portraits instead) · D26 keep `Crpg.exe` · D27 leave the window title · D28 the ORC file may name the licensed works · D29 new big art stays laptop-only · D30 the deletes in Z-7 (the `Prefabs/Models` folder now kept) · D31–D33 draft docs (Art Direction, Lore Books, Meshy Asset Plan) · D34 a backup drive with a script.
