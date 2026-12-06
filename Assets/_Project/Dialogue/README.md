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
- `#retry_on_improve`: after a failure, the option reopens once someone who could roll it has a higher modifier in
  that skill than at the failed attempt.
- Who rolls: the main character by default. `#check_by:choose` lets the player pick a party member (each listed with
  their modifier). `#check_by:companion.tobias-underhill` has that companion roll; the option is hidden if they're
  not in the party.

## [The Mark] (D-3)
```
He wants to say yes. Let me give him a reason. #mark
-> \[Accept the Mark's gift\] #line:test_gate_mark_accept
    <<mark gift>>
-> Ignore the whisper. #line:test_gate_mark_refuse
```
A line tagged `#mark` is spoken by **[The Mark]**, in violet italics. Offers are ordinary options that call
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
- `approval_word(companionId)`: their word (Hostile, Disillusioned, Uneasy, Neutral, Friendly, Loyal, Devoted).
- `approval_at_least(companionId, word)`: that word or better. For "or worse", use `not approval_at_least(...)`
  with the next word up.
- Write the line as `Wren:` (the companion's short name) so their name and portrait show.

## Saving
- `<<autosave>>` makes an autosave (before big choices). It's skipped in combat and within 30 seconds of the last.
- The player can't save during a conversation. Loading an autosave made mid-conversation puts the party back where
  they stood, before talking. Yarn variables, visit counts and check attempts are all in the save.

## Running a conversation
Give the NPC an `Interactable` of kind **Talk** with the start node's name. Clicking them opens the dialogue panel:
click or Space to continue, 1-9 or click to choose. Movement, the C/I/Esc shortcuts and saving wait until the
conversation ends.
