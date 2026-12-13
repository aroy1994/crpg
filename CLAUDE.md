# CLAUDE.md

Instructions for Claude Code in this repo. Read this at the start of every session.

## What this project is
An isometric, turn-based party RPG built on **Pathfinder 2e (Remaster)** rules, in an original setting. Unity (LTS), Universal Render Pipeline, C#, Windows PC only. Hobby project. Owner: Anthony Roy.

System specs for build tasks are copied into `docs/systems/` in this repo; read the one a task points to. The full design lives in the owner's claude.ai project docs (Core Design Doc, CRPG Decisions Log, World Bible and others), which you cannot read directly. Approved world and story docs are copied into `docs/world/` and `docs/story/`; read them for setting and story detail. When a task needs design detail that isn't in this file or those folders, **ask the owner to paste the relevant doc section** rather than guessing.

## Key design facts (summary)
- **Visuals: full 3D world, isometric camera at a fixed angle** (pans and zooms, no rotation), like Owlcat's Pathfinder games. **Art style: stylized, hand-painted, with moody lighting** (keep it grounded, not cartoonish).
- Party of up to 4: a custom main character plus companions.
- Combat: turn-based, initiative, PF2e 3-action economy, multiple attack penalty, degrees of success. **Free movement measured in feet, no grid.**
- Levels 1–20 and every PF2e class and ancestry are supported by the engine. First release: levels 1–3; player classes Fighter, Rogue, Cleric, Sorcerer (plus Wizard for a companion); ancestries Human, Dwarf, Elf, Halfling.
- Story systems: Good/Evil and Law/Chaos scores, a hidden Mark score, faction and individual reputation, companion approval, and global story flags.
- Later releases are **DLC content packs** that continue the same save.
- Dialogue: **Yarn Spinner**.

## Architecture rules (do not break these)
1. **Rules engine is plain C#.** Put PF2e math (checks, proficiency, degrees of success, actions, conditions, damage, leveling) in its own assembly with **no reference to UnityEngine**. It must be unit-testable without Unity running.
2. **Content is data, not code.** Classes, ancestries, feats, spells, items, creatures, saints (deities), factions and companions are data assets. Adding content should never require changing engine code.
3. **Every content item has a permanent unique ID** (a string like `class.fighter` or `item.longsword`). Never change or reuse an ID once created. Saves refer to IDs, never to names or file paths.
4. **Build for levels 1–20 and any class from the start.** No hard-coded level caps, class lists or "first release only" shortcuts in engine code. A class's full 1–20 progression lives in its data, even if only early levels have content.
5. **Saves are versioned.** Every save has a version number, and older saves must keep loading (write migrations when the format changes).
6. **One "player standing" framework** handles morality scores, the Mark score, faction and individual reputation, and companion approval, so dialogue and quests check them the same way.
7. **Story flags** are a single global store any content pack can read and write.
8. **Base game and DLC are separate content packs** (Unity Addressables) loaded into one game. Engine code never assumes which packs exist.
9. Keep game logic out of MonoBehaviours where possible: MonoBehaviours connect Unity to the plain C# systems.

## Folder layout (set up in task 4-1)
```
Assets/_Project/
  Code/
    Rules/        plain C# PF2e engine (no UnityEngine)  -> Crpg.Rules.asmdef
    Game/         game systems: party, standing, flags, quests, saves -> Crpg.Game.asmdef
    Unity/        MonoBehaviours, scene glue, camera, input -> Crpg.Unity.asmdef
    UI/           UI code -> Crpg.UI.asmdef
  Data/           content data assets (by type: Classes, Ancestries, Spells, Items, Creatures, Saints, Factions, Companions)
  Dialogue/       Yarn Spinner scripts
  Scenes/
  Art/  Audio/
  Tests/
    EditMode/     unit tests for Rules and Game (Unity Test Framework / NUnit) -> Crpg.Tests.EditMode.asmdef
    PlayMode/     -> Crpg.Tests.PlayMode.asmdef
docs/
  systems/        system specs from the project manager (read the one your task names)
```
Tests live under `Assets/_Project/Tests/` because Unity only compiles code inside `Assets/`.
Namespaces follow folders: `Crpg.Rules`, `Crpg.Game`, `Crpg.Unity`, `Crpg.UI`.

## Coding conventions
- C# standard naming: PascalCase for types, methods and properties; camelCase for locals and parameters; `_camelCase` for private fields.
- Small, focused classes. Prefer clear code over clever code; the owner reviews changes and is still learning.
- Write unit tests for all rules math. Test level 1 and level 20 cases.
- No magic strings for content IDs scattered in code: use constants or data references.
- Comments explain *why*, not *what*.

## How to work in this repo
- **Tasks come from `TASKS.md`.** At the start of a session, pull the latest changes and do the first unfinished task there, following the rules at the top of that file. The owner may also give tasks directly.
- **One task per session**, with a clear "done" test. Before a large change, explain the plan in a few lines and wait for an OK.
- **Packages:** Addressables and Yarn Spinner are pre-approved: install each when a task first needs it and note it in that task's Result line. **Ask before** adding any other package.
- **Ask before** changing `ProjectSettings/`, renaming or moving existing assets, or deleting anything.
- Run tests before committing. Commit with a short, clear message. Push when a `TASKS.md` task is finished (so the project manager can see progress), or when the owner asks.
- Never commit `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/` or IDE files (the .gitignore covers these). Large binary assets go through Git LFS.
- **One developer switch (owner, 2026-12-13).** Every debug panel, test button, debug block, cheat (+XP, respec, JSON export), world label used for building or testing (area names floating in the world, encounter names, path info), and system-font control hint sits behind **one** developer switch. It is **off in release builds** and on in the editor and development builds; a release build turns it on only with the `-dev` launch flag. New debug UI must check the same switch. A test checks that a release build shows none of them.
- **Screenshots:** at the end of every milestone task, save 1–3 Play-mode screenshots to `docs/screenshots/<task>-<n>.png` and commit them (see TASKS.md rule 5).
- At the end of a session, summarize what changed and anything the owner should record in the CRPG Decisions Log.

## Art tools (Blender)
- **No paid assets for now** (owner decision 2026-12-12). Free Asset Store packs plus models made in Blender fill the gaps.
- **Blender 5.3.1** is installed on the laptop at `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe` (check the folder name if that path fails).
- Run it **in the background from scripts**: `blender.exe --background --python Tools/Blender/<script>.py -- <args>`. Keep the Python scripts in `Tools/Blender/` (committed), so every model can be rebuilt.
- Export FBX into `Assets/_Project/Art/Generated/<Category>/`. Keep the `.blend` source next to the script output in `Tools/Blender/Sources/` (Git LFS).
- Good uses: props, Elder Age stonework, rubble, mine supports, kit variations, LODs, batch cleanup of AI-made or pack models. Not for faces, bodies or character animation.
- Match the art direction: stylized, hand-painted look, moody lighting. Use our scale (1 Unity unit = 1 m in art, 5 ft in rules), keep triangle counts modest, unwrap UVs, and give each model a simple painted-style material or vertex-color gradient.
- **Render and check every model (owner, 2026-12-12).** Don't model blind. For each new or changed model, the script also renders previews (Eevee or Workbench, 512–1024 px): a three-quarter view from the game camera's angle (about 50° down), a front view and a side view, with our scale reference (a 1.8 m figure block) beside it. Save them to `Tools/Blender/Previews/<model>.png`, look at them, and fix what's wrong (proportions, gaps, floating parts, flat or noisy shading, too many triangles), then render again. Do **two or three rounds** per model, or until it reads clearly at game distance. Then check it once in Unity from the game camera under the scene's lighting. Commit the final previews with the script.
- Use the docs as references (`elder-age-look.md`, `heraldry-and-symbols.md`, the town descriptions) and list in the Result anything a reference picture from the owner would have improved.
- Never edit third-party pack files; work on copies.

## Rules accuracy (fact-check every number)
- **Check every rules number against the Archives of Nethys** (https://2e.aonprd.com), using the **Remaster** versions: proficiency levels, HP, feature levels, heritages, feat prerequisites, spell ranks and stats, item stats, creature numbers.
- If the Archives and your memory disagree, **follow the Archives**. If the Archives is unclear or unreachable, note it in the task's Result line for the owner.
- **Never copy text from the Archives or the books.** Use them only to check facts; write every description in your own words (ORC license and copyright).
- In each data task's Result line, say what you checked and anything you couldn't confirm.

## Content rules
- Original setting only. Pathfinder **mechanics** are fine; **no Paizo setting content** (no Golarion places, gods or characters, no Paizo setting text).
- Rated Teen: darkness by implication, no gore. **No nudity or sexual content of any kind. No romance.**
- **The Prisoner's true name is never shown to the player** in the first release (internal IDs and notes are fine).
- Keep a license notice for Pathfinder mechanics used under the ORC license (add `LICENSES/ORC-NOTICE.md` when the first rules data is created; the owner will confirm the wording).
