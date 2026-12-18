# System spec: Batch 13, "A world worth living in" (depth and immersion)

**Written by the PM, 2026-12-17. Owner approved (16:59): "go big. We need depth and lots and lots of immersion. More immersive and depth than the Owlcat games."** Runs after Batch 12 (DD-0 to DD-13) and EE-1 (free travel between visited areas). Builds on Batch 12's looting, containers, stealing, Alt key, set dressing, ground cover, weather, NPC schedules and sounds; extend those systems rather than starting new ones.

**The bar:** Owlcat's games have great depth in choices and companions, but their towns are mostly static backdrops. Ours should beat them on **place**: a town where every person has a life, every corner has a story, the world remembers what you did, and there is always something worth stopping for. Depth over breadth: a smaller world that feels completely alive beats a big empty one.

**Run:** tasks FF-0 to FF-18 in order, no OK needed between them (pre-approved). Commit and push after each task. **Estimate: 8–10 overnight runs.** If a run is cut off, pull, check `git status` and TASKS.md, redo the cut-off task and carry on.

## Standing rules (same as Batch 12)
1. Read `docs/art/art-direction.md` before art or dressing work, and the `docs/world/` docs a task names before writing any text. **Setting facts:** the story starts on **3 Leaffall 812 AC: autumn** (turning leaves, harvest in, cold mornings, early dark). Silverdell = Old Dell (the old farming village) + the Diggings (the boomtown). Lady Thorne owns the mine; the Compact works it.
2. Never touch `C:\Users\antho\CRPG-Playtest\` (except adding the new build folder in FF-18) or the owner's saves, options or logs.
3. Content is data with permanent IDs; every number in settings; saves versioned, old fixtures keep loading, and **0.1.6 saves must load into 0.1.7**.
4. **Text:** all new player-facing words are drafts in the setting's voice, from `docs/world/`; never the Prisoner's name; townsfolk never say "Vigil" or "ward stone"; "the Unwritten King" only from scholars and clergy; Teen rating, no gore; no romance. Names for new townsfolk come from the names already in `docs/world/silverdell-life.md` and the glossary first; invent only where needed, check against the glossary for look-alikes, and list every new name. **List every new text and name ID in the summary** for the world-building chat's review.
5. **Art:** Blender from scripts with the render-and-check rule; the Blender 2 material library; big files laptop-only. Meshy models only if already in `Tools\Meshy\_incoming\`; otherwise build the system with placeholders behind the developer switch and list what's missing.
6. Debug tools behind the one developer switch.
7. **Performance budget:** 60 fps on Medium at 1080p on the laptop (RTX 4050) in every scene, D3D11; streaming hitches under 50 ms. Measure after every task that adds content and fix before moving on.
8. Screenshots per task to `docs/screenshots/FF-<n>-<k>.jpg`.

---

## FF-0 A bigger Silverdell: the Dell valley
Turn Silverdell and its surroundings into **one connected, walkable valley about three times the current outdoor area**, streamed in sections (additive scenes or terrain tiles loaded by distance, with no loading screen inside the valley).
1. **What's in the valley** (positions from `docs/world/the-thornvale.md`; the mine stays its own levels):
   - **Old Dell and the Diggings** as now, edges opened out.
   - **The fields and orchards** of Old Dell: harvested strips, stubble, haystacks, an orchard with windfalls, the tithe barn and mill (S6).
   - **The Silverrun** below the mine, running grey with tailings, with a footbridge, a washing place and the tailings ponds.
   - **The mine hillside:** the pithead, spoil heaps, the lamp room, old abandoned adits (sealed or shallow), the miners' path.
   - **The Wealdheart's arm:** woodland on the western side of town curling south-west, with **Reed's Hollow** at its edge 1½ mi south-west (scaled down for play: the real miles are on the travel map).
   - **The Ravensmoor road south** to the Grey Company camp, with the milestone (Ashcombe's hacked stag), a wayside shrine and a few farmsteads; it connects to the existing camp area.
   - **The Dell's graveyard** behind the chapel, with the fresh graves of the blast's dead.
2. Use the gazetteer's directions; scale the distances down so walking from end to end takes about 4–6 real minutes. The travel map (EE-1) still handles the wider Thornvale.
3. Terrain: real height (the valley floor, the foothills, the mine hill), blended ground materials, rivers with banks. Ground cover and dressing to Batch 12's standard throughout (vignettes, wear, variety, grounding, motivated light).
4. Saves, bodies, containers, pickups and NPC schedules work across the whole valley; the town map (BB-6) and the World atlas cover it.
**Done when:** the valley is walkable end to end without a loading screen; the performance budget holds; a top-down overview screenshot plus 12 views.

## FF-1 Nature that lives
1. **Autumn:** the valley is in Leaffall. Turning leaves (greens, golds, rusts), falling leaves in the wind, leaf litter under trees, morning mist in the low ground, frost on cold dawns later in the story.
2. **Wildlife** (ambient, not fought unless provoked): birds (crows on the fields, sparrows in town, a heron on the Silverrun, birdsong by day, an owl at night), squirrels, a fox at dusk, deer at the woods' edge that flee the party, frogs and moths by water at night, fish rising in the river. **Meshy models only where already delivered;** otherwise simple Blender-built small creatures (birds, squirrels, fish, frogs are fine in Blender) moved by code; list the rest.
3. **Sky and light:** a proper day-night cycle with sunrise and sunset colour, moving cloud shadows, stars and the one moon at night (phase follows the calendar), lit windows that switch on as people get home.
4. **Wind** moves grass, trees, cloth, banners, smoke and laundry together.
**Done when:** a dawn-to-night time-lapse of the valley in screenshots (six times of day); wildlife present and reacting.

## FF-2 People with lives (deep NPC simulation)
Batch 12 gave named NPCs daily schedules. Go deeper:
1. **Every townsperson is a person.** About **60 townsfolk** across the valley (named NPCs plus named "minor" townsfolk; no nameless clones in Silverdell), each with: a **home**, a **workplace**, a **family or household**, **two or three relationships** (friend, rival, spouse, sibling, debt, grudge; never courtship or romance), a **trait** or two (devout, gossip, drinker, honest, greedy) and a **schedule** that changes by weekday (calendar canon: **Hildesday** is the day of rest and church; **Wendelsday** is market day and the miners' day off; Corvinsday the graves are tended; Marasday healers keep open doors; Isoldesday Lady Thorne hears complaints), weather and story state. **Use the schedules in `docs/world/dell-valley.md` (section 2) where they exist.**
2. **Needs drive them:** eat at home or the tavern, sleep, work, worship, socialise; a miner who lost his shift drinks more; a widow visits the graveyard.
3. **They interact with each other:** greetings by relationship, haggling at stalls, arguments between rivals, children playing games and running errands, the watch patrolling and moving drunks along, a funeral procession on the right day.
4. **They react to the world:** rain, night, a fight nearby (flee, shut doors, the watch comes), a body in the street, a crime they saw (DD-5), the party's reputation (warm greetings, cold shoulders, a spat at your feet if you sold out to Blackwood), the player's visible mark at Spreading or worse (people cross themselves and step away).
5. **They remember:** each named townsperson keeps a few memory flags about the player (helped them, stole from them, saved their kin in the mine, was rude) that change their greeting and prices.
6. **Journal:** a "People" tab listing everyone met, where they usually are by hour, their household and what you know about them (filled in as you learn it).
**Done when:** simulation tests (schedules, needs, reactions, memory) pass; a 24-hour game-day time-lapse shows the town living; the People tab works.

## FF-3 Conversations with depth
1. **Ask about:** every named townsperson has an "Ask about" menu with topics that unlock as you learn things: the blast, the dead, Lady Thorne, the Compact, Rook, the Grey Company, the price of bread, the silver, each other, local places, and rumours from `docs/world/` (none answering the deliberate mysteries). Their answers differ by who they are and what they've seen. About **30 named people × 4–8 topics** in all.
2. **Opinions:** people say what they think of the party based on reputation, memory flags and companions present; companions interject now and then.
3. **Small favours:** about 20 townsfolk have one small personal request (a letter delivered, a tool found, a word put in), each a few minutes long, rewarding a little coin, a memory flag and standing. These run through the existing quest system as "Errands" (a separate journal list from quests).
4. Text drafts per rule 4, as `topic.*`, `favour.*` and `bark.*` IDs.
**Done when:** every named townsperson has topics; 20 favours playable; tests for unlocks and memory.

## FF-4 Things to do (activities with depth)
Each is a small system with its own data; none are grinds; all use PF2e checks where a check fits (fact-check DCs against the Archives of Nethys, Remaster).
1. **Gathering:** herbs and mushrooms in the woods and fields (Nature or Survival to find, Medicine to know what's useful); Goodwife Pike buys them and teaches what they're for.
2. **Hunting and fishing:** hunt small game in the woods (Survival to track, a Strike to take), fish the Avel and the Silverrun's clean stretches (a simple, calm fishing interaction with a few catches and a rare one). Sell to the tavern or eat them (FF-5).
3. **The tavern:** dice (a simple, fair dice game for coins, Deception to cheat with consequences if caught), arm-wrestling (Athletics), songs from a musician by night, rented beds.
4. **The job board** outside the Compact hall: short paid jobs (clear rats from a cellar, guard a cart to the camp, carry ore samples, mend a fence with Crafting) that refresh every few days.
5. **Shrines and the chapel:** pray at a saint's shrine for a small blessing that matches the saint (once a day), light candles for the dead, ring the chapel bell at the right hour (the town reacts).
6. **The memorial:** contribute to the blast memorial (coin or a stone carried from the mine); it grows visibly as the story goes on.
**Done when:** every activity playable in the valley; tests for each system; balanced so none is a better income than the story.

## FF-5 Living in the world (comfort, not survival)
No hunger or thirst meters (owner, 2026-12-06: no rations). Instead, comfort gives small rewards:
1. **Meals:** eat at the tavern, a stall or a camp fire (with food you bought, gathered, hunted or caught) for a small "well fed" bonus until next rest (a +1 status bonus to one save type, or temporary HP by level; check numbers against PF2e norms and keep them modest).
2. **Beds:** a rented bed at the Lucky Strike or a bunk at the Grey Company camp gives a "well rested" bonus; sleeping rough in the open costs nothing but gives none.
3. **Clothes and weather:** a cloak or hood keeps the party dry in rain (no penalty without it, just a "soaked" look and a companion grumble).
4. **Time matters:** shops keep hours, the chapel locks at night, the tavern fills in the evening, the mine works in shifts.
**Done when:** each comfort works and is tested; nothing is required to play.

## FF-6 A world you can touch
1. **Sit, lean and warm up:** the party can sit on benches and at tables, lean on rails, warm up at fires (companions banter there).
2. **Doors, shutters and lights:** doors open and close (and lock at night for homes), shutters close in rain, lamps can be lit and put out (the town reacts to a dark street).
3. **Readable world:** the notice board changes with the story and the party's deeds (a reward notice, a funeral notice, a Blackwood proclamation, a warning about a thief if you were seen); books on shelves are readable where it makes sense (existing readables and Library rules).
4. **Physical bits:** push open gates, knock on doors (someone answers by schedule), ring the shop bell, drink from the well, feed the stray dog (it follows you for a while).
**Done when:** each interaction works and is tested; the Alt key (DD-6) shows them.

## FF-7 The world remembers (reactivity)
1. **Story-state dressing:** the town changes visibly with the main story: mourning ribbons and the funeral after the blast, the graves filled and later flowered, Rook's posters, Blackwood's men in the Diggings after certain flags, the Grey Company in the square on the Night Before, celebrations or a sullen quiet after the council depending on the outcome. Each a data-driven "state" per area keyed to flags.
2. **Deeds:** the saved miners and their families thank you in the street; a thief's reputation follows you; helping or harming someone changes their household's behaviour.
3. **Companions in places:** about **40 location barks** (Wren at the graveyard and the Lowmere marker rubbing; Tobs in the Diggings and near the Hollow Banner haunts; Vance at the mine hillside and the chapel), plus companion reactions to activities (Wren hates the dice game, Tobs loves it).
4. **Time:** a few things change with days passing (the memorial grows, the harvest festival on Wendel's Day if it falls in play, frost later in Leaffall).
**Done when:** a "reactivity map" in the summary lists every state and what triggers it; tests for each.

## FF-8 Presentation: closer to the people
1. **Conversation framing:** in dialogue, the camera eases in a little and frames the speaker (keep the isometric angle, no rotation; zoom and slight pan only), with the portrait panel as now.
2. **Overhead bubbles** for barks and ambient lines (short, fading, never overlapping, readable over any background), with the existing hover names.
3. **Small idle life:** NPCs and party members shift weight, look at things nearby, react to rain (hunch), warm hands at fires, using the Mixamo clips already in the project.
4. **Footprints and trails:** faint footprints in mud and snowless frost that fade.
**Done when:** screenshots of three conversations, bubbles in a crowd, idles.

## FF-9 Sound and music with depth
1. **Layered ambience** by area, time and weather: town by day (crowd, hammering, carts, livestock), town by night (dogs, the tavern, wind), fields (birds, wind in stubble), woods (leaves, creaks, distant water), riverside, the mine hillside (winding gear, picks echoing).
2. **Music by place and time:** day and night themes per district from the free packs, quieter at night, silent in some places on purpose (the graveyard).
3. **Crowd sound** that follows how many people are nearby; voices murmur (no words) for the Kokoro test's off state.
4. Free sources only; licences recorded.
**Done when:** every area and time has its own soundscape; mixer levels sit under dialogue.

## FF-10 Fill the new spaces with stories
The bigger valley must not be empty. Place **8–12 small found stories** (no quest marker; discovered by looking): an overturned cart with a letter, a poacher's snare line leading to a hidden camp, a child's den in the woods, an old Unrecorded-Age standing stone (human-made, nothing Elder) with offerings, a collapsed adit with a miner's last note (pre-blast, an accident years ago), a Hollow Banner lookout's abandoned post, a fox's den, two old friends' initials carved in a tree (no romance), a lost dog's owner searching by the river. Each ties into existing lore, a favour, a reputation or a readable. Text per rule 4.
**Done when:** each found story placed and listed in `docs/world-objects.md` with what triggers what.

## FF-11 Companions with their own lives (added 17:07)
When a companion isn't in the active party, they keep a **schedule in the valley** like the townsfolk (FF-2): Wren at the Grey Company camp, the graveyard or drilling at the yard; Tobs at the Lucky Strike's dice table, the Diggings or somewhere he shouldn't be; Vance at the chapel's records, the mine hillside or the Collegium's room at the inn. Find them, talk to them (the existing Talk action and banter), swap them in on the spot (not only at camp points). Their schedule changes with approval and story (an Uneasy Wren keeps away from you; Tobs hides when Rook is in town). Reactions to what they see you do in town use the existing approval system.
**Done when:** each companion's schedule works across the valley and day, with tests; swap-in from the world works.

## FF-12 Camp and rest scenes (added 17:07)
Resting outdoors, at the Grey Company camp or in a rented room becomes a **short scene** instead of a fade:
1. A fire (or the inn's hearth); the party sits; cook a meal from what you hunted, gathered, caught or bought (feeds FF-5's "well fed"); simple choices (who keeps watch, what to cook, whether to tend wounds first).
2. **Camp conversations:** companions talk to you and to each other; about **24 camp conversations** that unlock by story step, approval and what happened that day (the first night after the blast; after the Deep Works; before the council; Wren and Tobs testing each other; Vance's questions about the mark). Each a short Yarn scene with choices that move approval. Never romance.
3. Dreams (the existing [The Mark] dreams) start from this scene when due; the interruption chances in dungeons stay as they are.
4. A "skip scene" option for players who just want to rest.
**Done when:** camp scene playable at three kinds of rest spot; 24 conversations in data (drafts per rule 4 unless the world-building chat has delivered them); tests for unlock rules.

## FF-13 Who you are matters (added 17:07)
Dialogue options that depend on the player character: **ancestry** (dwarf, elf, halfling, human; also the heritage where it fits), **background** (all ten), **class** (fighter, rogue, cleric, sorcerer) and, for clerics, **saint**; plus the visible mark's stage. Examples: a dwarf talks Compact business with Brunna; a former miner knows the pit's ways with Coombs's widow; a Succession War veteran shares old campaigns with Hale; a cleric of St. Wendel blesses the dead at the graveyard; a sorcerer gets the licence question from Vance and Rook.
1. A data-driven condition on dialogue options (`requires: ancestry/background/class/saint/heritage`) shown with a small tag like "[Dwarf]" or "[Miner]".
2. Aim for **at least 3 tagged options per background and per ancestry, and 3 per class**, spread across the main quest, the townsfolk topics (FF-3) and the favours (FF-3), each with a real effect (a check skipped, information, standing, a price, a unique line).
3. The world-building chat is writing these; use its doc if it's delivered, otherwise draft per rule 4.
**Done when:** the tag system works; every background, ancestry and class has its options; a test walks one character of each through a sample.

## FF-14 Every shop and key building enterable (added 17:07)
Beyond Batch 12's 3–4 homes: **every shop** (the smithy, Hesketh's Wares, Pratt's Supply, the assayer, the herbalist, the bakery, the stalls' back rooms), **the Compact hall**, **the guardhouse**, **the chapel's vestry and stores**, **Lady Thorne's manor** (hall, study, kitchen; private rooms locked), the **Lucky Strike's** rooms upstairs, and a few more homes. Dressed with intent (DD-7 rules), with owned items (DD-5), schedules (FF-2) and opening hours (FF-5). Interiors load fast (additive, under a second) and hold the performance budget.
**Done when:** every listed building is enterable and dressed; screenshots of each.

## FF-15 Market day and town events (added 17:07)
1. **Market day** once a week (**Wendelsday**, calendar canon): extra stalls from farms and the Diggings fill the square, farmers' carts on the road, more people, more barks, better buys on food, a pickpocket (who can rob the party if Perception fails, or be caught).
2. **Events on the calendar** (data, keyed to date and story): the funeral of the blast's dead, a dice night at the tavern, Wendel's Day (the miners' feast, if it falls in play), a Grey Company drill, a Compact moot, a wedding feast **seen only as a village celebration** (no romance content).
3. Each event changes schedules, dressing, music and barks for its day.
**Done when:** market day and each event run on schedule in a time-lapse test.

## FF-16 Weather, light and the world in combat (added 17:07)
1. **Weather and light use the real PF2e rules** (fact-check on the Archives of Nethys, Remaster): fog and dim light give **concealment**, darkness as now, heavy rain can put out torches and unprotected flames, strong wind affects ranged attacks only if the rules support it.
2. **Interactive objects in combat:** shove a barrel or cart into enemies (Athletics, a Shove-like check), cut a hanging lamp's rope to drop fire (difficult terrain and fire damage by the rules), topple a stall for cover, open sluices or kick braziers. Each object is data (what action, what check, what effect), placed where it makes sense, and the AI can use some of them too.
3. The combat preview shows these effects before you commit.
**Done when:** each effect is tested and shown in a fight in the valley, the mine and the Burnt Mill.

## FF-17 Performance and polish pass
1. Profile every area at three times of day and in rain on Low, Medium and High; fix to the budget (LODs, impostors for distant trees, culling, light counts, crowd update rates by distance, streaming sizes).
2. Fix every floating or buried object the Batch 12 check finds in the new areas.
3. A 2-hour scripted soak test of the valley (time passing, schedules, weather changes, saves every 15 minutes) with no errors and no memory growth over 10%.
**Done when:** the fps table and soak results are in the summary.

## FF-18 Build 0.1.7, checks and summary
1. All tests pass; a scripted playthrough from a new game to the end screen passes; 0.1.6 saves load.
2. Build **0.1.7**; copy it to `C:\Users\antho\CRPG-Playtest\0.1.7\` with a desktop shortcut "CRPG 0.1.7 playtest" (D3D11 default, no flags needed) and a `PLAYTEST.txt` (what's new; what to look at: does the valley feel alive? do people feel like people? is there always something to stop for?).
3. `docs/batch-13-summary.md`: what was built per task; the valley map; the people list (name, home, work, household, relationships); fps and soak results; every new text and name ID for the world-building review; skipped items and why; numbered questions for the owner with a recommendation each. Push.
