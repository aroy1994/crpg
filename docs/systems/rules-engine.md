# System Spec: Rules Engine (task 4-2)

Copied from the project manager's "System Doc - Rules Engine". The plain C# Pathfinder 2e (Remaster) core that every other system calls. Each part below is one `TASKS.md` task. Follows CLAUDE.md's architecture rules.

## Goals
- **Correct PF2e Remaster math**, levels 1–20, any class or ancestry.
- **Plain C#, no UnityEngine** (`Crpg.Rules` assembly). Fully unit-testable.
- **Data-driven:** no class, ancestry, spell or creature is named in engine code. The engine knows *how* proficiency works, not *who* is trained in what.
- **Deterministic when tested:** all randomness goes through an injectable dice roller, so tests can force any roll.

## Out of scope (other tasks)
Content data files (4-3), saves (4-4), dialogue (4-5), player standing (4-6), story flags (4-7), encounter building (4-8), and anything visual. Movement *pathing* is Unity's job; the engine only answers "how many feet can this creature move with these actions."

## Build order (each part is one TASKS.md task)

### 4-2a Dice, checks and degrees of success
- **Dice roller** interface (`IDiceRoller`) with a real random version and a scripted test version. Supports expressions like `1d20`, `2d6+4`, `3d8`.
- **Check:** d20 + total modifier vs a DC.
- **Degrees of success:** critical success (≥ DC+10), success (≥ DC), failure, critical failure (≤ DC−10). A natural 20 improves the result one step; a natural 1 worsens it one step.
- **Result object** carries the roll, each modifier, the total, the DC and the degree, so the UI can show the breakdown later.
- **Tests:** every degree boundary, nat 20 and nat 1 shifting (including nat 20 on a total that would critically fail).

### 4-2b Modifiers and stacking
- **Bonus and penalty types:** circumstance, status, item, and untyped.
- **Stacking rule:** for each typed bonus, only the highest applies; for each typed penalty, only the worst applies; untyped penalties all stack. (Untyped bonuses are rare; treat as stacking and flag them.)
- Every modifier has a **source** (e.g. "frightened 2", "+1 striking rune") for the breakdown.
- **Tests:** mixed stacks, two status bonuses, a status bonus with a status penalty, multiple untyped penalties.

### 4-2c Attributes, proficiency and core statistics
- **Attribute modifiers:** Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma (Remaster uses modifiers directly).
- **Proficiency ranks:** untrained, trained, expert, master, legendary. Proficiency bonus = **0 if untrained**, otherwise **level + 2 / 4 / 6 / 8**.
- **Statistics built from those:** skill modifiers, Perception, saves (Fortitude, Reflex, Will), attack modifiers, class DC, spell attack and spell DC (DC = 10 + modifier), and **AC** (10 + Dex capped by armor + proficiency + item bonus).
- **Hit Points:** ancestry HP + (class HP + Con modifier) × level.
- **Level:** 1–20 for characters. Creatures can be −1 to 25+, so no hard cap in the creature path.
- **Tests:** a level 1 and a level 20 character of each proficiency rank; untrained at level 20 still gets 0; AC with a Dex cap; HP at levels 1 and 20.

### 4-2d Actions, turns and the multiple attack penalty
- **Turn economy:** 3 actions and 1 reaction per turn; free actions; activities that cost 1, 2 or 3 actions. Track what's been spent.
- **Multiple attack penalty:** second attack −5, third and later −10; **agile** weapons −4 / −8. Resets each turn.
- **Stride:** one action moves up to the creature's Speed in feet. The engine reports feet available; Unity measures the actual path.
- **Tests:** MAP across three attacks, agile vs not, a 2-action activity leaving 1 action, reaction refresh at turn start.

### 4-2e Conditions
- A **condition system** where each condition is data (name, value if any, what it modifies, how it ends) and applies through the modifier system from 4-2b.
- Start with the conditions the first release needs: **frightened, sickened, clumsy, enfeebled, drained, stupefied, off-guard, prone, grabbed, restrained, slowed, quickened, stunned, dying, wounded, unconscious, persistent damage**.
- Value conditions (frightened 2) and their rules: frightened drops by 1 at end of turn; dying and wounded interact as in the Remaster rules.
- **Tests:** frightened 2 applies −2 status to checks and DCs and decays; two status penalties don't stack; slowed 1 removes an action.

### 4-2f Damage
- **Damage rolls:** dice + modifiers, with **critical hits doubling** total damage.
- **Damage types**, plus **resistances, weaknesses and immunities**.
- **Applying damage:** HP, temporary HP, reaching 0 HP leading to dying (with wounded), and healing.
- **Tests:** crit doubling, resistance and weakness on the same hit, temp HP absorbing first, dying value from a crit.

### 4-2g Experience and leveling
- **XP:** 1,000 per level. Level-up triggers are data-driven (what a class gains at each level comes from 4-3 data, not code).
- **Tests:** leveling from 1 to 20 updates proficiency-based statistics correctly.

## Done for all of 4-2
- All parts above built and tested in `Crpg.Rules`, with no UnityEngine references.
- Tests run green in Unity's Test Runner (EditMode).
- No class, ancestry or creature names in engine code.

## Notes
- Write rules in our own words in code comments; don't paste rulebook text.
- When a rule detail is unclear, ask the owner rather than guess. The owner can check it against the Player Core / GM Core rules.
