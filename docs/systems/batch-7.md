# System Doc: Batch 7, playtest fixes and release polish (2026-12-13)

Owner-approved 2026-12-13. Makes 0.1.0 presentable: the real title, no debug clutter, characters that match the story, a less bare town, leaner storage, and answers to Batch 6's questions. **Run rules:** the "Overnight rules" in `docs/systems/overnight-1.md`; push after every task; screenshots per TASKS.md rule 5; finish with `docs/batch-7-summary.md` (owner's to-do list at the top). Art rules and the render-and-check loop in CLAUDE.md apply.

**Order (owner, 2026-12-13):** run **P-1 to P-4 first** (the playtest fixes, section A first), then **X-4 (storage) before any new art**, then X-1, X-2, X-3, X-5, X-6. Source: "Docs Review (Fable) - Round 4 (Playtest)", copied to `docs/reviews/round-4-playtest.md`; fix numbers below are that review's. **Anything a P task already fixed is marked done in the later X task, not done twice** (P-4 covers most of X-1).

## P-1 Section A: fix before anyone else plays
The tester used remote clicks. **For fixes 1, 2, 3 and 9, reproduce first in the built player** (a release build, real input through the Input System test harness where possible). If you can't reproduce one, don't change code for it: write "not reproduced" and the steps you tried in the Result, for the owner to check by hand.
1. **Can't climb out of the mine** (`Opening_Daylight` never starts; the ladder hint never appears after Dace). Check the walk-in trigger and the hint at the end of the Dace nodes. Make the ladder a clickable exit with a hover highlight.
2. **Saving does nothing in the opening** (Save as new, F5, autosave). **Read `Player.log` from a run of the built player** for errors. If saving is blocked in the opening on purpose, say so on screen. Autosave after every fight and area change. Show "Saved" when it works and a message when it can't.
3. **Buttons that ignore clicks:** hint "Got it", "Save as new", Save/Load "Back". Find what they share (click handler, an invisible element on top). Hints also close themselves after the player's next action.
4. **Home-made characters start with no gear** (owner choice 1: **a fixed starting kit per class**, the same data as the Quick Start characters, plus 15 crowns). Always list an unarmed Strike.
5. **World clicks vanish:** faded scenery must not catch clicks; show a click marker and a small "can't go there" cue; clicking an NPC with nothing to say walks you beside them.
6. **One copy only:** a single-instance guard at start-up (bring the running copy forward).
9. **Demoralize did nothing** (reproduce first, as above). When any action can't be used on a target, the log says why.
- **New PlayMode test, run against the built player:** a new home-made character (not Quick Start) goes from the Deep Gallery through the rat fights and Dace to the chapel, **saving on the way** (a manual save and an autosave), then loads that save and checks it lands in the right place. It must pass in the build, not only in the editor.

## P-2 Section B: combat (fixes 7–15)
- 7: units behind props get an outline; foreground timber frames fade like the rocks; an enemy never ends its move inside a party member.
- 8 (owner choice 3: **click twice to confirm a Stride**): the first click shows the preview, the second moves; ignore moves under 5 ft.
- 10: one spell row per spell with "×N" and an action-cost choice; keep the scroll position; hide the menu while aiming.
- 11: a new prepared caster's default spells are ones that work in combat (from the M4 status list); one line on the creation Spells step explains preparing.
- 12: the weak adjustment can't take a creature below half HP or 4 HP, whichever is higher.
- 13 (owner choice 2): **the player acts first in the first fight of a new game only** (the tutorial); the first rat is visible before the fight starts.
- 14: log order (the bite before "Resists Rat Fever"); "vs AC" not "vs DC" on attack rerolls; no "Moving…" under the prompt; the turn card keeps "Weak Tunnel Rat 1".
- 15: the Victory box has no "Restart test"; the combat log closes after a fight; conditions show what they do and when the next save comes.

## P-3 Section C: character creation (fixes 16–20)
- 16: a clear selected state on every card and button.
- 17: doctrine and saint get their own step (or the page scrolls to them and Next is blocked until chosen). Saint cards show font, domains, favored weapon and a one-line creed.
- 18 (owner choice 4: **hide feats that don't work yet** in creation for this release). Fix the "Ancestry feat (Cleric)" header; Healing Hands listed once; Battle Medicine under its right heading.
- 19: no layout jumps; the Feats title and reminders fit; scrolling a list doesn't move the page; tooltips use the painted skin and sit beside the card; the difficulty tooltip follows the pointer; Review lists every feat and the domain.
- 20: no "two free boosts" option for humans where it changes nothing; a single key-attribute option is picked for you; one spelling for "Imperial Law Lore"; Lores grouped apart from skills; the Name box focused, with a random-name button (setting-style names); a one-line summary on heritage cards.

## P-4 Section D: screen and feel (fixes 21–29)
- 21: **the developer switch** (CLAUDE.md rule): the top-left debug box, system-font hints, the sheet's Debug block, "Test Fight", "Restart test", and all floating build labels ("A rat in the dark", "Daylight above", area and NPC labels) are hidden in release builds. *(This also does X-1's "release mode" part.)* Control hints, if kept, use the painted skin.
- 22: a wider zoom range, camera follow on by default, no jumps when panels or conversations open and close; a small compass or an objective marker.
- 23: a dark backdrop or fog round every level; no other scene's pieces visible (the camp tent under the exit platform).
- 24: the opening's clock and light match the narration ("the last of the light": dusk, not 00:09 bright light).
- 25: conversations: portraits instead of letter tiles (rendered or painted, from X-2), no empty flash before the first line, click **or** Space advances, speaker labels on the speaker, Coombs's scene starts near Coombs, the player never stands inside an NPC.
- 26: inventory item names wrap by word and fit, or show as a tooltip.
- 27: save names (location, time and date by default), a picture per save, real play time; Esc closes the screen from the name box; an empty name gets a default.
- 28: hints reset for each new game; "Journal updated" never shows twice in a row.
- 29 (nice to have): a cleric can cast Heal on Dace; after "carry him" he is moved.

## X-1 Title and release mode
- The game is **Chronicles of Tellune**; this release is **The Unwritten Door**. Main menu: the series title large, the subtitle below; remove "Test build: milestone 3". Window title, Credits, README and the release zip name (`ChroniclesOfTellune-TheUnwrittenDoor-<version>-win64.zip`) follow.
- **Don't change Unity's productName or company name** (they set the data folder `LocalLow/Roy Games/CRPG`; saves, options and logs must stay where they are). If the window title needs productName, ask under Questions instead.
- **Release mode:** done in P-4 (fix 21); just confirm it here.
- **Done when:** a release build shows none of them; screenshots of the menu and a town view.

## X-2 Characters that match the story
- Check every named NPC and companion against `docs/world/` and fix what the model shows (Polytope parts, colours, scale): **Brunna** and other dwarves at dwarf proportions (shorter, broader); **Tobs** and halflings at halfling size; **Elsa Reed** visibly old (grey/white hair, stooped idle if one exists); **Father Tobin, Bishop Anselm, Brother Osgood** in undyed white with gold; **Rook** in red-bordered grey; Blackwood's men in black with silver; Lady Thorne in green.
- Vary faces as far as the parts allow (hair, beards, skin tone, scars, age); no two named characters should share the same head, hair and colours. List what a face or head pack would still fix.
- Re-render the portraits (V-2 menu item) after the changes.
- **Painted portrait override:** if `Assets/_Project/Art/Portraits/Painted/<portrait id>.png` exists (e.g. `portrait.brunna-ironvein.png`), use it instead of the rendered one everywhere. Write the expected file names for every portrait into `docs/art/portraits.md`, so the owner's AI-painted portraits can be dropped in.
- **Done when:** the portrait contact sheet is redone and no two named characters look alike; screenshots.

## X-3 A less bare world
- **Market stalls:** replace the box stalls with proper stalls (posts, a cloth awning, goods on the counter) in Blender with the render-and-check loop; 3–4 variants by goods.
- **No capsules left:** any named NPC or townsperson still shown as a capsule or primitive gets a model.
- **Ground:** break up the flat ground in Silverdell and on the road: worn paths, mud, grass edges, cobbles in Old Dell, small height changes. Painted-style textures made by script.
- **The bot's world kits** (`Generated/Bot/World/`: biomes-expanded, camp-ruins-study, nature-foliage, tavern-and-home-furniture, town-tavern-craft, plus the two W-1 clutter kits; imported in W-1b) are ready to place. Their FBX are laptop-only, which is fine: builds are made on the laptop. If more kit folders arrive later, import them with `CRPG > Art > Import Bot Kits` (after X-4's storage rules are in), and place the ones that fit the Thornvale now (village, road, mine, ruins, nature) in story scenes. Future-region kits (Ravenhold, Elder Age, Skarn) stay in scratch scenes.
- **Use the bot's generic clutter kits** (`Generated/Bot/World/world-village-and-road-clutter`, `world-dungeon-and-ruins-clutter`) to dress Silverdell, the road and the mine where they fit. Add simple colliders or NavMesh obstacles for anything placed on walkable ground (the bot will add proper LODs and colliders later; replace ours then). Keep paths clear; keep fps above V-5's numbers.
- **Done when:** screenshots of the market, Old Dell, the road and a mine level from the game camera.

## X-4 Storage
- **Mostly done in W-1b (2026-12-13):** the `.gitignore` rules are in, and the 9 Batch 2 kits' FBX and textures are laptop-only (their .meta and .mat files committed). Only do what's left: the LFS report and the laptop-only list.
- Report Git LFS use by folder (`git lfs ls-files -s`) in `docs/storage.md`.
- From now on, keep art lean in Git: in `Tools/Blender/Imported/` and future bot drops, **commit the build scripts, NOTES.md and the FBX/textures Unity uses; don't commit .glb duplicates, full-size renders or the bot's .blend files** (add `.gitignore` rules; keep the files on disk). Previews and renders committed as JPG at most 1024 px. Don't rewrite history and don't delete anything already committed.
- **No backup target yet (owner, 2026-12-13):** the laptop-only files stay on the laptop; don't write or run a backup script. List in the summary exactly which folders and file types are laptop-only, so a backup can be set up later.
- **Done when:** the rules are in, the report and the laptop-only list are written, nothing committed is lost.

## X-5 Answers to Batch 6's questions (owner-approved PM defaults)
- **V-1:** keep the clock at 6 game minutes per real minute. Night doesn't change Stealth or darkvision rules yet (later).
- **V-3:** rebuild the old IMGUI exploration panels in UI Toolkit with the painted skin. Add a **UI Scale** option (80–150%). Keep brass frames.
- **V-4:** no painted loading pictures yet. **Don't name Pathfinder** in the Hard description or anywhere in the game (trademark); say "the full rules". Tutorial hints **pause** combat while shown (with P-1 fix 3's self-closing hints).
- **V-5:** fix the build-only NavMesh warnings if it takes under an hour; otherwise list them. 4096 shadow atlas on High: yes.
- **V-7:** hide "Test Fight" (done in X-1).
- **Batch 5 looks:** Factor Teague he/him, an older sober banker; Nab Fletch he/him; Dace Hollin he/him, a young miner; the four shopkeepers as in `silverdell-life.md` (invent within it where it's silent and note it).
- **W-1:** use the **Baked** materials for the bot kits.
- **W-2:** the Breach stays silent until a darker track is imported.
- **W-3:** turn-order tiles show "brood-mother"; capitalize a name at the start of any panel or line.

## X-6 Build 0.1.1
- Version **0.1.1**. Re-run the P-1 built-player test. Rebuild the release zip with the new name; smoke test and one scripted playthrough on the unzipped build; check the release build hides every developer item.
- **Done when:** the zip exists, both runs pass, `docs/batch-7-summary.md` written with before-and-after screenshots, and which playtest fixes were not reproduced (for the owner's hand check).
