# Review of the whole game, December 2026 (Opus 5.6)

Reviewed: `main` at 87b90ca0, in a release build made for this review (`Builds/review-opus56`). Review only: nothing in the game was changed.

## Verdict

**The game underneath is good, and it isn't ready to ship as 0.1.11.** The opening is fair, the writing is often strong, the rules numbers are accurate, and the main story can be finished. But pressing Continue can end a playthrough for good, fights often pay no XP at all, and "Paused" doesn't pause a fight. None of these is caught by the tests. Most of the fixes are small.

**Is it fun? In parts, and the parts are the right ones.** The companions, the Mark and a fair four-hero fight are worth playing for. The middle hours aren't yet: fights in the dark, a party of two, long corridors and dead time. [Is it fun?](#is-it-fun) has the detail. That part is opinion.

**Against the bar you set (the best commercial isometric RPGs):** rules accuracy and quest structure are close. Interface and story are a clear step below. The look is the furthest away: my fresh scores average **2.3 out of 5 for the main slice and 2.0 for the other areas**, where 4 means a shipped commercial scene. The project's own scores were 3.1 and 2.6, so they are too generous.

### What matters most

1. **Three ways to break a playthrough** (AS-1, CR-1, CB-3). The worst: the game autosaves while the ward stone choice is on screen. Load that save and the choice never comes back. I reproduced it in the build.
2. **Fights don't pay their XP** (CB-1). At best the hero alone is paid. If anyone opened a bundle of arrows or used a potion or scroll, nobody is, while the screen says "Each party member earns 80 XP". By the Deep Works I had a level 2 hero, three level 1 companions, and the game itself warning "This area is dangerous for your level."
3. **"Paused" doesn't pause a fight** (CB-12). My hero went from 12 HP to 3 behind the pause menu.
4. **The first dungeon is unfair in ways the player can't see** (P57, P66). Most lamps don't count as light, half of all attacks miss without the hit chance saying so, and two heroes can meet fights sized for four. The same fight went from a 12-round defeat to a 3-round win once I found a checkbox at the bottom of the character sheet.
5. **The first ten minutes have two faults every new player can hit**: a black screen that looks like a hang (CH-1), and a rat disease that keeps running through the three-day sleep (CH-2).
6. **The level-up window hides its own Confirm button** (P99), at the moment players use it most.
7. **Creation promises things that do nothing** (CR-3, CR-6, CR-7): 14 of 17 dwarf, elf and halfling heritages, about half the spells, and every level 2 class feat for 13 of the 24 classes.
8. **The scenes look unfinished because of placement more than because of models** (LS-1 to LS-5, LA-1): bridges lying along the river, blank slabs in story spots, mine "walls" that are separate standing stones.

### Your four complaints

| Complaint | Now | Evidence |
|---|---|---|
| Tough early rats | **Fixed in the opening, not yet in the mine** | I lost 4 HP over the two opening fights as a sorcerer. In simulation every class tested wins both in a row 97 to 100% of the time. But the vermin nest in the Upper Workings wiped out my party of two, mainly because of the dark (P57). In light it's fair |
| "How did my hero get here?" | **Fixed in the opening** | The chapel scene explains the rescue and the three days |
| Jarring scene drops | **Half fixed** | Doors, ladders and roads are staged now. The finale still jumps from noon on the green to a candlelit chapel in one line (SW-1), people still pop in and out in talks, and Sir Garrick is introduced while he isn't there (SW-9) |
| Finding the way around | **Half fixed** | Exits, the map list and the journal directions are good. The arrow disappears at the first open choice (UA-2), points across town when you're indoors (P36), a main lead can be hidden behind a door's click area (P45), and at night the marker sends you to someone who is asleep elsewhere (P87) |

### Counts

| | Blocker | Major | Minor | Polish | Total |
|---|---|---|---|---|---|
| Before 0.1.11 | 4 | 44 | 83 | 10 | 141 |
| Batch 17 or later | 0 | 3 | 57 | 26 | 86 |
| **All** | 4 | 47 | 140 | 36 | **227** |

## Is it fun?

**Short answer, and an opinion: yes in the writing, the companions and a fair four-person fight; not yet in the hours between them.** I wanted to know what the Mark, Tobs and Vance would say next. I did not want to walk the same mine corridor a fourth time, or be told I had won 80 XP and find none.

### What was actually played

| | |
|---|---|
| Build | The release build made for this review (`Builds/review-opus56`), with a test save folder, by mouse and keyboard in a window |
| Hero | One human sorcerer (angelic). No other class was played by hand |
| How far | New game, the whole opening, the chapel, Silverdell, both leads needed for the mine, all of the Upper Workings, Garrick and Vance back in town, the first level-up, and the first fight in the Deep Works |
| How long | Two sittings of about an hour each, some of it spent on deliberate bug tests. I moved fast and knew the files |
| Fights | Seven: two rat fights, a deliberate pause test, the vermin nest (lost once, then won), the saboteurs, the flooded gallery |
| Also tried by hand | Stealing and being noticed, sneaking, a shop, resting twice, arm-wrestling, refusing Vance and then reloading to accept |
| Not played | Rook's lead, the laundry, side quests, the banner hideout, the Night Before, the council and the ending. I visited the Breach through a prepared save. These were read or simulated only |

I know this kind of game well and I had the code to hand. A new player will be slower and more easily lost than I was.

### How it felt, stretch by stretch

**The first ten minutes: good.** The blast lands, the Mark is a real mystery, and the rats are fair. It loses the player twice: the grey capsule figure in creation, and the black screen after the ladder (CH-1). That black screen is the first place I think somebody would quit.

**The first hour: good people, long walks.** Lady Thorne, Hale, Wren and Brack are worth talking to. Between them are minutes of empty scrub (P43). Clicking Brunna, a main lead, was the first thing that truly frustrated me (P45).

**The Upper Workings: the weakest stretch.** This is where I expect most people to stop.
- The first fight there was a **total defeat after 12 rounds**, because attacks in the dark miss half the time and the game doesn't show it (P57). My own controls wasted about two of those turns. The same fight with my light orb switched on was a **win in 3 rounds**. [Lost](screenshots/review-opus56-play-defeat-no-light.jpg), [won](screenshots/review-opus56-play-victory-with-light.jpg).
- Both set fights are sized for four heroes. I met both with two, because I didn't find Tobs in time (P66).
- The rooms look alike, and the route means walking the long corridors several times (P79).
- Then a very good scene, the trapped miners, rewards the stubborn.

**Back in town: the best and the worst together.** In half an hour I met the Duke's letter, a rich man's bribe, a wizard who can see my secret, a thief who noticed me stealing, and the Mark in my dreams. In the same half hour Sir Garrick introduced himself while nobody was standing there (SW-9), and I had to pass eleven game hours with no way to wait (P87).

**The Deep Works: fun arrives.** With four heroes and light, the flooded gallery took four rounds. Tobs dropped one crawler, Wren cut down another with [a critical hit for 18](screenshots/review-opus56-play-critical-hit.jpg), and wading through water cost real choices. This is what the game should feel like from hour one.

### Combat

- **Choices:** good with four heroes, thin with two. The three-action turn works: move, bless, raise a shield, reposition. Hero points are the best part. One turned a miss into [an 18-point critical](screenshots/review-opus56-play-hero-point-crit.jpg).
- **Fairness:** the dice are fair and the log proves it. It *feels* unfair, because a "70%" shot can hide a second coin flip.
- **Length:** 3 to 4 rounds when I had light, which is right. Twelve rounds of missing is far too long.
- **Hits, wins and losses:** critical hits read well. Ordinary hits barely register, and the first enemies are hard to see. Winning is a small box with a number that isn't true. Losing doesn't say why.

### Reward and curiosity

- **Loot:** the cutthroats' potion, scroll and note felt earned. After that I had 19 crowns and nothing I was saving up for.
- **Levelling:** the choices are good and well explained. The moment is flat: nothing on screen celebrates it (I can't hear sound), only one of four heroes levels, and the Confirm button was [hidden under the log](screenshots/review-opus56-play-levelup-confirm-hidden.jpg) (P99).
- **Companions:** the strongest reason to keep playing. They argue, joke and notice things.
- **Choices with visible results:** better than I expected. After I robbed the poor box, townspeople said "Watch that lot", and by the fire Tobs said [he'd seen my hands](screenshots/review-opus56-play-tobs-noticed-theft.jpg). Smaller consequences like that are rare in much bigger games.
- **Reasons to explore:** a shrine that blesses you, an arm-wrestling table, dice, a readable log. Good, but sparse for the size of the map.
- **The Mark:** the best idea in the game. A [second chance at a failed roll](screenshots/review-opus56-play-second-chance.jpg), for a price, and [a voice that visits when you rest](screenshots/review-opus56-play-mark-dream.jpg). I hesitated over that choice, which is the best thing I can say about any scene here.

### The few changes that would add the most enjoyment

Separate from the bug list, in my order:

1. **Pay the XP, and make it a moment.** Fix CB-1 and P102, then give wins and level-ups a sound, a flourish and a line that says what was gained. Today the largest reward so far, 400 XP for the mine, arrives without a word.
2. **Make light simple.** Count the lamps you can see, switch the orb on when a hero with the spell enters the dark, and put "dark: half your attacks miss" in the hit chance.
3. **Make sure nobody fights the Upper Workings two-handed.** Put Tobs on the main path before the first big fight, and let fixed fights shrink for a small party.
4. **Add "Wait until morning"** next to Rest.
5. **More of the Mark and more of being noticed.** They cost only writing and flags, and nothing else here makes the game feel as much its own.
6. **Shorten the empty walks:** a shortcut out of each finished mine wing, and something to find halfway along the Silverdell paths.

### Five things to try yourself

Play these without reading further about them, and write down what you felt before you ask why.

1. **Start a new game and play to the chapel without stopping.** Were you ever unsure whether the game had frozen?
2. **Walk into the Upper Workings with only Wren** and fight the first room. Did losing feel like your fault?
3. **Steal something in town while someone is looking**, then rest at the inn with Tobs.
4. **When Vance makes his offer, answer him the way you naturally would.** Did what happened next surprise you?
5. **After your next three fights, open everyone's character sheet** and compare the XP.

## How to read the findings

- **Severity:** *blocker* can end a playthrough or breaks progress for every player; *major* breaks a main feature or is seen by most players; *minor* is a real fault with limited reach; *polish* is small.
- **Proof:** *Live* = I saw it in the release build. *Engine* = reproduced by running the game's own code outside Unity. *Traced* = read end to end in code, data or scene files, not seen running. *Shots* = seen in the captured pictures. *Suspected* = not proven.
- **2nd** = checked by someone other than whoever found it. Every blocker and major has this. A dash means nobody re-checked it, so treat it as less certain.
- **Size:** S up to about half a day, M a day or two, L more. Rough estimates.
- Paths are under `Assets/_Project/` unless they start with `docs/` or `ProjectSettings/`.

## Before 0.1.11

### Blockers

| ID | Severity | What happens | Evidence | Proof | 2nd | Size |
|---|---|---|---|---|---|---|
| AS-1 | blocker | An autosave made at the **ward stone**, in the **first dream** or at the **council** leaves the main quest with no next step once loaded. At the stone the journal ticks all four objectives and nothing is left to do. Only an older save helps. There is no pause menu in conversations, so closing the window there is natural | `Code/Unity/Story/StoryTrigger.cs:83` marks the scene done before it plays; `Dialogue/Mine/M6.yarn:329`, `Dialogue/Town/M4.yarn:183-229`, `Dialogue/Town/M7.yarn:539`. 0 of 150 random playthroughs from those saves recovered. Steps: reach the choice, close the window, Continue. [No choice](screenshots/review-opus56-ward-stone-no-choice.jpg), [journal](screenshots/review-opus56-ward-stone-journal-done.jpg) | Live (stone), Engine (all) | yes | S to repair on load, M proper |
| CR-1 | blocker | An **Inventor, Commander or Thaumaturge** who raises their own class skill at level 3 loses the level, and saves made after that won't load. Continue then offers a broken save | `Code/Game/Characters/LevelUpPlan.cs:83-94,152-160` checks old ranks; `Code/Game/Party/PartyMember.cs` changes the build before it can fail; `Code/UI/Party/LevelUpView.cs:68-78` | Engine | yes | S |
| CB-3 | blocker | **A torch in the hand while it rains** breaks a fight as it starts: heroes can't move or target, only end their turn. Uncommon: needs rain, a torch and an outdoor fight | `Code/Unity/Combat/CombatController.cs:408-462,1628-1648`; `Code/Unity/Exploration/ExplorationController.cs:761-791` | Traced + Engine | yes | S |
| CB-1 | blocker | **Fights don't pay their XP.** Only the first hero is paid. If anyone opened a bundle of ammunition or used a potion or scroll, nobody is. The banner says "Each party member earns". Companions fall a level behind on the main route, and the next area warns that you are too weak for it. In simulation the gap cuts a sorcerer's party from 68% to 32% in the banner hideout | `CombatController.cs:1377-1384`: paying one hero rebuilds the party (`:278-296`), so the rest aren't found. Used items cause the same rebuild first (`:1180`, `PartyMember.cs:35`). Live: hero 395, 455, 535 while Wren stayed at 220. Then an 80 XP fight in which Tobs shot arrows paid 0 to all four. [Banner](screenshots/review-opus56-play-victory-80xp.jpg), [hero's sheet after it, still 185](screenshots/review-opus56-play-hero-still-185.jpg), [one level-up of four](screenshots/review-opus56-play-levelup-one-of-four.jpg), [earlier case](screenshots/review-opus56-xp-not-awarded.jpg). The tests check the main character only | Live | yes | S |

### Major: progress, saves and fights

| ID | Severity | What happens | Evidence | Proof | 2nd | Size |
|---|---|---|---|---|---|---|
| CB-2 | major | Potions, arrows and shield damage used by later heroes come back after the fight. Same cause as CB-1 | `CombatController.cs:1178-1181` | Engine | yes | S |
| CB-12 | major | **"Paused" doesn't pause.** Enemies keep acting, and a fight can start behind the menu, map or a talk | `CombatController.cs:1119,1269`; nothing sets a pause. Steps: end your turn, press Esc, wait. 12 HP became 3 in 8 seconds. [After](screenshots/review-opus56-paused-fight-went-on.jpg) | Live | yes | S |
| P57 | major | **Darkness halves your hits and the game doesn't show it.** Most lamps in the mine are only for looks: they light the picture, not the rules. Outside a few dim patches every attack needs a second roll that misses half the time, so "70% to hit" was really 35%. Dwarves see in the dark and skip it. The hint says "cast Light", but casting it only writes a line in the log. What works is holding a torch, or a checkbox at the bottom of the character sheet that starts switched off | `Code/Editor/GreyboxBuilder.Lighting.cs:154-168`: 10 of 13 Upper Workings lamps and 4 of 8 in the Deep Works give no rules light; `CombatController.cs:832-833` leaves the roll out; `Data/Spells/spell.light.json`; `PartyMember.cs:52-56`. Same fight: [defeat after 12 rounds without light](screenshots/review-opus56-play-defeat-no-light.jpg), [a win in 3 with it](screenshots/review-opus56-play-victory-with-light.jpg). [The hidden roll](screenshots/review-opus56-play-darkness-hidden-roll.jpg), [the checkbox](screenshots/review-opus56-play-light-checkbox.jpg) | Live | yes | M |
| P66 | major | **The first dungeon's fights don't shrink for a small party.** Both are fixed at a size for four. The vermin nest comes before you can have more than Wren, and counts as *severe* for two, though in good light two heroes win it more than 90% of the time. The saboteurs are *extreme* for two: they won 51 to 87% of simulated fights by class, against 81 to 93% with Tobs along. Tobs can be found before them, down the south tunnel, but nothing says he matters; I missed him. Wren is optional too, so a hero can arrive alone, and a lone sorcerer or cleric then wins the nest about 4% of the time | [Simulation](#fight-simulation); 60 and 80 XP of creatures against the Archives' encounter budgets; `levelType: fixed` in `Data/Encounters/encounter.mine-vermin-nest.json` and `encounter.mine-saboteurs.json`; `Dialogue/Mine/M3.yarn:121` | Live | yes | S-M |
| P102 | major | **Companions join with no XP and never catch up.** Vance arrived 935 XP behind my hero. Any later or DLC companion would be further behind | `Code/Game/Party/PartyState.cs:229-253`. [Vance after his first day](screenshots/review-opus56-play-vance-250xp.jpg) | Live | yes | S |
| P58 | major | **A fallen friend is hard to heal.** Clicking the body on the ground or the portrait doesn't work; only the empty air where they stood does. The click area stays upright when the figure falls | `Code/Unity/Combat/CombatantView.cs:243-245`; `CombatHudView.cs:335-342` | Live | yes | S-M |
| AS-2 | major | The autosave on arriving somewhere skips the scene that was about to play: **Continue can lose the opening talk, the sealed order and the first quest**, or the chapel waking and its 40 XP | Same cause as AS-1; `Code/Unity/Session/SaveService.cs:398`. Seen in two saves from the earlier hands-on test | Engine | yes | with AS-1 |
| AS-15 | major | No test loads a save made in or just before a story scene, which is why AS-1 and AS-2 got through | `Tests/PlayMode/PlaythroughSceneTests.cs:83,106` save only at quiet points | Traced | yes | M |
| AS-4 | major | **Endless items:** open a container, close it, F5, F9, take the "Loot", and the container is still full | `Code/Unity/Session/GameSession.cs:48`; `Code/UI/Party/PartyScreens.cs:1234`. [After taking everything](screenshots/review-opus56-satchel-still-full.jpg) | Live | yes | S |
| CB-4 | major | **F9 while walking to an exit** freezes the party in every save until the game is restarted. Rare: the window is about 4 seconds | `Code/Unity/Session/SceneTransition.cs:101-139` | Live | yes | S |
| RC-1 | major | **Conditions outlive the fight.** In 108 of 371 won fights against one Hollow Banner Thug, a hero stayed "grabbed" for good and couldn't move in the next fight | `Code/Game/Party/PartyMember.cs:185`, `CombatController.cs:1170`. The clean-up must run before XP is paid | Engine | yes | S-M |
| VC-1 | major | Moving **any** item deletes a hero's disease but leaves its penalties for good, and brings a dead hero back to life | `Code/Game/Party/PartyMember.cs:35-41` | Engine | yes | S |
| RC-3 | major | **Spells go through walls**, for the party and for enemies. Strikes don't | Only `Code/Game/Combat/Actions/StrikeAction.cs:193` checks sight; `Code/Game/Combat/Spells/CastSpellAction.cs:73-129` doesn't. Archives rules 2241, 2382 | Engine | yes | S-M |
| CB-6 | major | A hero with one bundle of ammunition can't shoot after the first fight or so. Tobs and Vance reach this by about the fourth | `PartyMember.cs:160,226` | Engine | yes | S |
| CB-7 | major | A new companion's gear and level changes may be ignored until the area reloads | `CombatController.cs:170,248-255` | Traced | yes | S |
| CB-8 | major | The druid's and ranger's **animal companions are invisible** in fights | `CombatController.cs:413` runs before `:425` | Traced + Engine | yes | S |
| CB-14 | major | When a companion leaves for good, everything they carry is lost | `Code/Game/Party/PartyState.cs:256` | Traced | yes | S |

### Major: the first hours

| ID | Severity | What happens | Evidence | Proof | 2nd | Size |
|---|---|---|---|---|---|---|
| CH-1 | major | After the mine the screen goes **black with no text until a key is pressed**. I waited 45 seconds. It looks like a hang, and every new player gets it. Text is hidden the same way in three other scenes | `Dialogue/Opening/Chapel.yarn:14-15`; also `Opening.yarn:98-103`, `Town/M7.yarn:683-686`, `Town/NightBefore.yarn:75-81`; the fade draws over the dialogue (`Code/Unity/Story/Stage.cs:573-586`). [Black screen](screenshots/review-opus56-chapel-black.jpg) | Live | yes | S |
| CH-2 | major | **Rat Fever runs during the three-day sleep.** In simulation 76% of infected heroes wake cured, 15% sick or slowed, 6% unconscious and 2.5% dead, with no game-over screen. Whether it runs at all depends on script order: it did in both of my runs, and didn't in one earlier test | `Dialogue/Opening/Chapel.yarn:11`; `Code/Game/Dialogue/DialogueApi.cs:672` should cure first | Live (saves rolled), Engine (odds) | yes | S |
| P99 | major | **The level-up window's Confirm and Cancel can both be covered**, by the message log and the place panel. It happens at 1080p too, most often straight after a rest, when people level up. Confirm still works if you click where it should be. A click aimed at Cancel can land on "Rest 8 hours" instead. Esc also closes the window | `Code/UI/Party/PartyScreens.cs:108-126` against `ExplorationHud.cs:105-112`: the exploration screen is drawn on top. Hiding it while the window is open fixes both. [Hidden buttons](screenshots/review-opus56-play-levelup-confirm-hidden.jpg) | Live | yes | S |
| P87 | major | **There is no "wait", and the main quest can need one.** You can rest once in 24 hours, and the Deep Works open only after a rest. If you rested in the mine, as I did, that leaves about 16 game hours, or well over two real hours of walking about. Jobs, hunting and meals pass time too, but nothing tells you so. At the inn the whole fireside scene plays first and only then says you rested too recently. Vance sleeps until 07:00 while the marker points at his empty spot. I passed the time by walking between the mine and the Diggings about seven times | `Code/Game/Party/PartyCare.cs:124-129`; `Code/UI/Party/ExplorationHud.cs:182-211`; `Dialogue/Town/M4.yarn:227-229`; `map.silverdell.json:37`. [Refused after the scene](screenshots/review-opus56-play-rest-refused.jpg) | Live | yes | S-M |
| P45 | major | **People standing at doors are hard to click.** The door's click area covers Brunna, a main lead: about half of her can be clicked at the screen centre, almost none on the left. Edda Orefast, Bodvar Flintwell, Dorcas Heron and Lettice Ashworth can be impossible to click, and they matter to favours | `Code/Unity/World/WorldPick.cs:26` takes the first hit; `Code/Editor/GreyboxBuilder.Homes.cs:70-76`; `GreyboxBuilder.Life.cs:74`. [Door label over Brunna](screenshots/review-opus56-door-over-brunna.jpg) | Live | yes | S |
| P35 | major | **It rains inside houses** when you zoom out, and after loading an arrival autosave, which also stores the wrong zoom. 19 of 20 rooms | `Code/Unity/World/WeatherDirector.cs:100-102`; `SaveService.cs:314,369,398-404`. [Rain in the manor](screenshots/review-opus56-rain-indoors.jpg) | Live | yes | S |
| UA-2 | major | The arrow and compass pip vanish as soon as the player is let loose in Silverdell, because that objective has no place on the map. The map and journal still list the four leads | `Code/Game/Story/QuestTracker.cs:51-53`; `Data/Quests/quest.unwritten-door.json:88` | Live | yes | S |
| CR-3 | major | **14 of 17 dwarf, elf and halfling heritages do nothing**, and creation doesn't say so. A forge dwarf takes full fire damage | `Data/Heritages/`; `Code/Game/Combat/CombatantFactory.cs:72` | Engine | yes | S to label, M to build |
| CR-6 | major | **About half the spells do less than they say**, or nothing in a fight, and the player learns it only after picking them | `engineNotes` in `Data/Spells/` is never shown; 10 of a random 20 fell short | Engine | yes | S to label, M to build |
| CR-7 | major | **13 of 24 classes have no working class feat left at level 2**, so the first level-up is a choice between feats that do nothing | `Code/Game/Characters/EngineSupport.cs:28-36` | Engine | yes | S to mark, L to fill |
| CR-2 | major | A **draconic sorcerer learns no new spells** at levels 2 and 3, with no warning | `Code/Game/Characters/LevelUpPlan.Choices.cs:156` | Engine | yes | S |
| CR-5 | major | A **Ruffian rogue gets no sneak attack** with a mace, club or spear. Scoundrel, Mastermind and Surprise Attack also do nothing | `Code/Game/Combat/CombatWeapon.cs:76`; `Code/Game/Combat/Actions/FeatActions.cs:52-83`. Archives: Rogue | Engine | yes | S for Ruffian, M for all |

### Major: story

| ID | Severity | What happens | Evidence | Proof | 2nd | Size |
|---|---|---|---|---|---|---|
| SL-1 | major | **Trapped and dead miners walk around town.** Pell and Marrow chat at the gate while they are under the rock, and after you left them to die. Dace too if you left him | `Scenes/Silverdell.unity` (Life: Pell, Marrow, Dace Hollin, no gate); `Code/Unity/World/NamedLife.cs:218-256` ignores the show and hide rules. `docs/world/dell-valley.md` line 221 disagrees with the script, so the doc needs your ruling | Traced | yes | S-M |
| SL-2 | major | **Tobs confesses to laying the fuse, then says at camp he didn't know about the powder** | `Dialogue/Mine/M5.yarn:172` against `Dialogue/Camp/Camp.yarn:214-218` | Traced | yes | S |
| SL-6 | major | Lady Thorne asks for a name and can never be given it. She has the same line from the mine to the council | `Dialogue/Town/M2.yarn:34-49` | Traced | yes | S-M |
| SW-1 | major | **The finale jumps** from the noon council to an evening chapel with no fade, move or time change | `Dialogue/Town/M7.yarn:530-545`; also `:218`, `:484`, `:501` | Traced | yes | M |
| SW-2 | major | **The Night Before, one of the best scenes, is easy to miss.** It needs a rest nobody suggests, while a runner says to come now. The scenes also disagree on whether the council is today or tomorrow | `Data/Settings/settings.night-before.json`; `Dialogue/Town/M7.yarn:20-40`; `Dialogue/Camp/Camp.yarn:146,317` | Traced | yes | S-M |
| SW-8 | major | **One ordinary reply loses Vance, the party's wizard, for good.** "Your silence sounds like a threat" and "That's not an answer. Not yet." both count as a final no. Nothing warns you before or tells you after. An autosave just before the choice softens it | `Dialogue/Town/M4.yarn:46-55,76-91`. [The choice](screenshots/review-opus56-play-vance-refusal-trap.jpg) | Live | yes | S |
| SW-9 | major | **Sir Garrick, the main rival, introduces himself while nobody is there.** The scene starts wherever you stand in a 140 by 110 m area, straight after the runner's. Mine played near midnight in the Diggings, with text about a street, a well and "Good day" | `GreyboxBuilder.Silverdell.cs:371-377`. [Nobody there](screenshots/review-opus56-play-garrick-nobody-there.jpg) | Live | yes | S |
| N-8 | major | After the ending, clicking the miners' memorial throws an error in the middle of the talk | `Dialogue/Town/Activities.yarn:704` reads a number as yes/no; `Code/Game/Story/StoryFlags.cs:126` | Traced | yes | S |

### Major: look and sound

| ID | Severity | What happens | Evidence | Proof | 2nd | Size |
|---|---|---|---|---|---|---|
| LS-1 | major | **All three river footbridges lie along the water** instead of across it, and are blown up 2.8 times | `Code/Editor/GreyboxBuilder.DellValley.cs:528-565`. [Picture](screenshots/review-opus56-model-footbridge.jpg) | Shots | yes | S |
| LS-3 | major | The **tavern's walls all fade at once**, so grass shows where a room should be, and at night the street outside turns bright orange. Trees and the manor leave dot noise over the scene | `Code/Unity/World/WallFader.cs:22-23,59-63`. [Manor](screenshots/review-opus56-manor-see-through.jpg) | Live, Shots | yes | M |
| LS-4 | major | At dusk, **blank glowing cards** hang on porch rails and in the air beside houses that already have real windows (same as LA-2) | `Code/Editor/GreyboxBuilder.Life.cs:254-305`. [Picture](screenshots/review-opus56-model-window-cards.jpg) | Shots | yes | S-M |
| LS-5 | major | **Bare grey boxes in story spots**: Tobs's rescue, both mine mouths, the mill race | `GreyboxBuilder.Mine.cs:147,155,166,170`; `GreyboxBuilder.Silverdell.cs:229`; `GreyboxBuilder.Opening.cs:88`; `GreyboxBuilder.DellMill.cs:97`. [Tobs](screenshots/review-opus56-model-fallen-prop.jpg), [the mine gate](screenshots/review-opus56-play-mine-gate-box.jpg) | Live, Shots | yes | S, mouths M |
| LA-1 | major | **Eleven blank cream slabs** stand where the player should read something, some in the last dungeon | `GreyboxBuilder.Opening.cs:452-462` | Shots | yes | S |
| LA-3 | major | All 20 rooms are the same box with a flat floor. Better floors, beds and rugs are already in the project, unused | `GreyboxBuilder.Homes.cs:84-102`; `Interiors.cs:130-133` | Shots | yes | S for floors and beds, L for the rest |
| UA-3 | major | **The mine music is almost silent** (16 dB under its own background sound), and one tavern track is 22 dB quieter than the other. The volume check skips store-bought clips, so it never saw this | `Data/Audio/audio.music.mine.json:11`; `Code/Editor/AudioLoudnessCheck.cs:22` | Engine (measured) | yes | S-M, then a listen |

### Minor and polish worth doing now

| ID | Severity | What happens | Evidence | Proof | 2nd | Size |
|---|---|---|---|---|---|---|
| AS-5 | minor | Loyal and Devoted companions lose their bonuses on every load | `Code/Game/Saves/SaveReader.cs:105` | Engine | yes | S |
| CB-5 | minor | A fight that starts while you walk to an exit is skipped; a load during the fade sends you to the wrong place | `SceneTransition.cs:108-129` | Traced | yes | S, with CB-4 |
| CB-10 | minor | A healing scroll can be reused by moving an item between casts | `Code/Game/Spells/Spellcaster.cs:272-280,508` | Engine | yes | S |
| CB-11 | minor | F5 on the Defeat screen overwrites the quicksave with the fallen party | `SaveService.cs:444` | Engine | yes | S |
| CB-13 | minor | Sneaking carries over into a new or loaded game | `Code/Game/Sneaking/SneakMode.cs` | Traced | yes | S |
| CB-16 | minor | Typing a save name containing E or X opens containers and toggles sneaking | `PartyScreens.cs:546` | Traced | - | S |
| CB-18 | minor | Picking a pocket or lock gives no result text | `PartyScreens.cs:781,1334,1370` | Traced | - | S |
| SL-20 | minor | With full packs, story items are lost for good (same as CB-15) | `DialogueApi.cs:630-651` | Traced | yes | S |
| AS-6 | minor | A failing autosave retries every 5 seconds and never tells the player | `SaveService.cs:571-578` | Traced | - | S |
| AS-7 | minor | One badly damaged save file can break the whole save list | `Code/Game/Saves/SaveSlots.cs:250-271` | Engine | - | S |
| AS-10 | minor | No old-save test from 0.1.10 or from late in the story | `Tests/EditMode/Game/OldBuildLoadTests.cs` | Traced | - | S |
| AS-16 | minor | 9 of 27 save fields can be deleted without any test failing. The fields do work today | `SaveTests` compares a party with little in it | Engine | yes | S |
| RC-2 | minor | A held or cornered enemy still "flees" and gives a full win. Whether bosses and mindless creatures should flee is your call | `Code/Game/Combat/Ai/SimpleEnemyBrain.cs:50,79,264` | Engine | yes | S |
| RC-4 | minor | A restrained enemy wastes its turn instead of trying to escape | `SimpleEnemyBrain.cs:244-260` | Engine | yes | S |
| RC-8 | minor | A dead grappler keeps holding its victim | `Code/Game/Combat/Actions/AthleticsActions.cs:484-489` | Engine | - | S |
| RC-9 | minor | Mystic Armour ends before the first enemy acts | `Data/Spells/spell.mystic-armor.json`. Archives: Mystic Armor | Engine | yes | S-M |
| RC-13 | minor | A downed hero can die of bleeding or burning with no line in the log | `Code/Game/Combat/Encounter.cs:707` | Engine | - | S |
| CR-9 | minor | 31 of 40 backgrounds give a skill feat that does nothing, unlabelled | `Code/UI/Creation/CreationView.cs:380` | Engine | - | S to label |
| CR-14 | minor | The Warpriest text shows a developer's note, and lacks a promised feat | `Data/Subclasses/subclass.cleric.warpriest.json:6` | Traced | - | S |
| P3 | minor | Creation says "Choose skill.acrobatics or skill.athletics" | `Code/Game/Characters/CharacterDraft.cs:732,737`. [Picture](screenshots/review-opus56-creation-raw-ids.jpg) | Live | - | S |
| P1 | minor | **The first thing a new player sees in creation is a grey capsule with a ball for a head** | [Picture](screenshots/review-opus56-creation-capsule-hero.jpg) | Live | - | S |
| P11 | minor | Rats are dark shapes on dark ground and hard to spot | [Picture](screenshots/review-opus56-rat-hard-to-see.jpg) | Live | - | S |
| P5 | minor | The selection marker is a solid white disc that hides the ground and cuts through bumps | `Code/Editor/TestMovementSceneBuilder.cs:304-348` | Live | - | S |
| P15 | minor | Rat Fever is listed on the sheet with no word on what it does or how to cure it | Character sheet, Conditions | Live | - | S |
| P16 | minor | Dace's rescue talk starts again word for word if you walk near him | Send help back, then walk around him | Live | - | S |
| P36 | minor | Indoors, your map marker sits on the map's edge and the arrow points across town | `Code/Game/Maps/MapAtlas.cs`. [Picture](screenshots/review-opus56-map-marker-indoors.jpg) | Live | yes | S-M |
| P41 | minor | The journal's portrait and button cover its heading, and text runs off the bottom | [Picture](screenshots/review-opus56-journal-layout.jpg) | Live | - | S |
| P34 | minor | There is no pause, save, options or quit during any conversation, which makes AS-1 likelier | `PartyScreens.cs:465` | Live | yes | S-M |
| UA-1 | minor | Hints close on the next click after 1.5 seconds, too soon to read. They are kept in the journal, but nothing says so | `Code/UI/Story/HintPanel.cs:172-198` | Live | yes | S |
| UA-4 | minor | Outside the mine, music gets quieter when a fight starts | `Data/Audio/audio.music.combat.json:11` | Engine (measured) | yes | S, with UA-3 |
| UA-6 | minor | The master volume slider is applied twice, so half is far too quiet | `Code/Unity/Settings/AudioVolumes.cs:37-47` | Traced | - | S |
| UA-9 | minor | Two actions can share a key, and leaving Options mid-change blocks the keyboard | `Code/Unity/Settings/GameInput.cs` | Traced | - | S |
| UA-11 | minor | Hit sounds play when the arrow is fired, not when it lands | `Code/Unity/Combat/CombatFeedback.cs:102-206` | Traced | - | S |
| UA-13 | minor | Rain doesn't get quieter during conversations | `WeatherDirector.cs:218-250` | Traced | - | S |
| UA-15 | minor | Daytime birds sing all night in five outdoor areas | Area data without `ambienceNight` | Traced | - | S |
| UA-19 | minor | **Unity Analytics is switched on again** in the working copy, against your decision. Builds use the working copy, so this review's build had it too, and it wrote analytics files into your real game folder even with a test folder set. I left the setting alone | `ProjectSettings/UnityConnectSettings.asset:7`; `docs/qa-0.1.10.md:121,174`; new files under `AppData/LocalLow/Roy Games/CRPG/Unity` | Live | yes | S |
| SW-3 | minor | Rook says you never confessed, even right after you do | `Dialogue/Town/M7.yarn:620-625` | Traced | yes | S |
| SW-7 | minor | A cleric names the wrong sons to a grieving mother | `Dialogue/Town/AskAbout.yarn:1303` against `:1276` | Traced | yes | S |
| SW-11 | minor | 11 companion remarks are spread over 89 places, and several don't fit | `Dialogue/Town/AskAbout.yarn` | Traced | - | S-M |
| SW-14 | minor | Wren's "I've never told anyone" secret is told in her first lines | `Dialogue/Companions/C1_Wren.yarn:10`; `M2.yarn:401` | Traced | yes | S |
| SW-15 | minor | You are thanked for rescuing three miners you never met | `Dialogue/Side/S3_TheQuietSleep.yarn:8` | Traced | - | S |
| SW-16 | minor | Foreman Coombs is annoyed by the answer his own log says he was waiting for | `Data/Readables/readable.coombs-log.json`; `Opening.yarn:50` | Traced | yes | S |
| SW-18 | minor | Two player lines don't make sense | `Dialogue/Side/S2_PaperDebts.yarn:109`; `Dialogue/Mine/M5.yarn:29` | Traced | - | S |
| SL-3 | minor | Penn's burned ledger can be taken from the desk again | `Dialogue/Side/S2_PaperDebts.yarn:35-56,170-188` | Traced | yes | S |
| SL-4 | minor | Father Tobin says "go and see Lady Thorne" all game when met inside the chapel | `Dialogue/Opening/Chapel.yarn:76-83` | Traced | yes | S |
| SL-5 | minor | The council opens as if you hadn't already sold the proof | `Dialogue/Town/M7.yarn:50-88` | Traced | yes | S |
| SL-7 | minor | You can show Teague a ledger the raiders took | `M7.yarn:150` | Traced | yes | S |
| SL-8 | minor | Lady Thorne says Vane is gone while he stands in town | `M2.yarn:22-25`; `M7.yarn:444-451` | Traced | yes | S |
| SL-9 | minor | The end screen gets Harrow's fate wrong | `Code/Game/Story/StoryEnding.cs:156-175` | Traced | yes | S |
| SL-10 | minor | An objective ("Decide what to do about Tobs") gives away the Tobs twist as the chapter starts, then disappears when it matters | `Data/Quests/quest.unwritten-door.json:190-196` | Live | yes | S |
| SL-12 | minor | Talking to Lady Thorne or Vane starts the council on the green, wherever you are | `M2.yarn:10-13`; `M4.yarn:236-239` | Traced | yes | S |
| SL-13 | minor | Jennet's son can be awake before he is cured | `Data/Topics/topics.jennet-carrow.json` | Traced | yes | S |
| SL-15 | minor | Tobs can be at camp and still pinned in the mine | `GreyboxBuilder.Mine.cs:151` | Traced | yes | S |
| SL-16 | minor | Three scenes use someone who isn't there | `C2_Tobs.yarn:35`; `M5.yarn:169-171`; `GreyboxBuilder.Opening.cs:318` | Traced | yes | S |
| SL-17 | minor | Dace is still "carried" in lines spoken after you healed him | `M2.yarn:133,278`; `Dialogue/Silverdell/Placeholders.yarn:15` | Traced | - | S |
| SL-23 | minor | The main quest ends with an empty journal entry | `quest.unwritten-door.json:251` | Traced | yes | S |
| P93 | minor | The "Loot" button stays lit after you walk away. I emptied the town assayer's desk from inside the mine | `Code/UI/Party/PartyScreens.cs:801-809`. [Picture](screenshots/review-opus56-play-remote-loot.jpg) | Live | yes | S |
| P64 | minor | Finishing a chapter pays its XP silently. The largest reward so far, 400 XP for the mine, was never announced | Hero's saves before and after: 535, then 935 | Live | - | S |
| P108 | minor | "This area is dangerous for your level" prints over the turn order for two rounds | [Picture](screenshots/review-opus56-play-dangerous-over-turn-order.jpg) | Live | - | S |
| P109 | minor | The blue movement circle ignores difficult ground: a point on its edge cost three actions. The text beside it is right | Flooded gallery | Live | - | S |
| P72 | minor | Beat the saboteurs before finding the miners, and people still say they got away | `Dialogue/Mine/M3.yarn:60` | Live | - | S |
| P75 | minor | The travel box on the world map is dark text on dark: its heading, time and question can't be read | World map, travel | Live | - | S |
| P88 | minor | The travel list talks about itself ("The prologue's road ... can't be walked again") and names places you haven't heard of yet | World map, travel | Live | - | S |
| P86 | minor | Resting text ignores where you are: the hearth "burned down" and the room "nearly empty" at noon in a full inn, a watch set in an inn, a small fire beside two corpses in the mine | `Dialogue/Camp/`, inn and mine | Live | - | S-M |
| P74 | minor | With a letter or note open, the box says "press Space" and Space does nothing | The saboteur's note, Vance's commission | Live | - | S |
| P69 | minor | Dead enemies keep their "z", "!" and "?" marks, drawn over the map and the pause menu | After fights with sleeping or alerted enemies | Live | - | S |
| P92 | minor | Old warnings come back in red over later windows. One from the day before was still showing | Loot and bag windows | Live | - | S |
| P63 | minor | The combat log doesn't follow its newest line | Any longer fight | Live | - | S |
| P62 | minor | A crawler standing beside you on open floor counts as behind cover | Upper Workings | Live | - | S |
| P70 | minor | "Tend everyone's wounds before we sleep" does nothing, without a word, if you treated wounds within the hour | Resting in the mine | Live | - | S |
| N-2 | minor | The notice about tomorrow's council goes up after the council | `notice.dell.council` | Traced | - | S |
| N-3 | minor | Two townspeople speak the writer's note about them | `AskAbout.yarn:2504,3304` | Traced | - | S |
| N-4 | minor | Arm-wrestling shows the same option twice and plays two rounds, not three | `Activities.yarn:1046,1091,1135` | Live | - | S |
| N-5 | minor | Jory Coombs's tag is in two places | `AskAbout.yarn:2322,924` | Traced | - | S |
| LS-6 | minor | Heroes show solid gold patches where nothing hides them | `CrpgBehindSilhouette.shader` | Shots | - | S |
| LA-5 | minor | Town street lamps stand in the ancient ruin, one through a ghost's head | `GreyboxBuilder.cs:598-610`; `Mine.cs:347-414` | Live, Shots | - | S |
| LA-6 | minor | A tree stands on the graveyard gate and hides it | `GreyboxBuilder.Silverdell.cs:296` | Shots | - | S |
| LA-7 | minor | Two buckets sit on a thatched roof | `dressing.silverdell.json` | Shots | - | S |
| LA-8 | minor | The burnt mill has a clean wheel that turns through its wall | `BurntMill.cs:51` | Shots | - | S |
| LA-10 | minor | Six fresh graves are plain brown boxes | `DellValley.cs:688-694`. [Picture](screenshots/review-opus56-model-fresh-grave.jpg) | Shots | - | S-M |
| LA-13 | minor | The camp's cook stands in the fire | `activities.silverdell.json:422` | Suspected | - | S |
| SL-11 | polish | The last objective sends you to three wrong buildings; the map and hint are right | `quest.unwritten-door.json:245` | Traced | yes | S |
| SW-12 | polish | Two lines contradict the count and names of the dead | `AskAbout.yarn:529`; `Chapel.yarn:54` against `M2.yarn:644` | Traced | yes | S |
| SW-24 | polish | Wren and the hero are called "Captain", Rook "Brother" | `Camp.yarn:329,366`; `World.yarn:10` | Traced | - | S |
| UA-20 | polish | A tooltip points to a developer document | `Code/UI/Combat/CombatHudView.cs:834` | Traced | - | S |
| UA-21 | polish | "gp" in creation, "crowns" everywhere else | `CreationView.cs:744,749,946` | Live | - | S |
| P23 | polish | Ordinary words become rules links in story text: "stand", "reach", Tobs calling a theft "clumsy", even "The cold settles into your chest" | Dialogue panel | Live | - | S |
| P38 | polish | Several townspeople say "Morning." at the same moment, and speech draws over every open window, the world map included | Old Dell, by day; the world map; the level-up window | Live | - | S |
| P101 | polish | Cantrip Expansion says "choose 2 different skills"; they are cantrips | Level-up, level 2 | Live | - | S |
| P100 | polish | "Regains 0 HP" four times after a rest at full health | Log after resting | Live | - | S |
| P106 | polish | "Darkness" and "carries a light orb" stand side by side, so you can't tell whether you are lit | Place panel | Live | - | S |

### Tests and tools

| ID | Severity | What happens | Evidence | Proof | 2nd | Size |
|---|---|---|---|---|---|---|
| T-1 | minor | **Every full EditMode run overwrites the player's real `options.json`.** A UMA example test starts Play mode, the game boots with it, and the settings are saved to the real file. This review's run did that to yours (see "Test runs") | `Tests/PlayMode/SaveFolderSetup.cs:30` guards PlayMode only. The file changed at 18:46:00, inside `RandomCharacterWalkerPlayModeTests` (18:45:56 to 18:46:46) | Live | - | S |
| T-2 | minor | **The release smoke test can't pass any more**, so nothing checks the mine, a fight, quicksave and Continue in a release build. Players aren't affected. The hero now stops when a talk starts, and the test gives its walking order only once | `Code/UI/Menu/SmokeTest.cs:374-391`; `Code/Unity/Dialogue/ConversationFacing.cs` (`StopWalking`, added in 2e89bcca). Failed 4 of 4 at "the mine gate", each time after the Wren and Vance talk began. 0.1.10.1 had the same talk and passed | Live | - | S |

## Batch 17 or later

| ID | Severity | What happens | Evidence | Proof | 2nd | Size |
|---|---|---|---|---|---|---|
| LS-2 | major | **The mine has no walls**, only separate standing stones round a floor in a dark void. It weakens the opening and the whole first dungeon. New rock models alone won't fix it: each rock is fitted to about 0.6 to 0.9 of its 2 m cell, so the fit must change too. A dark rock skirt could come sooner | `Code/Editor/GreyboxBuilder.cs:342-389` (spread at `:382`); `RockVariety.cs:26-75`. [In play](screenshots/review-opus56-mine-tray-in-void.jpg) | Live, Shots | yes | L, skirt M |
| RC-7 | major | **Enemies walk straight through the front line**, and running past a fighter never triggers a reaction | `Code/Game/Combat/Actions/MoveActions.cs:121-140`. Archives: Reactive Strike, Tumble Through | Engine | yes | M-L; the reaction alone M |
| UA-5 | major | Hovering a target shows the odds for Strikes only, never for spells or skill actions | `CombatController.cs:823-843` | Live | yes | M |
| CR-4 | minor | Vance lacks the wizard's daily extra spell; two wizard theses do nothing (players can't pick wizard yet) | `Code/Game/Spells/Spellcaster.cs:360,412` | Engine | yes | S-M |
| CR-8 | minor | **174 descriptions share 14 or more words in a row with the Archives text**, mostly rules wording. It breaks our own rule, so clean it before any public release. 33 of them matter at levels 1 to 3 | Word-run comparison of all descriptions | Engine | yes | S for the 33, M for all |
| CR-10 | minor | Some bloodlines and domains give a focus spell that isn't built | `Spellcaster.cs:775-777` | Engine | - | S to label, M |
| CR-11 | minor | Sorcerers know one spell too many at each rank | `Data/Classes/class.sorcerer.json:44-50` | Engine | yes | S |
| CR-12 | minor | Spontaneous casters can't swap a spell when they level up | `LevelUpPlan.Choices.cs` | Traced | - | M |
| CR-13 | minor | Feat requirements written as text always count as met | `Code/Game/Characters/FeatRules.cs:93-130` | Traced | - | S |
| CR-15 | minor | Critical specialisation is promised from level 5 and doesn't exist | No code for it | Traced | - | M |
| CR-16 | polish | Some feats are offered that can't be completed or do nothing | Level 3 options | Engine | - | S |
| RC-10 | minor | Sickened has no way out, and two conditions describe rules that aren't there | `Data/Conditions/condition.sickened.json` | Traced | - | M |
| RC-11 | minor | A spell lost to a failed check doesn't use its slot | `Encounter.cs:311` | Engine | - | S |
| RC-12 | minor | Dropping from your own critical failure gives dying 1, not 2 | `SpellResolver.cs:650-657`. Archives rules 2324 | Engine | yes | S |
| RC-14 | minor | Creatures immune to fear can be frightened | `SkillActions.cs:54-84` | Engine | - | S |
| RC-15 | minor | Range penalties don't add up with others; monsters' special attacks ignore concealment | `StrikeAction.cs:254`; `CreatureActions.cs:67` | Engine | yes | S |
| RC-16 | polish | Shield Block breaks a shield without asking | `CharacterSheetView.cs:222-232` | Traced | - | S-M |
| VC-2 | minor | Weak creatures keep their full disease difficulty: the opening rats use 14, not 12 | `Code/Game/Combat/CreatureAdjuster.cs`. Archives rules 3265 | Engine | - | S |
| CB-9 | minor | Summoned creatures may stay after a fight | `CombatController.cs:616` | Suspected | - | S, with CB-8 |
| CB-17 | minor | Esc throws away a level-up in progress without asking | `PartyScreens.cs:281-313` | Traced | - | S-M |
| CB-19 | minor | Haggling resets when the shop is reopened | `PartyScreens.cs:623` | Traced | - | S |
| CB-20 | minor | A list of townsfolk is never emptied between areas: a possible cause of slow memory growth | `Code/Unity/World/CrowdPlaces.cs:136` | Suspected | - | S |
| CB-21 | polish | Light and area checks search the whole scene each time | `ExplorationController.cs:101-146` | Traced | - | S |
| AS-8 | minor | "Its data is kept" isn't true for everything if content is missing | `SaveReader.cs` | Engine | - | M |
| AS-9 | minor | Lock-picking progress carries over into other games | `Code/Game/Sneaking/Crime.cs:131` | Traced | - | S |
| AS-11 | minor | **A DLC area couldn't be saved in** (architecture rule 8). Needed before the first DLC | `SaveService.cs:39,164` | Traced | yes | S |
| AS-12 | minor | This chapter's ending is written into engine code (rules 2 and 8) | `Code/Game/Story/StoryEnding.cs` | Traced | - | M |
| AS-13 | polish | Nothing stops the Game code from using Unity by accident | `Crpg.Game.asmdef` | Traced | - | S |
| AS-14 | polish | Three test launch flags work without `-dev`. No debug screens leak to players | Smoke, soak and perf tests | Traced | - | S |
| AS-17 | minor | Real clicks and keys aren't part of the regular test run | `docs/qa-0.1.10.md:34` | Traced | - | M |
| AS-18 | polish | A few tests check a copy of the code instead of what it does | `PlaytestSixTests:429` and others | Traced | - | S |
| SW-5 | minor | Most speakers share the same clipped rhythm: about five words a sentence | Measured over 3,606 lines | Engine (measured) | yes | L |
| SW-6 | minor | The ending is a list of facts, with nothing on Vance, the miners or several families | `StoryEnding.cs` | Traced | yes | M |
| SW-17 | minor | Vance's notes mention a companion he never had | `readable.vance-notes` | Traced | - | S |
| SW-19 | polish | The claimants at the council can't be questioned | `M7.yarn:80-87` | Traced | yes | M |
| SW-21 | minor | Prices and coin names contradict the setting document | `AskAbout.yarn:1572-1575,2515` | Traced | - | S |
| SW-22 | polish | "Ask about X" labels instead of the hero speaking | `AskAbout.yarn` | Traced | - | M |
| SW-23 | polish | British and American spelling are still mixed | "center", "color" and others | Traced | - | S |
| SW-25 | polish | Eleven herb spots share one line | `Activities.yarn` | Traced | - | S |
| SW-13 | polish | Tobs's night has two versions; one linking line fixes it | `M5.yarn:173`; `C2_Tobs.yarn:12` | Traced | yes | S |
| SW-20 | polish | One line about where Harrow stays is loose | `C1_Wren.yarn:25,43` | Traced | yes | S |
| SL-14 | polish | Vance's approval for agreeing at once is lost | `M4.yarn:44` | Traced | yes | S |
| SL-18 | polish | Saying "not now" to one rite holds up Tobin's other quest | `M4.yarn:283-285` | Traced | yes | S |
| SL-19 | minor | The Quiet Sleep can become impossible to finish in a narrow case | `M2.yarn:218-247` | Traced | - | S |
| SL-21 | polish | Rook may mention a hearing that didn't happen | `M7.yarn:620,658` | Traced | yes | S |
| SL-22 | minor | A side quest gift assumes another quest was started | `S5_WitchAtTheWoodsEdge.yarn:104` | Traced | - | S |
| SL-24 | minor | **Most side quest outcomes are never mentioned again.** At least ten flags are set and never read | For example `m4-harrow-whispered`, `s1-tarrow-compact` | Traced | yes | M |
| SL-25 | polish | Evidence stays in your pack after you hand it over; two small loose ends | `M7.yarn`; `Camp.yarn:88` | Traced | yes | S |
| N-6 | polish | One topic label is wrong | `AskAbout.yarn:2673` | Traced | - | S |
| N-7 | polish | The fiddle plays after the fiddler has left | `Activities.yarn:882` | Traced | - | S |
| UA-7 | minor | Combat text is small at 1080p (14 px) | `UI/Styles/crpg.uss` | Traced | - | S-M |
| UA-8 | minor | Creation gives newcomers no starting point among 24 classes. A "Start here" line on Quick Start is a cheap first step | `Code/UI/Creation/CreationView.cs` | Live | - | S, then M |
| UA-10 | minor | Defeat doesn't explain itself, and may offer another hero's save | `CombatHudView.cs:1264-1279` | Traced | - | S-M |
| UA-12 | minor | One hit sound for all weapons, one cast sound for all spells | `CombatFeedback.cs:150-155` | Traced | - | M |
| UA-14 | minor | Music restarts from the top after every fight | `AudioDirector.cs:392-425` | Traced | - | S-M |
| UA-16 | minor | Possible clicks where six background sounds loop | Measured jumps; needs a listen | Suspected | - | S |
| UA-17 | minor | Ultrawide screens may cramp the interface | `CrpgPanelSettings.asset:27-29` | Suspected | - | S |
| UA-18 | minor | No gamepad, no switch for edge scrolling or screen flashes | `GameInput.cs:53-70` | Traced | - | S for switches, L gamepad |
| UA-22 | polish | End Turn doesn't warn about unused actions. I lost three that way | `CombatController.cs:531-538` | Live | - | S |
| P43 | minor | Long walks through empty, repeated scrub with no path | The Upper Workings corridors too, walked four times for one chapter. Manor to camp, about 2.5 minutes. [Picture](screenshots/review-opus56-empty-scrub.jpg) | Live | - | M |
| P44 | minor | Wren speaks before she is on screen, then appears behind the hero | Hiring her at the camp | Live | - | S |
| P19 | minor | The climb out of the mine is told in text while the hero stands in the pit | End of the opening | Live | - | M |
| SIM-1 | minor | **The two last fights may be too hard at level 3.** A full party won 24 to 54% of simulated fights. The simulated heroes never heal or use hero points, so real players will do better. Play these by hand before changing any number, and only after CB-1 is fixed | `encounter.breach-vigil-final`, `encounter.breach-touched-horror`. [Simulation](#fight-simulation) | Suspected | - | S |
| P79 | minor | The Upper Workings send you through the same long, empty corridors about four times. A shortcut from each finished wing would help | Upper Workings | Live | - | M |
| P56 | minor | Clicking a far container says "Move closer" instead of walking there | Chests | Live | - | S |
| P103 | minor | Winning a fight and gaining a level have no flourish: a small box, and the sheet reopening | Judged from the picture; I can't hear sound | Live | - | M |
| P73 | minor | People stand in the open while the text traps them: four miners "behind the rockfall", one with a broken leg on their feet, Tobs "pinned" beside two slabs | Upper Workings | Live | - | M |
| P98 | polish | Asking Tobs to teach you gets one line and nothing else | `Dialogue/Companions/C2_Tobs.yarn` | Live | - | S |
| P110 | polish | Solid colour blocks behind the turn-order portraits look like placeholders; Bless shows nothing while it lasts; a slime stood halfway through a crate | Deep Works | Live | - | S-M |
| P27 | polish | Town map labels print over each other | Around the chapel | Live | - | S |
| LS-7 | minor | The edge of the world still shows in places | Map edge, chapel | Shots | - | S-M |
| LS-8 | minor | Lighting is flat; noon and dusk look alike in many places, and story subjects stand in the dark | Slice pictures | Shots | - | M |
| LS-9 | minor | Large empty floors with evenly scattered clutter | Slice pictures | Shots | - | M |
| LS-10 | minor | Ground textures clash and end on hard lines | Slice pictures | Shots | - | S-M |
| LS-11 | minor | The river reads as smoke | Slice pictures | Shots | - | M |
| LA-4 | minor | Most rooms never have anyone in them | `Interiors.cs` spots unused | Traced | yes | M |
| LA-9 | minor | Water at the Burnt Mill and in the Deep Works is a flat sheet | `BurntMill.cs:46,53`; `Mine.cs:190` | Shots | - | M |
| LA-11 | minor | Holly, hawthorn, yew and apple are other models standing in | `DellValley.cs:684-1223` | Shots | - | M |
| LA-12 | minor | Lady Thorne's banner flies for three different groups | `Silverdell.cs:96,331` | Shots | - | S |
| LA-14 | polish | See-through dots where nothing seems hidden | Dellwood, camp | Suspected | - | S |
| PF-1 | minor | **The first launch after a break takes 17 to 24 seconds**, most of it with nothing on screen, so it looks as if the game didn't start. Later launches take 5 | 24.0, 21.2 and 22.5 s to the first scene, against 4.9 to 5.5 s in six others. The time passes before the engine's first log line. Cause not proven; a virus scan or a cold disk cache would fit | Live (cause suspected) | - | M |
| PF-2 | minor | Silverdell still has single slow frames | On High at 3200×2000, one frame of 82 ms in one of two runs, 76 ms of it in game scripts. Otherwise the worst was 28 ms | Live | - | M |
| PF-3 | minor | Unity's own memory count creeps up in a long session | About 18 MB an hour from minute 22 to 45, comparing each area with itself. Reserved memory, GC heap and the process's private memory stayed level. A longer run is needed to tell a leak from settling | Live | - | M |
| PF-4 | polish | Log noise hides real problems: animals registered with two LOD groups, and "no valid NavMesh" for agents | Any player log on arriving in Silverdell | Live | - | S |
| PF-5 | polish | The memory test reports the working set as 0 MB, so half of its verdict is blank | `docs/perf/ff17-soak.md` and this run; Windows showed about 2,680 MB | Live | - | S |
| PF-6 | polish | The game ignores `-screen-width` and `-screen-height`: it applies its saved size, which is the full desktop at first. Frame-rate runs can measure the wrong size without anyone noticing | `Code/Unity/Settings/OptionsService.cs:99-103` | Live | - | S |

## The gap to the best commercial games

The comparison is with Owlcat's Pathfinder games, Baldur's Gate 3 and Pillars of Eternity. These are my judgements, except where a number is given.

| Area | Distance from that bar |
|---|---|
| Rules accuracy | Close |
| Rules the engine applies | One clear step below |
| Story and text | One step below; two in the last hour |
| Play feel | One to two steps below |
| Interface | One step below |
| Models | Two steps below |
| Lighting | Two steps below |
| Animation | Two steps below or more |
| Sound | Can't be placed without a listen; the mix has measured faults |
| Performance | Close |

### Rules
- **Now:** the numbers are more accurate than in most video games. But walls don't stop spells, bodies don't block, enemies all behave alike, and creation offers many choices that do nothing.
- **Better looks like:** fewer options, all of them true. In the best games, whatever the creation screen says is what happens.
- **What closes most of it:** one "not working yet" label shown on every kind of choice; finishing the launch four classes and four ancestries completely; line of sight for spells (RC-3); a front line that holds (RC-7); two or three enemy behaviours set in data.
- **Can't close here:** all 24 classes with every feat working. 1,884 of 2,047 feats aren't built. Label them or limit them.

### Story
- **Now:** a strong plot, clue trail and documents. Of what I played, the Mark's night visit is the best scene. Of what I read, Rook's questioning, the Night Before and Tobs taking the tags to the families are. The last hour is rushed, and the town mostly doesn't know what you did.
- **Better looks like:** the quest giver has something new to say after each chapter, the dead stay dead, and the ending shows what became of people.
- **What closes most of it:** stage the finale and move the council to the next day (SW-1, SW-2); one rule for who is where and alive (SL-1); a new line per chapter for Lady Thorne, Tobin, Brunna, Rook and Hale; six to ten short ending slides (SW-6); a voice pass on Vance and Vane first.
- **Can't close here:** full voice acting, close-up performances, and the amount of branching a full writing team produces.

### Play feel
- **Now:** movement, the combat log, hero point prompts and the first fight are clear and fair. Trust is what breaks: saves, pause, XP, hit chances and clicks on people don't always do what they say. See [Is it fun?](#is-it-fun).
- **Better looks like:** you can save, load, pause and click anywhere without thinking about it.
- **What closes most of it:** the "before 0.1.11" progress and fight fixes. Two causes sit behind most of them: hero objects are rebuilt on any change, even in the middle of ending a fight; and no single place knows whether the game is fighting, talking, travelling or paused.
- **Can't close here:** hundreds of hours of play by strangers on different PCs. A few friends who have never seen the game would help more than any test.

### Interface
- **Now:** most of what a commercial game has is there: log, map, journal, compass, tips, load screen. The last step to the player is weak: hints that leave too soon, a marker that drops out, odds for only half the actions, small combat text.
- **Better looks like:** the current objective is always on screen in words, and every targeted action shows its chance.
- **What closes most of it:** UA-2 plus a one-line objective by the compass; UA-5; a "good first class" group and Suggest button in creation; larger combat text.
- **Can't close here:** gamepad support without a long project.

### Models
- **Now:** a few pieces are good (the mill, market stalls, manor, wagon, forge, newer characters). Many scenes hold grey boxes, stretched rocks and creatures built from spheres. 46 of my 282 area scores are 1 out of 5.
- **Better looks like:** one clear subject on each screen, and nothing on screen that looks unfinished.
- **What closes most of it:** remove the placeholders and misplaced pieces first (mostly small jobs), then replace the worst models below, then give the mine real walls.
- **Can't close here:** unique hand-sculpted bosses and hero pieces for every area without bought or commissioned art. A steady 3 with some 4s at story spots is realistic. An average of 4 isn't.

### Animation
- **Now:** judged only from my play and from stills, so this is the least certain section. People pop in and out instead of walking, the hero slides from the cot to standing in one cut, and nobody carries the wounded man the text says you carry.
- **Better looks like:** people arrive and leave on foot, and the camera shows whoever is speaking.
- **What closes most of it:** walk-on and walk-off for people in story scenes; the camera framing the speaker; two or three key moments staged instead of narrated (the climb out, Wren joining).
- **Can't close here:** hand-made character animation and facial acting.

### Lighting
- **Now:** the camp at dusk, the chapel and the Breach have real mood. Elsewhere noon and dusk look the same, the mine is one blue-grey murk, and story subjects often stand outside the light.
- **Better looks like:** the light tells you where to look.
- **What closes most of it:** light the subject of each room first; copy the lantern group from the trapped miners' scene to the other mine rooms; fix the dusk window cards.
- **Can't close here:** hand-lit scenes throughout.

### Sound
- **Now:** **nobody has listened to the new sounds, me included.** I measured files and read code. No files are missing or damaged. The mine music is nearly silent, one tavern track too, and one hit sound serves every weapon.
- **Better looks like:** fights raise the energy, and a mace doesn't sound like a sword.
- **What closes most of it:** level the store-bought tracks (UA-3, UA-4), fix the master slider (UA-6), then **an hour of you listening**, starting in the mine, the tavern and a fight. Then sounds per weapon type.
- **Can't close here:** voice acting, a score that changes with the action, and judging a mix without ears.

### Performance
- **Now:** speed is a strength. Measured on this laptop (RTX 4050), noon, party of four, two runs of every area:

| | Average fps by area | Slowest 1% of frames, worst area |
|---|---|---|
| Medium, 1920×1080 | 144 to 365 | 74 (Silverdell) |
| High, 1920×1080 | 124 to 331 | 55 (Silverdell) |
| Medium, 3200×2000 | 104 to 180 | 59 (Silverdell) |
| High, 3200×2000 | 81 to 159 | 33 (Silverdell, one run of two; 48 in the other) |

  Your bar is 60 fps on Medium. Every average clears it, even at the laptop's full resolution. Moving between areas took 2.2 seconds or less, 17 times out of 17. A 45-minute tour logged no errors. The older frame-rate notes used other times of day and places, so I haven't claimed a trend.
- **Better looks like:** something on screen within two or three seconds of a double-click, and no single frame long enough to notice.
- **What closes most of it:** find out what the first launch waits for (PF-1), then the Silverdell frames (PF-2).
- **Can't close here:** proof on other PCs. One laptop was measured.

## Worst-looking models

Seen at game distance. "Placement" means the model is usable but used wrongly. The full list of 30, with paths and causes, went to the Art Pass session.

| # | Model | What's wrong | Picture |
|---|---|---|---|
| 1 | Mine wall rocks (`rock_wall_a/b/c` and swaps) | Upright stretched stones with empty dark between them. In every mine scene | [see](screenshots/review-opus56-model-rock-walls.jpg) |
| 2 | Last boss, `touched_horror` | Smooth grey capsules and pipe legs; no head and no threat | [see](screenshots/review-opus56-model-touched-horror.jpg) |
| 3 | `giant-centipede` (also the crawler and sluggard) | A string of pale balls with wire legs. One of the first enemies | [see](screenshots/review-opus56-model-centipede.jpg) |
| 4 | "Holly", `scrub-bush` and `scrub-bush-gnarled` | Balls stuck together, no leaves. The most repeated bad model | [see](screenshots/review-opus56-model-scrub-bush.jpg) |
| 5 | `road-wooden-footbridge` | Placement: lies along the river, planks giant beside people | [see](screenshots/review-opus56-model-footbridge.jpg) |
| 6 | Mine mouth | A black box for a tunnel, with a plain post frame | [see](screenshots/review-opus56-model-mine-mouth.jpg) |
| 7 | "Fallen Prop" and "Bedroll" | Bare coloured boxes at Tobs's rescue | [see](screenshots/review-opus56-model-fallen-prop.jpg) |
| 8 | Fresh graves | Brown boxes at an emotional moment | [see](screenshots/review-opus56-model-fresh-grave.jpg) |
| 9 | "Hawthorn", `tree-moor-thorn-01/02` | Rock slabs on sticks | [see](screenshots/review-opus56-model-hawthorn.jpg) |
| 10 | `collapse_pile` | A smooth brown dome with round stones, for the cave-in that traps you | [see](screenshots/review-opus56-model-collapse-pile.jpg) |
| 11 | "Yew", `tree-pine-01/02` | A crumpled cone with smeared texture | [see](screenshots/review-opus56-model-yew.jpg) |
| 12 | `moor-drystone-wall` | Reads as toy castle battlements round a graveyard | [see](screenshots/review-opus56-model-drystone-wall.jpg) |
| 13 | Ground cover (`gc_weeds`, `gc_grass_dry`) | Knee-high tufts, evenly sown even on trodden ground. The most-seen model in town | [see](screenshots/review-opus56-model-ground-cover.jpg) |
| 14 | "Miner by the Fire" | Pale, faceted and stiff. The first person the player sees | [see](screenshots/review-opus56-model-miner-by-fire.jpg) |

## Good, and worth keeping

- **Rules numbers.** About 4,000 scripted comparisons with the Archives found no wrong level, price, damage die or rank in feats, spells, items, class features or the six creatures checked.
- **The first fights** and their tuning, and the hint before them.
- **The combat log.** Few commercial games show the maths this clearly.
- **Save files on disk:** written safely, recovered after a crash, five rotating autosaves.
- **No dead ends in the quest leads:** a failed check always leaves another way, and the "before the council" card says what unfinished quests are worth.
- **Writing:** Blackwood's letters, Rook asking the same question twice, Tobs's jokes between the rats, small griefs such as the lamp roll and Pip's copybook. [Lady Thorne's scene](screenshots/review-opus56-good-lady-thorne.jpg) is well framed too.
- **Choices that notice who you are:** class and background options and topics.
- **Places with real mood:** [the Grey Company camp](screenshots/review-opus56-good-camp.jpg), [the chapel](screenshots/review-opus56-good-chapel.jpg) and [the Breach](screenshots/review-opus56-good-breach.jpg).
- **Architecture:** the rules engine has no Unity in it, content IDs have stayed permanent, classes level to 20 from data alone, and there is one standing system and one flag store.
- **Content rules hold where checked:** no romance, sexual content or gore, no Paizo names shown, and the Prisoner's true name appears only in tests that forbid it.
- **The tests for rules and data.** When I broke the code on purpose 70 times, they caught 52. The gaps are saves around story scenes, loading at awkward moments, and real clicks.

## Test runs for this review

Every suite ran unfiltered, from the working copy as it stood.

| Run | Result |
|---|---|
| EditMode | **Ours: 3,012 passed, 0 failed, 3 skipped.** Another 22 tests that came with third-party packages failed |
| PlayMode, on a quiet PC | **Ours: 284 passed, 0 failed, 83 skipped.** Third-party: 65 passed. 22 minutes |
| PlayMode, while I was playing | Ours: 283 passed, 1 failed (`PT2SceneTests.ArrivingThroughADoor_WalksIn_AndTheNameShows`), 83 skipped. It passed on the quiet PC, so the test is sensitive to load. One third-party test failed too and also passed the second time |
| Release smoke test | **Failed 4 of 4**, always at the mine gate. The test is out of date, not the game (T-2) |
| Frame-rate tours | Four, two per resolution. All clear 60 on average (see Performance) |
| 45-minute memory run | No errors. A small climb in Unity's own memory count (PF-3) |
| Saves from 0.1.6 to 0.1.9 | Load in the EditMode tests. 0.1.10 has no such test (AS-10) |

Afterwards I compared 453 files that already had uncommitted edits with checksums taken before I started. All were identical.

**Two things my runs changed outside the project.** Both are in your real game folder, `AppData/LocalLow/Roy Games/CRPG`:
- The EditMode run saved over your `options.json` at 18:46 (T-1). The settings in it look normal, but I had no earlier copy to compare. Please check your volume, graphics and key settings once.
- Test runs and release launches wrote Unity's own files there: a test results file and analytics files (UA-19). Your saves weren't touched.

### Fight simulation

150 fights per class and row, through the game's own combat engine at Normal difficulty, with quick-start heroes (fighter, rogue, sorcerer, cleric) and the real companions. Read it as a comparison between fights, not as real win rates. Everyone fights in full light, positions are simple, and heroes never heal, use hero points or retreat. A few fights that reached a stalemate count as not won.

| Fight | Party | Wins, by class | Someone goes down |
|---|---|---|---|
| Vermin nest | Hero and Wren | 91 to 99% | 6 to 50% |
| Vermin nest | Hero alone | fighter 95%, rogue 47%, casters 3 to 4% | 5 to 97% |
| Saboteurs | Hero and Wren | 51 to 87% | 29 to 79% |
| Saboteurs | With Tobs | 81 to 93% | 34 to 69% |
| Flooded gallery | Four | 100% | 1 to 21% |
| Banner patrol | Four | 99 to 100% | 4 to 35% |
| Banner hideout | Four, all level 2 | 65 to 91% | 50 to 89% |
| Banner hideout | Four, **companions still level 1 (CB-1)** | **32 to 75%** | 69 to 97% |
| Burnt Mill | Four, all level 2 | 79 to 95% | 41 to 85% |
| Burnt Mill | Four, **companions still level 1 (CB-1)** | **46 to 83%** | 65 to 93% |
| Breach, touched | Four | 95 to 99% | 27 to 66% |
| Breach, vigil (last fights) | Four | 24 to 44% | 93 to 99% |
| Breach, touched horror (last fights) | Four | 35 to 54% | 96 to 99% |

So the difficulty jumps sharply at the end of the story, and a fighter has an easier game throughout than a sorcerer or cleric. Fix the XP before touching any fight's numbers.

## What I couldn't check

- **Sound:** nobody listened. Everything about sound is measured or read.
- **Not played by hand:** any class but sorcerer, Rook, the laundry and counting-house leads, the Deep Works after its first fight, the Burnt Mill, side quests, the Night Before, the council and the ending. I reached the Breach through a prepared save. Those parts were reviewed in script and code only, and the counts of "Traced" findings reflect that.
- **CB-3** (torch in the rain) wasn't tried in the running game.
- **Animation, water movement and flicker:** the scores come from stills.
- **Real difficulty after the first Deep Works fight:** simulated only, by heroes who fight simply.
- **Levels 4 to 20** beyond automatic levelling.
- **32 of 38 creatures** are renamed or original, so there was nothing to compare them with.
- **Ultrawide, 4K and other PCs:** one laptop only, mostly at 1080p or in a window.
- Findings with a dash under "2nd" were not checked by a second reader.

### Checked and dropped
These looked like faults and weren't: the two opening rats can't join one fight; a "dead" strip on the right of the screen was another window lying over the game; Hester Coombs isn't blocked by a door; creation does hide unbuilt feats and spells in most places.

## Appendix: my look scores

Scored from the project's captured pictures, noon and dusk together, before I opened any earlier score. 1 is broken, 3 is acceptable, 4 is a shipped commercial scene. Columns: ground, composition, props, light, atmosphere, water, characters.

### The 24 slice spots

| Spot | Grd | Comp | Prop | Light | Atm | Wat | Char | Mine | Project's | Worst thing |
|---|---|---|---|---|---|---|---|---|---|---|
| opening-campfire | 2 | 3 | 2 | 3 | 2 | - | 2 | **2.33** | 3.00 | Flat empty mud fills two thirds of the view; barrel's shadow is detached from it; miner has a pale, faceted body and stiff arms |
| opening-headframe | 2 | 2 | 2 | 2 | 2 | - | 2 | **2.00** | 3.00 | Mine mouth is a plain black box with a paper sign floating in it; warm-brown murk, noon and dusk the same |
| opening-adit | 2 | 2 | 1 | 2 | 1 | - | - | **1.60** | 3.00 | "Walls" are separate upright sausage boulders on a floor strip in a navy void |
| opening-face | 2 | 1 | 2 | 2 | 1 | - | - | **1.60** | 2.60 | No subject: an empty floor, two loud tiled textures; floor slab edge cut against void |
| opening-gallery | 2 | 2 | 2 | 2 | 1 | - | - | **1.80** | 2.60 | Dark empty floor; cave-in is a smooth brown dome studded with potato boulders |
| upper-entrance | 2 | 3 | 3 | 3 | 2 | - | 2 | **2.50** | 3.00 | Open floor in the middle, bright grey-blue slab bottom left, boots and weapons rendered flat yellow |
| upper-collapsed | 2 | 2 | 2 | 2 | 2 | - | 1 | **1.83** | 3.00 | Centipede is a row of pale spheres; rats are unreadable; the collapse does not read as one |
| upper-saboteurs | 2 | 2 | 2 | 2 | 2 | - | 2 | **2.00** | 2.60 | Two identical ghostly enemies in the dark centre; two blank cream boards standing on the floor |
| upper-tobs | 2 | 2 | 1 | 2 | 1 | - | 2 | **1.67** | 3.00 | Two untextured slabs (grey box) in the centre of a story scene; Tob nearly invisible |
| upper-trapped-miners | 2 | 3 | 2 | 3 | 2 | - | 3 | **2.50** | 3.17 | Rock posts and void behind; two of four miners share model and pose; floor empty |
| chapel-nave | 3 | 3 | 2 | 3 | 2 | - | 2 | **2.50** | 3.17 | Eight identical cots in two lines; clutter dotted evenly; light shaft starts in mid-air beside the window; ghostly see-through people |
| chapel-altar | 3 | 3 | 3 | 3 | 2 | - | 3 | **2.83** | 3.50 | Objects dropped singly on clean floor; repeated plaster-patch stamp; candles have no flames |
| silverdell-green | 2 | 2 | 3 | 2 | 2 | - | 2 | **2.17** | 3.17 | Huge screen-door dither patch over the centre; knee-high weed carpet on a village green |
| silverdell-gate-street | 3 | 3 | 3 | 2 | 3 | - | 3 | **2.83** | 3.00 | Dusk windows are blank cream cards; wide empty street |
| silverdell-market-rows | 3 | 3 | 4 | 3 | 3 | - | 3 | **3.17** | 3.67 | Dithered seventh stall; mud patches with a worm-like pattern; no sellers or buyers at stalls |
| silverdell-lucky-strike-outside | 3 | 3 | 3 | 2 | 3 | - | 2 | **2.67** | 3.50 | Dusk "windows" float across porch railings; people crowd and overlap; hitching rail barely fits the horse |
| silverdell-lucky-strike-inside | 1 | 2 | 2 | 2 | 1 | - | 2 | **1.67** | 3.33 | Grass and hills show through where walls should be; dither over everything; lantern hangs from nothing; twin barkeepers |
| silverdell-chapel-yard | 2 | 3 | 3 | 3 | 3 | - | 3 | **2.83** | 3.50 | Cobbles are a hard-edged blob on grass; weed carpet up to the walls; blank sheet floating in the grass |
| silverdell-mill | 3 | 4 | 3 | 3 | 3 | 2 | 2 | **2.86** | 3.14 | Bare grey block under the wheel; dusk window cards; hard white foam blobs |
| silverdell-footbridge | 3 | 3 | 1 | 3 | 3 | 2 | 3 | **2.57** | 3.17 | Bridge lies ALONG the stream; both ends stop over water |
| silverdell-river-north | 2 | 2 | 1 | 3 | 3 | 2 | - | **2.17** | 3.00 | Same bridge, same fault; castle battlements used as a graveyard wall |
| silverdell-tailings | 2 | 2 | 2 | 3 | 2 | 2 | - | **2.17** | 2.50 | Contour-map stripes on the banks; brown conifer covers a third of the frame |
| silverdell-map-edge | 2 | 2 | 2 | 2 | 1 | 2 | - | **1.83** | 3.00 | Backdrop wall visible bottom left as a flat yellow sheet; black, blobby oak crowns |
| silverdell-mine-gate | 3 | 3 | 2 | 3 | 3 | - | 2 | **2.67** | 3.00 | Mine mouth is a black rectangle with a plain red-brown box post; ore on a grey box table |

The largest gap is inside the Lucky Strike (1.67 against 3.33). The project's note says the room is right now. In both pictures grass shows where the walls should be.

### The 51 area spots

The project scored these areas as a whole from contact sheets, so only area averages can be compared.

| Area | Spots | Mine | Project's |
|---|---|---|---|
| Dellwood | 5 | 2.2 | 3.2 |
| Reed's Hollow | 2 | 1.9 | 2.8 |
| Rest of the Dell | 10 | 2.0 | 2.8 |
| Breach | 4 | 2.3 | 3.0 |
| Deep Works | 4 | 1.9 | 2.5 |
| Grey Company camp | 3 | 2.8 | 3.3 |
| Interiors | 20 | 1.8 | 2.2 |
| Burnt Mill | 3 | 2.2 | 2.5 |
| **All** | **51** | **2.0** | **2.6** |

| Spot | Grd | Comp | Prop | Light | Atm | Wat | Char | Avg | Worst thing | Best thing |
|---|---|---|---|---|---|---|---|---|---|---|
| dellwood-holloway | 2 | 2 | 2 | 2 | 2 | 2 | 2 | 2.00 | Dither cut-out left on the party and ground by a see-through tree nobody can see; red-spike grass at even spacing; dirt fork as flat fill | The footbridge, and the mossy log with leaf drift |
| dellwood-hoar-stone | 2 | 2 | 2 | 2 | 2 | - | - | 2.00 | The landmark is a smooth grey capsule about 200 px high in an evenly sown lawn; no clearing, no wood in view | The offerings idea (bowl, candle dish) |
| dellwood-clearspring | 2 | 3 | 2 | 2 | 2 | 2 | - | 2.17 | Lumpy "broccoli" bushes, one with its lobes visibly apart; brook is a see-through sheet over the same grass texture with smeared foam | Diagonal brook gives the only real composition in the wood |
| dellwood-charcoal-hearth | 2 | 2 | 2 | 2 | 2 | 2 | - | 2.00 | The focal charcoal stack is a 60 px pile of black balls; stump stands on its roots above ground; no smoke, no turf clamp | Burnt-ground layer blends well into the path |
| dellwood-holloway-south | 3 | 3 | 2 | 3 | 3 | 2 | - | 2.67 | Grey and dark-green lobe bushes beside the real trees; bank is only a smooth dirt slope | Sunken path with dappled shade: best view in the wood |
| reeds-hollow-approach | 2 | 2 | 1 | 2 | 2 | 2 | - | 1.83 | The "dark holly screen" is four boulder-like bushes standing in the open, one mid-path; hut not in view | Beech and birch trunks, tree shadow on the path |
| reeds-hollow-hut | 2 | 2 | 2 | 2 | 2 | - | - | 2.00 | Elsa Reed is not visible; the hut is a plain brown slab roof seen from above; giant sacks as big as the hut's side; grass sown to the walls | The sacks are at least well modelled |
| dell-graveyard | 2 | 2 | 1 | 2 | 2 | 2 | - | 1.83 | Six "fresh mounds" are untextured flat brown boxes; the yew is a low-poly crumpled cone; toy castle wall segments with gaps | Layout reads as a graveyard; lamp glow at the lychgate |
| dell-lychgate | 2 | 1 | 2 | 2 | 2 | - | - | 1.80 | A tree sits exactly on the lychgate: the spot's subject and its lamp are hidden | Leaf patches at the wall foot |
| dell-manor | 2 | 3 | 2 | 2 | 2 | - | 3 | 2.33 | At dusk blank yellow window cards hang in the air beside the house; lady's yard is wild meadow with a chest and strongbox lying in it | The manor front itself: slate, timber, stone, porch |
| dell-counting-house | 2 | 3 | 2 | 2 | 2 | - | 3 | 2.33 | A blank cream slab floats by the house; dusk window cards poke out past the wall corner; a plain brown box as lectern | Slate porch and house corner, good materials |
| dell-strips | 2 | 2 | 2 | 2 | 3 | - | - | 2.20 | Stubble dots on a perfect grid on flat colour; no furrows or ridges on "fresh ploughing"; edges ruler-straight | Crows on the plough, haze over the wood edge |
| dell-orchard | 2 | 2 | 2 | 2 | 3 | - | - | 2.20 | Orchard is the oak model with 20 cm leaves turned almost black; no fruit, press unreadable; dusk is mud-dark | Leaf patches under each tree |
| dell-farms | 2 | 2 | 1 | 2 | 2 | - | 2 | 1.83 | Roof studded with evenly spaced loose rocks fills the frame; empty pound; no yard, track or door in view | The post-and-rail pound fence |
| dell-road-south | 2 | 2 | 1 | 2 | 2 | - | - | 1.80 | Hawthorns are green rock slabs on sticks, eight copies; beehive hut and ring pen look like toy bricks; bald tiled turf | Overturned cart with spilled sacks tells a story |
| dell-lamp-room | 2 | 1 | 1 | 2 | 2 | - | - | 1.60 | Two lit buckets sit on the thatch roof; stretched-texture boulder with holes in it; a chimney with a black lid; "stone" room is timber | Thatch courses and ridge roll |
| dell-mine-hill | 3 | 2 | 2 | 3 | 2 | - | - | 2.40 | Rubble is stacks of identical grey boxes; boulders have open torn tops; no adits visible | Terrain shape and gravel-to-rock blend, best ground outdoors |
| camp-fire | 3 | 3 | 3 | 3 | 3 | - | 2 | 2.83 | Fire sits on the cook, whose leg is in the flames; noon fire is orange haze without flame; second pot tripod with no fire; horses merged | Tents, bedrolls, fire pool at dusk |
| camp-captain | 3 | 3 | 3 | 2 | 2 | - | 3 | 2.67 | Banner symbol is broken white triangles, and it is Thorne's banner; a blank yellow window card pasted on the shed at dusk | The covered wagon and the two walking mercenaries |
| camp-wide | 3 | 3 | 3 | 3 | 3 | - | 3 | 3.00 | Tent dithers to a black mesh rectangle beside the party; even grass all round | Reads as a camp at a glance; best outdoor spot |
| burnt-mill-road | 2 | 3 | 3 | 2 | 2 | 1 | 3 | 2.29 | Water is a flat navy plane with a razor edge; party walks a bare, rutless road | Density of story props: cart, wheel, milestone, shrine |
| burnt-mill-camp | 2 | 3 | 2 | 3 | 2 | 1 | 2 | 2.14 | A plain orange box with corner posts is the toll crate; camp-fire has almost no flame; sergeant alone and pasted-looking red flag behind | Fire ring and pot, lit rubble |
| burnt-mill-mill | 2 | 3 | 2 | 3 | 2 | 1 | - | 2.17 | Unburnt pale mill wheel stands through the floor inside the ruin and turns; blue water polygons cut into grass; one plain black beam | Charred wall and chimney: a real focal ruin |
| interior-smithy | 1 | 3 | 3 | 3 | 2 | - | - | 2.40 | Untextured grey floor; no smith; tool rack faces out and sticks through the wall | Forge with its glow and the anvil |
| interior-hesketh | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | A shop of eight objects; flat brown floor; goods are spheres on plates; grain spilled through the wall into the void | Produce baskets give the only colour |
| interior-pratt | 1 | 1 | 2 | 2 | 2 | - | - | 1.60 | Six objects in an empty room; powder jar floats at the wall; back of the room bare | Lattice wall catching the brazier light |
| interior-pike | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | Herbalist with two herb sprigs and no drying rack; shelf turned back to camera | Table shadow play |
| interior-assay | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | Desk and shelf show their backs; three small props; no ore, no furnace | The alembic |
| interior-bakery | 1 | 3 | 3 | 2 | 2 | - | - | 2.20 | "Bake hearth" is the same house fireplace, unlit, with the light on top of it | Sacks, loaves and flour spill say bakery |
| interior-compact-hall | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | Table pushed into the hearth, chair through the table end; Thorne's green banner in the miners' hall | Long table and benches |
| interior-guardhouse | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | Table, two stools, two rolled mats: no arms, no guard | Nothing beyond the shell |
| interior-vestry | 1 | 1 | 2 | 2 | 2 | - | - | 1.60 | Unlit candles in a room "lit by candles"; same cracked farmhouse walls as every home; nothing says church | Candle stand silhouette |
| interior-chapel-stores | 1 | 1 | 2 | 1 | 2 | - | - | 1.40 | Loose props along the walls, light with no source, bare grey floor | None worth keeping |
| interior-manor-hall | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | A lady's hall is the same cracked cottage room with one bench; banner hangs outside the wall in the void | Banner colour |
| interior-manor-study | 1 | 1 | 1 | 2 | 2 | - | - | 1.40 | Empty shelf, desk facing the wall, stool behind it, cracked plaster; it is a poor cottage | None |
| interior-manor-kitchen | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | One loaf, one cabbage; no cook, no fire in the hearth; kettle floats at the wall | Table |
| interior-lucky-upstairs | 1 | 1 | 1 | 2 | 2 | - | - | 1.40 | Tavern rooms without beds or partitions: three rolled mats in a bare box | Warm brazier light |
| interior-larch-home | 1 | 3 | 3 | 2 | 2 | - | - | 2.20 | Washing line hangs through the mantel; still flat floor | The laundry line tells who lives here: best home |
| interior-thatcher-home | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | Bench runs through the table; cheese is a flat yellow disc | Hoe by the door |
| interior-coombs-home | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | "Three beds" are three rolled mats in a row; unlit hearth | Pick and lamp by the door |
| interior-gerta-stone-home | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | Candle dish on the floor; cupboard back to camera; identical shell again | Mourning-candle idea |
| interior-diggings-shack | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | Two sleeping men are not there; boomtown shack has a dressed stone plinth | Crate as table |
| interior-old-hamm-cottage | 1 | 2 | 2 | 2 | 2 | - | - | 1.80 | Same shell, same table, same hearth; no Hamm | Stool by the fire |
| deep-works-landing | 2 | 2 | 2 | 3 | 2 | 1 | 2 | 2.00 | Floor is a flat jigsaw slab floating in black, ringed by finger-like rock pillars; no walls, no roof; a black box beside the party | Lamp post pool on wet rock |
| deep-works-flooded-gallery | 1 | 1 | 1 | 1 | 1 | 1 | 2 | 1.14 | The flood is a flat navy sheet with no surface, and the "sump" is a hard rectangle of a different water lying on it | None |
| deep-works-hideout | 2 | 1 | 2 | 2 | 2 | - | 2 | 1.83 | Huge empty floor; a blank grey slab floats by the sacks; no tablet, beds or food to read as a den | Two lit figures under the lamp |
| deep-works-evidence-room | 2 | 3 | 3 | 3 | 2 | - | - | 2.60 | A blank cream board floats at the table; rock pillars around a slab in a void | Table with ledger and papers in lamp light: best mine spot |
| breach-edge | 2 | 2 | 2 | 2 | 2 | - | 2 | 2.00 | Gravel rectangle with a ruled edge laid on the floor; blank white slab in the air; town street lamp in an Elder ruin | The idea of mine rock against Elder stone |
| breach-halls | 2 | 3 | 2 | 2 | 3 | - | 2 | 2.33 | A street lamp stands in the Elder basin; ring slabs lie about like tiles; blank cards on the wall | Spiral light channels: a real identity |
| breach-ward-passage | 2 | 3 | 2 | 3 | 3 | - | 2 | 2.50 | Lamp post grows out of the Vigil's head; wardens are stacked rings; rectangle of gravel | Cold light on the wardens, strong mood |
| breach-final-chamber | 2 | 2 | 2 | 2 | 3 | - | 2 | 2.17 | The end boss is grey capsules; two town street lamps, one through the broken ward stone; 90 % empty floor | Violet crack in the ward stone |
