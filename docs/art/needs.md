# Art needs: free downloads and gaps

Art the game still needs that our tools can't make: bodies, faces and animation are not Blender work (owner decision, 2026-12-12). Each entry says what it's for and what kind of free pack would fill it. Only free packs, no paid assets. Record each pack you import in `docs/third-party-assets.md`.

## Creatures (U-4)

| Need | For | Look for (free) |
|---|---|---|
| **Rat** (rigged, with idle, run, attack, death) | giant rat, Touched rat (`creature.giant-rat`, `creature.touched-rat`) | Any free low-poly animated rat. Stylized is fine; we tint it for the Touched. |
| **Bat** (rigged, with fly, attack, death) | Hollowling (`creature.touched-hollowling`) | A free low-poly animated bat. |
| **Centipede or crawler** (rigged) | giant centipede, sluggard (`creature.giant-centipede`, `creature.touched-sluggard`) | A free low-poly bug or crawler with walk and attack. |
| **Spider** (rigged) | future mine encounters | A free low-poly animated spider. |

When one is imported, add it to `GreyboxBuilder.Figures.cs` (the same way the Blender figures are added) and the frost overlay applies to the Touched ones automatically.

## People

| Need | For | Notes |
|---|---|---|
| **The main character's body in play** | the player character, everywhere | Character creation still shows primitives. Wiring creation to Polytope parts is a code task (no download needed); it needs a decision on which parts each choice maps to. |
| **A lying or injured pose** | Dace Hollin (Opening) | A free "lying down" or "wounded" animation for humanoids (Mixamo-style), if the owner wants it. |
| **Small heraldry decals** (silver raven, three thorns, flaming sword) | tabards and banners | Optional. They're hard to read at the game camera. A free decal or icon pack, or a painted texture done by hand. |

## Animations (U-5)

The imported packs only have movement: Kevin Iglesias *Human Basic Motions FREE* has idle, walk, run, sprint, jump, fall, turn and talk, and Polytope has one pose. Combat hides the gap with effects (a flash, a push back, sparks, a slump and sink when someone falls), but these would make fights read much better. All are for the Polytope humanoid rig (Humanoid avatar), so any free Humanoid clip will retarget.

| Need | For | Look for (free) |
|---|---|---|
| **Melee attack** (one-handed swing, two-handed swing, thrust) | every Strike by a person | Asset Store: search "melee animations free" or "sword animations free" (several publishers, Kevin Iglesias included, have free sets). Mixamo (free with an Adobe account) has many sword swings. |
| **Ranged attack** (bow draw and release, crossbow shot, throw) | bows, crossbows, thrown weapons | Mixamo "Standing Draw Arrow", "Throw". Polytope's bow controllers have no human clips. |
| **Spellcasting** (one-handed cast, two-handed cast, channel loop) | every spell and cantrip | Mixamo "Standing 1H Magic Attack", "Standing 2H Magic Area Attack", or an Asset Store "magic animations free" set. |
| **Hit reaction** (flinch front, flinch back) | taking damage | Mixamo "Hit Reaction"; many free combat sets include one. |
| **Death or fall** (fall backward, fall forward) | dying and dead | Mixamo "Dying", "Falling Back Death". Today the body tips over and sinks instead. |
| **Block** (shield raise, block impact) | Raise a Shield, Shield Block | Mixamo "Sword And Shield Block". |
| **Dodge or sidestep** | misses (today the target sways aside) | Optional. Mixamo "Dodging". |
| **Kneel or work** (kneel, pray, dig) | healing, the trapped miners, chapel scenes | Optional. Mixamo "Kneeling", "Praying". |

Mixamo needs a free Adobe account, so only the owner can download from it. Download as FBX for Unity, "without skin", 30 fps, and put the clips in `Assets/ThirdParty/Animations/` (outside `_Project`, like the other packs), then add a row to `docs/third-party-assets.md`. That folder is in `.gitignore`: the licenses let us use the clips in the game but not share the raw files in a public repo. Hooking the clips into `CombatFeedback` (play the clip, then the effect) is a small follow-up task.


## Creatures and effects (BB-4)

Where every creature stands after BB-4. **Rigged** means a model with its own skeleton and clips; **code-driven** means a model with no skeleton whose whole body (and named parts) is moved by code (`CreatureMotion`, `CreatureParts`); **stand-in** means a body put together from primitives in `GreyboxBuilder.Vermin.cs`, also code-driven, waiting for a real model. No rigged rat was in `Tools\Meshy\_incoming\` (only the thirty-one humanoid FBX files), so the tunnel rat is a stand-in for now.

How a creature moves is chosen from its data: its traits, its size, whether it has a fly Speed, or the stat block's optional `"motion"` field (`lurch`, `scuttle`, `flutter`, `drift`, `rigid`, `ooze`). A new creature moves without any code.

| Creature | ID | Body | Motion | Death | Still needed |
|---|---|---|---|---|---|
| Tunnel Rat | `creature.giant-rat` | stand-in (primitives: legs, tail) | scuttle | folds flat | **A rigged quadruped rat** (idle, run, bite, hit, death). Meshy's quadruped rig would do; put the FBX in `Tools\Meshy\_incoming\`. |
| Touched Rat | `creature.touched-rat` | the rat stand-in + violet frost | scuttle, held still, twitches | folds flat | the same rat model; the frost is laid over it automatically |
| Rubble Crawler | `creature.giant-centipede` | stand-in (7 plates, 14 legs, mandibles) | scuttle, rippling | folds flat, legs curl | a rigged crawler or centipede |
| Touched Crawler | `creature.touched-crawler` | the crawler stand-in + frost | scuttle, held still | folds flat | the same crawler model |
| Sluggard | `creature.touched-sluggard` | a short, heavy crawler stand-in + frost | scuttle, held still | folds flat | the same crawler model, fattened |
| Gallery Bat | `creature.giant-bat` | stand-in (wings beat) | flutter (hangs in the air, swoops) | drops and folds | a rigged bat (not in a story encounter yet) |
| Hollowling | `creature.touched-hollowling` | a small bat stand-in with a sting + frost | flutter, held still | drops and folds | the same bat model |
| Shaft Spider | `creature.hunting-spider` | stand-in (8 jointed legs, fangs) | scuttle | folds flat, legs curl | a rigged spider (not in a story encounter yet) |
| Stood-Up | `creature.touched-wretch` | Blender figure `stood_up` + frost | lurch (its data says so), held still | tips over | nothing |
| Touched Horror | `creature.touched-horror` | Blender figure `touched_horror` + frost + the knot (frost, shadow, stolen ward-light, made in code) | scuttle, held still | folds flat, the knot goes out | a version with separate legs (named `SideLeg 0L`…) would let them move |
| Sump Slime | `creature.sump-ooze` | Blender figure `sump_slime` | ooze (pulses, stretches) | melts flat | nothing |
| Vigil Warden | `creature.vigil-warden` | Blender figure `vigil_warden`, ghost shader | drift | fades, ward-light rises | nothing (never rigged: it has no body) |
| Vigil Sentinel | `creature.vigil-phantom-knight` | Blender figure `vigil_sentinel`, ghost shader | drift | fades | nothing |
| Ward-Wraith | `creature.ward-wraith` | Blender figure `ward_wraith`, ghost shader | drift, held still | fades | nothing |
| Ward-Frame | `creature.vigil-armor` | Blender figure `ward_frame` + three loose bands of ward-light (made in code) | rigid (stiff, shudders when struck) | the bands drop and it collapses into a heap | a version of `ward_frame` exported as separate bands (named `Band A`…) so the real bands move, not only the added ones |
| The Hands | `creature.vigil-stone-guardian` | Blender figure `vigil_hands` (one mesh) | rigid | topples | a version with the two hands as separate objects (named `Arm L`, `Arm R`) so they can reach and grab |
| People (Hollow Banners, Blackwood, Grey Company, Wren, Mags, Harrow) | | Meshy or Polytope humanoids | the shared humanoid controller (Z-6), not this system | their own clips | see "Animations" above |
| Thornling, Kindle Wisp, Bone Sentry, Bewitched Broom, the brood-mother | | capsules (not in the first release's encounters) | chosen from their traits like any other | tip over, fade or fall as their kind does | models, when they're used |

A rigged model replaces a stand-in by being added to `FigureLooks` in `GreyboxBuilder.Figures.cs`. If it has clips, give it an Animator and its own driver; if it has none, name its moving parts (`Leg…`, `SideLeg…`, `Arm…`, `Wing…`, `Tail…`, `Segment…`, `Mandible…`, `Band…`, ending in `L` or `R`) and the code moves them.

### Reference pictures that would have helped

- The tunnel rat and the rubble crawler (how big against a person, how many legs, what "pale" means for the crawler).
- The Sluggard and the Hollowling: the stat blocks say "a crawler gone heavy" and "a cave bat hollowed out by the cold", and the stand-ins follow those words only.
- The Ward-Frame coming apart, and The Hands reaching.

### Spell effects (BB-4)

Every damage type has its own look in four shapes (bolt, ray, cone, burst), chosen from the spell's data. The Hovl *Magic Effects FREE* pack has impacts and area bursts but **no projectiles, beams or cones**, so those three shapes are our own particle systems in each element's color and behavior. A free pack with bolts and beams (search "projectiles free" on the Asset Store) would make them richer.

## The hero's bodies (BB-5)

Character creation now offers the imported Meshy models as the hero's body, by ancestry (`Assets/_Project/Data/Bodies/`, one file per body). Only generic models are offered, never a model that plays someone the story names. What there is today, and what is missing:

| Ancestry | Bodies offered | Gap |
|---|---|---|
| Human | 7: carter, stable-hand, courier, farmhand (men); laborer, weaver, market-trader (women) | All are townsfolk in working clothes. **No adventurer-looking human** (armor, robes, a traveller's cloak), and none that reads as a caster or a priest. |
| Dwarf | 2: dwarf-miner, dwarf-smith (both men) | **No dwarf woman** (Brunna Ironvein's model is hers alone). The smith is also the smith standing in the Ironvein Smithy. |
| Elf | 1: elf-scribe (a man) | **Only one elf, and no elf woman.** The elf herbalist from BB-5 item 1 is Agna Pike's, so she doesn't count. |
| Halfling | 2: halfling-cook, innkeeper (both men) | **No halfling woman.** The innkeeper model is also Barnaby Crook at the Lucky Strike, so a hero in that body meets his double; a second generic halfling would let us drop it. |
| Reedfolk and later ancestries | none | They keep the stand-in capsule figure until a model exists. |

Wanted, in order: an elf woman and a second elf man; a dwarf woman; a halfling woman and a halfling who isn't the innkeeper; two or three humans dressed for adventure (one in armor, one in robes), men and women.

Other limits the models set:

- **Clothes tint only.** Each model is one painted texture with no hair or skin masks, so hair, skin and eye color can't be changed, and creation hides those rows for a model body. The clothes tint recolors every pixel that isn't skin-colored, so grey or white hair and beards stay, but strongly colored hair shifts with the clothes, and brown leather and red hair (close to skin's hue) keep their color. Masks from Meshy (or painted by hand) for hair and skin would allow real hair color choices.
- **Empty hands.** The companions' weapons are put in their hands when the scenes are built, from their fixed builds. The hero's weapons aren't known then, so a hero in a model body carries nothing in the hand yet. This needs a small runtime library of the weapon props (a code task, no new art).
- **Everyday clothes whatever the class.** A fighter in plate looks like a carter. Armor and robe variants per body would be new models.
- A painted portrait for a body goes in `Assets/_Project/Art/Portraits/Painted/` as `portrait.body.model.<name>.png` (for example `portrait.body.model.carter.png`) and replaces the rendered "from your appearance" portrait for every hero in that body.

## CC-1 leftovers (the switch to URP Lit)

What the converter (`CRPG > Art > Convert To URP Lit`) cannot bring up to the new look by itself. This list was
made offline from the scene files; the tool writes the exact list, per material and scene, to
`Logs/art-convert-report.txt` (section "CC-1 LEFTOVERS") each time it runs.

**Flat-coloured greybox materials (the biggest leftover).** About 75 materials in
`Assets/_Project/Scenes/Greybox/Materials/` have a colour and no texture at all; every story scene uses them
(walls, floors, ground, water, props built from boxes). They convert to URP Lit and take the light correctly,
but a flat colour under real lighting looks like plastic. They wait for textured kit pieces and ground
materials (CC-1 item 3 and Blender 2).

**The old flat-coloured kit.** `Kit Paint` (vertex colours, in all seven story scenes) and the kit's `Glow`,
`Rune` and `Ward` materials have no maps. They keep working (on `Crpg/World/Lit`, which reads the vertex
colours) and go away as Blender 2 pieces replace the kit.

**Bot-kit pieces: colour and normal, no mask.** About 50 materials under
`Assets/_Project/Art/Generated/Bot/World/.../Materials/Baked/` (Silverdell, the Burnt Mill road, the upper
mine: plants, leaves, flowers, rocks) are already URP Lit with a colour and a normal map, but the bot kits
bake no mask, so metal, smoothness and occlusion are one flat value per material. Good enough for plants and
stone; a bot-kit piece with metal on it would need a mask baked in Blender.

**Characters have a colour texture only.** Every Meshy character (and each of its tint variants) has one
colour texture: no normal map, no mask. The new figure shader guesses: skin tones get a soft sheen, cloth is
matte, and on armoured characters (name contains guard, arms, captain, knight, soldier or templar) bright
grey is treated as worn metal. A normal map and a mask from Meshy (or baked in Blender) would do this
properly, most of all for the guards and men-at-arms.

**The Polytope stand-ins.** The townsfolk still on Polytope bodies (about 32 `_Plain` materials in Silverdell,
the opening, the chapel and the road) use our copies of the pack's materials; they convert to the new figure
shader with the pack's own masks. They are low-poly and flat-shaded by design and will read as the old style
beside Meshy characters until they are replaced.

**One pack material used directly.** `Assets/Polytope Studio/Lowpoly_Characters/Sources/Modular_Armors/Materials/PT_Armors_Material.mat`
(the pack's own shader) is still referenced from Silverdell, the opening, the chapel and the road. Pack files
are not edited; whatever uses it should be pointed at one of our copies when its builder is next touched.

**Test_Movement and character creation.** Their materials (`Scenes/Test_Movement/Materials`,
`Scenes/CharacterCreation`) were already URP Lit with flat colours: nothing to convert, nothing textured.
The party's selection rings and markers come from the same folder and are meant to be flat.

**Glows that were switched off.** The art direction keeps glow for fire, lamps, spells, ward-light and the
Mark. The converter drops it from anything else (the report lists each one). Known ones: the greybox
`Daylight` material (light through a door or shaft: the lighting should do this now), the bot-kit cooking pot,
and the bot-kit Elder-stone and regalia "Painted" variants that glowed by a flat colour with no glow map.
The colour stays on the material, so a glow is one tick to bring back.

**A reference picture would help with:** how worn the metal on guards and men-at-arms should look (dull grey
iron against brighter steel), and how strong the edge light on figures should be at night
(`Assets/_Project/Art/Resources/FigureRimSettings.asset`).
