# System Doc: Story Systems (4-6, 4-7, 4-4, 4-5)

Player standing, story flags, saves and dialogue. Owner decisions S-1 to S-9, F-1, SV-1 to SV-4 and D-1 to D-4 were approved on 2026-12-05. These four tasks lead into M5 (quests and dialogue in Silverdell).

Build order: **4-6 → 4-7 → 4-4 → 4-5.** Saves need standing and flags; dialogue reads and writes all three.

## Goals
- One way to read and change any story number, from code, quests and Yarn scripts alike (architecture rule 6).
- Every number below lives in **data**, not code, so the owner can tune it without engine changes (rule 2).
- Everything is plain C# in `Crpg.Game` (no UnityEngine), with EditMode tests. Unity and UI code only connect it to the screen (rule 9).
- Saves are versioned and refer to IDs only (rules 3 and 5).

---

## 4-6 Player standing framework

### What it tracks
| Kind | ID pattern | Range | Start | Shown to the player |
|---|---|---|---|---|
| Morality: Good ↔ Evil | `standing.good-evil` | −100 to +100 (+ is Good) | 0 | label on the sheet only |
| Morality: Law ↔ Chaos | `standing.law-chaos` | −100 to +100 (+ is Lawful) | 0 | label on the sheet only |
| Mark score | `standing.mark` | 0 to 100 | 0 | never (only its effects) |
| Faction reputation | the faction's ID (`faction.grey-company`) | −100 to +100 | per faction data, default 0 | a word |
| Individual standing | the person's ID (`individual.elinor-thorne`) | −100 to +100 | per data, default 0 | a word |
| Companion approval | the companion's ID (`companion.wren-ashby`) | −100 to +100 | per data, default 0 | a word |

All values are integers and clamp to their range.

### One API
A `PlayerStanding` service with, at minimum:
- `int Get(string id)`, `void Change(string id, int amount, string reason)`, `void Set(string id, int value, string reason)`
- `string GetWord(string id)` (the display word for reputation, individual or approval)
- `string GetMoralityLabel()` (e.g. "Lawful Good", "True Neutral")
- `int GetMarkStage()` / stage ID
- An event raised on every change (ID, old value, new value, reason, and whether it's visible to the player), used by the notifications, companions and the log.

Quests, Yarn and code all go through this API. Unknown IDs are errors (checked against the content registry), so typos fail loudly in tests.

### S-1 Morality labels
Each axis: **+30 or higher** = Good / Lawful; **−30 or lower** = Evil / Chaotic; otherwise Neutral. Both Neutral = "True Neutral" (our hybrid system; the Remaster itself has no alignment). Thresholds come from a data file.

### S-2 Words
Same cut-offs for everything on the −100..+100 scale:

| Score | Reputation / individual | Companion approval |
|---|---|---|
| −60 or lower | Hated | Hostile |
| −30 to −59 | Hostile | Disillusioned |
| −10 to −29 | Wary | Uneasy |
| −9 to +9 | Neutral | Neutral |
| +10 to +29 | Friendly | Friendly |
| +30 to +59 | Trusted | Loyal |
| +60 or higher | Revered | Devoted |

### S-3 Rival pairs
Defined in faction data (the `rivals` field already exists). When a faction's reputation changes by N, each rival changes by **−N/2** (rounded toward zero). The rival change never chains further (a rival's rival is not touched). First release pairs:
- House Blackwood ↔ the Free Lords
- the Grey Company ↔ the Hollow Banners

The ratio (½) is a data setting.

### S-4 Key individuals
A new content type **`individual`** (`Data/Individuals/`), with ID, name, short description, `factionId`, starting standing. First release: Lady Elinor Thorne (Free Lords), Bishop Anselm (the Church), Inquisitor Matthias Rook (Order of the Pyre), Baron Harwick (Free Lords). Changing an individual does **not** change their faction automatically; content changes both when it should.

### S-5 Mark score
Stages, from data:

| Stage | ID | Score | Effects (flags for content to check; most are written in M5+) |
|---|---|---|---|
| Faint | `mark-stage.faint` | 0–19 | nothing visible |
| Spreading | `mark-stage.spreading` | 20–44 | the mark shows on the character model/portrait (a placeholder visual is fine); Rook's suspicion content unlocks |
| Marked | `mark-stage.marked` | 45–69 | companions comment; stronger whisper lines unlock |
| Claimed | `mark-stage.claimed` | 70–100 | Rook moves against the player; offers become harder to refuse (content will raise refuse DCs) |

Amounts (data): accepting a **favor +3**, a **lasting gift +10**, a weakening **rite −5**. Expose them as named amounts (`mark.favor`, `mark.gift`, `mark.rite`) so Yarn and quests don't repeat numbers. Hiding the mark (gloves, collars, Deception) is not part of this task; leave a `IsMarkHidden` flag on the player for later content.

### S-6 Companions leaving
Data per companion (defaults below, can be overridden per companion):
- **Warning** when approval first drops to **−30** (Disillusioned): raise a `CompanionWarning` event once per drop (it re-arms if approval climbs back above −30).
- **Confrontation** when it drops to **−60** (Hostile): raise `CompanionConfrontation`. The scene itself is written in Yarn later (M5); for now the event is logged and a test hook exists.
- The companion never leaves silently; leaving only happens from a confrontation outcome (an API call `CompanionLeaves(id)`).

### S-7 Loyalty bonus
- **Loyal (+30):** +1 **status bonus** to initiative and Will saves while the companion is in the party. Implement as a normal modifier through the rules engine's modifier system (source: "Loyalty"), so it stacks by the normal rules.
- **Devoted (+60):** a once-per-combat special action per companion. **Only add a data slot for it** (`devotedAbilityId`, empty for now); the abilities are designed later.

### S-8 Morality drift reactions
Companions have `goodEvil` and `lawChaos` values in data (`good`/`neutral`/`evil`, `lawful`/`neutral`/`chaotic`). When the player's label on an axis changes (e.g. Neutral → Good), each companion in the party whose value on that axis is not neutral reacts:
- the player moved **toward** the companion's value: **+5**
- moved **away**: **−5**

Companions neutral on that axis don't react. The amount is data. These changes are visible notes ("Wren approves").

### S-9 Notifications
- Approval and reputation changes show a short note: "Wren approves", "Wren disapproves", "The Grey Company approves", "Lady Thorne disapproves". No numbers. Several changes from one choice show together.
- Morality and Mark changes are **never** shown.
- Changes are also written to a hidden **standing log** (ID, amount, reason, game time), viewable in a debug panel for testing and kept in the save for future recaps.
- UI: a small UI Toolkit toast stack (top-left or above the action bar; avoid the corner readouts that overlap on Prepare Spells, see backlog). The character sheet gets a **Standing** tab: morality label, factions and people the player has met (word only), companions (word only). Factions/people the player hasn't met are hidden (a `met` set in standing).

### Data to add in 4-6
Factions (five new files; two exist). Original wording, short:
| ID | Name | Leaning | Rivals | Notes |
|---|---|---|---|---|
| `faction.house-blackwood` | House Blackwood | evil | free-lords | Duke Roderick Blackwood of Ravensmoor; wants the Thornvale's silver, then the crown. Main villain. |
| `faction.free-lords` | The Free Lords | neutral | house-blackwood | Small Thornvale lords (Lady Thorne, Baron Harwick) trying to stay independent; quarrelsome. |
| `faction.church` | The Church | neutral | — | The Church of the Most High in the vale, led by Bishop Anselm of Saint's Ford; wants tithes and order. |
| `faction.order-of-the-pyre` | The Order of the Pyre | lawful | — | St. Hilde's witch-hunters; zealous, sometimes right, often cruel. |
| `faction.deepdelve-compact` | The Deepdelve Compact | lawful | — | The dwarven miners' guild; wants fair shares and safe tunnels. |

Add `rivals` to the existing two only if missing. The other six world factions (Greenwardens, Collegium, hedge mages, House Fennimore, Crown Assessors, Crowned Circle) are **not** needed yet; the engine must not assume a fixed list.

Companions (two new files; Wren exists). Add `approvalStart` (default 0), `warningAt`, `confrontAt` only where they differ from defaults (none do yet).
| ID | Name | Class | Values | Approves | Disapproves |
|---|---|---|---|---|---|
| `companion.tobias-underhill` | Tobias "Tobs" Underhill | rogue, halfling | chaotic, neutral | cleverness, mercy toward the desperate, getting paid | zealots, pointless rules, abandoning a friend |
| `companion.aurelian-vance` | Magister Aurelian Vance | wizard, human | lawful, neutral (drifting evil) | curiosity, ambition, using every tool, bending rules for knowledge | destroying Elder Age lore, superstition, the Order of the Pyre |

Tobs: former Hollow Banner, quick and funny, with a guilty secret (keep the secret out of his public description). Vance: Collegium wizard studying the breach; brilliant, charming, hungry for knowledge. Link existing quick-start/test builds to these IDs if they're currently loose.

Individuals (four new files): `individual.elinor-thorne`, `individual.anselm`, `individual.matthias-rook`, `individual.harwick` (see S-4).

Standing settings: one data file (e.g. `Data/Settings/standing.json`, a new `settings` content type or similar) holding the thresholds, words, rival ratio, Mark stages and amounts, drift amount and companion defaults.

### Tests (4-6)
Clamping; every word boundary; morality labels at ±29/±30; rival change and rounding, no chaining; Mark stages at 19/20, 44/45, 69/70; warning and confrontation fire once and re-arm; loyalty bonus appears at +30 and is a status bonus; drift +5/−5 and no reaction from neutral companions; unknown IDs throw; events carry the right visibility.

**Done when:** the API, data and UI above work; tests pass; a debug panel (or test scene buttons) can change values and show the toasts and Standing tab; pushed. Screenshot of the Standing tab and a toast.

---

## 4-7 Story flags

- **F-1:** flags are content IDs: `flag.<name>` in kebab case (`flag.harwick-spared`, `flag.bandits-killed`). Like every ID, never renamed or reused.
- Each flag is **declared in data** (`Data/Flags/`, one file per flag, or one file per pack listing many; Claude Code's choice, but each flag needs ID, `pack`, type `bool` or `int`, default, and a one-line note of what sets it). Declaring flags lets the validator catch typos in Yarn and quests.
- One global `StoryFlags` store in `Crpg.Game`: `GetBool`, `GetInt`, `Set`, `Increment`, `IsSet` (true if changed from default), change event. Unknown flag IDs are errors. Any content pack can read or write any declared flag; a DLC can declare new ones.
- Flags declared by a pack that isn't loaded still keep their saved values (so a save made with a DLC and loaded without it doesn't lose them; see 4-4).
- A few test flags for the test scene, plus first real ones the slice will need are fine to stub (e.g. `flag.tobs-secret-revealed`, `flag.proof-given-to`, int: 0 none, 1 Thorne, 2 Anselm, 3 Fennimore, 4 Blackwood).

**Tests:** defaults, set/increment, type mismatch errors, unknown ID errors, undeclared-pack values survive.

**Done when:** store, data type and validator checks work; tests pass; pushed.

---

## 4-4 Save system

- **SV-1 Format:** plain, indented JSON (Newtonsoft), one file per save, with a top-level `saveVersion` (integer, starts at 1). Files in `Documents/CRPG/Saves/` (same root as the portraits folder).
- **What a save holds:** save version; game build version; list of content packs (ID and version) in use; timestamp, play time, location name and party level (for the slot list); a small thumbnail screenshot (PNG next to the JSON, same name); the current scene and party positions; the party clock; every party and reserve character's full state (build choices, level, XP, HP, conditions and durations, spell slots/focus points/prepared spells, reaction toggles, inventory with grid positions and item state like charges, invested items); the shared stash; coins; all player standing values, `met` set, warning re-arm state and the standing log (4-6); all story flags (4-7); a quests section (empty object until M5); a dialogue section for Yarn variables and visited nodes (filled by 4-5). **Everything by ID**, never by name or path.
- **Migrations:** a chain of steps, each upgrading version N to N+1 on the raw JSON before it's read. Keep a **v1 fixture save** in the tests and keep it loading forever. Loading a save **newer** than the game refuses with a clear message.
- **Missing content:** if a save uses a pack or an ID that isn't loaded, warn the player and list what's missing; keep unknown data in the save (round-trip it) instead of dropping it.
- **SV-2 Slots:** unlimited manual saves (player can name them, overwrite and delete with a confirm); **one quicksave** (F5 save, F9 load, keys rebindable later); **3 rotating autosaves**.
- **SV-3 Autosave** when entering a new area/scene, after each fight ends, after resting, and before story choices marked `autosaveBefore` (a hook 4-5 calls). Skip if one happened in the last 30 seconds (data setting).
- **SV-4 No saving during combat:** the save buttons and F5 are disabled in combat with a short message. Loading is allowed any time.
- **UI (UI Toolkit):** Save and Load screens from the main menu (Continue = latest save) and an Esc menu in game; each slot shows thumbnail, name, location, party level, date and play time; autosaves and the quicksave are labeled.

**Tests:** round-trip every part of the state (save → load → compare); the v1 fixture loads; a fake v2 migration test; newer-version refusal; missing pack/ID keeps the data; autosave rotation keeps 3; quicksave overwrites; combat blocks saving. PlayMode: save mid-scene, change things, load, and everything is back (party positions, HP, inventory, standing, flags).

**Done when:** saving and loading work from the menus and keys; tests pass; pushed. Screenshot of the Load screen.

---

## 4-5 Dialogue (Yarn Spinner)

Install **Yarn Spinner** (pre-approved; note the version in the Result line). Scripts live in `Assets/_Project/Dialogue/`.

### Connections (Yarn commands and functions)
Names are suggestions; keep them short and consistent and list them in a `Dialogue/README.md` for the writers.
- **Standing:** functions `standing("faction.grey-company")`, `standing_word(id)`, `morality_label()`, `mark_stage()`; command `<<standing id amount>>` (shows the S-9 note when visible); `<<meet id>>` adds to the `met` set; `<<mark favor>>`, `<<mark gift>>`, `<<mark rite>>` use the named amounts.
- **Flags:** `flag(id)`, `flag_int(id)`; `<<set_flag id value>>`, `<<inc_flag id>>`.
- **Party:** `in_party(companionId)`, `approval_word(companionId)`.
- **Checks (D-1):** an option shows its check as "[Diplomacy DC 15]" (skill name and DC; no odds). The **rules engine** rolls it with the speaking character's real modifier (main character by default; allow choosing another party member if the check says so), with degrees of success available to the script (`check_result()` returns crit success / success / failure / crit failure). Show the roll and result briefly in the dialogue and log it.
- **D-2 Failed checks are final:** after an option's check is attempted, it can't be picked again (it shows greyed with the result) for the rest of the game, unless the option is tagged `#retry_on_improve`, in which case it reopens once the character's modifier for that skill is higher than at the failed attempt. Track attempts in the save.
- **D-3 Mark whispers:** lines tagged `#mark` show as **[The Mark]** in their own color and italics (pick a sickly violet or similar that fits the moody palette; put it in `crpg.uss`). Offers appear as normal choices like "[Accept the Mark's gift]" and call `<<mark ...>>`; a declined offer is just another option.
- **D-4 Companion interjections:** a convention for nodes or lines that only run if a companion is in the party (and optionally at an approval word or better/worse), shown with that companion's name and portrait. Document the pattern in the README.
- **Autosave:** a `<<autosave>>` command (the 4-4 hook) for before big choices.
- Yarn's variable storage is saved and loaded with the save file (4-4's dialogue section).

### UI (UI Toolkit)
Bottom-of-screen dialogue panel: speaker name and portrait, line text (click or Space to continue), numbered options (keys 1–9), check labels, greyed used checks, [The Mark] styling, companion interjections with their portraits. Game time pauses and party movement is locked during dialogue. Standing toasts (S-9) still appear.

### Test conversation
Add a test NPC to the test scene with one conversation that uses everything: a Diplomacy check with a final failure, a `#retry_on_improve` check, a flag set and read back, standing changes with notes (one faction, one individual, one companion), `<<meet>>`, a [The Mark] whisper and offer (accept raises the Mark score), and a Wren and Tobs interjection. Keep it in-setting, Teen, original wording, and clearly a test (e.g. a Silverdell gate sergeant). This is not the real slice dialogue; M5 writes that.

**Tests:** EditMode tests for each command/function against the standing and flag services; check rolling and degrees; the final-failure and retry rules; variable storage round-trips through a save. PlayMode: run the test conversation start to end on a scripted path.

**Done when:** the test conversation plays fully in the test scene; tests pass; pushed. 1–2 screenshots: a line with a check option, and a [The Mark] whisper.

---

## For the Decisions Log (filled in by the project manager)
Record each task's Result-line choices after review.
