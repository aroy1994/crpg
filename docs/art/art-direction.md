# Art Direction

*(Repo copy of the project doc "Art Direction (draft)", added by the PM 2026-12-14. **Status: approved as the target for all art (owner, 2026-12-14); it becomes the live look in Batch 11.** Sections 9 "Storage" and 12 "The look test" are history: storage is laptop-only with a USB backup, and the look test ran small in Batch 9 AA-3.)*

**The one-line target:** *a lived-in late-medieval world that looks painted by hand but real enough to touch*: realistic shapes and proportions, rich worn surfaces, dense scenes and strong mood lighting, in the spirit of Owlcat's Pathfinder games without copying them.

---

## 1. Pillars
1. **Real shapes, painted surfaces.** Proportions, construction and materials are believable; colour and texture carry a painter's hand (soft value shifts, gentle hue variation, no photo textures, no noise).
2. **Everything is used.** Wear on edges, mud on hems, soot above hearths, patched cloth, worn steps. Nothing looks new except what the story says is new (the Diggings' raw timber).
3. **Dense, not cluttered.** Each view has a clear path and a focal point, surrounded by layers of detail (props, foliage, smoke, light pools).
4. **Light tells the mood.** Each area has its own lighting recipe (section 5). Darkness by implication; the player can always see the ground, the party and enemies.
5. **Readable from the game camera.** The camera is high and about 50° down. Silhouettes, colours and faction marks must read at that distance; detail too small to see is wasted.

## 2. Don'ts
- No cartoon proportions (big heads, big hands, chunky fingers), no toon outlines, no flat cel shading.
- No photo-scanned or photo-sourced textures; no visible tiling; no plastic shine.
- No glowing everything: emissive light only from fire, lamps, spells, ward-light and the Mark.
- No gore, wounds or blood decals (Teen). No nudity or revealing clothes.
- No Paizo or other games' designs, symbols or characters. No copying any living artist or studio.
- **Elder Age rules still hold** (Elder Age Look, W17): seamless dark stone, rings, cold blue-white light and violet frost belong only to the Elder Age, the Vigil and the Touched.

## 3. Proportions and scale
- **Scale:** 1 Unity unit = 1 m in art (5 ft in rules). A human is about 1.75 m (range 1.6–1.9).
- **Ancestries (realistic, not caricature):** human 1.6–1.9 m; elf 1.7–1.95 m, slender; dwarf 1.2–1.4 m, broad and heavy-boned; halfling 0.9–1.1 m, adult proportions (not childlike). Heads about 1/7.5 of height for humans and elves, 1/6 for dwarves and halflings.
- **Doors, stairs, furniture:** built for humans (doors 2 m, steps 18 cm), except dwarf-made places (lower, wider). Elder Age spaces are slightly too tall and narrow for anyone.

## 4. Materials and textures
- **Material model:** Unity URP Lit (base colour, normal, and a mask for roughness, metal and ambient occlusion). Painterly feel comes from the **base colour** (hand-tinted value shifts, warm/cool variation) and gentle grading, **not** from a toon shader. The current painted-look outline shader is retired in the new style.
- **Texture sizes (laptop budget):** hero characters and companions 2K; NPCs 1K–2K; buildings use **tileable textures and trim sheets** (2K) shared across a kit; props 512–1K; small clutter shares atlases.
- **Texel density:** about 512 px per metre for buildings and props, 1024 px per metre for characters.
- **Core material library** (tileable, AI-generated, then hand-checked): rough limestone, river-stone wall, slate roof, thatch, oak timber (new and weathered), plaster (clean, stained, cracked), cobbles, packed mud, wet mud, grass, gravel, iron (worn), brass, wool, linen, leather, mine rock, wet mine rock, Elder stone (Elder Age only).
- **Wear:** edges lighter and rounder, crevices darker, soot and water streaks by gravity, moss on north faces outdoors.

## 5. Colour and lighting by area
| Area | Palette | Light | Fog and air |
|---|---|---|---|
| **Old Dell** (village) | warm ochre plaster, oak brown, slate grey-blue, moss green | late golden sun or soft overcast; warm windows at dusk | thin warm haze, chimney smoke |
| **The Diggings** (boomtown) | raw pale timber, canvas cream, churned brown mud, soot black | harsher light, long shadows; lanterns at night | dust in the air by day, smoke at night |
| **Night in town** | deep blue-grey, warm orange windows and torches | moonlit blue fill bright enough to read the ground (owner, 2026-12-12) | low cool mist |
| **The road and the woods' edge** | autumn browns, rust, dull gold, dark green | overcast, soft; dusk for the Burnt Mill | ground mist in hollows |
| **The mine (Upper Workings, Deep Works)** | wet brown-grey rock, old timber, iron | lanterns and torches only, warm pools of light | dust, then cold damp; dripping water |
| **The Breach** | green-black Elder stone, pale pearl sheen | cold blue-white ward-light from channels; violet only where the Touched are | still, cold air; faint frost |
| **The chapel** | whitewash, candle gold, oak | candlelight and one high window | incense haze |

**Post-processing (URP Volume, per area):** gentle colour grading (warm or cool per table), soft bloom on light sources only, screen-space ambient occlusion, depth fog, light vignette. No heavy film grain, no chromatic aberration.

## 6. Characters
- **Look:** realistic faces and bodies, painterly skin (soft, not glossy), clothes with real weight and folds. Faces must differ clearly (age, shape, nose, brows, skin, hair, scars), since they're also used for portraits.
- **Factions read by colour and badge** (Heraldry and Symbols): Lady Thorne's people green with three thorns; Blackwood black with a silver raven; the Church undyed white with the gold seven-rayed sun; the Ashen Order red-bordered grey with the downward flaming sword; the Grey Company grey with a grey sash; the Hollow Banners in old soldiers' coats with the badges cut off; the Collegium deep blue with silver; the Deepdelve Compact leather aprons and brass tags.
- **Budget:** party and companions 15–25k triangles; named NPCs 10–15k; townsfolk 5–10k with LODs. One shared humanoid skeleton (Unity Humanoid) for every ancestry, so Mixamo and shared animations fit all of them.
- **The Mark:** a faint violet-grey frost pattern on the back of the hand that grows up the wrist and (from Claimed) the neck. Hidden by gloves and collars.

## 7. Creatures
- **Animals and vermin:** realistic anatomy, scaled as the bestiary says; no cartoon features.
- **The Touched:** wrong, not wounded (Bestiary Lore): violet frost, unnatural stillness, no open flesh.
- **The Vigil:** robed, masked figures in cold blue-white light; never a face, never what's behind the mask.
- **Constructs** (ward-frame, the Hands): smooth Elder stone and pale alloy, no faces.

## 8. Effects and UI
- **Spells:** grounded and readable: fire with real smoke, cold with frost on surfaces, divine light warm and soft, occult and the Mark violet and quiet. Effects never hide the battlefield.
- **UI:** the current wood, parchment and brass skin fits the new look; keep it. **Portraits** move to painted portraits (Graphic Design), with the rendered ones as a fallback.

## 9. Technical budget (owner's laptop)
- Keep **60 fps at 1080p** on Medium (V-5). LODs on everything over 2k triangles; light probes and baked lighting where possible; shadows from the sun or key light, plus a few local lights per view.
- **Storage:** realistic textures are much larger. Before the full switch, the owner chooses a storage plan for art (laptop-only with a backup, his own drive, or paid GitHub storage). The look test stays small enough to fit what's left.

## 10. Reference
Look at these, don't copy or ship them. All are public domain in the US (painters who died long ago); check each image's licence line before saving a copy.
- **Pieter Bruegel the Elder** (1500s): village life, crowds, mud, work; the model for Silverdell's density.
- **Albrecht Dürer** (watercolours and engravings, around 1500): German towns, timber framing, armour and dress.
- **Jean-François Millet** (1800s): working people, plain clothes, earthy palette.
- **John Atkinson Grimshaw** (1800s): moonlit streets and lamp-lit windows; the model for night in town.
- **Caspar David Friedrich** (1800s): mist, ruins, mood; the road and the Breach's stillness.
- **Ivan Shishkin** (1800s): forests and woods' edges.
- **Viollet-le-Duc** (architecture plates, 1800s): castle and town construction (also in the concept-art doc).

## 11. Prompt block for AI art (paste first, every session, once this doc is approved)
> You are making art for an isometric fantasy RPG seen from a high camera about 50° down. Style: **semi-realistic and painterly**: realistic proportions, construction and materials, with a hand-painted feel in the colour (soft value shifts, warm and cool variation), never photographic, never cartoonish, no outlines. A lived-in late-medieval world: everything worn and used. Muted earth tones with one accent colour from the faction or area. Readable silhouettes from a high camera. No text, letters, logos, signatures or watermarks. Rated Teen: no blood, gore, wounds, nudity or anything sexual. Original designs only: don't copy any game, film, book, artist or studio. For models: realistic scale (a human is 1.75 m), clean topology, a budget of triangles given in the request, tileable textures or trim sheets for buildings.

## 12. The look test (after the owner's playtest)
- **Scene:** one Silverdell corner: a timber-framed house, the market with two stalls, two townsfolk and one named NPC, a stretch of cobbles and mud, the edge of the mine gate. Built twice: current style and this one, same layout, same camera, same lighting presets (day, dusk, night).
- **Who:** Graphic Design makes the materials, the house, the stalls and one character; Claude Code builds both scenes, the lighting volumes and the screenshots; the Fable chat reviews them; the owner picks.
- **Pass if:** the new style reads clearly from the game camera, keeps 60 fps, and the owner prefers it.
