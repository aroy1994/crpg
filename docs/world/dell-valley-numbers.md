# The Dell Valley: numbers (PM, 2026-12-17)

**For Claude Code, Batch 13.** The numbers that go with `docs/world/dell-valley.md` (the owner approved the doc and asked the PM to set every number). Put them all in data and `settings`, never in code. Display units: penny = cp, shilling = sp, crown = gp (10 cp = 1 sp; 10 sp = 1 gp).

**Sources checked (2026-12-17):** Player Core's Basic Services and Cuisine (Archives of Nethys, Rules: Player Core chapter 6, Services): mug of ale 1 cp, poor meal 1 cp, square meal 3 cp, bed for one 1 sp, floor space 3 cp, private room for two 8 sp, stabling 2 cp a day, bottle of wine 1 sp, unskilled hireling 1 sp a day, skilled hireling 5 sp a day. DCs use the engine's existing **level-based DC table and simple DCs** (already fact-checked in Phase 4; simple DCs: untrained 10, trained 15, expert 20, master 30). **Nothing here comes from Paizo's kingdom or camping rules** (Holdings H1 applies to them too): the comfort bonuses below are our own.

## 1. Corrections to the doc (approved with it)
1. **Graves:** six fresh mounds plus **Brannoc Stone's cairn** in the Compact's corner (seven buried; two still beneath the hill). `examine.fresh-graves` reads "Six mounds of new earth …".
2. **Durgan's line** (`topic.durgan.the-graves`): "I made the iron lamp-hooks for the new row. Seven. I'd rather have made seven ploughshares." The grave markers stay painted wood until the stone.
3. **The milestone** (`examine.milestone`): use the text in the doc ("an imperial milestone with the worn crowned stag … SILVERDELL I · MERROW XXV"); ignore the reference to "Found in the World F40" (only F1–F10 are approved).
4. **Market day is Wendelsday; church is Hildesday** (calendar canon); the Batch 13 spec now says so.
5. **Still to come from the world-building chat:** the "who you are" options (FF-13) and the 24 camp conversations (FF-12). Until they arrive, Claude Code drafts them per the standing rules and lists them.

## 2. Food, drink and beds (Leaffall prices in Silverdell)
Rules price → Silverdell price. Food made with flour runs up to **×2** while the mine is shut (stages A–D: carters charge more for the Gorge road), then falls back to ×1.25 in [E-thorne], [E-church] and [E-bank], and stays ×1.5 in [E-blackwood] (`settings.dell.shortage`). Everything else stays within GG-5's ±25%.

| ID | Item | Rules base | Price in game |
|---|---|---|---|
| food.strike-stew | Mutton and barley stew, bread | square meal 3 cp | 4 cp |
| food.strike-dripping | Bread and dripping | poor meal 1 cp | 2 cp (shortage) |
| food.strike-cheese | Dell cheese and an apple | poor meal 1 cp | 2 cp |
| food.strike-trout | Trout fried in butter | square meal 3 cp | 4 cp (only after `favour.dewberry-trout`) |
| food.strike-rabbit-pie | Rabbit pie | square meal 3 cp | 4 cp |
| food.strike-ale | Ale, a cup | mug of ale 1 cp | 1 cp |
| food.strike-small-beer | Small beer | (below ale) | 1 cp for two cups |
| food.strike-cider | Old Dell cider | mug of ale 1 cp | 1 cp |
| food.strike-hot-cider | Hot spiced cider | — | 2 cp ([night] or [rain]) |
| food.strike-bed | A bed for the night | bed for one 1 sp | 1 sp |
| — | A stall in the stables | stabling 2 cp | 2 cp |
| food.market-veg | Three apples or roots | poor meal 1 cp | 1 cp |
| food.market-pie | Mutton pie (Sybil) | poor meal 1 cp | 2 cp (1 cp after `favour.sybil-pies` kind) |
| food.market-eggs | Four eggs | — | 1 cp |
| food.market-hen | A boiling hen | — | 4 cp |
| food.market-cider-jug | Jug of cider | — | 3 cp |
| food.market-flour | Flour, a day's measure | — | 2 cp (shortage) |
| — | Dorcas's cloak | rules price for a cloak | rules price |

## 3. Comfort bonuses (FF-5; our own, modest)
- **Well fed** (`effect.well-fed`): eat a square meal or better (tavern stew, a pie, a camp meal you cooked). **Temporary Hit Points equal to your level**, lasting until your next rest. Doesn't stack with itself; a poor meal (bread and dripping) gives nothing.
- **Well rested** (`effect.well-rested`): sleep in a rented bed, a camp bunk or the manor. **+1 status bonus to Perception checks until your next rest**, and you wake without fatigue. Sleeping rough gives nothing and costs nothing.
- Both show as small icons; both are optional to the game.

## 4. Shrine blessings (FF-4; once a day per character, our own)
All are **status bonuses**, so they don't stack with each other or with other status bonuses; a new blessing replaces the old. Duration **1 hour** unless stated. Praying takes 1 minute (out of combat).
| ID | Saint (shrine) | Effect |
|---|---|---|
| blessing.wendel | St. Wendel (chapel altar) | +1 status bonus to Athletics checks |
| blessing.mara | St. Mara (well niche) | Regain Hit Points equal to your level (instant; once a day) |
| blessing.corvin | St. Corvin (lychgate lamp) | +1 status bonus to saving throws against effects from undead and the Touched, until your next rest |
| blessing.gerard | St. Gerard (wayside shrine; leave 1 cp) | +1 status bonus to Survival checks until your next rest |
| blessing.aldric | St. Aldric (the camp's spear rack) | +1 status bonus to Will saves against fear effects |
| blessing.isolde | St. Isolde (Brack's niche) | +1 status bonus to Perception checks to Sense Motive |
| blessing.hilde | St. Hilde (chapel side altar) | +1 status bonus to Intimidation checks |
A cleric of the shrine's own saint gets the effect for twice as long. A cleric whose anathema forbids the Mark's bargains and who has a strike (`flag.anathema-strikes` ≥ 1) is refused by their own saint's shrine (a line, no effect) until they atone.

## 5. Gathering, hunting and fishing (FF-4)
**Finding:** one search per plant patch, fishing spot or game sign per game day.
- **Herbs and mushrooms:** find with Nature or Survival; **DC 15** for common ones (feverfew, yarrow, rosehips, willow bark, wood mint, penny buns, jelly ears), **DC 18** for knitbone, elderberries and honey fungus. Knowing what it's for: Medicine or Nature **DC 15** (or ask Goodwife Pike). The **pale cap** is found with DC 15 but has no use; Pike pays 1 cp to keep it out of the stew. **Wakeroot** is never gatherable.
- **Sale to Pike:** common herbs 1 cp each, uncommon 2 cp, mushrooms 1 cp a handful. She pays fair weight; reputation (GG-6) changes it later.
- **Hunting:** track with Survival **DC 15** (rabbit, wood pigeon) or **DC 18** (hare, partridge); take the animal with a Strike against **AC 13** (small game; one hit). **Roe deer are never hunted** (the Lady's beasts). Sale: rabbit 2 cp (skin 1 cp to the tinker), pigeon 1 cp, hare 3 cp, partridge 4 cp (the Lucky Strike, quietly).
- **Fishing** (a calm interaction; one Survival check per cast of about 10 game minutes): trout **DC 15**, grayling **DC 18**; stone loach and minnows need no check (bait). **Old Bishop**: appears on a natural 20 at the Deep Pool, then needs Athletics **DC 25** to land; Barnaby pays **5 sp** and hangs it over the hearth (`flag.old-bishop-landed`). Fishing below the mine catches a boot. Sale: trout 1 cp, grayling 2 cp.

## 6. The tavern (FF-4)
- **Dice (`game.dice`):** a fair dice game against one townsperson, stakes 1–5 cp a throw (no stake above 5 cp). Each round both roll 2d6, high wins. **Cheating:** Deception (or Thievery for loaded dice) against the opponent's **Perception DC**; success wins the round; failure loses it; critical failure is **caught**: the table empties, Barnaby throws the player out for the night, the opponent's memory flag and the town's [thief]-style bark set fire. Wren disapproves of cheating; Tobs approves.
- **Arm-wrestling (`game.arm-wrestle`):** Athletics against the opponent's **Athletics DC** (their modifier + 10). Ursel Gill is the champion (**DC 19**); Durgan **DC 18**; most miners **DC 15**. Best of three; stakes 1 sp; beating Ursel sets `mem.ursel.arm-wrestle-won` and a bark set.
- **The fiddler:** a request costs 1 cp ("silence is two").

## 7. Favours (FF-3): checks and rewards
| Favour | Checks (DC) | Reward (kind) |
|---|---|---|
| favour.lucky-stone | Perception 15 on the miners' path; Diplomacy 15 or pay 5 cp to Tully | 3 cp from Hester (she insists) |
| favour.missing-plate | Diplomacy 15 with Felix | a free meal at the manor kitchen any day |
| favour.road-home | Diplomacy 16 with Brunna (level-2 DC) | Brannoc's small pick (`item.curio-brannoc-pick`, a light pick, rules price, no sale value to the player's conscience) |
| favour.rab-letter | Society 15 to write it well | Rab sober a week; `flag.nan-home` in [E] |
| favour.lettice-stones | — | the names on the memorial |
| favour.washing-stone | Athletics 15 (clear the stone) or Diplomacy 15 | free washing |
| favour.col-letter | Stealth 15 (unseen) or Deception 15 | Col's trust |
| favour.ursel-spear | — (Tarrow's price: 8 sp) | Grey Company standing +3 |
| favour.durgan-apprentice | Diplomacy 16 with Durgan | 10% off at the smithy |
| favour.dewberry-trout | fishing (above) | free stew for 7 game days |
| favour.quince-ditch | Athletics 15 or Crafting 15 | a cider jug a week |
| favour.mill-sluice | Perception 15 at night | 1 sp or a flour measure |
| favour.hamm-lamps | — | `item.curio-lamp-tally`; Compact standing +3 |
| favour.brack-weights | — | 2 cp and one extra hint |
| favour.sybil-pies | — | pies at 1 cp |
| favour.rafe-loan | Diplomacy 18 with Penn (level-3 DC), or pay 4 sp | miners' standing +2 |
| favour.wat-clause | Society 15 | free stabling and cart hire |
| favour.lark-coat | — (coat 1 sp at Hesketh's, or Dorcas for the cloth) | Lark's errands free |
| favour.kell-letter | — | Kell's or Tobin's memory; `flag.kell-letter-posted` or `flag.kell-letter-told` for release 2 |
| favour.gorse-face | Diplomacy 15 at the fire | Grey Company standing +3; `song.long-winter` |
Standing amounts use the existing −100..+100 scale (small: +2 to +3). The selfish endings cost the giver's memory and **−3 to −5** standing with their faction where one applies.

## 8. Jobs (FF-4)
Pay follows the rules' hireling rates: an **unskilled half-day 5 cp**, a full day **1 sp**; a **skilled** job (a check) **3 sp**. Checks at **DC 15**, except `job.copy-roll` Society **DC 16**. `job.strike-cellar` is a fight with 3–4 tunnel rats (pays 3 sp). No job pays more than 3 sp; the board refreshes every 3 game days with 2–3 jobs.

## 9. The memorial and the notices
- Contributions (FF-4): **1 cp or a stone carried from the mine** each; **10 contributions** (or stage [D]) move the memorial to stage 2.
- `notice.dell.lady-reward`: 10 crowns (10 gp) is a story reward, paid only through the existing proof and S1 outcomes; no separate payout.
- `notice.dell.thief` fades after **7 game days** with no further theft.
- `notice.dell.kind-errands` appears after **5 kind favours**.

## 10. Story wiring (decision 8, PM)
1. **Lark's key:** with `found.lark-den` seen, S1's back way into Pratt's needs no Thievery check (the key is under the bank's loose stone).
2. **Kell's letter:** `flag.kell-letter-posted` makes the Ashen path in release 2 start warmer; `flag.kell-letter-told` makes the Tobin path start warmer. Release 1 shows only the memory lines.
3. **Nan home:** `flag.nan-home` in [E] adds Nan to the Grieve shack and two barks; nothing else.

## 11. Numbers for sections 9–10 (approved 2026-12-17, decisions 11–14)
All on the existing scales (Decisions Log S-2, S-5): standing and approval −100..+100, Mark 0–100.

**Approval marks (camp scenes, `who.*` effects):** **+ = +3 · ++ = +8 · − = −3 · −− = −8.** "Approval up" in a `who.*` effect = +3. "Starts higher" (Vance, `who.scholar.2`, `who.wizard.1`) = he joins at **+10** (Friendly) instead of 0; both don't stack. "Approval up whatever you choose next" (`who.rogue.2`) = +5, on top of the choice's own change.

**Standing:** "up a little" = **+2**; plain "standing" = **+3**; a key individual's "trust" = **+5** with that person. "Memory" means only the `mem.*` flag, no number.

**Checks:**
- "Without a check" / "no check" = automatic success.
- "Easier" = the check's DC −2 (the rules' "easy" adjustment).
- Base DCs for the valley stay as in section 7 (simple trained DC 15; level-based 16 at level 2, 18 at level 3).
- `who.elf.3`, the extra lie: +1 circumstance bonus to Deception; on a failure Rook's suspicion rises **2 steps** instead of 1.
- `camp.tobs-tag`: Perception vs Tobs's Deception DC (his data), not "Insight".

**Prices:**
- "Better prices" / "prices drop" / "discount": **10% off** at that seller (Hesketh's, Tarrow's, Durgan; Coldwell's flour). Discounts don't stack; the best one applies. They sit inside Batch 14's ±25% band.
- `who.veteran.3`: respec at the drillmaster **25% off**.
- `who.dwarf.3`: one free repair of one item (no cost, no check).
- `who.halfling.1`: a free stew once a day for 3 game days ("well fed").
- `who.elf.4`: the cider reward doubled (two jugs a week).
- `who.miner.4`: pay doubled (6 sp); no check.

**Small effects:**
- `who.fighter.1`: +1 circumstance bonus to damage rolls with that one weapon for the next fight.
- `who.saint.gerard`: +2 circumstance bonus to Perception to notice found stories and hidden pickups for 1 game day.
- `who.scholar.3`, `who.elf.2`: the same one-time Recall Knowledge bonus lore books already give.
- `who.halfling.2`: one free Lucky Strike rumour per night until `flag.m4-started`.
- `who.saint.hilde`: Rook's suspicion rises at half rate while the mark is hidden (round down).
- `who.sorcerer.2`: with Vance's licence suspicion **−1 step**; without, **+1**; occult bloodline **+2**.
- `who.saint.morwen`: if anyone but Osgood is near enough to see, Rook's suspicion +1.

**Mark (decision 14):**
- An obeyed camp whisper (`camp.vance-dream`) = **+3**, the same as a favour.
- A refused one (`camp.vance-name`) = **−1**.
- No other camp scene moves the Mark. A cleric whose anathema forbids bargains is warned before obeying, as for any whisper.

**Unlocks in section 10:**
- "Wren Friendly or better" = approval ≥ +10.
- `camp.mark-marked` = Mark ≥ 45.
- "Wren Loyal" = ≥ +30.
- `camp.vane-coin` widows kept within **3 game days**.
- Only one camp scene per rest; if several unlock, the newest story step wins, then the one with the most companions present.

## 12. Condition tags → flags (for Claude Code)
| Tag | Check |
|---|---|
| [A] | `flag.m1-woke` and not `flag.rook-arrived` |
| [B] | `flag.rook-arrived` and not `flag.m3-done` |
| [C] | `flag.m4-started` and not `flag.night-before-started` |
| [D] | `flag.night-before-started` and not `flag.m7-done` |
| [E] / [E-x] | `flag.m7-done`; ending from `flag.proof-given-to` (`flag.m7-proof-thorne / -church / -bank / -blackwood`) |
| [after-rook] | `flag.rook-arrived` |
| [after-debts] | `flag.m2-lead-penn` |
| [after-powder] | `flag.s1-bill-found` |
| [after-m6] | `flag.m6-entered` |
| [after-vance] | `flag.vance-arrived` |
| [friendly] | that person's standing ≥ +10 |
| [rep+] / [rep-] | Free Lords standing ≥ +10 / ≤ −10 |
| [blackwood] | `flag.m7-proof-blackwood` |
| [saved] | `flag.m1-miner-saved` or `flag.m3-miners-saved` |
| Dace alive | `flag.m1-miner-saved` |
| [mark] | Mark ≥ 20 and the mark not hidden |
| [gloves] | the mark hidden by gear (Batch 12's hiding check) |
| [thief] | Batch 12's "seen stealing" state (DD-5); if none, add `flag.seen-stealing` with a 7-day timer |
| [Corvins-Night] | calendar date 1 Frostfall |
| Rook's hand check | `flag.m2-rook-truth` / `-lied` / `-evaded` |
| First dream | `flag.m4-dreamt` |
| Vane's coin | `flag.m4-vane-bribe-taken` / `flag.m4-vane-refused` |
| Tobs after M5 | `flag.m5-tobs-forgiven`, `-witness`, `-witness-forced`, `-leverage`, `-turned-in` |
| Vettel lives | `flag.m5-vettel-custody` |
| Breach | `flag.m6-ward-mended` / `flag.m6-ward-broken` |

**New flags from this doc** (declare in data):
- `flag.wren-asked-rubbing`, `flag.tobs-tag-seen`, `flag.tobs-named-vettel`
- `flag.overheard-watch`, `flag.vance-saw-mark`, `flag.fragment-promised`
- `flag.vane-coin-widows`, `flag.lark-pickpocket`, `flag.circle-seen`
- `flag.nan-home`, `flag.kell-letter-posted`, `flag.kell-letter-told`

**Check before building:** if a listed flag already exists under a nearby name (for example `flag.m5-tobs-named` vs `flag.tobs-named-vettel`), reuse the existing one, and note it in the Result line.

## 13. Topic names
Section 9 sometimes names a topic that section 3 calls something else. Use these:

| Section 9 says | Use |
|---|---|
| `topic.pike.the-wood` | `topic.pike.elves` |
| `topic.ursel.sister` | `topic.ursel.the-eastmarch` |
| `topic.will.the-barn` | `topic.will.the-tithe-barn` |
| `topic.nicolas.flour` | `topic.nicolas.the-price-of-bread` |
| `topic.brack.figures` | `topic.brack.penn` |
| `topic.prudence.the-plate` | `topic.prudence.the-silver-plate` |

Dewberry and Rafe have no topic list, so their `who.*` lines are single talk options. The repo copy already uses the right names.
