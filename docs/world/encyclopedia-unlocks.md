# Encyclopedia unlock keys → flags (PM, 2026-12-17)

For GG-E. `docs/world/encyclopedia.md` uses the world-building chat's unlock keys. This table maps each key to what the game checks. A page or section unlocks the first time its check is true and stays unlocked.

| Key | Check |
|---|---|
| `start` | always |
| `[A]` | `flag.m1-woke` |
| `[B]` | `flag.rook-arrived` |
| `m2-camp` | `flag.m2-thorne-met` |
| `lead.powder` / `lead.road` / `lead.debts` | `flag.m2-lead-brunna` / `flag.m2-lead-hale` / `flag.m2-lead-penn` |
| `m3` | `flag.m2-entered-mine` |
| `tobs-joins` | `flag.m3-tobs-found` |
| `[C]`, `m4` | `flag.vance-arrived` (or `flag.m4-started`, whichever is set first) |
| `dream-1` | `flag.m4-dreamt` |
| `m5` | `seen:deep-works` (first visit to the Deep Works scene) |
| `m5-evidence` | `flag.m5-evidence-found` |
| `tobs-secret` | `flag.tobs-secret-revealed` |
| `m6` | `flag.m6-entered` |
| `ward-mended` / `ward-broken` | `flag.m6-ward-mended` / `flag.m6-ward-broken` |
| St. Corvin's rite performed | `flag.m6-corvin-rite` |
| `[D]` | `flag.night-before-started` |
| `[E]` | `flag.m7-done` |
| `[E-thorne]` / `[E-church]` / `[E-bank]` / `[E-blackwood]` | `flag.m7-proof-thorne` / `-church` / `-bank` / `-blackwood` |
| `s1`…`s6` | `flag.sN-offered` |
| `s1-done`…`s6-done` | `flag.sN-done` |
| `c1`…`c3` | `flag.cN-started` |
| `c1-done`… | `flag.cN-done` |
| `flag.vance-refused` | as written |
| `mark:spreading` / `mark:marked` | Mark score ≥ 20 / ≥ 45 (Decisions S-5) |
| `firearms-on` | `settings.firearms` is on |
| first [The Mark] line | new `flag.mark-voice-heard`, set the first time a [The Mark] line is shown |
| first Mark favour offered | `flag.mark-boon-offers` ≥ 1 |
| cleric hero and first favour accepted | hero class cleric and `flag.mark-offers-accepted` ≥ 1 |
| oracle or exemplar hero, after M2 | hero class oracle or exemplar, and `flag.m2-leads-done` |
| `met:<person>` | new automatic trigger `flag.met.<person-id>`: the first conversation with that person (their `person.*` or NPC ID) |
| `seen:<place>` | new automatic trigger `flag.seen.<place-id>`: the first time the party enters that scene, area or named location |
| `read:<book>` | new automatic trigger `flag.read.<book-id>`: the first time the Library records that text. `read:R22` is the Crowned Circle note (R22); `read:collegium-licence` is `book.collegium-licence`; `read:lamp-oath` is `book.lamp-oath`. |
| `fought:<creature>` | new automatic trigger `flag.fought.<creature-id>`: the first fight with a creature of that ID (`fought:touched` = any creature with the Touched trait) |
| `met:dace` (only if saved) | `flag.met.dace-hollin` and `flag.m1-miner-saved` |
| `seen:reedbeds` | release 2 (the reedbeds aren't a release-1 scene); that section stays locked unless `met:hobb-twins` |

**Old saves:** on load, set the new `met`, `seen`, `read` and `fought` flags from existing records where possible: the Library list, the bestiary facts earned, the scenes in the travel memory (EE-1), and the dialogue memory. Then work out every unlock.

**If a flag here doesn't exist under exactly this name:** use the nearest existing one and list it in the GG-E Result line.
