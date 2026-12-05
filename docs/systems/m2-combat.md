# System Spec: M2 First Turn-Based Fight

The first playable fight, built on the M1 test scene, the rules engine (4-2) and the content data (4-3). All owner decisions M2-1 to M2-7 are approved (2026-12-05). Follow CLAUDE.md: game logic in plain C# (`Crpg.Game`, using `Crpg.Rules`), MonoBehaviours only connect Unity to it.

## M2-1 Combatants
- **Party:** the 4 M1 capsules become real **level-1 characters** built from the content data (4-3b/4-3c) through the engine:
  - **Hero:** human Fighter.
  - **Wren Ashby:** human Fighter (shield, longsword).
  - **Tobs:** halfling Rogue (shortsword, shortbow).
  - **Vance:** human Wizard. No spells yet (spellcasting is M4): he fights with a crossbow and a dagger.
- Pick sensible level-1 builds (attributes, skills, starting feat, gear from the item data). List each build in the Result line.
- Add any weapons, armor or shields the builds need to the item data (fact-checked against the Archives of Nethys).
- **Enemies:** 3–4 **Hollow Banner Cutthroats** (`creature.hollow-banner-cutthroat`) placed in a second room of the test map.

## M2-2 Starting combat
- Out of combat, movement works as in M1.
- Combat starts when an enemy **sees** a party member (simple line of sight within a range) or when the player **attacks** an enemy.
- Everyone rolls **initiative with Perception** (engine check). Ties: enemies go first, then by Perception modifier.
- Characters keep their positions when combat starts.

## M2-3 Player turns
- **Action bar:** 3 action pips (◆◆◆) and a reaction pip, spent as actions are used. Refresh per the engine's `TurnState`.
- **Stride:** hovering the ground shows the path and its cost (1, 2 or 3 actions) based on Speed in feet. A range ring shows how far one action reaches. Movement is free (no grid), measured along the path.
- **Strike:** click an enemy in reach (melee) or range (ranged) to attack: d20 + attack modifier vs AC, degrees of success, damage on hit, double on a critical, multiple attack penalty (agile aware). Ranged attacks apply range increments.
- **Flanking:** a melee target is **off-guard** (−2 circumstance to AC) when it's between two creatures that are both able to act and both have it in melee reach, on opposite sides (use the PF2e rule; fact-check it).
- **Step:** move 5 feet without triggering reactions.
- **Raise a Shield:** +2 circumstance to AC until the start of the next turn (needs a shield).
- **Take Cover:** simple cover from obstacles: lesser/standard cover based on a line check between attacker and target (fact-check the cover bonuses). Take Cover upgrades it.
- **End Turn** button and key.
- Keep actions as data/commands so later milestones (spells, items, skills) add new actions without rewriting the turn system.

## M2-4 Enemy AI (simple)
- On its turn an enemy: picks a target (nearest, preferring a dying-free, low-HP or off-guard target), moves to get flanking if an ally can help, Strikes up to its actions allow (accounting for the multiple attack penalty: don't make a third attack at −10 if moving or another action is better), uses Sneak Attack when the target is off-guard, and **flees** when below about 25% HP.
- Keep the AI as a small, swappable plain C# class so it can get smarter later.

## M2-5 Showing rolls
- **Floating text** over the target: "Hit! 9 slashing", "Miss", "Critical hit! 18 piercing".
- **Combat log** panel (collapsible): each roll with its full breakdown (d20 roll, each modifier and source, total vs AC/DC, degree of success, damage dice and total, resistances).

## M2-6 Winning and losing
- Combat ends when no enemies are able to fight (dead, unconscious or fled).
- Party members at 0 HP become **dying** (engine rules: recovery checks each turn, wounded, doomed). Allies can't heal yet (no spells/potions until later), so for M2 add a simple **"Stabilize" action** using a Medicine check (fact-check the Treat Wounds / stabilize rules and use the closest Remaster-accurate version; note what you chose).
- If the whole party is down, show "Defeat" and offer **Restart** (reload the test scene).
- After winning: "Victory", award XP (engine), and return to free movement.

## M2-7 Turn order panel
- Portraits (colored placeholders with names) along the top in initiative order, highlighting the active creature; dead/fled creatures removed; dying ones marked.

## Also in this milestone
- **Hide `heritage.observant` (Observant Halfling) from character creation:** it's legacy-only. Keep the file and ID; add a data flag (e.g. `playerSelectable: false` or `legacy: true`) the character creator will respect.

## Tests
- EditMode: initiative ordering and ties, Stride cost from path length, flanking detection geometry, cover from a line check, enemy AI choices in simple setups, combat end conditions.
- PlayMode: start a fight in the test scene, complete a Strike, end turns until combat resolves (scripted dice).

## Done when
In Play mode the owner can walk into the enemy room, start combat, see initiative order, move with a range preview, Strike with a visible roll breakdown, flank, raise a shield, take cover, watch enemies act and flee, and win or lose. All tests pass; committed and pushed; Result line lists the character builds and any rule choices.
