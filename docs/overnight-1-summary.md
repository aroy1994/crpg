# Overnight batch 1: summary

All nine tasks are done and pushed, in TASKS.md order. **Nothing is blocked.** Each task's full Result line in TASKS.md has the details; this page collects what you need to act on.

**Final test run:** EditMode 877 pass (1 skipped: the hand-run save-fixture writer). PlayMode 47 pass (17 skipped: editor-only screenshot captures, which were run separately with the editor window open).

## What got done

| Task | What it delivers | Commits |
|---|---|---|
| O-1 HUD and screen layering | One layout rule: the HUD keeps a top band and a bottom band, and every window and screen sits in a shared safe area between them. | c433daf, 62eafd8 |
| 4-2h Rules follow-ups | New conditions (blinded, dazzled, timed stun and others), Grapple / Escape / Trip / Shove / Stand, favored weapon and weapon-group ranks; spells now apply the new conditions. | 5d3a655, 433cd1b |
| 4-9 Hero points | 0-3 points per member: rerolls after failed checks (combat and dialogue), Heroic Recovery, pips on tiles and tabs, saved; `<<hero_point>>` in Yarn. | 5537cad, 0c69298 |
| 4-3g Creatures and factions | The first-release creatures (vermin, Hollow Banners, Blackwood soldiers, the Touched, the Vigil, Rook and others) and the six remaining factions with their rivalries. | 2af92d1 |
| 4-8 Encounters and difficulty | `encounter.*` content: GM Core XP budgets, elite/weak, scaling with party level, a difficulty option, and an editor budget tool. | c4b9f62, 3478a25 |
| 4-10 Content packs | Pack manifests, load order, overrides and conflicts, packs recorded in saves; Addressables groups per pack, with a test DLC you can switch on. | 8eaaf26, 199c6d5 |
| M7 Exploration and resting | Areas and light (darkness, held torches), exploration activities, locks, traps, secret doors, Detect Magic, and resting with interruptions; the dark test cellar. | 4c82a9d, 7b18828, 8cea9f2 |
| M5 Quests, companions, story | Quests with stages and objectives, plus the journal (J); companions join, leave and swap at camp; confrontations; dreams after rest; the inquisitor's hidden suspicion; Sergeant Marsh's test quest chain. | 962cdff, fc146f7 |
| M8a Greybox | Silverdell and the three mine levels as walkable greybox scenes, with exits, spawn points, NPC markers, area rules, 6 fixed-level encounters plus 3 rest ambushes, and moody placeholder lighting. | 57d599a |

**Packages:** Addressables 2.10.3 (4-10, pre-approved). Nothing else.

**ProjectSettings changes:**
- `EditorBuildSettings`: the Addressables config was registered (4-10), and the four greybox scenes were added (M8a).
- Unity keeps adding a SENTIS define to `ProjectSettings.asset`; it was reverted before each commit and never committed.

**Engine changes worth knowing about** (outside each task's own scope):
- Combat steps now run on a worker thread (EngineStepper) so the hero-point prompt can pause mid-action (4-9).
- A fight now starts with only the encounter that spotted, ambushed or was attacked by the party, because a scene can hold several encounters (M8a). `StartCombat(reason)` without an encounter still takes every enemy.
- The exploration HUD's activity list hides while a left-side window is open (M5).

## Questions for the owner

Each question records a reasonable default I chose rather than stopping. Tell me which to change.

### O-1
1. I kept the HUD visible behind screens (a safe area) rather than hiding it. Say if you'd rather full screens hide the HUD.
2. Non-16:9 screens (ultrawide) follow the same rule but weren't checked.

### 4-2h
1. On a Grapple critical failure the target may choose to grab you or knock you prone. The engine always picks prone.
2. Escape frees you from every hold at once, at the highest DC; the rules have you escape one effect at a time.
3. Not built yet: Shove's follow-up Stride, the free 5-ft Stride on an Escape crit, Crawl, and size limits (creatures have no sizes in combat yet).
4. Fighters have no level-up screen to pick their weapon group yet (it comes at level 5, after the first release).
5. Area spells that blind or dazzle only affect enemies, as before.

### 4-9
1. Heroic Recovery is offered only at the moment dying would rise, not also at the start of your turn while dying.
2. Flat checks (recovery checks, concealment) can't be rerolled with hero points (Player Core arguably allows it).
3. Rerolls are offered only for failures, never for a success you'd like to make a critical.
4. (Now answered by M5: quest rewards can give hero points.)
5. Enemy turns and reactions also pause for prompts if a party member fails a save during them.

### 4-3g
1. The final encounter creature in the data is the Brood Horror (adapted from Monster Core's bogwid, level 5): a Severe fight alone for four level-3 heroes. M8a's final fight uses the Vigil wardens instead; the Brood Horror isn't placed.
2. Rook uses the Lawbringer Warpriest, made human (its darkvision dropped). The hedge-caster is Mage for Hire, made human.
3. Creature spellcasting, reactions, auras, poisons and diseases, hardness and flight are flagged rather than built. Ghosts use their fly Speed as land Speed. The rat swarm was left out because it has no Strikes.
4. The Grey Company veteran is an ally stat block, but creatures always spawn as enemies for now.
5. The zealot's unnamed cult Lore +8 was omitted.

### 4-8
1. Party level for scaling is the rounded average of member levels.
2. The difficulty and level-up refit only happen before the first fight in a scene. Once a fight has happened, enemies keep their state.
3. Creatures more than 4 levels below the party cost 0 XP, and those more than 4 above are capped at 160 (GM Core gives no value outside -4 to +4).
4. Elite/weak don't change ability DCs written in descriptions (spells and abilities aren't run yet).
5. Placement hints are stored but not yet used to place figures.
6. Long "Elite ..." names wrap to three lines on the turn-order tiles.

### 4-10
1. Packs are named `pack.base` in manifests, but content `pack` fields and saves use the short name (`base`), as the existing saves already did.
2. I built the Addressables content but did not make and run a full Windows player, so the build-time loading path (AddressablePacks) is untested at runtime.
3. The test DLC is left out of play mode and builds by default.
4. Scenes, art and Yarn scripts aren't in pack groups yet. They join when they exist; the four new greybox scenes aren't in groups either.
5. Consider the newer Addressables 4.x/5.x later.

### M7
1. Force Open uses the lock's Pick a Lock DC, because the rules give no DC for locks.
2. A Pick a Lock critical failure leaves the picks unusable until the next rest. Repair and replacement picks aren't built.
3. Darkness gives only the flat checks. The off-guard part of hidden/undetected, and full "undetected", aren't applied.
4. Found traps are stepped around automatically. Simple traps are spent once sprung (no reset).
5. Avoid Notice changes initiative only; it doesn't yet stop enemies from spotting the party. Follow the Expert covers only that Stealth roll.
6. "Enemies aware" means any living enemy within 60 ft, with no Perception check.
7. Fatigued doesn't exist as a condition yet, so rest can't clear it.
8. Detect Magic only reports "a magic aura nearby".
9. The Poisoned Lock's poison (an affliction) isn't applied, and the Hidden Pit has no pit to climb out of (10 damage, then prone).
10. An interrupted rest passes no time.
11. Each character gets one secret check per hidden thing.
12. (Done in M5: dreams hook the party's Rested event.)

### M5
1. Companions at camp get no approval changes from dialogue at all, even for choices they'd plausibly hear about later.
2. Suspicion rises 2 a day in town while the Mark shows. I picked the number; it's in settings.standing.
3. `hidesMark` is set on every worn-gloves item (charlatan's, healer's, gloves of devotion, handwraps of mighty blows: 11 items). Trim the list if some shouldn't count.
4. Any Campfire interactable allows swaps; there's no camp flag on areas.
5. A dream counts as dreamt as soon as it's queued, so loading a save made after a rest won't replay it.
6. Quest hero points go to every active member, not just the main character.
7. Test flag `flag.test-cellar-secret-found` was renamed to `flag.test-cellar-cache-found` before it was ever pushed (it never shipped).
8. Confrontations wait until no conversation or fight is running. If several are due, they play one after another.
9. The journal is on the left like the character sheet; opening one closes the other.

### M8a
1. New games still start in Test_Movement. Should they start in Silverdell (on the Ravensmoor road) now?
2. Silverdell is one scene, so moving between districts means walking the streets. Scene exits are only at the mine gate and between mine levels.
3. The outskirts, including the Grey Company camp, don't allow resting (town rule: the Lucky Strike only). The camp may deserve a rest spot.
4. The interrupt chances (15/30/45%) and the dormant interrupt encounters are my picks.
5. The Banner hideout is 90 XP for level 2: moderate by the budget, a little above it.
6. The test party includes Vance, so with his arrival flag set, his Silverdell figure and his party figure both show. The figure is for real games, where he joins later.
7. Trapped miners, Tobs's hiding place and the evidence room are props and labels only, with no interaction yet.
8. I left town fog off. The cyan shown in early screenshots came from placeholder shaders still compiling, not from the fog; light fog can come back in the art pass.
9. Enemies of other encounters stay put during a fight, even if it happens right next to them.

## For the CRPG Decisions Log

Proposed entries, one line each:

- **UI layout (O-1):** the HUD owns a top band (84) and a bottom band (56) at 1920x1080. Every window and screen sits in one safe area between them.
- **Conditions (4-2h):** conditions are content data. The engine has Grapple/Escape/Trip/Shove/Stand, and the Fighter's favored weapon group raises proficiency in that group.
- **Hero points (4-9):** 0-3 per member, start 1, a rest tops up to 1, max 3 (settings.hero-points). Rerolls are offered after failures only. Heroic Recovery comes at the moment dying would rise. There's a per-character "ask to use hero points" switch.
- **Creatures (4-3g):** first-release stat blocks are adapted from Monster Core with original names and setting; unsupported abilities are flagged in data, not faked.
- **Encounters (4-8):** `encounter.*` content with fixed or scaled level, GM Core budgets, and elite/weak adjustments. Difficulty (Story / Normal / Hard) shifts the threat one step.
- **Content packs (4-10):** each pack has a `pack.json` manifest (id, version, display name, `requires`, overrides), packs load in dependency order and saves record the packs used. Addressables 2.x has one group per pack (see docs/content-packs.md).
- **Exploration (M7):** areas and light are content. Darkness gives flat checks, and held lights brighten the place. Locks use the Player Core grades. Traps and secrets get one secret check per character. Resting is 8 hours, once a day, with a per-area interrupt chance.
- **Quests (M5):** `quest.*` content with stages, flag-driven objectives, optional objectives, automatic stage advance and rewards. There's a journal (J) and toasts.
- **Companions (M5):** a party of 4 plus a camp. Waiting companions earn XP but don't react to choices they didn't witness. Swaps happen at a campfire. A confrontation plays the `<ShortName>_Confrontation` node.
- **Dreams (M5):** `dream.*` content plays after a completed rest, with a violet presentation and no portraits.
- **Suspicion (M5):** hidden `standing.suspicion` 0-100, stages Unaware/Curious/Suspicious/Hunting at 0/25/50/75. It rises 2 a day in town while the Mark shows (from Spreading on), unless worn gloves or content hide it.
- **World layout (M8a):**
  - Silverdell is one scene, and the mine is three scenes (Upper Workings level 1, Deep Works level 2, Breach level 3).
  - In town, resting is only at the Lucky Strike.
  - Rook and Vance appear when their arrival flags are set.
  - A fight involves only the encounter that triggered it.
- **Scene travel (M8a):** exits name a scene and a spawn point. The party travels with you, and arriving autosaves.
