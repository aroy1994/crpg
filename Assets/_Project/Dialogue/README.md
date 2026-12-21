# Dialogue

Yarn Spinner 3 scripts (`.yarn`) for every conversation. `Crpg.yarnproject` compiles every `.yarn` file in this
folder and its subfolders; `crpg.ysls.json` declares the game's commands and functions so the compiler checks how
they're used. `Test/GateSergeant.yarn` is the 4-5 test conversation (the test scene's Sergeant Marsh) and uses every
feature below. It is not real game dialogue.

Two EditMode tests guard every script: the project must compile with **no errors or warnings**, and every content
ID a script mentions (flags, factions, people, companions, standing axes), every Mark amount, approval word and
check tag must exist. A typo fails the tests, not the game.

## Lines
- `Sergeant Marsh: Hold there.` The name before the colon is the speaker. A companion's short name (`Wren:`,
  `Tobs:`, `Vance:`) or a party member's name shows that character's portrait; anyone else gets a plain frame with
  their initial. A line with no name is narration.
- Square brackets are Yarn markup. To show them literally, escape them: `\[Accept the Mark's gift\]`.
- Inline values: `{standing_word("faction.grey-company")}`, `{flag_int("flag.test-gate-visits")}`.

## Standing
| Yarn | Does |
|---|---|
| `<<standing faction.grey-company 10>>` | Changes reputation, a person's standing or a companion's approval; the player sees "The Grey Company approves". Rivals move by half the other way. On `standing.good-evil` / `standing.law-chaos` it's silent. |
| `<<meet individual.elinor-thorne>>` | The faction or person now shows on the Standing tab. Meet someone before changing their standing. |
| `<<mark favor>>`, `<<mark gift>>`, `<<mark rite>>` | Changes the hidden Mark score by the named amount (+3, +10, -5, set in `settings.standing`). |
| `standing("faction.grey-company")` | The number, -100 to 100 (the Mark 0 to 100). |
| `standing_word(id)` | Hated ... Revered for factions and people; Hostile ... Devoted for companions. |
| `morality_label()` | "Lawful Good", "True Neutral" and so on. |
| `mark_stage()` | 0 faint, 1 spreading, 2 marked, 3 claimed. |

## Story flags
| Yarn | Does |
|---|---|
| `flag("flag.test-gate-opened")` | A bool flag. |
| `flag_int("flag.test-gate-visits")` | An int flag. |
| `<<set_flag flag.test-gate-opened true>>`, `<<set_flag flag.proof-given-to 2>>` | Sets a flag (true/false or a whole number, matching its type). |
| `<<inc_flag flag.test-gate-visits>>` | Adds 1 to an int flag. |

Flags must be declared in `Data/Flags` first. Use Yarn's own `$variables` for anything only one conversation cares
about (`<<declare $asked_about_gate = false>>`); they're saved too.

## Skill checks (D-1, D-2)
```
-> Waive the toll for us. #check:diplomacy:18 #line:test_gate_toll
    <<if check_result() == "crit_success">>
        ...
    <<elseif check_passed()>>
        ...
    <<else>>
        ...
    <<endif>>
```
- `#check:<skill>:<DC>` makes the option a check. It shows as "[Diplomacy DC 18] Waive the toll for us." Skills are
  the statistic IDs without `skill.` (`diplomacy`, `society`, `lore.silverdell`).
- Every check option needs its own **`#line:` ID, which must never change**: the game remembers attempts by it.
- When the player picks it, the rules engine rolls before the option's lines run. `check_result()` gives
  `crit_success`, `success`, `failure` or `crit_failure`; `check_passed()` is true for either success. The roll shows
  briefly in the panel ("Hero: Diplomacy 4 + 0 = 4 vs DC 18: critical failure").
- **A check can be tried once per game.** Afterwards it shows greyed with its result. Always offer a way on that
  isn't a check.
- `#dc_less:flag.x` (4c): the DC is lowered by that int flag's value, for preparations that make a check easier (M6's Vigil).
- `#retry_on_improve`: after a failure, the option reopens once someone who could roll it has a higher modifier in
  that skill than at the failed attempt.
- Who rolls: the main character by default. `#check_by:choose` lets the player pick a party member (each listed with
  their modifier). `#check_by:companion.tobias-underhill` has that companion roll; the option is hidden if they're
  not in the party.

## [The Mark] (D-3)

4c-2: two Mark offers come from code, not Yarn. **Second Chance** (reroll a failed check, +3 Mark) is offered after a failed check whose option's line ID starts `line:m<n>_` (the main quest), so keep that prefix on M1–M7 check options. **Cold Surge** (+1d6 void on a hit, +3 Mark) is offered once a fight from the Breach on and in the M5 hideout. They share three offers in the release (`flag.mark-boon-offers`). A **Whispered Secret** is an ordinary `<<mark favor>>` option that reveals a secret in a `#mark` line.

```
He wants to say yes. Let me give him a reason. #mark
-> \[Accept the Mark's gift\] #line:test_gate_mark_accept
    <<mark gift>>
-> Ignore the whisper. #line:test_gate_mark_refuse
```
A line tagged `#mark` is spoken by **The Mark** (Z-4: the name shows without brackets, beside its own portrait, a broken violet ring), in violet italics. Offers are ordinary options that call
`<<mark ...>>`; refusing is just another option. `<<autosave>>` just before an offer is a good habit.

## Companion interjections (D-4)
```
<<if in_party("companion.wren-ashby")>>
    Wren: Better the watch knows than finds out the hard way.
    <<if approval_at_least("companion.wren-ashby", "Friendly")>>
        Wren: You did right by these people.
    <<endif>>
<<endif>>
```
- `in_party(companionId)`: is the companion with the party now?
- `recruited(companionId)`: is the companion still with you, in the party or waiting at camp (4c)? Use it when someone at camp would still hear about a choice by evening.
- `approval_word(companionId)`: their word (Hostile, Disillusioned, Uneasy, Neutral, Friendly, Loyal, Devoted).
- `approval_at_least(companionId, word)`: that word or better. For "or worse", use `not approval_at_least(...)`
  with the next word up.
- Write the line as `Wren:` (the companion's short name) so their name and portrait show.

## Quests (M5)
Quests are `quest.*` data: stages with journal text and objectives, plus rewards. The journal (J) shows them.

| Command | What it does |
|---|---|
| `<<quest_start quest.test-missing-patrol>>` | Starts the quest at its first stage, with a journal entry and a toast. |
| `<<quest_stage quest.test-missing-patrol report>>` | Moves to a stage, starting the quest if needed. The stage's objectives start fresh. |
| `<<journal quest.unwritten-door "Brack says someone is buying her debts.">>` | Z-4: adds a line to an active quest's journal (what someone said), once, without moving its stage. No double quotes inside the text. |
| `<<quest_objective quest.test-missing-patrol find-box>>` | Ticks off an objective of the current stage. An objective with `completeOnFlag` also ticks itself off when that flag turns true. |
| `<<quest_complete quest.test-missing-patrol>>` | Completes it and pays the rewards: XP for everyone (camp included), coins, items, standing and hero points. |
| `<<quest_fail quest.test-missing-patrol>>` | Fails it. |

- `quest_state(id)`: `"not_started"`, `"active"`, `"completed"` or `"failed"`.
- `quest_stage(id)`: the current stage id (empty before the quest starts).

## Companions joining and leaving (M5)
- `<<join_party companion.x>>`: the companion joins the party, or waits at camp when the party is full (4). Swap companions at a camp
  (a Camp interactable).
- `<<leave_party companion.x>>`: the companion leaves the story for good (the confrontation outcome).
- A companion waiting at camp didn't see the choice, so `<<standing companion.x n>>` does nothing for them. They still
  get XP.
- When approval falls to the confrontation threshold, the companion's `<ShortName>_Confrontation` node plays.

## Dreams (M5)
`dream.*` data names a Yarn node, a Mark stage range, the flags and quests needed, and a priority. After a completed rest, the
highest-priority eligible dream plays once, in the dream presentation (dark violet, no portraits). Lines tagged
`#mark` show as The Mark; offers use `<<mark ...>>`.

## The inquisitor's suspicion (M5)
- `<<suspicion 10>>`: changes the hidden suspicion (0 to 100). It also rises each day the party spends in a town
  area with the Mark visible.
- `suspicion_stage()`: 0 Unaware (0-24), 1 Curious (25-49), 2 Suspicious (50-74), 3 Hunting (75+).
- `<<hide_mark true>>` / `<<hide_mark false>>`: content covers or uncovers the Mark (for example, after a Deception that worked).
  Worn items with `hidesMark` (gloves, a high collar) cover it too. `mark_visible()` tells you whether it shows.
- `sneaking()` (GG-4): true while the party is in Sneak mode. `night()`: true from 9 in the evening to 5 in the morning.
- `<<bank_deposit c>>`, `<<bank_withdraw c>>`, `<<bank_borrow c>>`, `<<bank_repay>>` (GG-7): the House Fennimore bank, in copper. `banked()`, `owed()`, `loan_limit()`, `loan_due()` read it; `coins(c)` writes copper in coin names.
- What covers it depends on the stage (B-7, `mustCover` in settings.standing): at Spreading and Marked it's on the hand
  and wrist, so gloves are enough; from Claimed it reaches the neck, so it takes gloves **and** a high collar or hood.
- `mark_hidden()`: true when onlookers can't see it (it doesn't show yet, content hid it, or clothes cover it).
- `mark_close_look(dc)`: someone looks closely. Clothes alone aren't enough: the main character rolls Deception against
  the DC (use the onlooker's Perception DC). True means it stays hidden (no roll if it doesn't show or content hid it);
  an uncovered Mark is seen without a roll. Call it once and keep the answer in a variable:
  `<<set $seen to !mark_close_look(17)>>`.

## Saving
- `<<autosave>>` makes an autosave (before big choices). It's skipped in combat and within 30 seconds of the last.
- `<<autosave_now>>` (BB-1) is the same without the 30-second rule. Only for the few places where the story must be on disk (the end of the chapter).
- The player can't save during a conversation. Loading an autosave made mid-conversation puts the party back where
  they stood, before talking. Yarn variables, visit counts and check attempts are all in the save.

## Running a conversation
Give the NPC an `Interactable` of kind **Talk** with the start node's name. Clicking them opens the dialogue panel:
click or Space to continue, 1-9 or click to choose. Movement, the C/I/Esc shortcuts and saving wait until the
conversation ends.

## Staging scripted scenes (T-3)
Story beats that play as the player walks (the opening, later the Breach) use a **StoryTrigger** in the scene: a box
with a Yarn node, a once-flag it sets when it fires, and optionally a flag it waits for. It waits until nothing else
is being said and no fight is on. Props the script moves are **StageMarker**s (an id, unique in the scene).

| Yarn | Does |
|---|---|
| `<<camera_to carvings 2 15>>` | Moves the camera to a marker over 2 seconds at zoom 15 (0 keeps the zoom). The conversation waits. |
| `<<camera_to_party 1.5>>` | Back to the party leader, at the player's own zoom from before the first `camera_to`. |
| `<<shake 2.5 1.5>>` | Shakes the camera for 2.5 seconds: 0.3 is a tremor, 1.5 a blast. |
| `<<flash violet 1.5>>` | A full-screen flash that fades: `white`, `violet` or `orange`. PT-1: violet also brings the Mark's cold for a few seconds (frost at the screen edges, the scene greying, a cold rush and its release); so does any `#mark` line, and a dream holds it throughout. |
| `<<fade_out 2>>`, `<<fade_in 2>>` | Fades to or from black (waits). A new scene always starts unfaded. |
| `<<show collapse>>`, `<<hide carvings>>` | Shows or hides a staged object. |
| `<<burst blast>>` | Plays the marker's particle effects once. |
| `<<move_party opening.gallery>>` | Moves the party to a spawn point in this scene. |
| `<<sfx blast>>` | PT-1: plays a story sound once, through the Effects volume. Generated: `blast`, `rockfall`, `cold-rush`, `cold-release`. QB-13, recorded: `bell`, `riders`, `rumble`, `crows`, `swell` (the cue `audio.sfx.story-<name>`; a new one is a cue file, no code), or a whole cue id such as `audio.sfx.door-stone`. |
| `<<party_fall>>`, `<<party_lie>>`, `<<party_get_up 2>>` | PT-1: the party is knocked down (falls backwards), lies down at once (while the screen is black), or gets back up (the conversation waits the seconds given; PT-2: with the "Getting Up" clip when the controller has it). |
| `<<hero_clip climb-start>>` | PT-2: the hero plays a passage clip (`door`, `gate`, `climb-start`, `climb-top`, `get-up`, `stand-up`); the conversation waits. Skipped while the clip isn't in the humanoid controller. |
| `<<party_thrown blast>>` | PT-2: the blast throws the party a short way toward a stage marker, and they fall forward. |
| `<<npc_walk coombs coombs-path true>>` | PT-2: a staged person walks the children of a path marker in order, on the NavMesh; `true` hides them at the end (gone into a doorway). The conversation doesn't wait. |
| `<<npc_thrown coombs-face blast>>` | QA 0.1.10 H-7: a staged person is thrown a short way from a marker (the blast) and falls on their back, and stays down; a person with a `StoryCasualty` flag is found lying there on a later load. The conversation doesn't wait. |
| `<<travel Chapel_StWendel chapel.cot>>` | Goes to another scene when the conversation ends. |
| `<<hint "Head west.">>`, `<<hint "">>` | Shows (or clears) a hint line on the HUD. Z-4: a hint also clears itself when the party enters another area, or when a quest moves on (an objective, a stage, the end) outside the conversation that set it. |
| `<<hint_enemy "A giant rat. Click it.">>` | Z-4: a hint about an enemy: shown only while a living enemy is in view, and cleared when a fight starts. |
| `<<give_item item.sealed-order>>`, `<<take_item item.x>>`, `has_item("item.x")` | Story items: into the first pack with room (the main character's first), out of whoever carries it, and a check. |
| `<<tend_wounds>>` | Days of care: a full rest, then everyone alive back to full HP (waking in the chapel). |

The script tests check that every item, quest (with its stages and objectives) and travel scene named in the scripts exists.

## Story feats and coin (T-4)
| Yarn | Does |
|---|---|
| `<<grant_feat feat.hollow-strength>>` | Gives the main character a story feat (`featType: story`): a Mark gift or a rite's blessing. It joins their build (`storyFeats`), so it's saved, and its effects apply at once. Pair a gift with `<<mark gift>>`. |
| `has_feat("feat.hollow-strength")` | Does the main character have it? Use it for the gift's [The Mark] options: `-> \[The Mark\] Say nothing. <<if has_feat("feat.hollow-strength")>> #line:x`. |
| `<<give_copper 1500>>`, `<<pay_copper 500>>`, `copper()` | Coin in copper (100 cp = 1 gp). Paying does nothing if the purse is short, so offer it as `-> Pay. <<if copper() >= 500>>`. |

**Conditional options go inline.** An option inside its own `<<if>>` block becomes a separate choice from the options
after it, so the player gets two rounds of choices. Write `-> Text <<if condition>> #line:id` instead (the script tests
catch the block form).

## Readables, who the player is, news and anathema (T-4 review fixes)
| Yarn | Does |
|---|---|
| `<<read book.saints-primer>>` | Z-5: the same command shows a lore book (`Data/Books/`, from `docs/world/lore-books.md`). Books and readables both go into the Journal's Library when read, and a book gives its reward the first time its words are read. World objects use the `Book_*` nodes in `Town/Library.yarn`; Elder script needs its rendered flag first (see that file). |
| `<<read readable.notice-board>>` | Shows a readable (`Data/Readables/`, R1–R18 from `docs/world/readables.md`) in the reading panel and waits until the player puts it down. A world object to read is a Talk interactable whose node is just this command (`Read_*` nodes). Items with `readable` open it on double-click. |
| `pc_background()`, `pc_class()`, `pc_saint()`, `pc_tradition()` | The main character's background, class and saint IDs, and magic tradition (arcane, divine, occult, primal or empty): for lines that depend on who the player is. |
| `mark_forbidden()`, `<<anathema>>` | A cleric whose saint forbids the Mark's bargains (`forbidsMarkBargains` on the saint: Hilde, Corvin) sees a second version of every Mark offer tagged `\[Anathema\]`; accepting it runs `<<anathema>>` (sets `flag.anathema-broken`). Write offers as a pair: `<<if not mark_forbidden()>>` and `<<if mark_forbidden()>>`. |
| `<<news companion.wren-ashby -10>>` | Approval news that reaches a recruited companion even at camp (plain `standing` only touches companions in the party). |
| `<<mark marking>>`, `<<mark question>>` | The marking in M1 (+10, the Mark's starting score) and Unwritten Sight's daily question (+1). |

## Fights and time from dialogue (T-5)
| Yarn | Does |
|---|---|
| `<<fight encounter.mine-banner-hideout>>` | Starts the fight with that encounter in this scene once the conversation closes. Pair it with a **parley** encounter (`EncounterMarker.Parley`): its creatures don't attack on sight, so a story trigger can open the talk first (clicking them still attacks). |
| `<<pass_time 60>>` | Advances the party clock by some minutes (digging out the trapped miners). |
| `<<recover 3 9>>` | Z-4: days in a sickbed: `tend_wounds`, then the clock moves to that hour, that many days after the day it began (day 1 evening + 3 days = day 4, 09:00). |
| `<<pass_until_hour 9>>` | Advances the clock to the next time it's that hour (0–23): waking in the morning. Silverdell's routines and light follow the clock. |
| `victoryFlag` on an encounter | Not Yarn: a flag set when the party wins that fight (`flag.m3-saboteurs-beaten`, `flag.m5-vettel-beaten`), for triggers and Yarn to follow it. |

Mine scripts live in `Dialogue/Mine/` (M3 Upper Workings, M5 Deep Works). Things to search are Talk interactables,
like readables (`M3_CoombsSatchel`, `M3_SearchCamp`, `M5_Evidence`).

**Names:** the Prisoner's true name never appears in player-visible text (a script test checks). Coin in dialogue is
penny, shilling, crown and sovereign (cp, sp, gp, pp). Townsfolk say "the ring-people", never "Vigil" or "ward stone".

## Banter and companion scenes (T-7)
- `banter.*` data (`Data/Banter`) names a Yarn node, the companions who must all be in the party, and a trigger:
  - `area`: on entering `areaId`.
  - `flag`: as soon as `requiresFlags` are all true, whenever the party is idle out of combat.
  - `rest`: after a completed rest when no dream plays.
- Each plays once (saved in `banterSeen`). `requiresNotFlags`, `minApproval` (30 is Loyal) and `priority` narrow it.
- Banter is two to four lines between companions (`Dialogue/Companions/Banter.yarn`). A companion quest's opening scene uses the
  same data with one companion (`banter.c1-start`, `c2-start`, `c3-request`, `c3-margin`).
- The scripted PlayMode tests switch banter off (`StoryDirector.BanterOn`); `CompanionQuestSceneTests` switches it on.
- `<<end_screen>>` (T-6) shows the end-of-chapter summary and waits until the player closes it. BB-1: the summary gains the grant of Lowmere and Lady Thorne's debts (worded in `Data/Settings/settings.ending.json`), and its last card is the readable named there (`lastCard`).
- `<<before_council>>` (BB-1) shows the point-of-no-return card and waits until the player closes it: every side and companion quest still unfinished, with what it would add. The list is built from the quests' own data (`beforeNoReturn` in `Data/Quests/`); follow it with the "Go to the council." / "Not yet." options.
- The night before the council (BB-2, `Town/NightBefore.yarn`, numbers and conditions in `Data/Settings/settings.night-before.json`): `<<night_before_begin>>` brings the night, the earned allies (`flag.night-before-ally-*`) and the witnesses; `<<night_before_fight>>` starts the raid once the conversation closes; `<<night_before_open_door>>` is the sale at the door (no fight, everyone taken). `proof_lost()` is the proof strength the raid cost and `night_taken("vettel")` asks about one witness (`vettel`, `tobs`, `miner`, `tarrow`, `holloway`, `chest`); M7 reads both.
- `#check:religion:level` (BB-1): write `level` in place of the number and the DC comes from the level table (GM Core's DC by level), by the main character's level.
- A readable's text may say `{player}` for the player character's name, and may carry `alternates` (another wording while a flag is set). A paper that turns up in the pack after a rest is listed in `Data/Settings/settings.rest-notes.json`.
- A narration line must never have a colon after its first few words: Yarn reads "The far wall is carved: rings" as a
  speaker called "The far wall is carved". A lint test checks every script.
