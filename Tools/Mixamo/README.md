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

## Life clips (FF-A, wired 2026-12-18)

The PM's second download (sit, sleep, lean, work, carry, social, small life, the party's touches; list in
`_incoming/CLIPS.md`) stays in `Tools/Mixamo/_incoming/` (laptop-only; never move or rename those files).
`Code/Editor/LifeClipLibrary.cs` lists every clip once: its file there, its game name and whether it loops (the
importer's `Looping` list takes the loops from it). **CRPG > Art > Import Life Clips (FF-A)**, or
`-executeMethod Crpg.Editor.LifeClipLibrary.ImportFromCommandLine`, copies them to
`Assets/ThirdParty/Animations/Mixamo/Life/` (git-ignored), imports them as Humanoid in place, makes the clips below,
and rebuilds the shared controller with one state per `Life_…` clip plus `Sneak_Walk`.

Made from them (saved as `.anim` beside them, also not in git):
- **Seated clips** (`Src_Sit_*` to `Life_Sit_*`): Mixamo sits them at the clip's origin, but a use spot is where the body
  stands before sitting, so each is moved back to where Stand To Sit ends (about 0.47 m). `Life_Sit_Drink` also drops
  the 4.7 s walk to the chair and is turned to face forward. Sleeping Idle is moved the same way (`Life_Sleep_Ground`,
  for bedrolls).
- **`Life_Sleep_Bed`**: the last frame of Lying Down, held (beds).
- **`Life_Kneel_Idle`**: Kneel_Idle, free of the Kneel switch.
- **Keyframed** (Mixamo has none; first passes, to check on a figure): `Life_Work_Hammer`, `_Chop`, `_Sweep`, `_Stir`,
  `_Knead` (from Idle), `Life_Kneel_WarmHands`, `Life_Work_Scrub` (from Kneel_Idle), `Life_Party_Read` (from Holding
  Idle). Each is its base clip with a few arm and back muscles swung by sine curves; the numbers are in the `Overlays` table.

Data picks the clips: `settings.world-life.json`, `animation.clips[].state` (a clip with no state keeps its stand-in),
and each use-spot kind's enter, idle (or one of its `variants`) and exit. Not made yet: arm-wrestling, folk dance and a
jig, the children's skipping and play, a toast, whispering, shivering, coughing, scratching the head, rubbing hands,
lighting a lamp, putting down, carrying on the shoulder, arms crossed, hands on hips, a guard at rest. The door clips
travel 1.6–2.1 m, so opening a door keeps its stand-in.

Lengths are frames / 30 (measured in Blender).

| Source file (under `_incoming/`) | Game copy | Length | Loops | Notes |
|---|---|---|---|---|
| Sit/Stand To Sit.fbx | Life_Sit_Down | 2.23 s | no |  |
| Sit/Sit To Stand.fbx | Src_Sit_Up (made into Life_Sit_Up) | 2.27 s | no |  |
| Sit/Seated Idle.fbx | Src_Sit_Idle (made into Life_Sit_Idle) | 4.17 s | yes |  |
| existing/X Bot@Sitting Talking.fbx | Src_Sit_Talk (made into Life_Sit_Talk) | 44.97 s | yes |  |
| Sit/Sitting Laughing.fbx | Src_Sit_Laugh (made into Life_Sit_Laugh) | 8.33 s | yes |  |
| Sit/Sitting Drinking.fbx | Src_Sit_Drink (made into Life_Sit_Drink) | 15.20 s | no | Walks 2.9 m and turns before sitting: Life_Sit_Drink keeps 4.7 s on. |
| Sit/Sitting Clap.fbx | Src_Sit_Clap (made into Life_Sit_Clap) | 6.50 s | yes |  |
| Sit/Sitting Disapproval.fbx | Src_Sit_Disapproval (made into Life_Sit_Disapproval) | 3.93 s | yes |  |
| Sit/Sitting Angry.fbx | Src_Sit_Angry (made into Life_Sit_Angry) | 3.47 s | yes |  |
| Sit/Sitting Rubbing Arm.fbx | Src_Sit_RubArm (made into Life_Sit_RubArm) | 7.97 s | yes |  |
| Sit/Sitting Yell.fbx | Src_Sit_Yell (made into Life_Sit_Yell) | 3.77 s | yes |  |
| Social/Standing Clap.fbx | Src_Sit_StandClap (made into Life_Sit_StandClap) | 4.43 s | no | Rises from a seat, claps, sits again. |
| Work/Writing.fbx | Src_Sit_Write (made into Life_Sit_Write) | 5.00 s | yes |  |
| Work/Typing.fbx | Src_Sit_Ledger (made into Life_Sit_Ledger) | 16.47 s | yes |  |
| Sleep/Lying Down.fbx | Life_Sleep_LieDown | 5.73 s | no | Lies down onto a bed-height surface (hips end 0.8 m up, 0.45 m back). |
| Sleep/Sleeping Idle.fbx | Src_Sleep_Ground (made into Life_Sleep_Ground) | 17.60 s | yes | On the ground, lying sideways. |
| Sleep/Laying Sleeping.fbx | Life_Sleep_Laying | 1.70 s | yes |  |
| Sleep/Standing Up.fbx | Life_Sleep_GetUp | 11.40 s | no |  |
| existing/X Bot@Getting Up.fbx | Life_Sleep_GetUpBack | 8.33 s | no |  |
| Lean/Leaning On A Wall.fbx | Life_Lean_Rail | 1.93 s | yes |  |
| existing/X Bot@Leaning.fbx | Life_Lean_Wall | 3.33 s | yes |  |
| Work/Dig And Plant Seeds.fbx | Life_Work_PlantSeeds | 5.50 s | yes |  |
| Work/Plant A Plant.fbx | Life_Work_Plant | 7.57 s | yes |  |
| Work/Pull Plant.fbx | Life_Work_PullPlant | 4.73 s | yes |  |
| Work/Pulling A Rope.fbx | Life_Work_HaulRope | 14.73 s | yes |  |
| Work/Pull Heavy Object.fbx | Life_Work_PullHeavy | 1.10 s | yes |  |
| Work/Fishing Cast.fbx | Life_Work_FishCast | 8.77 s | no |  |
| Work/Fishing Idle.fbx | Life_Work_FishIdle | 3.53 s | yes |  |
| Work/Wheelbarrow Walk.fbx | Life_Work_BarrowWalk | 0.97 s | yes |  |
| Work/Wheelbarrow Idle.fbx | Life_Work_BarrowIdle | 1.50 s | yes |  |
| Work/Wheelbarrow Dump.fbx | Life_Work_BarrowDump | 6.23 s | no |  |
| existing/X Bot@Digging.fbx | Life_Work_Dig | 4.83 s | yes |  |
| existing/X Bot@Pushing.fbx | Life_Work_Push | 3.97 s | no | Starts crouched, ends standing. |
| existing/X Bot@Idle.fbx | Src_Stand_Idle (made into Life_Stand_Idle) | 1.97 s | yes |  |
| Carry/Carrying.fbx | Life_Carry_Walk | 10.00 s | yes |  |
| Carry/Carrying Turn.fbx | Life_Carry_Turn | 3.87 s | no |  |
| Carry/Box Idle.fbx | Life_Carry_Idle | 6.30 s | yes |  |
| Carry/Box Turn.fbx | Life_Carry_BoxTurn | 1.17 s | no |  |
| Carry/Lifting.fbx | Life_Carry_Lift | 7.20 s | no |  |
| Carry/Lifting Object.fbx | Life_Carry_LiftObject | 11.50 s | no |  |
| Carry/Picking Up Object.fbx | Life_Carry_PickUp | 3.43 s | no |  |
| Carry/Holding Idle.fbx | Life_Carry_HoldIdle | 6.00 s | yes |  |
| Carry/Holding Walk.fbx | Life_Carry_HoldWalk | 1.37 s | yes |  |
| existing/X Bot@Picking Up.fbx | Life_Carry_PickUpGround | 9.57 s | no |  |
| existing/X Bot@Talking.fbx | Life_Social_Talk | 10.27 s | yes |  |
| existing/X Bot@Standing Arguing.fbx | Life_Social_Argue | 20.80 s | yes |  |
| existing/X Bot@Pointing Gesture.fbx | Life_Social_Point | 1.83 s | no |  |
| existing/X Bot@Cheering.fbx | Life_Social_Cheer | 2.90 s | no |  |
| Social/Agreeing.fbx | Life_Social_Agree | 4.70 s | no |  |
| Social/Angry Gesture.fbx | Life_Social_AngryGesture | 2.20 s | no |  |
| Social/Angry Point.fbx | Life_Social_AngryPoint | 2.43 s | no |  |
| Social/Beckoning.fbx | Life_Social_Beckon | 2.60 s | no |  |
| Social/Clapping.fbx | Life_Social_Clap | 1.17 s | yes |  |
| Social/Crying.fbx | Life_Social_Cry | 6.27 s | yes |  |
| Social/Guitar Playing.fbx | Life_Social_Guitar | 6.23 s | yes |  |
| Social/Laughing.fbx | Life_Social_Laugh | 9.77 s | yes |  |
| Social/Playing The Violin.fbx | Life_Social_Fiddle | 40.50 s | yes |  |
| Social/Quick Formal Bow.fbx | Life_Social_BowFormal | 2.73 s | no |  |
| Social/Quick Informal Bow.fbx | Life_Social_BowInformal | 2.73 s | no |  |
| Social/Shaking Hands 2.fbx | Life_Social_Handshake | 4.37 s | no |  |
| Social/Shaking Head No.fbx | Life_Social_ShakeHead | 1.80 s | no |  |
| Social/Shrugging.fbx | Life_Social_Shrug | 2.00 s | no |  |
| Social/Standing Greeting.fbx | Life_Social_Greet | 5.10 s | no |  |
| Social/Thoughtful Head Shake.fbx | Life_Social_Thoughtful | 3.07 s | no |  |
| Social/Waving.fbx | Life_Social_Wave | 0.53 s | no |  |
| Life/Neck Stretching.fbx | Life_Small_NeckStretch | 3.20 s | no |  |
| Life/Arm Stretching.fbx | Life_Small_Stretch | 8.87 s | no |  |
| Life/Yawn.fbx | Life_Small_Yawn | 8.33 s | no |  |
| Life/Drunk Idle Variation.fbx | Life_Small_DrunkIdle | 3.97 s | yes |  |
| Life/Drunk Walk.fbx | Life_Small_DrunkWalk | 3.00 s | yes |  |
| Life/Praying.fbx | Life_Small_PrayStanding | 1.17 s | yes | Standing, head bowed. |
| existing/X Bot@Looking Around.fbx | Life_Small_LookAround | 6.33 s | yes |  |
| existing/X Bot@Bored.fbx | Life_Small_Bored | 10.67 s | yes |  |
| existing/X Bot@Searching Pockets.fbx | Life_Small_CheckPouch | 5.00 s | no |  |
| Party/Kneeling Down.fbx | Life_Kneel_Down | 2.77 s | no |  |
| Party/Kneel.fbx | Life_Party_KneelBrief | 10.80 s | no | Kneels, stays, stands again. |
| Party/Kneeling Pointing.fbx | Life_Party_SearchBody | 3.90 s | yes |  |
| Party/Open Door Outwards.fbx | Life_Party_DoorOut | 4.10 s | no | Travels 2.1 m: not used yet. |
| Party/Opening Door Inwards.fbx | Life_Party_DoorIn | 6.37 s | no | Travels 1.6 m: not used yet. |
| Party/Opening.fbx | Life_Party_OpenChest | 4.80 s | no |  |
| Party/Climbing Ladder.fbx | Life_Party_Climb | 0.77 s | yes |  |
| Party/Start Climbing Ladder.fbx | Life_Party_ClimbStart | 2.03 s | no | Steps 1.1 m onto the ladder. |
| Party/Climbing To Top.fbx | Life_Party_ClimbTop | 4.00 s | no | Climbs 1.6 m up and 1.4 m on. |
| Party/Throwing.fbx | Life_Party_Dice | 5.57 s | no | Steps 0.8 m. |
| Work/Pulling Lever.fbx | Life_Party_Lever | 6.27 s | no |  |
| existing/X Bot@Drinking.fbx | Life_Party_Drink | 8.87 s | no |  |
| existing/X Bot@Opening A Lid.fbx | Life_Party_OpenLid | 8.93 s | no |  |
| existing/X Bot@Sneak Walk.fbx | Sneak_Walk | 0.90 s | yes |  |
