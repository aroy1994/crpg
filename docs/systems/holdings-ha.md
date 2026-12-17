# System spec: Holdings H-A (engine only)

**Written by the PM, 2026-12-15. Owner approved running H-A now (2026-12-15, 15:39).** Source design: the project doc "Design - Holdings Management" (decisions H1–H20, approved 2026-12-14). This spec copies everything H-A needs from it; ask the owner to paste a section only if something here is unclear.

## Goal
Build the holdings system's **engine** in plain C#: data types, settings, state, the Reckoning logic, Strain and crisis rules, saves, and tests, including a balance simulation. **No scenes, no UI, no Yarn content, no art.** H-B to H-G (screens, the Lowmere scene, content, the barony map, the defence set piece) come after 1.0.

**Why now:** it is pure C# and data, so it can't disturb release 1. The owner is playtesting 0.1.5 from `C:\Users\antho\CRPG-Playtest\0.1.5\` while this runs.

## Hard rules for this batch
1. **Release 1 must not change.** No scene, prefab, UI, Yarn, art or build change. No change to any existing data file except adding optional fields (below). A release-1 save loads and plays exactly as before; nothing may assume a holding exists.
2. **Never touch `C:\Users\antho\CRPG-Playtest\`** or the owner's saves, options or logs. Don't run any built player while the owner may be playing (no fps runs).
3. Engine code goes in **`Crpg.Game`, namespace `Crpg.Game.Holdings`**, with no UnityEngine reference. EditMode tests only (`Assets/_Project/Tests/EditMode/Holdings/`).
4. **The holding keeps no reputation, approval or morality of its own.** It reads and writes those only through the existing `PlayerStanding` and story-flag services.
5. **Original system (H1).** Never use these words in code, data or comments as terms: Culture, Economy, Loyalty, Stability, Unrest, Ruin, Fame, Infamy, Resource Points, Build Points, "kingdom turn", Kingmaker. Nothing is taken from Paizo's or Owlcat's kingdom rules.
6. **Content data goes in a test or sample form only.** The real release-2 content (matters, structures' final numbers) is written later. Put H-A's sample data in a **new content pack `pack.release2`** (`Assets/_Project/Packs/Release2/`), switched **off** in play mode and builds by default, like the test DLC. Engine code ships in the base game; content ships in the pack.
7. Every number lives in **`settings.holdings`** (data), never in code.
8. Commit after each task, run all EditMode tests before each commit, push when the batch is done.

## Words used (all approved, W20)
- **Holding stats:** Hearth (people), Purse (trade), Wall (defence), Word (law and good name). 0 to 10; **the Manor caps at 5**, the Barony at 10.
- **Resources:** Crowns (the holding's own treasury), Stores (food and material, one number), Labour (working hands per Reckoning; grows with Hearth).
- **Strain:** the one trouble track, 0 to 10.
- **Reckoning:** one sitting of court, chosen by the player.
- **Tiers:** the Manor, the Barony.
- **Seats:** Steward (Purse), Captain (Wall), Reeve (Hearth), Magistrate (Word); the Barony adds Envoy and Loremaster.
- **The Raven's shadow:** Blackwood's hidden pressure track, 0 to 5.
- **The Raven's due:** what a Blackwood tenure owes.

## HA-1 Data types and settings
New content types (JSON, one file per item, permanent IDs; loaders, validation and registry entries like every other type). **The PM checked the registry on 2026-12-15: none of these prefixes is in use.** Structures never use `build.*` (taken by character builds).

| Prefix | Holds |
|---|---|
| `holding.*` | A holding: display name, plot count by tier (Manor 12; a thin case 9 until the hall's first upgrade), stat caps by tier, the hall structure, scene name (string only; no scene yet) |
| `tenure.*` | Terms under a patron: patron (an individual or faction ID), dues (kind and amount), starting stats, resources and Strain, starting structures, the watcher (an individual ID or none), matters it unlocks |
| `seat.*` | A council seat: the stat it serves, the skills that count, tier |
| `structure.*` | A structure: three levels, each with costs (Crowns, Stores, Labour, Reckonings to finish), stat gains, and adventure effects as tagged entries (engine reads only the tags in H-A) |
| `site.*` | A barony site: plots (3), bonus, terms (sworn, bought, protected, taken) |
| `matter.*` | A court matter: conditions, a Yarn node name (string only), rulings with results (stat, resource, Strain, standing and flag changes), "leave it" worsening, check (seat, DC step) |
| `project.*` | A multi-Reckoning work (2 to 4 Reckonings), costs, results |
| `errand.*` | An errand: skill, DC step, results by degree; failure means empty hands or the follower rests one Reckoning; **no one dies on an errand** |
| `settings.holdings` | Every number below |

**Seat candidates** are optional fields on existing `companion.*` and `individual.*` data (best seats, perk tag, trouble tag). Adding them must not change those files' other fields; add them only to a few sample entries in `pack.release2` overrides, not to base data.

**`settings.holdings` defaults (from the design; Claude Code may not change them, only report):**
- Stats 0–10; Manor cap 5; Barony cap 10.
- Reckoning gap: **7 game days** after the last.
- Income banked while away: **up to four weeks' worth** (4 Reckonings' income).
- Holding check bonus: **matching stat ÷ 3, rounded down**.
- Advisor approval modifier: Devoted +2 · Loyal +1 · Friendly or Neutral 0 · Uneasy −1 · Disillusioned or worse: gives up the seat after one warning.
- Empty seat: the player's own skill **at −2**.
- Strain bands: **0–3 Settled · 4–6 Grumbling (−1 to holding checks, an advisor warning) · 7–9 Troubled (one structure closes until Strain drops; a confrontation scene flag) · 10 Crisis (a crisis quest flag; afterwards Strain resets to 5)**.
- Ruling by fear: **while Wall ≥ Strain, no crisis fires** (Strain still rises; nothing is cured).
- Tier 2 needs: **all four stats ≥ 4**, plus a main-story flag and a recognition flag (both flag IDs in settings; the PM picks them later; leave placeholders `flag.barony-story-step` and `flag.barony-recognised`).
- Barony sites: **up to 6**. Barony seats: 6.
- The Raven's shadow: 0–5; **advances only when a named main-story flag is set**, never by time.
- Lord's share: a small fixed fraction of the holding's income each Reckoning (default **10%**, PM placeholder; report if the simulation says otherwise).
- Bank loans and liens: missed payment → a lien on one plot (its income goes to the bank); a second → a bank clerk takes a seat; **never the whole holding**.

**Done when:** the types load, validate (unknown or wrong-prefix IDs throw), and appear in the registry; sample data in `pack.release2` loads only when that pack is switched on; EditMode tests cover loading and validation.

## HA-2 State and the Reckoning
`HoldingState` (plain C#): tier, tenure ID, stats, resources, Strain, each plot's structure ID and level (or empty, or ruin), each seat's holder, the court queue (matter IDs and how long each has been left), projects and errands in progress, the game day of the last Reckoning, banked income, sites and their terms, the Raven's shadow, the stored roll seed, closed structures, wardship state, liens.

`Reckoning` service, five steps (H5):
1. **Ledger:** income in (banked income capped), dues paid by tenure (service: a flag/quest request, never coin; tithe: a tenth of income; the note: a fixed payment; the Raven's due: silver), finished works applied, the lord's share offered.
2. **Court:** two or three queued matters; each ruling applies its results; "leave it" is an explicit choice that worsens it next time (H5: no matter expires; a problem worsens only when heard and left).
3. **Works:** start, upgrade or continue structures and projects, paying costs; time counted in Reckonings, never days.
4. **Errands:** send followers; resolve returned ones by check.
5. **Summary:** a result object listing every change (for the UI later).

Rules:
- **A Reckoning never starts on its own**; `CanHoldReckoning(day)` enforces the 7-day gap.
- **No reload luck (H12):** the seed is drawn and stored when a Reckoning opens; every check in it uses that seed. Same seed and same choices → same result.
- **Holding checks (H11):** d20 + the seated advisor's real skill modifier (from their build, through the rules engine) + stat ÷ 3 + the approval modifier, against the **existing level-based DC table** for the party's level, with the matter's DC step. Four degrees of success with the existing nat 20/nat 1 rule. Empty seat: the player's skill at −2.
- **Standing writes** (morality, faction, individual, companion approval) go through `PlayerStanding`; flags through the story-flag store. Rulings never show an execution, torture or a pyre (content rule for later writers; no engine effect).
- **Steward mode (H6):** an option that makes safe choices automatically: slower growth, **can never reach a crisis**, story matters still come to the player (the engine marks them "needs the lord").
- **Wardship:** the worst crisis outcome; the patron runs part of the holding (income and perks drop; the player keeps the hall, rest and stash); a recovery flag ends it. **Never game over; the holding is never lost for good.**

**Done when:** EditMode tests cover every rule above, including: the 7-day gap; banking and its cap; each tenure's dues; each Strain band and its effect; crisis then reset to 5; Wall masking Strain; steward mode never reaching a crisis; wardship and recovery; liens and the clerk seat; tier-up conditions; the approval modifier and seat loss after a warning; empty seats at −2; same seed → same Reckoning; every standing and flag write goes through the existing services (use test doubles to prove it).

## HA-3 Saves
- A new **`holdings`** section in the save, added the way Batch 4 added story state. **Additive:** a save without it loads with no holding. Bump the save version only if the existing migration rules require it; if you bump it, write the migration and keep every older fixture loading.
- Everything by ID; unknown IDs from a missing pack are kept as raw JSON and written back, as today.
- A new fixture `Tests/EditMode/Fixtures/save-holding-v<n>.json` with a holding mid-Reckoning-cycle (a structure building, an errand out, a lien, Strain 5, the Raven's shadow at 2). It must load forever.

**Done when:** round trip (save, load, save: identical files); the new fixture loads; every existing fixture still loads and plays as before; the release-2 pack removed and restored keeps the holding data.

## HA-4 Balance simulation and summary
A `HoldingsBalanceTests` simulation, like the existing `BalanceTests`: **20 Reckonings for each of the four tenures** (Thorne, Bishop, bank, Blackwood) under **three scripted play styles** (careful, neglectful, harsh), with sample structures and matters from `pack.release2`.

It must prove:
- no tenure dead-ends (every run can still build and recover);
- **steward mode never reaches a crisis;**
- **the Blackwood start (Hearth low, Strain 3) is recoverable;**
- the harsh style can hold order by Wall, and collapses when Wall drops;
- the Manor caps at 5 and tier 2 is reachable only with the conditions met.

Write `docs/holdings-ha-summary.md`: what was built, the test counts, the simulation's numbers per tenure and style (stats, Strain and Crowns over time), any default in `settings.holdings` that looked wrong (report, don't change), and questions for the owner. Mark HA-1 to HA-4 `[x]`, commit and push.

**Estimate:** one overnight run, about 4–8 hours.
