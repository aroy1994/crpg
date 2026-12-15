# Batch 11: the art switch to semi-realistic painterly, build 0.1.5

**Written by the PM, 2026-12-14. Owner (17:55): move all the art over.** Runs straight after Batch 10 (BB-9 `[x]` or `[!]`). Tasks CC-1 to CC-6. About 12–18 hours.

**Why this is mostly a rendering job:** the art is already made for the target. Graphic Design's concept sheets set the "Owlcat bar, no outlines" look, and all 481 Blender pieces carry full **BaseColor, Normal and Mask** maps (16 also have Emission). The 31 Meshy characters are already semi-realistic. What is still the old style is **how the game draws them**: the `Crpg/World/Painted` shader with its outline, the old lighting and no per-area post-processing. Follow "Art Direction" (repo copy `docs/art/art-direction.md` if present; the key rules are repeated below).

**Run rules:** the "Overnight rules" in `docs/systems/overnight-1.md`. Batch 9's playtest rules still apply (never touch `C:\Users\antho\CRPG-Playtest\` or the owner's saves, options or logs; close only processes you started; measure fps only when no other `Crpg.exe` runs). Finish with `docs/batch-11-summary.md`.

**Art Direction rules that matter here:** URP Lit with base colour, normal and mask (roughness, metal, AO); the painterly feel comes from the base colour and gentle grading, **not** a toon shader; **the outline shader is retired**; no photo textures, no visible tiling, no plastic shine; emissive light only from fire, lamps, spells, ward-light and the Mark; **60 fps at 1080p on Medium** on the laptop; Elder Age rules hold (seamless dark stone, rings, blue-white light and violet frost only for the Elder Age, the Vigil and the Touched).

---

## CC-0 Rollback first
- Git tag `pre-art-switch` on the commit before any change.
- Copy every material you change to `Assets/_Project/Art/Legacy/Materials/` (same names) so the old look can be restored by a script `CRPG > Art > Restore Painted Look`. Test the restore once on a copy of one scene.

## CC-0b Bring in the Blender 2 rebuilds
A side session ("Blender 2", spec `docs/systems/blender-2.md`) rebuilt the **about 130 older, flat-coloured pieces** (Town, Boomtown, Market, Elder, Nature, Dressing, Life, Story, the old Mine and Figures sets) with full maps, made a **ground and surface material library**, and new release-1 props, in `C:\Users\antho\CRPG-blender-out\` (see its `SUMMARY.md`).
- Copy its build scripts into `Tools/Blender/` and its outputs into the matching `Assets/_Project/Art/Generated/<Set>/` folders, **replacing the old pieces of the same name** (same size and pivot). FBX and PNG stay laptop-only (git-ignored) as for Y-1; commit `.meta`, materials and scripts.
- Place the new release-1 props where they belong (lore books and notes at their Library spots, the evidence chest, signposts, shop signs, the ward-stone states, "The Night Before" barricades).
- Any old set Blender 2 didn't finish: rebuild it here to the same rules before CC-1, starting with Town, Boomtown and Elder.

## CC-1 Materials
1. A converter, `CRPG > Art > Convert To URP Lit`: every material on the painted shader becomes URP Lit using its existing maps (BaseColor → Base Map, Normal → Normal Map, Mask → metallic/smoothness/occlusion in URP's packing; convert the mask channels if they differ, and say how). Emission maps go to Emission only where the rules allow.
2. Characters (Meshy and the rest): URP Lit, skin soft not glossy, cloth matte, metal worn. No outline.
3. **Ground and terrain:** use Blender 2's material library for the town ground, mud, cobbles, grass, the road and the mine floors. Where it lacks a surface, build tileable painterly materials **in Blender from procedural shaders, baked** (no photo textures): cobbles, packed mud, wet mud, grass, gravel, mine rock, wet mine rock, plaster, oak, slate. Render a preview of each, two fix rounds, then use them. Add a little variation (decals or vertex-colour blend) so tiling doesn't show from the game camera.
4. Bot computer kits and free-pack leftovers still in story scenes: convert if they have maps; otherwise list them in `docs/art/needs.md`.

## CC-2 Lighting and post-processing per area
A URP Volume and a lighting preset per area, from Art Direction §5:
| Area | Palette | Light | Air |
|---|---|---|---|
| Old Dell | ochre plaster, oak brown, slate grey-blue, moss green | late golden sun or soft overcast; warm windows at dusk | thin warm haze, chimney smoke |
| The Diggings | raw pale timber, canvas cream, brown mud, soot | harsher light, long shadows; lanterns at night | dust by day, smoke at night |
| Night in town | deep blue-grey, warm windows and torches | moonlit blue fill **bright enough to read the ground** | low cool mist |
| Road and woods' edge | autumn browns, rust, dull gold, dark green | overcast, soft; dusk at the Burnt Mill | ground mist in hollows |
| The mine | wet brown-grey rock, old timber, iron | lanterns and torches only, warm pools | dust, then cold damp |
| The Breach | green-black Elder stone, pale sheen | cold blue-white ward-light; violet only where the Touched are | still, cold, faint frost |
| The chapel | whitewash, candle gold, oak | candlelight and one high window | incense haze |
- Post-processing: gentle grading per area, soft bloom on lights only, SSAO, depth fog, light vignette. **No grain, no chromatic aberration.**
- Keep the day/dusk/night clock and Batch 8's readable night. The party, enemies and the ground must always be readable (check darkness outlines still show).
- Light probes and baked lighting where it helps fps; shadows from the sun or key light plus a few local lights per view.
- Use Batch 9's look test (AA-3, scene B) as the starting point; fix anything its Result said B did worse.

## CC-3 Apply to every scene
All seven story scenes, the title screen backdrop, character creation's preview, the portrait studio (re-render every portrait in the new look; painted overrides still win), and the dev review scenes. Fading walls must still work with the new materials. Re-bake lighting and NavMesh where needed.

## CC-4 Check
- From the game camera at zoom 8 and 20, day, dusk and night: every scene. Fix: too dark, too shiny, visible tiling, colour drifting from the table, glowing things that shouldn't.
- **fps** per scene at 1080p Medium (target 60). Low and High quality presets still work; Low may drop SSAO and fog.
- Screenshots: `docs/screenshots/CC-4-<scene>-<time>.jpg`, plus before-and-after pairs for Silverdell, a mine fight and the Breach (before from Batch 10's build).

## CC-5 Build 0.1.5 and summary
- Build **0.1.5** to `C:\Users\antho\CRPG\Builds\` (never the playtest folder); smoke and built-player tests on a test data folder.
- `docs/batch-11-summary.md`: what changed, fps per scene, before-and-after shots, what still looks off, the ground materials made, how to roll back, and "Questions for the owner".
