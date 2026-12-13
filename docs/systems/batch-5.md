# System Doc: Batch 5, Polish and Look (2026-12-12)

Batch 4 made the first release playable end to end. Batch 5 applies the owner's decisions on it, then makes it look, sound and feel like a game: real models where there are capsules, lighting, combat feedback, audio, and a bug-fix playthrough.

**Run rules:** the "Overnight rules" in `docs/systems/overnight-1.md` (no waiting for an OK, "Questions for the owner" in each Result, push after every task, `[!]` and move on if blocked). Finish with `docs/batch-5-summary.md`. Screenshots per task as in TASKS.md rule 5.

**Art rules (CLAUDE.md, "Art tools"):** no paid assets. Free packs already imported plus Blender scripts. Blender is for props, constructs, ghosts, oozes, effects meshes and kit pieces, **not faces, bodies or character animation**. If a free pack the owner hasn't imported would fill a gap, don't fake it: list it in `docs/art/needs.md` (pack name, what it fills, Asset Store link if known) for the owner to download.

## U-1 Owner decisions on Batch 4 (2026-12-12, all approved)
- **Coins:** the purse, shops, loot and tooltips show **crowns, shillings and pennies** (and sovereigns), not gp/sp/cp/pp. Display only: data stays in copper. Update the tests that check the text.
- **Talk to a companion:** a Talk action on each companion in the party (portrait right-click or a button on the sheet) opens their current conversation: companion-quest starts and steps, approval reactions, and one or two idle lines. Banter can still open the quests too.
- **Scrolls in shops:** merchant stock can name a scroll's spell (`item@spell`). Add a few rank 1–2 scrolls to Father Tobin's and the Collegium-friendly merchant's stock (check prices on the Archives of Nethys).
- **Devoted moves** (approved; fact-check every number on the Archives, Remaster): fill each companion's `devotedAbilityId`.
  - **Wren, Stand Behind Me** (reaction, once per fight): trigger: an enemy's Strike would damage an ally within 15 ft of Wren. Effect: the ally gains resistance to all of that damage equal to 2 + Wren's level; then Wren Strides up to half her Speed toward the ally without triggering reactions. Line: "Behind me. Now." (Check against the champion's protective reaction.)
  - **Tobs, Got You** (reaction, **once per day**): trigger: an ally Tobs can reach with one Stride would gain the dying condition. Effect: Tobs Strides to them without triggering reactions; the ally stays conscious at 1 HP instead, and their wounded value rises by 1. Line: "Got you. Don't make it weird."
  - **Vance, The Exact Figure** (free action, once per fight): trigger: Vance starts to Cast a Spell that calls for a saving throw. Effect: every target takes a −2 status penalty to that save. Line: "Hold still. This is exact." (Hook for release 2: a darker version if `flag.ward-fragment-taken`.)
  - Tests at level 1 and 20.
- **Check against the logged decisions** (Decisions Log, "Round-2 review decisions") and fix any gaps: the daily +2 suspicion only from **Spreading** (never at Faint); about **8 favor offers** across the release (always accepting ends near 54, Marked; never accepting stays Faint), with a test; proof-strength bands 0–1 / 2–3 / 4–5 with the effects in the Batch 4 spec; S2's giver is Ludo Brack; every placed creature shows its bestiary name and renamed abilities.
- **HUD overlaps:** fix text that overlaps (e.g. the area panel's "Rest 8 hours" and its note) at 1920×1080 and 1280×720.

## U-2 Ancestry and heritage data (W16)
- Confirm on the Archives of Nethys the full Player Core 1 and 2 list of ancestries and versatile heritages (Remaster). Compare with `docs/world/ancestries-and-cultures.md` and note any difference in the Result.
- Add data (not player choices): the **reedfolk** ancestry (Paizo's tripkee, renamed; ID `ancestry.reedfolk`), and the **dragonblood** and **duskwalker** versatile heritages, with our descriptions from the world doc (duskwalkers: "Corvin's lanterns"; never tied to the Elder Age). Hidden from character creation like Observant Halfling. NPCs may use them.

## U-3 Lighting and readability
- Every story scene (Opening_Deepdelve, Chapel_StWendel, Silverdell, the three mine levels, Road_BurntMill): moody but readable from the game camera. Characters, exits, interactables and enemies must be clearly visible.
- **The Breach** and **the Burnt Mill** are too dark now. Keep the cold blue-white ward-light and violet traces in the Breach; use them as light sources.
- **Night and dusk are too dark (owner, 2026-12-12).** Raise ambient and moonlight in every night or dusk setup (the town-at-dusk preset, the opening track, the Burnt Mill, any rest or dream scene) so the ground, paths and characters read clearly from the game camera. Keep the mood with color (cool blue night, warm windows and torches) rather than darkness. Test: in screenshots, the darkest walkable ground is still clearly visible.
- Add a **Brightness** slider in Options (graphics), saved in `options.json`, applied as a post-process exposure offset, default 0.
- Interactable highlight on hover; exits always readable.
- Screenshots of every scene.

## U-4 Models for the placeholders
- First, list every placeholder (capsule, primitive or greybox) still visible in the story scenes, and what should replace it: `docs/art/placeholders.md`.
- **People:** Polytope characters with the painted-look shader for every named NPC and townsfolk still shown as a capsule; vary outfits, colors and gear by role (Lady Thorne, Rook in red-bordered grey, Brunna as a dwarf, Hollow Banners with cut-out banners, Blackwood men in black with the silver raven) per `heraldry-and-symbols.md`.
- **The Vigil's wardens:** Blender-made tall robed figures with a smooth, eyeless mask and a ring-topped staff, in a translucent blue-white ghost shader. No faces, never anything behind the mask.
- **The Vigil's works:** the ward-frame (bands of pale alloy in a standing outline, turning slowly, ring-bladed staff), the Hands (smooth dark pillar with two great stone hands), the Vigil sentinel (a warden with a ring-staff and ward-bolts). Rigid or procedural motion only.
- **The Touched:** violet frost and stillness over the base creature (a shader or effect layer); the stood-up (coat, rope and props held upright by frost); the Touched horror (a knot of frost, shadow and stolen ward-light around a crawler's shell). No open flesh, no gore.
- **Sump slime:** an animated surface on the flood water.
- **Animals** (rats, crawlers, spiders, bats) and anything else that needs a body or animation: use an imported free pack if one fits; otherwise keep the placeholder and add the gap to `docs/art/needs.md`.
- Screenshots of the town, a mine fight, the Vigil and the final fight.

## U-5 Combat feel
- **Feedback without new animations:** hit flash, small knockback nudge, a dying slump or fade, a shield-block spark, miss whiff; camera shake on crits (tunable, with an Options toggle).
- **Spell projectiles and impacts:** built from particle systems and the imported Hovl effects (bolts, rays, cones and bursts matching each spell's area and damage type: fire, cold, void, vitality, mental, force, electricity, sound).
- Use any attack, cast, hit or death animations the imported packs have; list the missing ones in `docs/art/needs.md` with free sources the owner could download.
- Screenshots of a fight with spells.

## U-6 Audio
- An audio director: music by situation (town day and dusk, the Lucky Strike, the mine, the Breach, combat, a severe fight, dreams), ambience by area, and effect hooks (weapons, spells, coins, UI, doors, the Mark's whisper). Everything through the mixer groups (Master, Music, Effects, Voice, Ambient) already in Options. All clips are data (`audio.*` IDs) so packs can fill them later.
- Wire whatever audio the owner has imported (the Audio Plan's free picks: Fantasy Tavern Music Pack, FREE Adventure Music Pack). Empty slots stay silent, never errors.
- If `Assets/Resources/Audio/GameMixer.mixer` is still missing, mark that part `[!]` for the owner and use the fallback volume path.
- List gaps in `docs/audio/needs.md`.

## U-7 Full playthrough, bugs and build
- Run the four Batch 4 playthroughs again, plus one with a cleric (strikes and atonement) and one that always accepts the Mark.
- Fix every bug found; tests for each fix.
- Re-run the text checks (no "Vaelthas", no "Pyre" display names, townsfolk wording) and rebuild `docs/story/choices-and-flags.md`.
- A Windows build with `-smoketest` passing.
- **Done when:** all tests and runs pass; `docs/batch-5-summary.md` with before-and-after screenshots (Silverdell, a mine fight, the Breach, the Burnt Mill, the end screen), and the owner's download list (from `docs/art/needs.md` and `docs/audio/needs.md`) at the top.
