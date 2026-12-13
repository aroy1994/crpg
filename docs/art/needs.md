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

