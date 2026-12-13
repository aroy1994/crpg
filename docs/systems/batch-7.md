# System Doc: Batch 7, release polish (2026-12-13)

Owner-approved 2026-12-13. Makes 0.1.0 presentable: the real title, no debug clutter, characters that match the story, a less bare town, leaner storage, and answers to Batch 6's questions. **Run rules:** the "Overnight rules" in `docs/systems/overnight-1.md`; push after every task; screenshots per TASKS.md rule 5; finish with `docs/batch-7-summary.md` (owner's to-do list at the top). Art rules and the render-and-check loop in CLAUDE.md apply.

## X-1 Title and release mode
- The game is **Chronicles of Tellune**; this release is **The Unwritten Door**. Main menu: the series title large, the subtitle below; remove "Test build: milestone 3". Window title, Credits, README and the release zip name (`ChroniclesOfTellune-TheUnwrittenDoor-<version>-win64.zip`) follow.
- **Don't change Unity's productName or company name** (they set the data folder `LocalLow/Roy Games/CRPG`; saves, options and logs must stay where they are). If the window title needs productName, ask under Questions instead.
- **Release builds hide developer things:** the selection/path debug panel, the "Test Fight" button, test scenes and any other debug overlay. They stay in the editor and in development builds, and in a release build behind a `-dev` launch flag.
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
- **Use the bot's generic clutter kits** (`Generated/Bot/World/world-village-and-road-clutter`, `world-dungeon-and-ruins-clutter`) to dress Silverdell, the road and the mine where they fit. Add simple colliders or NavMesh obstacles for anything placed on walkable ground (the bot will add proper LODs and colliders later; replace ours then). Keep paths clear; keep fps above V-5's numbers.
- **Done when:** screenshots of the market, Old Dell, the road and a mine level from the game camera.

## X-4 Storage
- Report Git LFS use by folder (`git lfs ls-files -s`) in `docs/storage.md`.
- From now on, keep art lean in Git: in `Tools/Blender/Imported/` and future bot drops, **commit the build scripts, NOTES.md and the FBX/textures Unity uses; don't commit .glb duplicates, full-size renders or the bot's .blend files** (add `.gitignore` rules; keep the files on disk). Previews and renders committed as JPG at most 1024 px. Don't rewrite history and don't delete anything already committed.
- Add `Tools/Backup/backup-project.ps1`: copies the whole project folder (excluding `Library`, `Temp`, `Logs`, `Builds`) to a folder given as an argument, with robocopy, so the ignored files have a backup. Don't run it; explain how in the summary.
- **Done when:** the rules are in, the report is written, nothing committed is lost.

## X-5 Answers to Batch 6's questions (owner-approved PM defaults)
- **V-1:** keep the clock at 6 game minutes per real minute. Night doesn't change Stealth or darkvision rules yet (later).
- **V-3:** rebuild the old IMGUI exploration panels in UI Toolkit with the painted skin. Add a **UI Scale** option (80–150%). Keep brass frames.
- **V-4:** no painted loading pictures yet. **Don't name Pathfinder** in the Hard description or anywhere in the game (trademark); say "the full rules". Tutorial hints **pause** combat while shown.
- **V-5:** fix the build-only NavMesh warnings if it takes under an hour; otherwise list them. 4096 shadow atlas on High: yes.
- **V-7:** hide "Test Fight" (done in X-1).
- **Batch 5 looks:** Factor Teague he/him, an older sober banker; Nab Fletch he/him; Dace Hollin he/him, a young miner; the four shopkeepers as in `silverdell-life.md` (invent within it where it's silent and note it).
- **W-1:** use the **Baked** materials for the bot kits.
- **W-2:** the Breach stays silent until a darker track is imported.
- **W-3:** turn-order tiles show "brood-mother"; capitalize a name at the start of any panel or line.

## X-6 Build 0.1.1
- Version **0.1.1**. Rebuild the release zip with the new name; smoke test and one scripted playthrough on the unzipped build; check the release build hides every developer item.
- **Done when:** the zip exists, both runs pass, `docs/batch-7-summary.md` written with before-and-after screenshots.
