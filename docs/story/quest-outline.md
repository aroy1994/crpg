# Quest Outline: First Release (approved 2026-12-12; review fixes applied 2026-12-12)

Approved by the owner on 2026-12-12, including the new names (Foreman Jory Coombs, Sergeant Mags Vettel, Edwin Harrow, Elsa Reed), the ward-stone choice, and keeping S6. Background: `docs/world/starting-town-and-dungeon.md`, `docs/world/companions.md`, `docs/world/religion-and-magic.md`.

**The Mark:** the score starts at **10** from the marking; at Faint it's faintly visible on a close look (Rook's M2 hand check). About 8 favor offers across the release, so always accepting ends in Marked (about 54); Claimed is for release 2. Mark offers carry a warning for clerics whose saint's anathema forbids them; accepting breaks anathema until the player atones with Father Tobin. Rook, Tobin and Vance have extra lines by the player's magic tradition and saint.

**Name rule:** the Prisoner's true name (Vaelthas) never appears in anything the player can read in this release: not in dialogue, speaker labels, the journal, items, the HUD or the end screen. Use "the Unwritten King", "the Prisoner", "the voice" or [The Mark]. Never give him a "Whispering" title.

Levels: the party starts at 1, reaches 2 around the end of the Upper Workings, and 3 before the Breach. Main story fights are fixed level; side quests scale within their range.

## Main quest: "The Unwritten Door"

### M1. The Sealed Order (prologue, level 1)
- The player rides to the Deepdelve mine with Lady Thorne's sealed order: stop digging in the new deep gallery, where miners found strange carvings. It's for **Foreman Jory Coombs**.
- One opening line per background explains why Lady Thorne trusted this player with the order (the miner knows Coombs, the veteran rode for her in the war, the acolyte carries letters for Father Tobin, and so on).
- The blast goes off on arrival. The player is thrown toward the deep gallery. The carvings split, something cold rushes past, and **the Prisoner marks the player**. First [The Mark] whisper.
- A short escape to the surface: a collapsing tunnel, a few vermin, helping one injured miner. This is the combat and movement tutorial.
- The player wakes in the **Chapel of St. Wendel**, where Father Tobin tends the wounded. Foreman Coombs is among the dead; the order is still sealed in the player's pocket.

### M2. Ashes and Accusations (level 1)
- **Lady Thorne** summons the player. The order arrived too late; she trusts them for trying, and takes them into her service: find out who caused the blast.
- **Inquisitor Matthias Rook** was already at Saint's Ford and arrives the next day. He holds his hearings in Father Tobin's chapel and questions every survivor. First suspicion check: a close look at the player's hand (hide the mark, lie, or tell the truth).
- Lady Thorne names the deadline: her debts come due on the last Saints' Day.
- **Lady Thorne sends the player to the Grey Company camp to hire an escort. Wren Ashby joins there** (always; she stays recruitable at the camp until M7 if the player leaves her).
- Three leads (any two move the quest on):
  - **Brunna Ironvein:** her miners smelled blasting powder, not mine gas. No accident.
  - **Captain Hale:** what his scouts saw on the Ravensmoor road the night before the blast (riders, a cart of kegs).
  - **The debts:** Master Ludo Brack or Hettie Larch lets slip that someone is buying up Lady Thorne's debts. Penn admits only what a check forces out of him ("an offer I was obliged to pass on").
- Brunna's crews clear the mine gate while the player works the leads; it opens once two leads are done. Ends on entering the mine.

### M3. The Upper Workings (levels 1–2)
- Rescue the **trapped miners** (Brunna's map shows where). Some can be saved only by choosing them over speed. Saved miners turn up in town (barks), raise the Compact's standing, and one can testify in S1.
- Vermin and the first **Hollow Banner saboteurs**, covering their tracks.
- **Tobs** is trapped by the collapse; he offers to guide the party down if freed. **Tobs joins.** He knows the mine because he hired on as a mucker weeks earlier to scout it for the Banners. If the player leaves him, Brunna's crew digs him out; he turns up at the Grey Company camp and can be recruited later, and M5 still names him.
- **Why the saboteurs are still below:** the "soft wall" they doubled the charge on (R7) was Elder stone; the blast was far bigger than planned and brought down their way out by the old shaft. They're trapped, short of food, and silencing witnesses. Say so through clues and Vettel's own words.
- Clue: a Hollow Banner badge and fresh fuse cord.

### M4. The Magister (interlude in town, level 2)
- **Magister Aurelian Vance** arrives with Collegium papers; offers help, and silence about the mark, for access to the breach. **Vance joins** (or waits at camp). If refused, he goes down on Lady Thorne's leave anyway, is met again in M6, and reports the mark to the Collegium, not to Rook (`flag.vance-refused`).
- **Sir Garrick Vane** visits politely: the blast was bad luck, and here is coin to stop digging. Taking it sets a flag, pleases Blackwood, costs Wren's approval, and the player can still go on (a double-cross Vane remembers in M7).
- Rook's suspicion grows if the mark shows. Rumors spread.
- The first rest **after M4 begins**: **the first dream**, the Prisoner's first bargain.

### M5. The Deep Works (level 2)
- Flooded galleries and the **Hollow Banner hideout**. Leader **Sergeant Mags Vettel** (once of Blackwood's Second Foot, turned off unpaid after the war) can be fought, bribed or talked into surrendering. Alive and in custody, she is a witness who strengthens the proof in M7. She kept Vane's letter though he wrote "burn this": "I keep what I'm told to burn."
- **Evidence room:** Blackwood's orders, Blackwood silver, **a letter from Sir Garrick Vane**, and a paymaster's ledger (names Edwin Harrow, for C1).
- **Tobs's secret comes out:** a captured Banner names him as one of the fuse crew (R10's "the halfling"). Choose: **forgive him**, **turn him in**, or **use him**, either as a **witness** (he testifies in M7; approval up if asked, down if forced) or as **leverage** (the player holds it over him; approval down; one C2 ending locked).

### M6. The Breach (level 3)
- Elder Age prison halls, broken wards, **the Touched**.
- **The Vigil's ghosts** take the marked player for the Prisoner's servant. Fight, or reason with them. Diplomacy works only once something lets the player be understood: Father Tobin's St. Corvin rite, the closed-ring sign (from Elsa Reed's notes, S5) or Vance's reading. Religion or Occultism checks help. Reasoning gives the item for S3's rite and a line of their rendered speech; fighting gives loot and closes that option. Father Tobin tells clerics of St. Corvin that the wardens are spirits to guide on, not undead to destroy.
- Vance urges taking an Elder ward fragment. Taking it starts C3, makes reasoning with the Vigil harder, and sets `flag.ward-fragment-taken`.
- **Final fight:** a Touched horror feeding on a broken ward stone, with ward-wraiths (severe for a level 3 party). Then choose: **mend the ward** (weakens the mark; the Vigil's blessing) or **break it for power** (a lasting Mark gift). Vance disapproves of breaking it unless the player let him take the fragment first; then he approves.

### M7. The Proof (finale, level 3)
- In Silverdell everyone wants the evidence: Lady Thorne, **Bishop Anselm** (arrives from Saint's Ford; seeded earlier by S6's steward, a letter to Father Tobin and rumor 6), the bank (a factor sent by Dame Constance Fennimore arrives; if S2 exposed Penn she already distrusts him, otherwise Penn stands beside the factor and R12 can expose him on the spot), and Sir Garrick Vane for Blackwood.
- **The choice:** Lady Thorne (the Free Lords rally; war looms) · the Bishop (Church leverage; the Ashen Order grows) · the bankers (debts settled; Fennimore owns the vale's future) · **sell to Blackwood** (rich reward; Wren leaves or turns on the player; the Free Lords hate them).
- **Wren on "sell to Blackwood":** she fights the player only if she is Uneasy or worse; otherwise she leaves, promising they'll meet again.
- **Factor Lucan Teague** speaks for the bank (sent by Dame Constance Fennimore). **Baron Harwick** sends a rider and a letter when the Free Lords rally.
- **Proof strength:** Vettel alive, Tobs testifying, Penn's ledger, Jem Tarrow's confession, a saved miner's testimony and a recruited Bea Holloway (S4) each add a point (0–1 thin, 2–3 solid, 4–6 strong). A strong case makes the chosen outcome land harder; a thin one lets Blackwood shrug it off.
- **Vane and Harrow:** Lady Thorne: Sergeant Ada Moss arrests them (or they flee if warned) · the Bishop: handed to a Church court · the bankers: quietly allowed to leave · Blackwood: they stay, smug. C1 changes how Harrow's part ends, not whether it happens.
- **Rook's verdict** (never a trial, torture or pyre on screen): **Cleared** (he leaves, unconvinced) · **Watched** (he stays in the vale; flag for release 2) · **Denounced** (he names the player a witch; they stay free only under the protection of whoever got the proof).
- **Epilogue dream, three versions:** broke the ward: he thanks the player; mended it: amused patience ("you closed a door I no longer need"); high Mark score: he speaks as to a partner. Always a promise to find them again, never a threat. Story flags record every choice for the next release.

## Companion quests
- **C1 Wren, "The Burned Village"** (needs Loyal): the officer who ordered her village (Lowmere, 783) burned is **Edwin Harrow**, now captain of Sir Garrick Vane's guard, in Silverdell. Wren carries a charcoal rubbing of the Lowmere marker (R18). End: a duel, Lady Thorne's justice, or letting it go. If it starts after M7: Harrow in a cell → justice or letting go there; Harrow gone → "Another day" (flag for release 2). Wren is about 40; Harrow about 55.
- **C2 Tobs, "What We Buried"** (after M5, if he stays): make amends with the dead miners' families (returning their Compact brass tags, door by door, starting with Hester and Pip Coombs) and find the Banner who lit the fuse knowing people were below. End: Tobs testifies, takes revenge, or runs.
- **C3 Vance, "The Locked Margin"** (starts in the Breach): he wants to study an Elder text and the player's mark. Helping him unlocks a lasting arcane gift and pushes him further toward darkness. First release covers only the start.

## Side quests
- **S1 Powder and Lies** (giver Brunna; 1–3): who sold the blasting powder → Pratt's Supply (R11) → **Jem Tarrow**, a Diggings pawnbroker and fence, who bought it for Captain Harrow. Tarrow can name Harrow. Hand Tarrow to the Compact's guild justice or Lady Thorne's court.
- **S2 Paper Debts** (giver **Master Ludo Brack**, the frightened assayer who saw the sale figures; 1–3): Penn sells Thorne's debts to Blackwood. Steal or copy his ledger; expose, blackmail, or take a cut.
- **S3 The Quiet Sleep** (giver Father Tobin; 2–3): miners near the breach fall into a deathly sleep (by implication only). Cure through St. Corvin's rite (an item from the Vigil's halls) or an old remedy from the woods' edge. Rook wants the sleepers locked away; helping him do it is a third outcome, with its own standing changes.
- **S4 Old Soldiers** (giver Captain Hale; 1–3): veteran bandits raid carts on the Ravensmoor road; some are Wren's old comrades. Recruit, scatter, or wipe out.
- **S5 The Witch at the Woods' Edge** (giver Rook; 2–3): Rook hunts a hedge-witch, **Elsa Reed**, a Greenwarden apprentice who is innocent and knows Vigil lore. It's also Rook's test of the player, and he says so if asked. Turn her in or hide her. Her notes (R14) carry the closed-ring sign, which helps with the Vigil in M6. Foreshadows Mother Sorrel.
- **S6 The Tithe Barn** (1–3, small): the Bishop's agent claims Old Dell's tithe barn and mill; the farmers refuse. Mediate, side with the Church, or side with the farmers. Tobs scorns the Church's claim; Wren favors a fair mediation.

## Notes
- Respec trainer (CG-6): a Grey Company drillmaster at Hale's camp.
- Every main step has a choice that Wren, Tobs or Vance reacts to strongly.
- Seeds kept for later releases: the disputed inheritance, the missing elector's heir, the free-city charter, the old war-crime murders.
- Deliberate mysteries stay unresolved (whether the Vigil survives, the Elder Age).
