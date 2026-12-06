# System Doc: Batch 3 (2026-12-06): Art look test and fixes

**Run rules:** the same as "Overnight rules" in `docs/systems/overnight-1.md` (no waiting for an OK, no stopping to ask, "Questions for the owner" in each Result, push after every task, `[!]` and move on if blocked). Finish with `docs/batch-3-summary.md`.

**Art direction (Decisions Log 1d):** full 3D, fixed-angle isometric camera; **stylized, hand-painted look with moody lighting**, grounded rather than cartoonish. Teen rating.

## A-1 Art look test (do first)
The owner has added four free Asset Store packs to the project (already imported under `Assets/`; find their folders):
- **Lowpoly Modular Armors – FREE** (Polytope Studio): modular human characters and armor.
- **Human Basic Motions FREE** (Kevin Iglesias): humanoid idle, walk, turn and talk animations.
- **Magic Effects FREE** (Hovl Studio): spell effects.
- **Stylized Hand Painted Dungeon (Free)**: dungeon pieces.

Goal: a small scene that shows whether these packs, under our lighting, look like one game. **This is a test, not final art.** Don't change gameplay scenes yet.
- **Third-party folders:** don't edit the packs' own files. Convert their materials to URP (Render Pipeline Converter or new URP materials in our own `Assets/_Project/Art/ThirdParty/<Pack>/` folder). Add the pack folders to `.gitignore` **only if** their size would bloat the repo; otherwise commit them with large binaries through Git LFS (check `.gitattributes` covers .fbx, .png, .tga, .psd, .mat stays text). Say which you did. Note each pack's license (Standard Asset Store EULA) in `docs/third-party-assets.md` (pack, publisher, version, where it's used).
- **Scene `Art_LookTest`** (Scenes folder, not in the build list):
  1. A **mine/ruin corner** built from the dungeon pack: a corridor and a small chamber, torch light, darkness beyond.
  2. A **Silverdell street stand-in**: we have no town pack yet, so use greybox buildings with simple painted-look materials, under daylight-to-dusk lighting. Keep it small.
  3. **The party of four** built with the Polytope modular parts: Hero (fighter-ish), Wren (armored fighter), Tobs (light leather, small: scale ~0.6 as a halfling stand-in), Vance (robes). Use the Kevin Iglesias animations through a humanoid Animator controller: idle, walk, talk. Hook the walk to NavMesh movement in the scene.
  4. **One spell** from the Hovl pack fired by Vance at a target dummy, and a magic circle under the caster.
- **Lighting and post-processing:** a URP Volume with a moody grade (warm torch, cool shadow, slight bloom, vignette, mild color grading toward desaturated greens/browns), our M1 camera angle. Make two lighting presets (dungeon, town at dusk) and save them as reusable Volume profiles.
- **A painted-look trial:** try one cheap way to push the Polytope characters toward "hand-painted" (e.g. a URP toon/ramp shader with soft shading and a light outline, or texture-based gradient maps). Show **before and after**.
- **Screenshots (required, 6):** `docs/screenshots/A-1-1.png` … `A-1-6.png`: party in the mine corner, party on the street at dusk, close-ish shot of the four characters, the spell mid-cast, painted-look before, painted-look after. Use our real camera angle and zoom for at least four of them.
- **Write `docs/art-look-test.md`:** what fits, what clashes (scale, texel density, color palettes, shading), what the paid packs on the shortlist would need to match, and your recommendation for the character look (plain Polytope vs. the painted-look shader).
- **Done when:** scene, presets, screenshots and the write-up are pushed.

## A-2 Small fixes (owner-approved 2026-12-06)
- **Company name** "Roy Games" in Player Settings (approved ProjectSettings change). Saves move from `DefaultCompany`: copy any existing save folder across on first launch so nothing is lost.
- **Light cantrip toggle:** on/off per caster (a sustained light, not forced on).
- **"Cast Knock" button** on the lock screen when a party member has Knock prepared or known; fact-check the Remaster Knock on AoN and apply its real effect.
- **Dream vignette:** replace the stepped rounded-rectangle bands with one smooth radial gradient.
- **Turn-order names:** enemies of the same kind get short numbered names ("Cutthroat 1", "Cutthroat 2") that fit the tile; full name in the tooltip.
- **Combat HUD:** center the "More" row above the action bar.
- **Greybox builder:** keep each scene's GUID when it rebuilds a scene.
- **Done when:** each fix has a test or screenshot; pushed.

## A-3 Rules gaps 2
Fact-check each on AoN.
- **Delay** (with the Remaster's rules on rejoining initiative) and a Delay button.
- **Difficult terrain** and greater difficult terrain in combat (area data and spell-made zones), with movement costs in the Stride preview; ghosts/flyers ignore it as their rules say.
- **Fleeing** and **paralyzed** conditions; update Clear Mind and Sure Footing.
- **The 35 still-flagged in-scope spells:** build what's now possible; refresh `docs/M4-status.md`.
- **Done when:** tests (level 1 and 20 where relevant), status docs updated, pushed.

## A-4 Feats and items pass 3
- Go through what's still flagged in `docs/4-11-status.md` (level 1–3 feats, level 0–4 items) and build what the engine now supports. Refresh the status doc.
- **Done when:** status doc updated, tests per group, pushed.
