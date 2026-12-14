# Mixamo animation sources

Downloaded by the owner from Mixamo (free with an Adobe account) on the **X Bot** character, FBX, 30 fps.
`Animations/` holds the untouched downloads and is **not in git** (the repo is public; the licence lets us use the
clips in the game but not share the raw files). The game's copies are in `Assets/ThirdParty/Animations/Mixamo/`
(also not in git), set up as Humanoid by `Assets/_Project/Code/Editor/MixamoAnimationImporter.cs`.

| Source file (`X Bot_….fbx`) | Game copy | Length | Loops | Notes |
|---|---|---|---|---|
| Dodging | Combat_Dodge | 1.63 s | no | Returns to its start spot. |
| Dying | Death_Dying | 4.40 s | no | Ends on the ground about 0.35 m to the side. |
| Falling Back Death | Death_FallBack | 2.60 s | no | Ends on the ground about 0.95 m behind the start. |
| Great Sword Slash | Attack_GreatSwordSlash | 3.53 s | no | **Travels 3.2 m forward** and is long for one Strike. Re-download with "In Place" ticked, or trim, before use. |
| Hit Reaction | Hit_Reaction_A | 2.73 s | no | Skinned (X Bot mesh inside). Different clip from B. |
| Hit Reaction(1) | Hit_Reaction_B | 2.30 s | no | Skinned. Bigger flinch (hips move back about 0.16 m). |
| Injured Idle | Idle_Injured | 9.33 s | yes | |
| Kneeling Down | Kneel_Down | 2.77 s | no | Standing to kneeling; follow with Kneel_Idle. |
| Kneeling | Kneel_Idle | 4.67 s | yes | Held kneel. |
| Praying | Pray_Kneeling | 1.93 s | yes | Held kneeling prayer. |
| Stabbing | Attack_Stab | 2.63 s | no | |
| Standing Draw Arrow | Attack_BowDraw | 1.03 s | no | Draw only; ends drawn, no release. |
| Sword And Shield Block | Shield_Block | 0.67 s | no | Starts crouched in guard and rises. |
| Sword And Shield Slash | Attack_SwordShieldSlash | 1.67 s | no | Steps about 0.5 m forward and back. |
| Throw | Attack_Throw | 2.20 s | no | |

Still missing: plain idle, walk, run (the Kevin Iglesias pack covers these for now), a bow release, spellcasting
(one-handed, two-handed, channel), a one-handed swing without a shield.

To add a clip: put the download in `Animations/`, copy it to the Assets folder under a clean name, add it to the
`Looping` list in the importer if it should repeat, and add a row here.

The shared controller for every humanoid figure (`Art/Generated/Characters/Humanoid.controller`, built by
`Code/Editor/HumanoidControllerBuilder.cs`, menu CRPG > Art > Build Humanoid Controller) uses the slash, stab, in-place
great sword slash, bow draw, throw (also the stand-in for spellcasting), both hits, block, dodge, both deaths, kneel,
pray and Kneel_StandUp; idle, walk, run and talk are the Kevin Iglesias pack's. A clip that isn't in the project is
skipped or replaced, and the build log lists which. To give a state a better clip later, add its name at the front of
that state's list in the builder (it already looks for `Cast_Spell`).

Rook's controller (`Art/Generated/Characters/matthias-rook/matthias-rook.controller`, built by
`MeshyCharacterBuilder`) uses the hits, dodge, stab, block, both deaths, kneel and pray. How far each clip's feet slide
on a real figure, and the wrists it bends: docs/art/meshy-pipeline.md, "Clips on a real figure".

Two clips are made from these by `Code/Editor/MixamoClipVariants.cs` instead of downloaded, saved as `.anim` beside
them (also not in git): **Kneel_StandUp** (Kneel_Down backwards) and **Attack_GreatSwordSlash_InPlace** (the slash with
its forward travel removed; the feet slide on its steps, and it's still 3.5 s long).
