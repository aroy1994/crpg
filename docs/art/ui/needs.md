# UI art: what Graphic Design should replace (QB-8)

Graphic Design's UI frames and icon set hadn't arrived when QB-8 ran, so Claude Code made a placeholder set in the house look (Art Direction section 8: dark wood, parchment and worn brass, painted frames). Everything below is made by script, so a delivered piece can drop in with the same file name and size.

- **Script:** `Tools/UI/build-ui-art.mjs` (plain Node: `node Tools/UI/build-ui-art.mjs`). It writes the pictures to `Assets/_Project/UI/Skin/Painted/` and a review sheet to `docs/art/ui/placeholder-sheet.png`.
- **Where they're used:** `Assets/_Project/UI/Styles/crpg.uss`, the "QB-8" section at the end. Screens put the classes on in code through `Code/UI/Common/UiFrame.cs` (frames, titles, header strips, rules) and `Code/UI/Common/UiIcons.cs` (icons).
- **To replace a piece:** keep the file name, keep the 9-slice border in the table (or change both the picture and the USS numbers together), PNG with alpha, no mipmaps. Then stop the script from overwriting it: delete that line from the script, or move the delivered file into `docs/art/ui/` and point the USS at a copy under `UI/Skin/`.
- **The V-3 skin** (`UI/Skin/*.png`, made by `Code/Editor/UiSkinBuilder.cs`) still supplies the buttons, slots, option cards, the main-menu backdrop and the action, item and condition icons. Those are placeholders too (see the end of this file).

## Frames and rules (Skin/Painted)

| File | Size | 9-slice border (px) | Used for | What a painted version should have |
|---|---|---|---|---|
| `frame_wood.png` | 256² | 36 | Party windows (sheet, inventory, journal, stash, camp), dialogue box, options, saves, main and pause menus, level-up, the end screen, the combat result banner | Carved dark wood, a brass band with real wear and a little relief, a corner piece with a motif from `heraldry-and-symbols.md` (not a generic diamond). |
| `frame_parchment.png` | 256² | 36 | The map, books and letters | Parchment with stained, softly burnt edges in a thin dark-wood frame; the corners could be iron corner caps. |
| `frame_dark.png` | 128² | 20 | HUD strips (turn order, action bar, spells, log), creation's columns, first-time tips, the travel and area panels, the loading caption | A quieter, darker wood with an iron-and-brass edge that won't fight the world behind it. |
| `frame_tip.png` | 64² | 14 | Hover boxes | Near-black with a fine brass hairline. Small and crisp at 1080p. |
| `header_band.png` | 256×40 | 24 left/right | Window and screen headers | A strip of wood under the title with a brass rule; ends that fade. |
| `divider.png` | 256×12 | 64 left/right | Rules under titles (tooltips, hints, the controls list, the loading caption) | A brass rule. A small centre ornament would need its own piece (the middle stretches). |
| `icon_frame.png` | 48² | 12 | The frame around every icon | A brass bezel with a dark inset. |

## Icons (Skin/Painted/Icons, 64², transparent)

Inked brass stamps, lit from the top: the same style as the V-3 icons so the two sets sit together. Each shows inside `icon_frame.png`.

| File | Where | What it shows now |
|---|---|---|
| `ui-character.png` | Toolbar: Character | A closed helm |
| `ui-inventory.png` | Toolbar: Inventory | A satchel |
| `ui-loot.png` | Toolbar: Loot | A chest |
| `ui-quests.png` | Journal: Active quests | A written scroll |
| `ui-completed.png` | Journal: Completed | A tick |
| `ui-failed.png` | Journal: Failed | A cross |
| `ui-errands.png` | Journal: Errands | A signpost |
| `ui-library.png` | Journal: Library | A stack of books |
| `ui-people.png` | Journal: People | Two figures |
| `ui-encyclopedia.png` | Journal: Encyclopedia | An open book |
| `ui-hints.png` | Journal: Hints | A candle |
| `ui-controls.png` | Journal: How to Play | A mouse (out of period; a painted hand or key would suit better) |
| `ui-journal.png`, `ui-map.png`, `ui-options.png`, `ui-save.png`, `ui-spells.png`, `ui-camp.png` | Made for the toolbar's next buttons (Journal, Map, Options, Save, Spells, Camp); not shown yet | A book, a folded map, a cog, a quill, a star, a campfire |

## Also wanted from Graphic Design

- **The V-3 icons** (`UI/Skin/Icons/`: 13 actions, 9 item types, 13 conditions): the same style brief. The condition icons are the weakest: several share a picture (slowed and delay are both an hourglass; grabbed and maneuver are both a hand; hidden and the Hide action are both a hood).
- **Buttons** (`UI/Skin/button*.png`, `slot.png`): plain, hover, primary (leather) and pressed, at 128² with an 8 px border.
- **Loading-screen paintings** of the slice (Silverdell's green, Gate Street, the Silverrun, the mine gate, the chapel). The loading screen still shows the generated `menu_backdrop.png` under the place name, a line of lore and a tip. Size: 1920×1080, the lower third kept quiet for the caption.
- **A main-menu painting** to replace `menu_backdrop.png`.
- **Painted portraits** (Art Direction section 6; the rendered ones stay as the fallback).
- **A cursor set** (pointer, talk, use, attack, travel, can't), which QB-13 asks for.

## What a reference picture from the owner would have helped

- A crop of the UI frames the owner likes (Owlcat's Wrath of the Righteous is the stated bar) to set the brass band's width and how ornate the corners should be.
- One of Graphic Design's board images, to match the brass colour and the wood's warmth.
