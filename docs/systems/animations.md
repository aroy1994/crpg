# Animations for life (spec, task FF-A)

**From the PM, 2026-12-17. Owner approved 20:29 ("approve all").** Runs as the **first task of Batch 13**, because the camp scenes, the tavern, the touchable world and the townsfolk's days all need it. About 1 night.

**Why:** Batch 12 found no sit, lean, work or carry animations in the project; townsfolk use stand-ins (a weapon swing for hammering).

## Where the clips come from
- **Mixamo** (free for games; Mixamo skeleton, the same as our characters).
- The PM downloads them in the laptop's built-in browser, with the owner signed in to Adobe. They're saved to `Tools\Mixamo\_incoming\` (laptop-only; FBX files are git-ignored like the other big art). Settings: FBX for Unity, **Without Skin**, 30 fps, **In Place** where offered.
- The PM writes `Tools\Mixamo\_incoming\CLIPS.md` listing each file and the row below it fills.
- **If the folder is empty when FF-A starts:** build the use-spot system with the clips we already have (kneel, pray, talk, idle), mark every missing row as a stand-in, carry on with Batch 13, and wire the real clips in FF-17 once they arrive.

## The clip list (about 80; Mixamo search words in brackets)
**Sit (chair, bench, ground, ledge)**
- sit down and stand up from a chair [sitting, stand to sit, sit to stand]
- ground versions [sitting ground, sit to stand ground]
- idles:
  - eating, drinking, talking with gestures, laughing
  - drunk or slumped, dozing
  - warming hands at a fire, writing at a desk
- legs dangling from a ledge [sitting idle, sitting talking, sitting drinking, sitting laughing, sitting disbelief, sleeping sitting, warming hands, writing]

**Sleep**
- lie down, sleeping idle, wake and stand (bed and bedroll) [lying down, sleeping, getting up]

**Lean and stand**
- lean on a wall, lean on a rail with both arms, arms crossed, hands on hips
- guard at rest [leaning, arms crossed, standing guard]

**Work**
- smith's hammer [hammering]
- pickaxe [mining]
- shovel [digging]
- sweeping
- chopping wood [chopping]
- stirring a pot [stirring]
- scrubbing on the knees [scrubbing]
- hauling a rope [pulling]
- pushing a cart [pushing]
- planting [gardening, picking up]
- fishing cast and idle [fishing]
- kneading or working at a bench [working, kneading]
- counting or writing standing [writing standing]

**Carry**
- carry a box or sack: idle and walk
- pick up from the ground, pick up from a table, put down
- carry on the shoulder [box idle, walking carrying, lifting, picking up, put down]

**Social**
- talk gestures (four variants)
- laughing, arguing or angry, waving, pointing
- clapping, cheering, raising a mug [toast]
- grieving or crying, bowing, shrugging
- nodding yes, shaking head no, whispering
- dancing for the tavern (two) [jig, folk dance]
- playing an instrument (fiddle if offered, else the nearest) [playing violin, guitar]

**Small life**
- look around, stretch, yawn, shiver from cold, cough, scratch head
- check a pouch, rub hands, tired idle, impatient tapping [looking around, stretching, yawn, cold, coughing, scratching head]

**The party**
- search a body (kneel and rummage), open a chest, pick up from the ground or a table
- open a door (push), read a book standing, light a lamp, pull a lever
- climb a ladder, drink a potion, kneel at a grave, throw dice [searching, opening chest, opening door, reading, lever, climbing ladder, drinking, kneeling, throwing]

**Children** (scaled down)
- skipping, playing tag, sitting cross-legged [skipping, children playing]

## What FF-A builds
1. **Import** every clip from `_incoming` to `Assets/_Project/Art/Animations/Life/<group>/` (FBX laptop-only, `.meta` and controllers committed). Retarget them to the Humanoid avatar and check them on a man, a woman, a dwarf and a halfling, with the foot-slide fix from Z-6.
2. **Use spots:** every bench, chair, stool, table seat, bed, bedroll, fire, anvil, rail, wall corner, well, workbench, washing stone and grave in all scenes gets "use spots" in data. Each spot has:
   - where the body stands, and which way it faces;
   - its enter, idle and exit clips;
   - who may use it (anyone, the party, a named person).
   Spots get the same scene-builder placement and tests as world objects.
3. **Townsfolk:** EE-3's daily routines use the spots. Examples:
   - eat at a table; drink at the Lucky Strike; sit on the chapel steps;
   - Durgan hammers at his anvil; Hettie scrubs at the washing stone;
   - miners lean at the shut gate; children play on the green.

   Two people never take one spot. Townsfolk walk up and sit or start working smoothly, with no snapping.
4. **The party:** right-click a bench, chair, rail or fire to sit, lean or warm up (Batch 13 FF-6). Companions join you and banter. Searching bodies and chests, picking up and opening doors play their clips (short, and skippable by moving).
5. **What Mixamo can't do** (arm-wrestling, beating linen on a stone, a proper fiddle bow if none exists): make them as keyframed poses with Unity's **Animation Rigging** package (owner approved). Keep them few and short.
6. **Performance:** clips off-screen don't play; townsfolk beyond 40 m use idle only. 60 fps on Medium at 1080p still holds.
7. **Tests:**
   - every use spot is reachable on the NavMesh, and every clip is set;
   - two people never share a spot;
   - a scripted day in Silverdell shows at least 30 people sitting, working, leaning or carrying, with screenshots in `docs/screenshots/ff-a-*.png`.

**Done when:** townsfolk and the party sit, lean, sleep, work and carry everywhere it makes sense, and no weapon-swing stand-ins are left.

## Also approved with it (owner, 20:29: Batch 12's open questions)
1. Meshy Wave 5: chicken, dog and horse first, then cat, crow and goat (PM).
2. One CC0 hen recording may be downloaded (record it in `docs/third-party-assets.md`).
3. Named homes are owned by their families: add `individual.*` owners for the Coombs home, Gerta Stone's house and Old Hamm's cottage.
4. Bounty parts: later, with a bounty board.
5. Add `flag.mark-seen`, set when someone sees the Mark; the Mark barks use it.
6. Keep the examine lines for the props that don't exist yet; the Grey Company banner, stacked spears and the cut-out Hollow Banner banner go on the Blender queue (FF-A or FF-17, whichever has time).
7. The Breach coins line is fine as a hint.
8. Holdings' eight questions in `docs/holdings-ha-summary.md`: the PM answers them before H-B starts.

**Version number:** EE already used 0.1.7, so Batch 13's build takes the **next free number** (0.1.8), and later batches move up one.
