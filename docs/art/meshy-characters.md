# Meshy characters in the game (AA-1)

Who wears which Meshy model in the story scenes, how the crowd is told apart, what each character carries, and what
happens on a computer where the models aren't built. The pipeline that makes a model is in `meshy-pipeline.md`.

**Everything in the tables below is data**: `Assets/_Project/Art/Generated/Characters/meshy-characters.json` (read by
`Code/Editor/MeshyCast.cs`). To give someone a different model or tint, change that file and rebuild the scenes.

## The two commands

1. **CRPG > Art > Meshy > Import Built Characters** (`MeshyCharacterPipeline.ImportBuiltFromCommandLine`): copies each
   character's FBX and base color texture from `Tools/Meshy/_built/<slug>/` into its folder under Assets. Unchanged
   files are skipped. `-allTextures` also copies the normal, metallic and roughness maps (our painted shader doesn't
   read them, and they are about 18 MB a character). The web-made Rook goes to `Characters/matthias-rook-web/`;
   `-overwriteRook` also copies it over the API-built one in `Characters/matthias-rook/`.
2. **CRPG > Art > Meshy > Build All Characters** (`MeshyCharacterPipeline.BuildAllFromCommandLine`): for every character
   with a model here: Humanoid avatar check, the painted material, the shared controller (the women's override for
   women; an idle-only one for the howe-guard), a prefab (Animator, no root motion, LOD group, sockets `Hand_R`,
   `Hand_L`, `Back`), one material per clothes tint, then the portraits again (`-noPortraits` skips that), and the
   build report at the end of this doc.

Then rebuild the story scenes (**CRPG > Build Greybox (Silverdell and the Mine)**), so the figures are placed.

Which Rook: `MeshyCast.UseWebRook` (default **true**, the web-made model in `matthias-rook-web`). Set it to false to
use the API-built one in `matthias-rook`.

## Storage (D29)

The FBX and PNG files under `Art/Generated/Characters/` and `Art/Generated/Future/` stay on the laptop (`.gitignore`).
Their `.meta` files, the materials, prefabs, controllers and the cast table are committed.

## Named people, companions and foes

| Slug | Meshy name | Height (m) | Stands in for | In fights as | Portrait |
|---|---|---|---|---|---|
| matthias-rook | Grey Sentinel | 1.82 | "Inquisitor Rook" | rook | portrait.matthias-rook |
| wren-ashby | Crimson Vanguard | 1.72 | party member companion.wren-ashby | wren-ashby | portrait.wren-ashby |
| tobs-underhill | Cheerful Tinker | 1.00 | "Tobs", party member companion.tobias-underhill | - | portrait.tobias-underhill |
| aurelian-vance | Blue Cloak Magistrate | 1.78 | "Magister Aurelian Vance", party member companion.aurelian-vance | - | portrait.aurelian-vance |
| elinor-thorne | Emerald Matriarch | 1.70 | "Lady Elinor Thorne" | - | portrait.elinor-thorne |
| captain-hale | Weathered Sentinel | 1.75 | "Captain Hale" | - | portrait.captain-hale |
| osric-penn | Purple Steward | 1.75 | "Master Osric Penn" | - | portrait.osric-penn |
| garrick-vane | Ravencrest Sentinel | 1.80 | "Sir Garrick Vane" | - | portrait.garrick-vane |
| mags-vettel | Crimson Sentinel | 1.72 | - | hollow-banner-sergeant (tint hb-brown), mags-vettel | portrait.mags-vettel |
| father-tobin | Starbearer | 1.75 | "Father Tobin" | - | portrait.father-tobin |
| brunna-ironvein | Ironbraid Matron | 1.30 | "Brunna Ironvein" | - | portrait.brunna-ironvein |
| elsa-reed | Herbalist Matriarch | 1.60 | "Elsa Reed" | - | portrait.elsa-reed |
| hb-cutthroat | Weathered Wanderer | 1.75 | - | hollow-banner-thug (tint hb-rust), hollow-banner-cutthroat | - |
| blackwood-man-at-arms | Eagle Guard | 1.78 | - | blackwood-man-at-arms, blackwood-knight (tint blackwood-black) | - |
| hb-archer | Weathered Wayfarer | 1.72 | - | hollow-banner-archer | - |
| town-guard | Ironclad Sentinel | 1.75 | - | grey-company-veteran (tint company-grey) | - |
| dwarf-smith | Blacksmith | 1.30 | "Ironvein Smithy" | - | - |

- **Named people** are matched by the name the scene builder gives them (`Person`, `LatePerson`, `Shop`). They stand
  with the idle animation and carry nothing.
- **Companions**: as people in a scene before they join (same row), and **in the party** through `PartyFigures`: every
  story scene holds one ready, switched-off figure per companion, armed from the companion's build; when a party
  member's build names that companion, the party slot wears a copy (with the Z-6 animation driver). **The main
  character is unchanged** (the creation figure).
- **Foes and allies** are matched by creature ID. They get the Z-6 animation driver (`FigureAnimator`) and the weapons
  below. The trapped miners in the Upper Workings take these looks in turn, each with a pick: town-miner, town-miner/slate, dwarf-miner, town-miner/ochre.
- **Tavern staff** (new, only when their models are here): Barnaby Crook (innkeeper) and The Lucky Strike's cook (halfling-cook) stand at the Lucky Strike's bar. They have no dialogue.
- **The howe-guard** is built (prefab, idle-only controller) in `Art/Generated/Future/Skarn/howe-guard/` and is in no scene.
- Everyone else (Bishop Anselm, Edwin Harrow, Bea Holloway, the hedge-caster, the pyre-zealot, the children, every
  creature that isn't a person) keeps the figure they had.

## The town's extras

One row per extra, in the order `GreyboxBuilder.SilverdellExtras` makes them. No two extras share both model and tint.

| Extra | Role | Model | Clothes tint |
|---|---|---|---|
| 1 | Miner | town-miner | as painted |
| 2 | Miner | dwarf-miner | as painted |
| 3 | Miner | town-miner | ochre |
| 4 | Miner | town-miner | slate |
| 5 | Miner | dwarf-miner | green |
| 6 | Stallholder | market-trader | as painted |
| 7 | Stallholder | farmhand | as painted |
| 8 | Stallholder | halfling-cook | blue |
| 9 | Townsperson | weaver | as painted |
| 10 | Townsperson | elf-scribe | as painted |
| 11 | Townsperson | laborer | as painted |
| 12 | Townsperson | courier | as painted |
| 13 | Villager | elder | as painted |
| 14 | Villager | weaver | plum |
| 15 | Villager | farmhand | blue |
| 16 | Child | (no child model: Polytope figure) | - |
| 17 | Child | (no child model: Polytope figure) | - |
| 18 | Child | (no child model: Polytope figure) | - |
| 19 | Child | (no child model: Polytope figure) | - |
| 20 | Washerwoman | laborer | blue |
| 21 | Town Guard | town-guard | as painted |
| 22 | Town Guard | town-guard | thorne-green |
| 23 | Carter | carter | as painted |
| 24 | Carter | stable-hand | as painted |
| 25 | Drinker | innkeeper | green |
| 26 | Drinker | weaver | green |
| 27 | Grey Company Soldier | town-guard | company-grey |
| 28 | Grey Company Soldier | town-guard | company-steel |
| 29 | Grey Company Soldier | hb-archer | company-grey |
| 30 | Prospector | stable-hand | slate |
| 31 | Prospector | carter | blue |
| 32 | Prospector | courier | slate |
| 33 | Washerwoman | laborer | green |
| 34 | Stallholder | dwarf-smith | blue |
| 35 | Stallholder | market-trader | plum |

## Clothes-only tint

A tint is a material beside the character's own (`<asset>_Tint_<name>.mat`) with the shader's `_CLOTH_TINT` option on
(`Crpg/Art/MaskTint`, base-texture-only path). For each pixel the shader decides **skin or not** from the texture's
own color: skin is a hue near orange-brown (`_SkinHue` 0.065, within `_SkinHueRange` 0.05) at a middling saturation.
Pixels that aren't skin are repainted: their own light and dark (so folds and painted shading stay) times the tint
color, by the tint's strength. `_ClothTintGreyKeep` holds back near-grey pixels, so steel, white hair and linen stay.

| Tint | Color | Strength | Greys kept |
|---|---|---|---|
| blue | #3F5F8C | 0.8 | 0.6 |
| green | #4E6B3A | 0.8 | 0.6 |
| plum | #6A4470 | 0.8 | 0.6 |
| slate | #5B6470 | 0.8 | 0.6 |
| ochre | #9A7A3A | 0.8 | 0.6 |
| thorne-green | #2F5233 | 0.8 | 0.8 |
| company-grey | #6A6D72 | 0.9 | 0.8 |
| company-steel | #565C66 | 0.9 | 0.8 |
| hb-rust | #6E2A22 | 0.8 | 0.6 |
| hb-brown | #5A4632 | 0.8 | 0.6 |
| blackwood-black | #1E1E22 | 0.9 | 0.6 |

**Limits.** The test is by color, not by a mask, so anything skin-colored is left alone: tan, orange or light brown
cloth, leather, wood, and fair or red hair don't take the tint; and a face in deep shadow or with strong red paint may
take a little. If a model tints badly, the cure is a mask texture from the Blender stage (not made in AA-1).

## Weapons and props

One place decides: `Code/Editor/MeshyHandProps.cs`. It reads the weapon's own data (group, hands, bulk, range) and the
shield's (AC bonus, hardness, speed penalty), never a list of item IDs. Foes are armed from their creature's loot and
shield; companions from their build. The models are the Blender sets from Y-1.

| Weapon | Model (`Art/Generated/Blender/<set>/Models/`) | Socket |
|---|---|---|
| sword, two-handed | weapons-by-tier/sword_great_{tier} | Hand_R |
| sword, light | weapons-by-tier/sword_short_{tier} | Hand_R |
| sword, other | weapons-by-tier/sword_arming_{tier} | Hand_R |
| knife | weapons-by-tier/dagger_{tier} | Hand_R |
| hammer (two-handed: maul) | weapons-by-tier/warhammer, maul | Hand_R |
| axe (two-handed, light, other) | weapons-by-tier/axe_great, axe_hand, axe_battle_{tier} | Hand_R |
| polearm | weapons-by-tier/halberd_common | Hand_R |
| spear | weapons-by-tier/spear_{tier} | Hand_R |
| club or mace | weapons-by-tier/mace_war_{tier}; a faction's own mace when there is one | Hand_R |
| staff | staves-and-wands/staff_walking | Hand_R |
| pick; a miner's tool | clutter/pickaxe | Hand_R |
| bow (range 100 ft or more: long) | weapons-by-tier/bow_long, bow_short | Hand_L; on the Back when it's the second weapon |
| crossbow | weapons-by-tier/crossbow_light; a faction's own when there is one | Hand_R; on the Back when second |
| shield | shields/shield_buckler, _round, _heater or _kite (`_common`, or the faction's) | Hand_L |

`{tier}` is `crude` for a creature of level 0 or lower when that piece exists, else `common`. A faction's piece
(`_hollow_banner`, `_blackwood`) is used when the creature's faction has one. Props are scaled to the carrier's height.

**Missing** (the hand stays empty, with a log line): flail, sling, dart, brawling weapons, and a plain wooden club
(the crude mace stands in). Town guards and soldier extras have no weapon data, so they carry nothing. Miners carry a
pick but no lantern (it would hang sideways from a hand socket). The Hollow Banner sergeants' and Mags Vettel's
back-banner is not put on the Meshy models. A companion's props are set when the scene is built, from the build's
weapons: they don't follow what the player equips later.

## When a model is missing

| What | Fallback |
|---|---|
| A named person's prefab or FBX isn't here | The Polytope figure, exactly as before AA-1 (or the capsule, for people who had one). |
| A foe's | The Polytope figure from `PeopleLooks`, as before. |
| A miner's | The Polytope miner. |
| A town extra's (and the four children, always) | The Polytope townsperson with the old colors. |
| A companion's, in the party | The creation figure (`AppearanceView`), as before. |
| The tavern staff's | Nobody is added. |
| A tint's material can't be made | The model as painted. |
| A prop's model file | Nothing in that hand. |
| A portrait's model | The Polytope portrait, as before. |
| The women's override controller (needs the free animation pack's female clips) | The shared controller. |

## Checks

- Edit mode: `Tests/EditMode/Art/MeshyCharacterTests.cs` (the table is whole; the extras' looks never repeat; every
  character built here is a valid Humanoid with the right controller within 5 % of its table height, with a LOD group
  and the three sockets; the tint compiles). With no character built, the prefab test is skipped.
- Play mode: `MilestoneScreenshots.AA1_MeshyCharactersInTheGame` (AA-1-1 to AA-1-4 in `docs/screenshots/`) and the
  explicit `AA1_CheckShots_EveryCharacterAlone` (every character alone, town and mine light, standing and walking,
  camera distance 8 and 20, into `Logs/aa1/`).

## Build report

<!-- BUILD-REPORT:START (written by CRPG > Art > Meshy > Build All Characters; don't edit by hand) -->

Built 2026-12-14 18:40: 31 of 31 characters have a prefab on this computer.

| Slug | Table height (m) | Measured (m) | Triangles (LOD0) | LODs | Avatar valid | Controller | Problems |
|---|---|---|---|---|---|---|---|
| matthias-rook | 1.82 | 1.82 | 20,167 | 3 | yes | Humanoid.controller | none |
| wren-ashby | 1.72 | 1.72 | 20,000 | 3 | yes | Humanoid_Female.overrideController | none |
| tobs-underhill | 1.00 | 1.00 | 20,000 | 3 | yes | Humanoid.controller | none |
| aurelian-vance | 1.78 | 1.78 | 20,125 | 3 | yes | Humanoid.controller | none |
| elinor-thorne | 1.70 | 1.70 | 20,143 | 3 | yes | Humanoid_Female.overrideController | none |
| captain-hale | 1.75 | 1.75 | 20,000 | 3 | yes | Humanoid.controller | none |
| osric-penn | 1.75 | 1.75 | 20,000 | 3 | yes | Humanoid.controller | none |
| garrick-vane | 1.80 | 1.80 | 20,000 | 3 | yes | Humanoid.controller | none |
| mags-vettel | 1.72 | 1.72 | 20,000 | 3 | yes | Humanoid_Female.overrideController | none |
| father-tobin | 1.75 | 1.75 | 20,104 | 3 | yes | Humanoid.controller | none |
| brunna-ironvein | 1.30 | 1.30 | 20,000 | 3 | yes | Humanoid_Female.overrideController | none |
| elsa-reed | 1.60 | 1.60 | 20,065 | 3 | yes | Humanoid_Female.overrideController | none |
| hb-cutthroat | 1.75 | 1.75 | 20,000 | 3 | yes | Humanoid.controller | none |
| blackwood-man-at-arms | 1.78 | 1.78 | 20,000 | 3 | yes | Humanoid.controller | none |
| hb-archer | 1.72 | 1.72 | 20,000 | 3 | yes | Humanoid.controller | none |
| town-guard | 1.75 | 1.75 | 20,845 | 3 | yes | Humanoid.controller | none |
| dwarf-smith | 1.30 | 1.30 | 20,000 | 3 | yes | Humanoid.controller | none |
| dwarf-miner | 1.28 | 1.28 | 20,847 | 3 | yes | Humanoid.controller | none |
| town-miner | 1.75 | 1.75 | 20,000 | 3 | yes | Humanoid.controller | none |
| elf-scribe | 1.88 | 1.88 | 20,000 | 3 | yes | Humanoid.controller | none |
| halfling-cook | 1.00 | 1.00 | 20,116 | 3 | yes | Humanoid.controller | none |
| innkeeper | 1.05 | 1.05 | 20,000 | 3 | yes | Humanoid.controller | none |
| laborer | 1.68 | 1.68 | 20,131 | 3 | yes | Humanoid_Female.overrideController | none |
| elder | 1.66 | 1.66 | 20,000 | 3 | yes | Humanoid.controller | none |
| carter | 1.80 | 1.80 | 20,000 | 3 | yes | Humanoid.controller | none |
| weaver | 1.62 | 1.62 | 20,134 | 3 | yes | Humanoid_Female.overrideController | none |
| stable-hand | 1.80 | 1.80 | 20,000 | 3 | yes | Humanoid.controller | none |
| courier | 1.68 | 1.68 | 19,990 | 3 | yes | Humanoid.controller | none |
| farmhand | 1.75 | 1.75 | 20,000 | 3 | yes | Humanoid.controller | none |
| market-trader | 1.65 | 1.65 | 20,125 | 3 | yes | Humanoid_Female.overrideController | none |
| howe-guard | 2.50 | 2.50 | 20,000 | 3 | yes | howe-guard_Idle.controller | none |

<!-- BUILD-REPORT:END -->
