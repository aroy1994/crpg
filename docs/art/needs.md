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

Listed by U-5, below.
