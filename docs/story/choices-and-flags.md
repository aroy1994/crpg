# Choices and flags (first release)

Every choice in the first release, what it changes, the story flags it sets and what reads them. Flags are the global
story store (`party.Flags`); later releases (DLC packs) read them from the same save, so **never rename or reuse a
flag ID**. Standing changes use the one standing framework: `standing.good-evil`, `standing.law-chaos`, the hidden
Mark (`standing.mark`), suspicion (`standing.suspicion`), factions, individuals and companion approval.

The top of this file is written by hand. Everything below the GENERATED marker is rebuilt from the Yarn scripts and
the flag data by `node Tools/Docs/choices-and-flags.js`. Run it after changing dialogue or flags.

## Flags later releases read

| What | Flags | Values |
|---|---|---|
| Proof choice | `flag.m7-proof-thorne`, `m7-proof-church`, `m7-proof-bank`, `m7-proof-blackwood` | One of the four is true once the proof is given (M7). |
| Proof strength | `flag.m7-proof-strength` (int), `m7-proof-thin`, `m7-proof-strong` | Sources counted: Vettel in custody, Tobs's testimony, Penn's ledger, Tarrow's confession, a saved miner. 0–1 thin, 2–3 solid (neither flag), 4+ strong. |
| Ward mended or broken | `flag.m6-ward-mended`, `m6-ward-broken` | M6, at the broken ward stone. |
| Tobs | `flag.m5-tobs-forgiven`, `m5-tobs-turned-in`, `m5-tobs-witness`, `m5-tobs-leverage`; `tobs-left`; `c2-testify`, `c2-revenge`, `c2-ran` | M5 decides forgiven, turned in, witness or leverage; C2 can add testimony (which also sets `m5-tobs-witness`). |
| Elsa Reed | `flag.s5-elsa-hidden`, `s5-elsa-handed` | S5. |
| Vane alive, and where | `flag.m7-vane-arrested` (Lady Thorne's cells), `m7-vane-fled` (escaped south), `m7-vane-church-court` (held for the Church's court), `m7-vane-left` (left for Stonehaven, ruined by the bank), `m7-vane-stays` (still in Silverdell) | Vane is alive in every outcome of the first release. |
| Harrow alive, and where | `flag.c1-justice` (jailed by Lady Thorne before M7), `c1-duel` (beaten, spared, left the vale), `c1-let-go` (still serving Vane) | Alive in every outcome. No C1 flag: never confronted, still Vane's captain. |
| Vettel alive | `flag.m5-vettel-custody` (alive, held), `m5-vettel-fled` (alive, let go), `m5-vettel-bribed`, `m5-vettel-surrendered`, `m5-vettel-peaceful` | Vettel is alive in every outcome (beaten, never killed). |
| Penn exposed | `flag.s2-penn-exposed` (S2), `m7-penn-exposed` (at the council); `s2-penn-blackmailed`, `s2-penn-cut` | |
| Jem Tarrow's fate | `flag.s1-tarrow-compact`, `s1-tarrow-court`; `s1-tarrow-confessed` (named Harrow) | |
| The sleepers' cure | `flag.s3-cure-rite`, `s3-cure-wakeroot`, `s3-locked-away` | S3. |
| Old Soldiers | `flag.s4-recruited`, `s4-scattered`, `s4-wiped-out` | S4. |
| Tithe barn | `flag.s6-mediated`, `s6-church`, `s6-farmers` | S6. |
| First-dream gift | `flag.m4-dream-accepted`, `m4-dream-refused` | M4's first dream. |
| Ward fragment taken | `flag.ward-fragment-taken` | M6. |
| Vance refused | `flag.vance-refused` (also `m4-vance-refused`) | M4. |
| Vane's coin taken | `flag.m4-vane-bribe-taken` | M4. |
| Rook's verdict | `flag.m7-rook-cleared`, `m7-rook-watched`, `m7-rook-denounced` | M7. |
| Brother Kell's path | `flag.kell-ashen`, `kell-stays`; `kell-saw-mark` | Town, any time after Rook arrives. |
| Mark at the end | `flag.end-mark-score` (int), `flag.end-mark-stage` (int: 0 faint, 1 spreading, 2 marked, 3 claimed) | Recorded when the end screen shows. |
| Companions who left | `flag.wren-left`, `tobs-left`, `vance-left`; `m7-wren-turns`, `m7-wren-left` | Confrontations and M7. |
| Companion quests | `flag.c1-done`, `c2-done`, `c3-helped`, `c3-vance-darker` (Vance's darker path, release 2) | T-7. |

## Quests and their outcomes

- **Main quest, The Unwritten Door** (`quest.unwritten-door`):
  - **M1:** saving the miner.
  - **M2:** the leads.
  - **M3:** miners saved (`flag.m3-miners-saved`, int).
  - **M4:** Vane's visit, the first dream and Vance.
  - **M5:** Tobs and Vettel.
  - **M6:** the Vigil, the fragment and the ward.
  - **M7:** the proof, Wren and Rook.
  - **Stage XP** (T-9): escape 60, summoned 40, leads 60, enter-mine 120, upper-workings 100, magister 400, deep-works 250, breach 540.
- **Companion quests:**
  - **C1 The Burned Village** (Wren): duel, Lady Thorne's justice, or let it go.
  - **C2 What We Buried** (Tobs): testify, revenge or run.
  - **C3 The Locked Margin** (Vance, part one): stop him, help him, or the Mark's way.
- **Side quests:**
  - **S1 Powder and Lies:** Compact or court.
  - **S2 Paper Debts:** expose, blackmail or a cut.
  - **S3 The Quiet Sleep:** rite, wakeroot or Rook.
  - **S4 Old Soldiers:** recruit, scatter or wipe out.
  - **S5 The Witch at the Woods' Edge:** turn her in or hide her.
  - **S6 The Tithe Barn:** mediate, Church or farmers.

<!-- GENERATED BELOW: node Tools/Docs/choices-and-flags.js -->

## Every choice with a lasting effect

One row per dialogue option that changes standing, the Mark or suspicion, sets a flag, or ends a quest. Effects are the option's own (including any that depend on a check or a condition inside it), then the node it goes on to, with what that node does on arrival in brackets.

### Companions/C1_Wren.yarn

| Node | Choice | Effects |
|---|---|---|
| C1_Start | Then we'll find him together. | companion.wren-ashby +5 |
| C1_Cell | Tell the court about Lowmere, Wren. Put his name in the record. | sets flag.c1-justice, companion.wren-ashby +10, standing.law-chaos +5; then C1_Done (sets flag.c1-done, quest_complete quest.c1-burned-village) |
| C1_Cell | Leave him to the court, Wren. You've seen him. | then C1_LetGo (sets flag.c1-let-go, companion.wren-ashby +5, standing.good-evil +5) |
| C1_Harrow | Draw on him, Wren. Here and now. | then C1_Duel (sets flag.c1-duel-called, fight encounter.c1-harrow) |
| C1_Harrow | [Lowmere and the ledger] Lady Thorne's court can hear this. (if has_item("item.banner-ledger")) | then C1_Justice (sets flag.c1-justice, companion.wren-ashby +10, standing.law-chaos +5, individual.elinor-thorne +5, faction.house-blackwood -10) |
| C1_Harrow | Walk away, Wren. He isn't worth it. | then C1_LetGo (sets flag.c1-let-go, companion.wren-ashby +5, standing.good-evil +5) |
| C1_WrenDecides | Then he fights you. Fairly. | then C1_Duel (sets flag.c1-duel-called, fight encounter.c1-harrow) |
| C1_WrenDecides | [Lowmere and the ledger] Then Lady Thorne's court. (if has_item("item.banner-ledger")) | then C1_Justice (sets flag.c1-justice, companion.wren-ashby +10, standing.law-chaos +5, individual.elinor-thorne +5, faction.house-blackwood -10) |
| C1_WrenDecides | Then let him go. | then C1_LetGo (sets flag.c1-let-go, companion.wren-ashby +5, standing.good-evil +5) |

### Companions/C2_Tobs.yarn

| Node | Choice | Effects |
|---|---|---|
| C2_Start | Then let's take them home. | companion.tobias-underhill +5 |
| C2_Hester | [Sealed order] Give her Lady Thorne's order. Jory was meant to stop digging. (if has_item("item.sealed-order")) | take_item item.sealed-order, sets flag.c2-order-given, individual.elinor-thorne +5, standing.good-evil +5 |
| C2_Fletch | Tobs, you testify. Both of you go in front of Lady Thorne. (if not flag("flag.m5-tobs-leverage")) | then C2_Testify (sets flag.c2-testify, sets flag.m5-tobs-witness, companion.tobias-underhill +10, standing.law-chaos +5, faction.deepdelve-compact +5) |
| C2_Fletch | Do what you need to, Tobs. | then C2_Revenge (sets flag.c2-revenge, companion.tobias-underhill +5, standing.good-evil -5, standing.law-chaos -5) |
| C2_Fletch | Go, then. Run, if that's what you need. | then C2_Run (sets flag.c2-ran, leave_party companion.tobias-underhill) |
| C2_Fletch_Again | Do what you need to, Tobs. | then C2_Revenge (sets flag.c2-revenge, companion.tobias-underhill +5, standing.good-evil -5, standing.law-chaos -5) |
| C2_Fletch_Again | Go, then. Run, if that's what you need. | then C2_Run (sets flag.c2-ran, leave_party companion.tobias-underhill) |

### Companions/C3_Vance.yarn

| Node | Choice | Effects |
|---|---|---|
| C3_Request | All right. Carefully. | sets flag.c3-started, companion.aurelian-vance +5 |
| C3_Request | Not now. Maybe not ever. | companion.aurelian-vance -5 |
| C3_Margin | Stop. Don't read any more of it aloud. | then C3_Stop (sets flag.c3-refused, companion.aurelian-vance -5) |
| C3_Margin | Go on. I want to know too. | then C3_Help (sets flag.c3-helped, sets flag.c3-vance-darker, grant_feat feat.margin-reader, companion.aurelian-vance +10, faction.collegium +5) |
| C3_Margin | [The Mark] Tell him where the ring opens. (if not mark_forbidden()) | Mark: favor; then C3_MarkHelp (sets flag.c3-helped, sets flag.c3-vance-darker, sets flag.c3-mark-taught, grant_feat feat.margin-reader, companion.aurelian-vance +10) |
| C3_Margin | [The Mark] [Anathema] Tell him where the ring opens, against your saint. (if mark_forbidden()) | Mark: favor, anathema; then C3_MarkHelp (sets flag.c3-helped, sets flag.c3-vance-darker, sets flag.c3-mark-taught, grant_feat feat.margin-reader, companion.aurelian-vance +10) |

### Companions/Confrontations.yarn

| Node | Choice | Effects |
|---|---|---|
| Wren_Confrontation | I've been wrong. I'll do better, starting now. | then Wren_ConfrontationCheck (companion.wren-ashby +25) |
| Wren_Confrontation | Everything I did kept us alive. You know it did. | then Wren_ConfrontationCheck (companion.wren-ashby +25) |
| Wren_Confrontation | Then go. | then Wren_Leaves (sets flag.wren-left, leave_party companion.wren-ashby) |
| Tobs_Confrontation | You're my friend, Tobs. I need you. | then Tobs_ConfrontationCheck (companion.tobias-underhill +25) |
| Tobs_Confrontation | [Leverage] Walk, and everyone hears about the fuse. (if flag("flag.m5-tobs-leverage")) | then Tobs_ConfrontationThreat (companion.tobias-underhill +10, standing.good-evil -5) |
| Tobs_Confrontation | Then walk. | then Tobs_Leaves (sets flag.tobs-left, leave_party companion.tobias-underhill) |
| Vance_Confrontation | There's more to learn with me than without me. | then Vance_ConfrontationCheck (companion.aurelian-vance +25) |
| Vance_Confrontation | [The Mark] Show him your hand. Let him feel it answer. (if not mark_forbidden()) | Mark: favor, companion.aurelian-vance +25 |
| Vance_Confrontation | [The Mark] [Anathema] Show him your hand, against your saint. (if mark_forbidden()) | Mark: favor, anathema, companion.aurelian-vance +25 |
| Vance_Confrontation | Then go. | then Vance_Leaves (sets flag.vance-left, leave_party companion.aurelian-vance) |

### Mine/M3.yarn

| Node | Choice | Effects |
|---|---|---|
| M3_TrappedMiners | Dig them all out, however long it takes. | then M3_AllOut (flag.m3-miners-saved = 4, sets flag.m3-gil-saved, sets flag.m3-saboteurs-fled, sets flag.m3-miners-resolved, faction.deepdelve-compact +10, individual.brunna-ironvein +5, standing.good-evil +5, companion.wren-ashby +5) |
| M3_TrappedMiners | Get the two by the gap out, then go after whoever passed. | flag.m3-miners-saved = 2, sets flag.m3-gil-saved, faction.deepdelve-compact +5, sets flag.m3-miners-resolved |
| M3_TrappedMiners | [The Mark] Listen. Something knows where the stone is hollow. (if not mark_forbidden()) | then M3_MarkWhisper (Mark: favor, flag.m3-miners-saved = 4, sets flag.m3-gil-saved, faction.deepdelve-compact +10, individual.brunna-ironvein +5, sets flag.m3-miners-resolved) |
| M3_TrappedMiners | [The Mark] [Anathema] Listen for the hollow stone, against your saint. (if mark_forbidden()) | anathema; then M3_MarkWhisper (Mark: favor, flag.m3-miners-saved = 4, sets flag.m3-gil-saved, faction.deepdelve-compact +10, individual.brunna-ironvein +5, sets flag.m3-miners-resolved) |
| M3_TrappedMiners | Leave them for Brunna's crews. Whoever did this is getting away. | sets flag.m3-miners-left, faction.deepdelve-compact -10, individual.brunna-ironvein -5, standing.good-evil -5, companion.wren-ashby -10, sets flag.m3-miners-resolved |
| M3_Tobs | Lift the prop. | then M3_TobsJoins (sets flag.m3-tobs-joined, join_party companion.tobias-underhill) |
| M3_Tobs | I don't trust you. Brunna's crews can dig you out. | sets flag.m3-tobs-left |

### Mine/M5.yarn

| Node | Choice | Effects |
|---|---|---|
| M5_Vettel | Thirty crowns, and you walk out past the Compact at night. Leave everything else. (if copper() >= 3000) | sets flag.m5-vettel-bribed, sets flag.m5-vettel-peaceful, standing.law-chaos -10, standing.good-evil -5, companion.wren-ashby -10, companion.tobias-underhill +5 |
| M5_Vettel | Then we do this the old way. | fight encounter.mine-banner-hideout |
| M5_VettelRefuses | [The Mark] Ask again. This time she'll hear you. (if not mark_forbidden()) | then M5_VettelMarkAgain (Mark: favor, fight encounter.mine-banner-hideout) |
| M5_VettelRefuses | [The Mark] [Anathema] Ask again, against your saint. (if mark_forbidden()) | anathema; then M5_VettelMarkAgain (Mark: favor, fight encounter.mine-banner-hideout) |
| M5_VettelRefuses | Fight. | fight encounter.mine-banner-hideout |
| M5_VettelAfter | Bind her. Lady Thorne will want her alive. | sets flag.m5-vettel-custody, individual.elinor-thorne +5 |
| M5_VettelAfter | Go. Crawl out however you can. I won't carry you. | sets flag.m5-vettel-fled, standing.law-chaos -5 |
| M5_TobsSecret | You didn't know. Stay. Help me make it right. | sets flag.m5-tobs-forgiven, companion.tobias-underhill +10 |
| M5_TobsSecret | You'll answer to Lady Thorne. Brunna's diggers will take you up. | sets flag.m5-tobs-turned-in, individual.elinor-thorne +5, faction.deepdelve-compact +5, leave_party companion.tobias-underhill |
| M5_TobsSecret | I need you to tell a court what you just told me. Will you? | sets flag.m5-tobs-witness, companion.tobias-underhill +5 |
| M5_TobsSecret | You'll testify against Blackwood, or I hand you to Thorne. Your choice. | sets flag.m5-tobs-witness, sets flag.m5-tobs-witness-forced, companion.tobias-underhill -10 |
| M5_TobsSecret | This stays between us. As long as you do what I say. | sets flag.m5-tobs-leverage, companion.tobias-underhill -10, standing.good-evil -5, companion.wren-ashby -5 |
| Silverdell_TobsAtCamp | Come with us. You know the mine. | sets flag.m3-tobs-joined, join_party companion.tobias-underhill |

### Mine/M6.yarn

| Node | Choice | Effects |
|---|---|---|
| M6_Fragment | Take it. Carefully. | then M6_FragmentTaken (sets flag.ward-fragment-taken, sets flag.c3-started, give_item item.ward-fragment, companion.wren-ashby -5) |
| M6_Fragment | [The Mark] It wants you to take it. Take it. (if not mark_forbidden()) | Mark: favor, sets flag.m6-fragment-hidden; then M6_FragmentTaken (sets flag.ward-fragment-taken, sets flag.c3-started, give_item item.ward-fragment, companion.wren-ashby -5) |
| M6_Fragment | [The Mark] [Anathema] Take it, as the cold asks, against your saint. (if mark_forbidden()) | Mark: favor, anathema, sets flag.m6-fragment-hidden; then M6_FragmentTaken (sets flag.ward-fragment-taken, sets flag.c3-started, give_item item.ward-fragment, companion.wren-ashby -5) |
| M6_Fragment | Leave it in the stone. It's holding something shut. | sets flag.m6-fragment-refused |
| M6_VigilChoice | Show them the closed ring. (if flag("flag.closed-ring-sign") and $vigil_hard <= 0) | then M6_VigilTalk (sets flag.m6-vigil-reasoned, sets flag.m6-vigil-passed, give_item item.warden-ring, standing.good-evil +5, companion.aurelian-vance +5, companion.wren-ashby +5) |
| M6_VigilChoice | Show them the closed ring. (if flag("flag.closed-ring-sign") and $vigil_hard == 1) | then M6_VigilTalk (sets flag.m6-vigil-reasoned, sets flag.m6-vigil-passed, give_item item.warden-ring, standing.good-evil +5, companion.aurelian-vance +5, companion.wren-ashby +5) |
| M6_VigilChoice | Show them the closed ring. (if flag("flag.closed-ring-sign") and $vigil_hard >= 2) | then M6_VigilTalk (sets flag.m6-vigil-reasoned, sets flag.m6-vigil-passed, give_item item.warden-ring, standing.good-evil +5, companion.aurelian-vance +5, companion.wren-ashby +5) |
| M6_VigilChoice | Speak St. Corvin's words. (if flag("flag.m6-corvin-rite") and not flag("flag.closed-ring-sign") and $vigil_hard <= 0) | then M6_VigilTalk (sets flag.m6-vigil-reasoned, sets flag.m6-vigil-passed, give_item item.warden-ring, standing.good-evil +5, companion.aurelian-vance +5, companion.wren-ashby +5) |
| M6_VigilChoice | Speak St. Corvin's words. (if flag("flag.m6-corvin-rite") and not flag("flag.closed-ring-sign") and $vigil_hard == 1) | then M6_VigilTalk (sets flag.m6-vigil-reasoned, sets flag.m6-vigil-passed, give_item item.warden-ring, standing.good-evil +5, companion.aurelian-vance +5, companion.wren-ashby +5) |
| M6_VigilChoice | Speak St. Corvin's words. (if flag("flag.m6-corvin-rite") and not flag("flag.closed-ring-sign") and $vigil_hard >= 2) | then M6_VigilTalk (sets flag.m6-vigil-reasoned, sets flag.m6-vigil-passed, give_item item.warden-ring, standing.good-evil +5, companion.aurelian-vance +5, companion.wren-ashby +5) |
| M6_VigilChoice | Answer through Vance. (if in_party("companion.aurelian-vance") and not flag("flag.closed-ring-sign") and not flag("flag.m6-corvin-rite") and $vigil_hard <= 0) | then M6_VigilTalk (sets flag.m6-vigil-reasoned, sets flag.m6-vigil-passed, give_item item.warden-ring, standing.good-evil +5, companion.aurelian-vance +5, companion.wren-ashby +5) |
| M6_VigilChoice | Answer through Vance. (if in_party("companion.aurelian-vance") and not flag("flag.closed-ring-sign") and not flag("flag.m6-corvin-rite") and $vigil_hard == 1) | then M6_VigilTalk (sets flag.m6-vigil-reasoned, sets flag.m6-vigil-passed, give_item item.warden-ring, standing.good-evil +5, companion.aurelian-vance +5, companion.wren-ashby +5) |
| M6_VigilChoice | Answer through Vance. (if in_party("companion.aurelian-vance") and not flag("flag.closed-ring-sign") and not flag("flag.m6-corvin-rite") and $vigil_hard >= 2) | then M6_VigilTalk (sets flag.m6-vigil-reasoned, sets flag.m6-vigil-passed, give_item item.warden-ring, standing.good-evil +5, companion.aurelian-vance +5, companion.wren-ashby +5) |
| M6_VigilChoice | Raise your hands and speak. They won't understand you. (if not flag("flag.closed-ring-sign") and not flag("flag.m6-corvin-rite") and not in_party("companion.aurelian-vance")) | then M6_VigilChoice (flag.m6-vigil-extra-preparations = 0, flag.m6-vigil-extra-preparations +1, flag.m6-vigil-extra-preparations +1) |
| M6_VigilChoice | Draw steel. | then M6_VigilFight (fight encounter.breach-vigil-final) |
| M6_WardChoice | Mend the ward. Set the halves together and close the ring. | then M6_Mend (sets flag.m6-ward-mended, sets flag.m6-ward-chosen, Mark: rite, grant_feat feat.vigils-blessing, standing.good-evil +10, companion.wren-ashby +10, companion.aurelian-vance -5, companion.tobias-underhill +5) |
| M6_WardChoice | [The Mark] Break it the rest of the way, and take the power. (if not mark_forbidden()) | then M6_Break (sets flag.m6-ward-broken, sets flag.m6-ward-chosen, Mark: gift, grant_feat feat.unwritten-sight, standing.good-evil -10, companion.aurelian-vance +10, companion.aurelian-vance -10, companion.wren-ashby -10) |
| M6_WardChoice | [The Mark] [Anathema] Break it and take the power, against your saint. (if mark_forbidden()) | anathema_gift; then M6_Break (sets flag.m6-ward-broken, sets flag.m6-ward-chosen, Mark: gift, grant_feat feat.unwritten-sight, standing.good-evil -10, companion.aurelian-vance +10, companion.aurelian-vance -10, companion.wren-ashby -10) |
| Tobin_CorvinRite | Please. Give me the rite. | sets flag.m6-corvin-rite |
| Tobin_Atonement | I'm ready to atone. (if copper() >= atonement_cost()) | individual.father-tobin +5 |

### Opening/Chapel.yarn

| Node | Choice | Effects |
|---|---|---|
| Chapel_WakingNews | Something cold came out of the carvings. It spoke to me. | sets flag.m1-told-tobin-mark, individual.father-tobin +5 |

### Opening/Opening.yarn

| Node | Choice | Effects |
|---|---|---|
| Opening_Arrival | Why does the camp smell of fresh blasting powder? | sets flag.m1-smelled-powder |
| Opening_InjuredMiner | Hold still. Let me see that leg. | then Opening_MinerSaved (sets flag.m1-miner-saved, faction.deepdelve-compact +5, standing.good-evil +5) |
| Opening_InjuredMiner | (Cast heal) Hold still. This will help. (if can_cast("spell.heal")) | then Opening_MinerSaved (sets flag.m1-miner-saved, faction.deepdelve-compact +5, standing.good-evil +5) |
| Opening_InjuredMiner | I'll carry you. Arm round my neck. | sets flag.m1-miner-saved; then Opening_MinerSaved (sets flag.m1-miner-saved, faction.deepdelve-compact +5, standing.good-evil +5) |
| Opening_InjuredMiner | I'll send help back for you. | sets flag.m1-miner-left, standing.good-evil -5 |

### Side/S1_PowderAndLies.yarn

| Node | Choice | Effects |
|---|---|---|
| S1_Offer | Not now. | flag.s1-offered = false |
| S1_Pratt | Five crowns says you remember who bought powder off the books. (if copper() >= 500) | then S1_PrattBill (sets flag.s1-bill-found) |
| S1_Tarrow | [The Mark] Let the cold in your hand ask him. (if not mark_forbidden()) | Mark: favor; then S1_Named (sets flag.s1-tarrow-confessed) |
| S1_Tarrow | [The Mark] [Anathema] Let the cold ask him, against your saint. (if mark_forbidden()) | Mark: favor, anathema; then S1_Named (sets flag.s1-tarrow-confessed) |
| S1_Hand | Hand him to the Compact. They lost the most. | sets flag.s1-tarrow-compact, faction.deepdelve-compact +10, individual.brunna-ironvein +5, standing.law-chaos -5 |
| S1_Hand | Hand him to Lady Thorne's court. | sets flag.s1-tarrow-court, individual.elinor-thorne +5, standing.law-chaos +5, companion.wren-ashby +5 |

### Side/S2_PaperDebts.yarn

| Node | Choice | Effects |
|---|---|---|
| S2_Offer | Not my business. | flag.s2-offered = false |
| S2_Desk | Pick the lock and take the ledger. | sets flag.s2-ledger-stolen; then S2_Ledger (sets flag.s2-ledger-taken, give_item item.penn-ledger) |
| S2_Desk | Open it gently and copy the pages. He'll never know. | sets flag.s2-ledger-copied; then S2_Ledger (sets flag.s2-ledger-taken, give_item item.penn-ledger) |
| S2_Desk | [Vance] Let Vance copy it. (if in_party("companion.aurelian-vance")) | sets flag.s2-ledger-copied, companion.aurelian-vance +5; then S2_Ledger (sets flag.s2-ledger-taken, give_item item.penn-ledger) |
| S2_Desk | Wait for the clerk to step out, however long it takes. Then take it. | sets flag.s2-ledger-stolen; then S2_Ledger (sets flag.s2-ledger-taken, give_item item.penn-ledger) |
| S2_Penn | I'm taking this to Lady Thorne. | then S2_Expose (sets flag.s2-penn-exposed, sets flag.s2-done, individual.elinor-thorne +10, individual.osric-penn -10, faction.house-fennimore -5, standing.law-chaos +5, companion.wren-ashby +5, quest_complete quest.s2-paper-debts) |
| S2_Penn | Blackwood pays you a hundred and twenty. Give me a share and I'll forget this. | then S2_Cut (sets flag.s2-penn-cut, flag.s2-ledger-taken = false, sets flag.s2-done, take_item item.penn-ledger, individual.osric-penn +10, faction.house-fennimore +5, individual.elinor-thorne -5, standing.good-evil -10, companion.wren-ashby -10, quest_complete quest.s2-paper-debts) |
| S2_Blackmail | Pay, Penn. | sets flag.s2-penn-blackmailed, sets flag.s2-done, individual.osric-penn -5, standing.good-evil -5, standing.law-chaos -5, companion.tobias-underhill +5, companion.wren-ashby -5, quest_complete quest.s2-paper-debts; then S2_Penn |

### Side/S3_TheQuietSleep.yarn

| Node | Choice | Effects |
|---|---|---|
| S3_Offer | I can't promise anything. | flag.s3-offered = false |
| S3_Tobin | [Warden's Ring] This came from the old watchers in the Breach. (if has_item("item.warden-ring")) | then S3_Rite (sets flag.s3-cure-rite, Mark: rite, grant_feat feat.vigils-blessing, individual.father-tobin +10, faction.church +5, standing.good-evil +5) |
| S3_Tobin | [Wakeroot] Elsa Reed sent this. Steeped, not boiled. (if has_item("item.wakeroot")) | then S3_Wakeroot (sets flag.s3-cure-wakeroot, take_item item.wakeroot, individual.father-tobin +5, faction.greenwardens +5, standing.good-evil +5, suspicion +5) |
| S3_Tobin | [Elsa's notes] Her notes say how to make the wakeroot remedy. (if flag("flag.s5-notes-read") and not has_item("item.wakeroot")) | then S3_Wakeroot (sets flag.s3-cure-wakeroot, take_item item.wakeroot, individual.father-tobin +5, faction.greenwardens +5, standing.good-evil +5, suspicion +5) |
| Silverdell_AgnaPike | [Elsa's notes] Do you have wakeroot? The true kind. (if flag("flag.s5-notes-read") and not has_item("item.wakeroot") and quest_state("quest.s3-quiet-sleep") == "active") | give_item item.wakeroot, sets flag.s3-wakeroot-bought |
| Silverdell_AgnaPike | Pay three crowns. (if copper() >= 300) | give_item item.wakeroot, sets flag.s3-wakeroot-bought |
| S3_Rook | Do it. Lock them away. | sets flag.s3-locked-away, sets flag.s3-done, individual.matthias-rook +10, faction.order-of-the-pyre +10, individual.father-tobin -10, standing.good-evil -5, standing.law-chaos +5, suspicion -10, companion.tobias-underhill -10, quest_complete quest.s3-quiet-sleep |

### Side/S4_OldSoldiers.yarn

| Node | Choice | Effects |
|---|---|---|
| S4_Offer | Not now. | flag.s4-offered = false |
| S4_Holloway | Come back to the Company. Hale will take you. (if not in_party("companion.wren-ashby")) | then S4_RecruitCheck (sets flag.s4-recruited, individual.captain-hale +10, faction.grey-company +10, standing.good-evil +5, companion.wren-ashby +10) |
| S4_Holloway | Wren can vouch for you. Come back to the Company. (if in_party("companion.wren-ashby")) | then S4_RecruitCheck (sets flag.s4-recruited, individual.captain-hale +10, faction.grey-company +10, standing.good-evil +5, companion.wren-ashby +10) |
| S4_Holloway | Leave the vale tonight, or we fight. | then S4_ScatterCheck (sets flag.s4-scattered, individual.captain-hale +5, standing.law-chaos -5) |
| S4_Holloway | You've robbed this road long enough. | then S4_Fight (sets flag.s4-fight, fight encounter.s4-burnt-mill) |
| S4_LastWord | Then we fight. | then S4_Fight (sets flag.s4-fight, fight encounter.s4-burnt-mill) |

### Side/S5_WitchAtTheWoodsEdge.yarn

| Node | Choice | Effects |
|---|---|---|
| S5_Offer | Why send me? You have your own people. | sets flag.s5-test-admitted; then S5_Accept |
| S5_Offer | No. | flag.s5-offered = false |
| S5_Choice | Come with me. The Inquisitor's waiting. | then S5_TurnIn (sets flag.s5-elsa-handed, sets flag.s5-done, individual.matthias-rook +10, faction.order-of-the-pyre +5, faction.greenwardens -10, standing.good-evil -5, standing.law-chaos +5, suspicion -10, companion.tobias-underhill -10, quest_complete quest.s5-witch) |
| S5_Choice | Hide. Somewhere he won't look. I'll tell him you'd gone. | then S5_Hide (sets flag.s5-elsa-hidden, give_item item.wakeroot, faction.greenwardens +10, standing.good-evil +5, standing.law-chaos -5, companion.tobias-underhill +5) |
| S5_Report | Gone when I got there. The hut was cold. | suspicion +5, suspicion +15, individual.matthias-rook -10 |
| S5_Report | I found her. I let her go. She's a herb-woman, nothing more. | suspicion +10, individual.matthias-rook +5 |

### Side/S6_TheTitheBarn.yarn

| Node | Choice | Effects |
|---|---|---|
| S6_Choice | The Church has the grant. The barn is the Bishop's. | then S6_Church (sets flag.s6-church, faction.church +10, individual.anselm +10, standing.law-chaos +5, standing.good-evil -5, companion.tobias-underhill -10, companion.wren-ashby -5) |
| S6_Choice | The farmers built it. It's theirs. Go home, Brother. | then S6_Farmers (sets flag.s6-farmers, faction.church -10, individual.anselm -10, standing.law-chaos -5, standing.good-evil +5, companion.tobias-underhill +10) |

### Town/Kell.yarn

| Node | Choice | Effects |
|---|---|---|
| Silverdell_Kell | Go with Rook. The Order could use someone who still gets frightened. | sets flag.kell-ashen, individual.matthias-rook +5, individual.father-tobin -5 |
| Silverdell_Kell | Stay. Father Tobin needs you more than Rook does. | sets flag.kell-stays, individual.father-tobin +5 |
| Silverdell_Kell | [The Mark] Show him your hand. Ask if he'd still burn something like this. (if mark_visible()) | sets flag.kell-saw-mark, sets flag.kell-stays, suspicion +5, individual.father-tobin +5 |

### Town/M2.yarn

| Node | Choice | Effects |
|---|---|---|
| M2_ThorneFirst | Your order, my lady. The seal cracked in the fall. It never reached him. (if has_item("item.sealed-order")) | take_item item.sealed-order, sets flag.m2-gave-order, individual.elinor-thorne +5 |
| M2_ThorneAsk | I'll find them. | individual.elinor-thorne +5, standing.law-chaos +5; then M2_ThorneHired (sets flag.rook-arrived, sets flag.m2-thorne-met) |
| M2_RookQuestions | Hold them out. Tell him about the cold that went through you. | sets flag.m2-rook-truth, suspicion +20, individual.matthias-rook +5 |
| M2_RookQuestions | Show them, but keep the marked palm turned from the lamp. | sets flag.m2-rook-evaded, suspicion +15 |
| M2_RookQuestions | A burn from the blast. That's all it is. | sets flag.m2-rook-lied, suspicion +5, suspicion +15 |
| Silverdell_Rook | [The Mark] Look at him until he looks away. (if not mark_forbidden()) | Mark: favor |
| Silverdell_Rook | [The Mark] [Anathema] Look at him until he looks away, against your saint. (if mark_forbidden()) | Mark: favor, anathema |
| Silverdell_Rook | Then we'll carry them down. | then S3_Rook (sets flag.s3-rook-asked) |
| Silverdell_Brunna | I smelled it too, at Coombs's camp. Before it went up. (if flag("flag.m1-smelled-powder")) | individual.brunna-ironvein +10 |
| Silverdell_Brunna | She tried to stop it. Her order would have saved them. | sets flag.m2-brunna-defended-thorne, individual.elinor-thorne +5, individual.brunna-ironvein -5 |
| Silverdell_Brunna | She'll answer for it, along with whoever lit the fuse. | sets flag.m2-brunna-blamed-thorne, faction.deepdelve-compact +5, individual.brunna-ironvein +5 |
| Silverdell_CaptainHale | Fifteen crowns. Here. (if copper() >= 1500) | sets flag.m2-paid-company, individual.captain-hale +5 |
| Silverdell_CaptainHale | Ten, and I'll put in a good word with Lady Thorne. | sets flag.m2-paid-company; then M2_HaleNoDeal (sets flag.m2-wren-volunteered, individual.captain-hale -5) |
| Silverdell_CaptainHale | I can't pay that. | then M2_HaleNoDeal (sets flag.m2-wren-volunteered, individual.captain-hale -5) |
| M2_BrackAsk | Has anyone been asking about Lady Thorne? | then M2_BrackDebts (sets flag.m2-lead-penn) |
| Silverdell_OsricPenn | Five crowns says you could tell me more. (if copper() >= 500) | sets flag.m2-paid-penn, individual.osric-penn +5, standing.law-chaos -5; then M2_PennTalks (sets flag.m2-penn-admitted, sets flag.m2-lead-penn) |
| Silverdell_OsricPenn | House Fennimore holds her notes. Nothing moves without your hand on it. | sets flag.m2-penn-refused; then M2_PennTalks (sets flag.m2-penn-admitted, sets flag.m2-lead-penn) |
| Silverdell_OsricPenn | Nine people died. Tell me, or I'll tell the whole town you wouldn't. | individual.osric-penn -5, sets flag.m2-penn-refused; then M2_PennTalks (sets flag.m2-penn-admitted, sets flag.m2-lead-penn) |
| Silverdell_OsricPenn | [The Mark] Say nothing. Let the cold do the asking. (if not mark_forbidden()) | Mark: favor, sets flag.m2-penn-whispered; then M2_PennTalks (sets flag.m2-penn-admitted, sets flag.m2-lead-penn) |
| Silverdell_OsricPenn | [The Mark] [Anathema] Let the cold do the asking, against your saint. (if mark_forbidden()) | Mark: favor, anathema, sets flag.m2-penn-whispered; then M2_PennTalks (sets flag.m2-penn-admitted, sets flag.m2-lead-penn) |

### Town/M4.yarn

| Node | Choice | Effects |
|---|---|---|
| Silverdell_Vance | Agreed. Come with us. | companion.aurelian-vance +5; then M4_VanceJoins (sets flag.m4-vance-joined, faction.collegium +5, join_party companion.aurelian-vance) |
| Silverdell_Vance | What do you want with the breach? | then M4_VanceRefused (sets flag.m4-vance-refused, sets flag.vance-refused, companion.aurelian-vance -5, faction.collegium -5, companion.wren-ashby +5) |
| Silverdell_Vance | Fine. Come along. | then M4_VanceJoins (sets flag.m4-vance-joined, faction.collegium +5, join_party companion.aurelian-vance) |
| Silverdell_Vance | That's not an answer. Not yet. | then M4_VanceRefused (sets flag.m4-vance-refused, sets flag.vance-refused, companion.aurelian-vance -5, faction.collegium -5, companion.wren-ashby +5) |
| Silverdell_Vance | Your silence sounds like a threat. | then M4_VanceRefused (sets flag.m4-vance-refused, sets flag.vance-refused, companion.aurelian-vance -5, faction.collegium -5, companion.wren-ashby +5) |
| M4_VaneVisit | Take the purse. Tell him you're done with the mine. | sets flag.m4-vane-bribe-taken, faction.house-blackwood +10, individual.garrick-vane +5, standing.good-evil -5, companion.tobias-underhill +5 |
| M4_VaneVisit | Keep your money. | sets flag.m4-vane-refused, faction.house-blackwood -5, individual.garrick-vane -5, companion.wren-ashby +5 |
| M4_VaneVisit | Why does a duke on the far side of the fells care about Silverdell's mine? | sets flag.m4-vane-slipped |
| M4_VaneVisit | [The Mark] Let the hand tell you what he isn't saying. (if not mark_forbidden()) | then M4_VaneMark (Mark: favor, sets flag.m4-harrow-whispered, sets flag.m4-vane-slipped, sets flag.m4-vane-read) |
| M4_VaneVisit | [The Mark] [Anathema] Let the hand read him, against your saint. (if mark_forbidden()) | anathema; then M4_VaneMark (Mark: favor, sets flag.m4-harrow-whispered, sets flag.m4-vane-slipped, sets flag.m4-vane-read) |
| Dream_FirstBargain | [Accept the Mark's gift] Let it in. (if not mark_forbidden()) | then M4_DreamAccept (sets flag.m4-dream-accepted, Mark: gift, grant_feat feat.hollow-strength) |
| Dream_FirstBargain | [Accept the Mark's gift] [Anathema] Let it in, and break faith with your saint. (if mark_forbidden()) | anathema_gift; then M4_DreamAccept (sets flag.m4-dream-accepted, Mark: gift, grant_feat feat.hollow-strength) |
| Dream_FirstBargain | No. Whatever you are, I want nothing from you. | sets flag.m4-dream-refused; then M4_DreamWake |
| Silverdell_FatherTobinTalk | Something offered me a gift. I took it. | individual.father-tobin -5 |

### Town/M7.yarn

| Node | Choice | Effects |
|---|---|---|
| M7_Council | [The Mark] Let the cold listen to them. (if not mark_forbidden()) | then M7_CouncilMark (Mark: favor, sets flag.m7-mark-listened) |
| M7_Council | [The Mark] [Anathema] Let the cold listen, against your saint. (if mark_forbidden()) | anathema; then M7_CouncilMark (Mark: favor, sets flag.m7-mark-listened) |
| M7_Decide | [Penn's ledger] Show Factor Teague what Penn's been doing. (if flag("flag.s2-ledger-taken") and not flag("flag.s2-penn-exposed") and not flag("flag.m7-penn-exposed")) | sets flag.m7-penn-exposed, faction.house-fennimore +5, individual.lucan-teague +5, individual.osric-penn -10; then M7_Decide |
| M7_Decide | Give it to Lady Thorne. | then M7_GiveThorne (sets flag.m7-proof-thorne, faction.house-blackwood -10, standing.law-chaos +5, sets flag.m7-harwick-came, companion.wren-ashby +10, companion.tobias-underhill +5) |
| M7_Decide | Give it to Bishop Anselm. | then M7_GiveChurch (sets flag.m7-proof-church, faction.order-of-the-pyre +5, standing.law-chaos +5, individual.elinor-thorne -5, sets flag.m7-archbishop-ward, companion.tobias-underhill -10, companion.aurelian-vance -5) |
| M7_Decide | Give it to Factor Teague, for House Fennimore. | then M7_GiveBank (sets flag.m7-proof-bank, faction.free-lords -5, individual.elinor-thorne -10, sets flag.m7-sale-cancelled, companion.tobias-underhill -5) |
| M7_Decide | Sell it to Sir Garrick. | then M7_GiveBlackwood (sets flag.m7-proof-blackwood, faction.free-lords -20, individual.elinor-thorne -20, standing.good-evil -10, sets flag.m7-blackwood-remembers, companion.tobias-underhill -10) |
| M7_RookCleared | "Something spoke to me. In the dark." | suspicion +5 |
| M7_RookCleared | "Something spoke to me. In the dark." | then M7_RookSecondTruth (suspicion +5) |
| M7_RookWatched | "Something spoke to me. In the dark." | suspicion +5 |

## Every flag

"Read by" lists the scripts and code that test the flag. Bool flags start false, int flags start at 0.

| Flag | Type | Meaning | Set by | Read by |
|---|---|---|---|---|
| `flag.anathema-broken` | bool | A cleric whose saint forbids the Mark's bargains accepted one. They lose their divine font and cleric spellcasting until they atone with Father Tobin (engine effect and atonement: T-6). | <<anathema>> after a Mark offer. | Town/M4.yarn, Code/Game/Party/PartyState.cs |
| `flag.anathema-strikes` | int | T-6: strikes against a cleric's saint for accepting Mark offers (a favor is 1, a gift 3); at 3, flag.anathema-broken. | <<anathema>>, <<anathema_gift>> (DialogueApi.AnathemaStrike); cleared by <<atone>>. | Code/Game/Party/PartyState.cs |
| `flag.atoned` | bool | T-6: the player has atoned with Father Tobin at least once. | Tobin_Atonement (<<atone>>). | Code/Game/Dialogue/DialogueApi.cs |
| `flag.bandits-killed` | int | How many road bandits the party has killed. | Bandit fights on the vale's roads (M5+), one per bandit killed. | (later releases) |
| `flag.book-elder-floor-ring-rendered` | bool | Z-5: the Elder script on book.elder-floor-ring has been rendered roughly (a check, Vance or Father Tobin's rite). | Town/Library.yarn, Book_ElderFloorRing. | Town/Library.yarn |
| `flag.book-elder-tablet-rendered` | bool | Z-5: the Elder script on book.elder-tablet has been rendered roughly (a check, Vance or Father Tobin's rite). | Town/Library.yarn, Book_ElderTablet. | Town/Library.yarn |
| `flag.book-elder-watchers-rendered` | bool | Z-5: the Elder script on book.elder-watchers has been rendered roughly (a check, Vance or Father Tobin's rite). | Town/Library.yarn, Book_ElderWatchers. | Town/Library.yarn |
| `flag.book-fennimore-rules-read` | bool | Z-5: the party has read House Fennimore's rules (book.fennimore-rules). Opens one line with Osric Penn in S2. | The Library, the first time book.fennimore-rules is read (its reward). | Side/S2_PaperDebts.yarn |
| `flag.book-soldiers-memoir-read` | bool | Z-5: the party has read Joss Haddon's memoir (book.soldiers-memoir). Opens one line with Wren. | The Library, the first time book.soldiers-memoir is read (its reward). | Companions/Talk.yarn |
| `flag.c1-after-m7-seen` | bool | Wren has learned where Harrow went after the proof was given. | C1_AfterM7. | Companions/C1_Wren.yarn |
| `flag.c1-done` | bool | Wren's quest is over. | C1_Done. | Companions/C1_Wren.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.c1-duel` | bool | Wren beat Harrow and let him live; he left the vale. M7 reads it. | C1_DuelAfter. | Town/M7.yarn |
| `flag.c1-duel-after` | bool | C1: the scene after the duel ran (once flag). | StoryTrigger C1_DuelAfter. | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.c1-duel-called` | bool | C1: the duel is on (shows his fight). | C1_Duel. | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.c1-harrow-beaten` | bool | C1: Harrow and his man beaten (encounter.c1-harrow victoryFlag). | CombatController (victory). | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.c1-harrow-confronted` | bool | C1: Wren faced Captain Harrow. | C1_Harrow. | Companions/Talk.yarn |
| `flag.c1-harrow-escaped` | bool | Harrow left the vale with Vane before Wren could face him (the bank's blessing, or warned and fled). For release 2. | C1_Escaped. | (later releases) |
| `flag.c1-justice` | bool | Harrow arrested for Lowmere and the powder before M7. M7 reads it. | C1_Justice. | Town/M7.yarn |
| `flag.c1-let-go` | bool | Wren let Harrow be. | C1_LetGo. | Companions/C1_Wren.yarn |
| `flag.c1-started` | bool | Wren showed the Lowmere rubbing; C1 is open. | C1_Start. | Companions/C1_Wren.yarn, Companions/Talk.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.c2-coombs` | bool | C2: Hester and Pip Coombs got Jory's tag. | C2_Hester. | Companions/C2_Tobs.yarn |
| `flag.c2-done` | bool | Tobs's quest is over. | C2_Done. | Companions/Talk.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.c2-doors` | int | C2: how many families got their tags back (3 to finish). | C2_Hester, C2_Gerta, C2_Hamm (inc_flag). | Companions/C2_Tobs.yarn |
| `flag.c2-doors-done` | bool | C2: every tag is home; Fletch is at the Lucky Strike. | C2_Door. | Companions/C2_Tobs.yarn, Companions/Talk.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.c2-fletch-found` | bool | C2: Tobs faced the Banner who lit the fuse. | C2_Fletch. | Companions/Talk.yarn |
| `flag.c2-hamm` | bool | C2: Old Hamm got his nephew Hobb Merriweather's tag. | C2_Hamm. | Companions/C2_Tobs.yarn |
| `flag.c2-order-given` | bool | C2: Hester learned Lady Thorne tried to stop the digging. | C2_Hester. | (later releases) |
| `flag.c2-ran` | bool | Tobs left the party and the vale. | C2_Run. | (later releases) |
| `flag.c2-revenge` | bool | Tobs dealt with Fletch himself, offscreen. | C2_Revenge. | (later releases) |
| `flag.c2-started` | bool | Tobs showed the brass tags; C2 is open. | C2_Start. | Companions/C2_Tobs.yarn, Companions/Talk.yarn |
| `flag.c2-stone` | bool | C2: Gerta Stone got her husband's tag. | C2_Gerta. | Companions/C2_Tobs.yarn |
| `flag.c2-testify` | bool | Fletch arrested; Tobs gave his statement (also sets flag.m5-tobs-witness). Locked by M5 leverage. | C2_Testify. | (later releases) |
| `flag.c3-helped` | bool | C3: the player helped Vance; Margin Reader granted. | C3_Help, C3_MarkHelp. | (later releases) |
| `flag.c3-margin-read` | bool | C3: the locked margin scene ran. | C3_Margin. | Companions/Talk.yarn |
| `flag.c3-mark-taught` | bool | C3: the player told Vance where the ring opens, through the Mark. | C3_MarkHelp. | (later releases) |
| `flag.c3-refused` | bool | C3: the player stopped him. | C3_Stop. | (later releases) |
| `flag.c3-requested` | bool | C3: Vance's request after M6 (fragment left). | C3_Request. | Companions/Talk.yarn |
| `flag.c3-started` | bool | Vance's quest (C3, The Locked Margin) begins: the ward fragment was taken. | M6_FragmentTaken. | Companions/Talk.yarn |
| `flag.c3-vance-darker` | bool | C3: read for release 2 (his own bargain). | C3_Help, C3_MarkHelp. | (later releases) |
| `flag.closed-ring-sign` | bool | S5: Elsa Reed's notes taught the Vigil's closed-ring sign; it lets the player be understood in M6. | S5 (T-8). | Mine/M6.yarn |
| `flag.end-mark-score` | int | T-9: the hidden Mark score when the end screen showed (M7). Later releases read it. | StoryEnding.Show | Code/Game/Story/StoryEnding.cs |
| `flag.end-mark-stage` | int | T-9: the Mark stage (0 faint, 1 spreading at 20, 2 marked at 45, 3 claimed at 70) when the end screen showed (M7). | StoryEnding.Show | Code/Game/Story/StoryEnding.cs |
| `flag.first-fight-done` | bool | P-2 fix 13: set when a new game's first fight ends. Until then the party acts first (the tutorial fight). | CombatController when a fight ends. | Code/Unity/Combat/CombatController.cs |
| `flag.harwick-spared` | bool | Whether Baron Harwick was spared. | The Harwick quest (M5+), when the player lets Baron Harwick live. | (later releases) |
| `flag.kell-ashen` | bool | Brother Kell went with Rook to join the Ashen Order (he stands with Rook at the M7 council). | Silverdell_Kell (T-9). | Town/Kell.yarn, Town/M7.yarn |
| `flag.kell-saw-mark` | bool | The player showed Kell the Mark; he stayed with Tobin and kept the secret. | Silverdell_Kell (T-9). | (later releases) |
| `flag.kell-stays` | bool | Brother Kell stayed as Father Tobin's assistant. | Silverdell_Kell (T-9). | Town/Kell.yarn |
| `flag.m1-arrived` | bool | M1: the player reached Foreman Coombs at the mine mouth (the first scene of the opening); he then leads the way down the adit. | The opening's arrival trigger (Opening_Arrival). | Opening/Opening.yarn, Code/Editor/GreyboxBuilder.Opening.cs, Code/UI/Menu/PerfProbe.cs |
| `flag.m1-blast` | bool | M1: the blast at the mine, deeper in than the working face; the player was thrown down the new incline toward the deep gallery. | Opening_Face, at the blast. | Code/UI/Menu/PerfProbe.cs |
| `flag.m1-collapse` | bool | M1: the escape tunnel collapsed behind the player (no way back to the deep gallery). | The opening's collapse trigger (Opening_Collapse). | Code/Editor/GreyboxBuilder.Opening.cs |
| `flag.m1-escaped` | bool | M1: the player climbed out of the mine and collapsed (the opening ends). | The opening's daylight trigger (Opening_Daylight). | Code/Editor/GreyboxBuilder.Opening.cs, Code/UI/Menu/PerfProbe.cs |
| `flag.m1-face` | bool | M1 (PT-2): the player walked down the adit with Foreman Coombs and reached the working face, where the blast goes off. | The face trigger in the adit (Opening_Face), or speaking to Coombs there (Opening_CoombsFace). | Opening/Opening.yarn, Code/Editor/GreyboxBuilder.Opening.cs |
| `flag.m1-marked` | bool | M1: the carvings split and something cold marked the player (the Prisoner; his name is never shown). The Mark score starts at 10 here (mark marking). | Opening_Face, as the player is thrown toward the deep gallery. | Code/Editor/GreyboxBuilder.Opening.cs, Code/UI/Menu/PerfProbe.cs |
| `flag.m1-miner-found` | bool | M1: the player found Dace Hollin, the injured miner, near the surface. | The opening's miner trigger (Opening_InjuredMiner). | Code/Editor/GreyboxBuilder.Opening.cs |
| `flag.m1-miner-left` | bool | M1: the player went on without the injured miner. He didn't come out. | Opening_InjuredMiner. | Opening/Chapel.yarn, Silverdell/Placeholders.yarn, Town/M2.yarn |
| `flag.m1-miner-saved` | bool | M1: the player brought the injured miner out alive (treated him or carried him). Brunna and the Compact remember. | Opening_InjuredMiner. | Opening/Chapel.yarn, Opening/Opening.yarn, Silverdell/Placeholders.yarn, Town/M2.yarn, Code/Editor/GreyboxBuilder.Opening.cs |
| `flag.m1-smelled-powder` | bool | M1: before the blast, the player noticed fresh blasting powder where nobody should have been blasting (a clue that it was no accident; Brunna's lead in M2 can use it). | Opening_Arrival (a Perception check). | Town/M2.yarn |
| `flag.m1-start` | bool | M1: the opening's first lines played (the player was given the sealed order and the main quest began). | The opening's start trigger (Opening_Start). | Code/Editor/GreyboxBuilder.Opening.cs, Code/UI/Menu/PerfProbe.cs |
| `flag.m1-told-tobin-mark` | bool | M1: the player told Father Tobin what happened in the deep gallery (the cold, the voice). He keeps it to himself. | Chapel_Waking. | Opening/Chapel.yarn |
| `flag.m1-vermin-warned` | bool | M1: the escape's warning before the vermin (the combat tutorial). | Opening_Collapse (the warning follows the collapse). | (later releases) |
| `flag.m1-woke` | bool | M1: the player woke in the Chapel of St. Wendel and spoke with Father Tobin. | The chapel's waking trigger (Chapel_Waking). | Code/Editor/GreyboxBuilder.Opening.cs, Code/UI/Menu/PerfProbe.cs |
| `flag.m2-brunna-blamed-thorne` | bool | M2: the player agreed with Brunna that Lady Thorne owes the miners an answer. | Silverdell_Brunna. | (later releases) |
| `flag.m2-brunna-defended-thorne` | bool | M2: the player told Brunna that Lady Thorne tried to stop the digging. | Silverdell_Brunna. | (later releases) |
| `flag.m2-entered-mine` | bool | M2 ends: the party entered the Upper Workings with two leads in hand. | M2_EnterMine (a story trigger in Mine_UpperWorkings). | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m2-gate-from-brunna` | bool | M2: Brunna was the second lead, so she gives the gate in person and no Compact runner comes. | Silverdell_Brunna. | Town/M2.yarn |
| `flag.m2-gave-order` | bool | M2: the player handed Lady Thorne her unopened order. | Silverdell_LadyThorne. | (later releases) |
| `flag.m2-lead-brunna` | bool | M2 lead: Brunna's miners smelled blasting powder, not mine gas. | Silverdell_Brunna. | Town/M2.yarn |
| `flag.m2-lead-hale` | bool | M2 lead: Captain Hale's scouts saw armed riders (Hollow Banners) near the mine the night before the blast. Wren joins here. | Silverdell_CaptainHale. | Town/M2.yarn |
| `flag.m2-lead-penn` | bool | M2 lead (the debts): Master Ludo Brack or Hettie Larch let slip that someone is buying up Lady Thorne's debts, or Osric Penn admitted it to a check. | Silverdell_LudoBrack, Silverdell_HettieLarch, M2_PennTalks. | Town/M2.yarn |
| `flag.m2-leads` | int | M2: how many of the three leads the player has followed. Any two move the quest on. | M2_LeadFound (inc_flag). | Town/M2.yarn |
| `flag.m2-leads-done` | bool | M2: two leads agree it was sabotage; the quest moves on to the mine. | M2_LeadFound. | Silverdell/Placeholders.yarn, Town/M2.yarn, Code/Editor/GreyboxBuilder.Mine.cs, Code/Editor/GreyboxBuilder.Silverdell.cs, Code/UI/Menu/PerfProbe.cs, Code/UI/Menu/SmokeTest.cs |
| `flag.m2-paid-company` | bool | M2: the player paid Captain Hale for Wren's sword (full price or haggled). | Silverdell_CaptainHale. | Town/M2.yarn |
| `flag.m2-paid-penn` | bool | M2: the player paid Osric Penn five crowns to get past his discretion (one of the ways through his check). He then admits the offer (flag.m2-penn-admitted). | Silverdell_OsricPenn. | (later releases) |
| `flag.m2-penn-admitted` | bool | M2: a check (or the Mark) forced Osric Penn to admit he passed on an offer for Lady Thorne's notes. Read by S2 and M7 (proof against Penn). | M2_PennTalks. | Town/M2.yarn |
| `flag.m2-penn-refused` | bool | M2: the player failed the check with Osric Penn. He won't talk about the debts again. | Silverdell_OsricPenn. | Town/M2.yarn |
| `flag.m2-penn-whispered` | bool | The Mark named Blackwood as the buyer of Lady Thorne's debts (a Whispered Secret). | Silverdell_OsricPenn. | (later releases) |
| `flag.m2-rook-evaded` | bool | M2: at Rook's hearing the player kept the marked palm turned from the lamp [Thievery DC 17]. Suspicion +15 if it failed. | M2_RookQuestions. | Town/M2.yarn |
| `flag.m2-rook-lied` | bool | M2: the player called the mark a burn from the blast [Deception DC 17]. Suspicion +5 on a success, +15 on a failure. | M2_RookQuestions. | Town/M2.yarn |
| `flag.m2-rook-questioned` | bool | M2: Inquisitor Rook questioned the player about the deep gallery (the first suspicion check). | M2_RookQuestions (a story trigger on the green after meeting Lady Thorne). | Town/M2.yarn, Code/Editor/GreyboxBuilder.Opening.cs |
| `flag.m2-rook-truth` | bool | M2: the player showed Rook their hand and told him about the cold. Suspicion +20. | M2_RookQuestions. | (later releases) |
| `flag.m2-thorne-met` | bool | M2: Lady Thorne took the player into her service and named the three leads. | Silverdell_LadyThorne (Dialogue/Town/Thorne.yarn). | Town/M2.yarn, Town/M4.yarn |
| `flag.m2-wren-volunteered` | bool | M2: the player couldn't or wouldn't pay; Wren volunteered anyway. | Silverdell_CaptainHale. | Town/M2.yarn, Town/M7.yarn |
| `flag.m3-clues-found` | bool | M3: the party searched the saboteurs' working: a Hollow Banner badge, fresh fuse cord and the note signed "— Mags". | M3_SearchCamp. | Mine/M3.yarn, Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m3-coombs-log` | bool | M3: the party picked up Foreman Coombs's log from his satchel in the entrance gallery. | M3_CoombsSatchel. | Mine/M3.yarn |
| `flag.m3-done` | bool | M3 ends: Tobs is freed and the party is back in town (starts M4). | T-5 (the Upper Workings content). | Companions/Talk.yarn, Mine/M3.yarn, Code/Editor/GreyboxBuilder.Mine.cs, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m3-gil-saved` | bool | M3: Gil Haddow, the miner who saw the powder carts, came out alive. He can testify (S1, M7 proof strength). | M3_TrappedMiners. | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m3-miners-found` | bool | M3: the party reached the trapped miners and chose what to do. | M3_TrappedMiners. | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m3-miners-left` | bool | M3: the party left the trapped miners to Brunna's crews and pressed on. They didn't make it. | M3_TrappedMiners. | Town/M2.yarn |
| `flag.m3-miners-resolved` | bool | M3: the choice at the trapped miners is made (dug out, two saved, or left). Hides their figures. | M3_TrappedMiners, M3_AllOut, M3_MarkWhisper. | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m3-miners-saved` | int | M3: how many of the four trapped miners the party got out (0, 2 or 4). Saved miners turn up in town; read by barks, S1 and M7. | M3_TrappedMiners. | Mine/M3.yarn, Town/M2.yarn, Town/M7.yarn |
| `flag.m3-saboteurs-beaten` | bool | M3: the party won the fight with the saboteurs in the Upper Workings (encounter.mine-saboteurs victoryFlag). | CombatController (victory). | Mine/M3.yarn |
| `flag.m3-saboteurs-fled` | bool | M3: digging out every miner took too long; the saboteurs went down the shaft to the Deep Works. Their camp is found abandoned. | M3_TrappedMiners. | Mine/M3.yarn, Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m3-tobs-found` | bool | M3: the party found Tobs pinned in his hiding place. | M3_Tobs. | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m3-tobs-joined` | bool | Tobs joined the party (in M3, or later at the Grey Company camp). | M3_TobsJoins, Silverdell_TobsAtCamp. | Code/Editor/GreyboxBuilder.Mine.cs, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m3-tobs-left` | bool | M3: the party left Tobs pinned. Brunna's crew digs him out; he waits at the Grey Company camp and can still be recruited. | M3_Tobs. | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m4-done` | bool | M4 is over (Vance heard, Sir Garrick's visit, the first dream). Brunna's crew has shored the shaft down to the Deep Works. | M4_Check. | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m4-dream-accepted` | bool | M4: the player accepted Hollow Strength from the Mark (+10 Mark). | Dream_FirstBargain. | Town/M4.yarn |
| `flag.m4-dream-refused` | bool | M4: the player refused the Mark's first bargain. | Dream_FirstBargain. | (later releases) |
| `flag.m4-dreamt` | bool | M4: the player had the first dream after resting in M4 (accepted or refused). | Dream_FirstBargain. | Town/M4.yarn |
| `flag.m4-harrow-whispered` | bool | The Mark named Captain Harrow as Vane's captain and the powder buyer (a Whispered Secret). | M4_VaneMark. | (later releases) |
| `flag.m4-rook-noticed` | bool | M4: Rook noticed the Mark on the player's hand in town (suspicion +10). | Silverdell_Rook. | Town/M2.yarn |
| `flag.m4-rook-stare-offered` | bool | The Mark's stare at Rook (with Hollow Strength) has been offered once. | Silverdell_Rook. | Town/M2.yarn |
| `flag.m4-started` | bool | M4: back in town after the Upper Workings; Vance has arrived and Vane wants a word. | M4_Return (a story trigger in Silverdell once flag.m3-done is set). | Silverdell/Placeholders.yarn, Town/M2.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m4-vance-joined` | bool | M4: Vance joined the party (or waits at camp if it's full). | Silverdell_Vance. | Town/M4.yarn |
| `flag.m4-vance-met` | bool | M4: the player talked with Magister Aurelian Vance. | Silverdell_Vance. | Town/M4.yarn |
| `flag.m4-vance-refused` | bool | M4: the player turned Vance down. Final since the 2026-12-12 review: he goes down alone (see flag.vance-refused). | Silverdell_Vance. | Town/M4.yarn |
| `flag.m4-vane-bribe-taken` | bool | M4: the player took Sir Garrick's purse (50 gp) and promised to stop digging. | M4_VaneVisit. | Companions/Confrontations.yarn, Silverdell/Placeholders.yarn, Town/M4.yarn, Town/M7.yarn |
| `flag.m4-vane-read` | bool | M4 (U-1): the player let the Mark read Sir Garrick, a favor. Learns the same as the Diplomacy check (also sets m4-vane-slipped). | M4_VaneMark. | (later releases) |
| `flag.m4-vane-refused` | bool | M4: the player turned down Sir Garrick's purse. | M4_VaneVisit. | (later releases) |
| `flag.m4-vane-slipped` | bool | M4: a Diplomacy check got Sir Garrick to imply Duke Blackwood is behind his offer. | M4_VaneVisit (Diplomacy) or M4_VaneMark (the Mark). | (later releases) |
| `flag.m4-vane-visited` | bool | M4: Sir Garrick Vane called on the player with an offer of coin to stop digging. | M4_VaneVisit (a story trigger in Silverdell). | Town/M4.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m5-done` | bool | M5 is over: Vettel dealt with and the evidence found. The way down to the Breach opens. | M5_Check. | Companions/Talk.yarn, Mine/M5.yarn, Town/M4.yarn, Code/Editor/GreyboxBuilder.Mine.cs, Code/Game/Story/MarkInCombat.cs |
| `flag.m5-evidence-found` | bool | M5: the party took the evidence room: Blackwood's orders (R8), Raven silver, Vane's letter (R9) and the paymaster's ledger (R10). | M5_Evidence. | Companions/Talk.yarn, Mine/M5.yarn |
| `flag.m5-tobs-forgiven` | bool | M5: the player forgave Tobs. Approval +10. | M5_TobsSecret. | Code/Game/Story/StoryEnding.cs |
| `flag.m5-tobs-leverage` | bool | M5: the player keeps Tobs's secret as leverage. Approval -10; locks one C2 ending. | M5_TobsSecret. | Companions/C2_Tobs.yarn, Companions/Confrontations.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m5-tobs-named` | bool | M5: the ledger's "the halfling" (and Vettel, if held) names Tobs as one of the fuse crew. | M5_Evidence. | Companions/Talk.yarn, Mine/M5.yarn |
| `flag.m5-tobs-resolved` | bool | M5: the player chose what to do about Tobs's part in the blast. | M5_TobsSecret. | Companions/Talk.yarn, Mine/M5.yarn |
| `flag.m5-tobs-turned-in` | bool | M5: the player handed Tobs over to Lady Thorne's justice. He leaves the party. | M5_TobsSecret. | Companions/Talk.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m5-tobs-witness` | bool | M5: Tobs will testify against Blackwood in M7 (proof strength). | M5_TobsSecret. | Town/M7.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m5-tobs-witness-forced` | bool | M5: the player made Tobs testify rather than asking him. Approval -10. | M5_TobsSecret. | Code/Game/Story/StoryEnding.cs |
| `flag.m5-vettel-beaten` | bool | M5: the party won the fight in the hideout (encounter.mine-banner-hideout victoryFlag). | CombatController (victory). | Mine/M5.yarn, Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m5-vettel-bribed` | bool | M5: paid thirty crowns, Vettel gave up the hideout and slipped out with her crew. Not a witness. | M5_Vettel. | Town/M7.yarn |
| `flag.m5-vettel-custody` | bool | M5: Mags Vettel is alive and held for Lady Thorne: a witness for M7 (proof strength). | M5_Vettel, M5_VettelAfter. | Mine/M5.yarn, Town/M7.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m5-vettel-dealt` | bool | M5: after beating Vettel's crew, the party bound her or let her go (M5_VettelAfter ran). | StoryTrigger M5_VettelAfter (once flag). | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m5-vettel-fled` | bool | M5: beaten, Vettel was let go. Not a witness. | M5_VettelAfter. | Town/M7.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m5-vettel-met` | bool | M5: the party reached the Hollow Banner hideout and Vettel spoke. | M5_Vettel. | Town/M7.yarn, Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m5-vettel-peaceful` | bool | M5: Vettel surrendered or took the bribe; her crew leaves the hideout without a fight. | M5_Vettel. | Mine/M5.yarn, Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m5-vettel-surrendered` | bool | M5: talked into surrendering. She goes into custody. | M5_Vettel. | (later releases) |
| `flag.m6-corvin-rite` | bool | M6: Father Tobin gave the player St. Corvin's rite before the Breach; it helps the Vigil understand them and renders inscriptions. | Tobin_CorvinRite. | Mine/M6.yarn, Town/Library.yarn, Town/M4.yarn |
| `flag.m6-done` | bool | The Breach is done; M7 (the proof) begins in Silverdell. | M6_Done. | Companions/Talk.yarn, Town/M4.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m6-entered` | bool | M6: the party went down the crack into the Breach (set in T-6). | M6 (T-6). | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m6-fragment-hidden` | bool | 4c-2: the fragment was taken with the Mark's help, so the Vigil doesn't sense it (it doesn't count against reasoning with them). | M6_Fragment ([The Mark] options). | Mine/M6.yarn |
| `flag.m6-fragment-offered` | bool | M6: the party reached the cracked ward stone in the halls (the fragment scene ran or was skipped). | StoryTrigger M6_Fragment (once flag). | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m6-fragment-refused` | bool | M6: the player refused Vance's ward fragment. Vance -5. | M6_Fragment. | Mine/M6.yarn |
| `flag.m6-horror-beaten` | bool | M6: the final fight is won (encounter.breach-touched-horror victoryFlag). | CombatController (victory). | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m6-horror-seen` | bool | M6: the party reached the last arch. | M6_Horror. | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m6-vigil-extra-preparations` | int | 4c fix 33: preparations beyond the first (the closed-ring sign, Tobin's rite, Vance in the party). Each lowers the Diplomacy DC with the Vigil by 1 (#dc_less). | M6_VigilChoice. | (later releases) |
| `flag.m6-vigil-fought` | bool | M6: the party destroyed the wardens (encounter.breach-vigil-final victoryFlag). Closes reasoning. | CombatController (victory). | Code/Editor/GreyboxBuilder.Mine.cs, Code/Game/Story/StoryEnding.cs |
| `flag.m6-vigil-met` | bool | M6: the wardens rose in the ward passage. | M6_Vigil. | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m6-vigil-passed` | bool | M6: the ward passage is open (reasoned or fought). | M6_VigilTalk, M6_VigilAfter. | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m6-vigil-reasoned` | bool | M6: the player made the wardens understand them; they gave the warden's ring (S3's rite item) and one rendered line. | M6_VigilTalk. | Code/Editor/GreyboxBuilder.Mine.cs, Code/Game/Story/StoryEnding.cs |
| `flag.m6-ward-broken` | bool | M6: broke the ward for power: Unwritten Sight, Mark gift (+10). Read by the epilogue dream. | M6_Break. | Town/M7.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m6-ward-chosen` | bool | M6: mended or broke the ward stone. | M6_Mend, M6_Break. | Code/Editor/GreyboxBuilder.Mine.cs |
| `flag.m6-ward-mended` | bool | M6: closed the broken ward stone: Vigil's Blessing, Mark rite (-5). Read by the epilogue dream. | M6_Mend. | Companions/Confrontations.yarn, Code/Editor/GreyboxBuilder.Mine.cs, Code/Game/Story/StoryEnding.cs |
| `flag.m7-archbishop-ward` | bool | M7: Church with strong proof; the matter goes to Ward, not Holt. | M7_GiveChurch. | (later releases) |
| `flag.m7-blackwood-remembers` | bool | M7: Blackwood with strong proof; paid double, and will remember the price. | M7_GiveBlackwood. | (later releases) |
| `flag.m7-council` | bool | M7: the council on the chapel green ran at least once. | StoryTrigger M7_Council. | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m7-done` | bool | M7 is finished and the end screen shown. The world stays open. | M7_End. | Town/M2.yarn, Town/M4.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m7-dream-seen` | bool | M7: the epilogue dream played. | M7_Dream. | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m7-harwick-came` | bool | M7: Thorne with strong proof; Harwick rides in himself instead of sending a rider. | M7_GiveThorne. | (later releases) |
| `flag.m7-mark-listened` | bool | The Mark told the player Sir Garrick's calm is a bluff (a Whispered Secret). | M7_CouncilMark. | (later releases) |
| `flag.m7-penn-exposed` | bool | M7: the player showed Teague Penn's ledger on the spot. | M7_Council. | Town/M2.yarn, Town/M7.yarn |
| `flag.m7-proof-bank` | bool | M7: House Fennimore settles the debts and owns the vale's future. Read by release 2. | M7_GiveBank. | Town/M2.yarn, Town/M7.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m7-proof-blackwood` | bool | M7: sold to Sir Garrick Vane; the Free Lords hate the player. Read by release 2. | M7_GiveBlackwood. | Town/M2.yarn, Town/M4.yarn, Town/M7.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m7-proof-church` | bool | M7: Church leverage; the Ashen Order grows. Read by release 2. | M7_GiveChurch. | Town/M2.yarn, Town/M7.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m7-proof-given` | bool | M7: the player gave the evidence to a claimant (set in M7). | M7 (T-6). | Companions/C1_Wren.yarn, Town/M2.yarn, Town/M4.yarn, Town/M7.yarn |
| `flag.m7-proof-strength` | int | M7: one point each for Vettel in custody, Tobs as witness, Penn's ledger, Tarrow's confession and a saved miner. 0-1 thin, 2-3 solid, 4-5 strong. | M7_Proof (inc_flag). | (later releases) |
| `flag.m7-proof-strong` | bool | M7: proof strength 4-5. One extra consequence for the chosen claimant. | M7_Proof. | Town/M7.yarn |
| `flag.m7-proof-thin` | bool | M7: proof strength 0-1. Blackwood calls it forgery; rewards and standing gains halved; Vane walks. | M7_Proof. | Town/M7.yarn |
| `flag.m7-proof-thorne` | bool | M7: the Free Lords rally; war looms. Read by release 2. | M7_GiveThorne. | Town/M7.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m7-rook-cleared` | bool | M7: Rook finds no cause and leaves for Saint's Ford, unconvinced. | M7_Rook. | Code/Editor/GreyboxBuilder.Silverdell.cs, Code/Game/Story/StoryEnding.cs |
| `flag.m7-rook-denounced` | bool | M7: Rook names the player touched; they stay free under the proof-holder's protection. | M7_Rook. | Town/M2.yarn, Town/M7.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m7-rook-watched` | bool | M7: Rook stays in the vale to watch the player. Read by release 2. | M7_Rook. | Town/M2.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.m7-sale-cancelled` | bool | M7: bank with strong proof; the sale of Thorne's debts to Blackwood is cancelled outright. | M7_GiveBank. | (later releases) |
| `flag.m7-started` | bool | Back in Silverdell with the evidence; the claimants gather (M7_Return). | StoryTrigger M7_Return. | Town/M2.yarn, Town/M4.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m7-vane-arrested` | bool | M7: Sergeant Ada Moss arrested Vane and Captain Harrow for Lady Thorne. | M7_VaneHarrow. | Companions/C1_Wren.yarn, Town/M2.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs, Code/Game/Story/StoryEnding.cs |
| `flag.m7-vane-church-court` | bool | M7: the Bishop holds Vane and Harrow for a Church court. | M7_VaneHarrow. | Companions/C1_Wren.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs, Code/Game/Story/StoryEnding.cs |
| `flag.m7-vane-fled` | bool | M7: warned (Vettel escaped), Vane and Harrow fled before Lady Thorne's arrest. | M7_VaneHarrow. | Companions/C1_Wren.yarn, Town/M2.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs, Code/Game/Story/StoryEnding.cs |
| `flag.m7-vane-left` | bool | M7: the bank let Vane (and Harrow, if C1 hadn't dealt with him) leave the vale quietly, for Ravensmoor. | M7_VaneHarrow. | Companions/C1_Wren.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs, Code/Game/Story/StoryEnding.cs |
| `flag.m7-vane-stays` | bool | M7: Vane walks free (sold to Blackwood, or the proof was thin) and stays, smug. | M7_VaneHarrow. | Code/Game/Story/StoryEnding.cs |
| `flag.m7-wren-fought` | bool | M7: Wren (Uneasy or worse) fought the player over the sale to Blackwood (encounter.m7-wren victoryFlag). | CombatController (victory). | Code/Editor/GreyboxBuilder.Silverdell.cs, Code/Game/Story/StoryEnding.cs |
| `flag.m7-wren-left` | bool | M7: Wren left the party over the sale to Blackwood, promising they'll meet again. | M7_Wren. | Code/Game/Story/StoryEnding.cs |
| `flag.m7-wren-turns` | bool | M7: Wren draws on the player; shows her as a foe in Silverdell. | M7_Wren. | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.m7-wren-yielded` | bool | M7: after Wren's fight, she yielded and left (M7_AfterWren ran). | StoryTrigger M7_AfterWren (once flag). | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.mark-boon-offers` | int | 4c-2: how many times the Mark has offered Second Chance (reroll a failed main-quest check) or Cold Surge (in a fight). At most 3 in the release, shared. | DialogueApi.MarkBoonOffered (dialogue panel, Cold Surge prompt). | Code/Game/Dialogue/DialogueApi.cs |
| `flag.mine-alone-warned` | bool | Z-1: the one-time warning at the mine gate has been shown to this party. | The mine gate, the first time a hero with no companion clicks it. | Code/UI/Party/PartyScreens.cs |
| `flag.proof-given-to` | int | Who received the proof, if anyone. | The main quest (M5+), when the player hands over the proof. 0 none, 1 Lady Thorne, 2 Bishop Anselm, 3 House Fennimore, 4 House Blackwood. | (later releases) |
| `flag.rook-arrived` | bool | Story gate for a person placed in Silverdell ahead of their arrival (M8a greybox). | Story content once the inquisitor reaches Silverdell after the escape (not written yet). | Town/Kell.yarn, Code/Editor/GreyboxBuilder.Books.cs, Code/Editor/GreyboxBuilder.Opening.cs, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.s1-bill-found` | bool | S1: Pratt gave up the bill of sale (R11) naming Jem Tarrow. | S1_PrattCheck | Side/S1_PowderAndLies.yarn |
| `flag.s1-done` | bool | S1: Powder and Lies is finished (Tarrow is gone from his shop). | S1_Hand | Side/S1_PowderAndLies.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.s1-offered` | bool | S1: Brunna offered Powder and Lies (false again if the player said not now). | S1_Offer | (later releases) |
| `flag.s1-tarrow-compact` | bool | S1: Jem Tarrow was handed to the Compact's guild justice. | S1_Hand | (later releases) |
| `flag.s1-tarrow-confessed` | bool | S1: Jem Tarrow confessed he bought the powder for Captain Harrow. +1 proof in M7. | S1 (T-8). | Town/M7.yarn |
| `flag.s1-tarrow-court` | bool | S1: Jem Tarrow was handed to Lady Thorne's court. | S1_Hand | (later releases) |
| `flag.s2-done` | bool | S2: Paper Debts is finished. | S2_Expose, S2_Blackmail, S2_Cut | Town/M2.yarn |
| `flag.s2-ledger-copied` | bool | S2: the player copied Penn's ledger and left it in place. | S2_Desk | (later releases) |
| `flag.s2-ledger-stolen` | bool | S2: the player stole Penn's private ledger. | S2_Desk | (later releases) |
| `flag.s2-ledger-taken` | bool | S2: the player stole or copied Penn's ledger (R12). +1 proof in M7. | S2 (T-8). | Side/S2_PaperDebts.yarn, Town/M2.yarn, Town/M7.yarn |
| `flag.s2-offered` | bool | S2: Brack told the player about Penn's sale (false again if the player declined). | S2_Offer | (later releases) |
| `flag.s2-penn-blackmailed` | bool | S2: the player blackmailed Penn for 50 crowns and kept the ledger. | S2_Blackmail | (later releases) |
| `flag.s2-penn-cut` | bool | S2: the player took 30 crowns of Penn's commission and gave the ledger back to burn; the sale goes ahead. | S2_Cut | (later releases) |
| `flag.s2-penn-exposed` | bool | S2: Penn was exposed; Teague already distrusts him in M7. | S2 (T-8). | Town/M7.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.s3-cure-rite` | bool | S3: St. Corvin's rite with the Warden's Ring woke the sleepers. | S3_Rite | (later releases) |
| `flag.s3-cure-wakeroot` | bool | S3: Elsa Reed's wakeroot remedy woke the sleepers. | S3_Wakeroot | (later releases) |
| `flag.s3-done` | bool | S3: The Quiet Sleep is finished. | S3_Woken, S3_Rook | (later releases) |
| `flag.s3-locked-away` | bool | S3: the player helped Rook seal the sleepers beneath the chapel. | S3_Rook | (later releases) |
| `flag.s3-offered` | bool | S3: Father Tobin asked for help with the sleepers (false again if declined). | S3_Offer | (later releases) |
| `flag.s3-rook-asked` | bool | S3: Rook has made his offer (once). | S3_Rook | Town/M2.yarn |
| `flag.s3-wakeroot-bought` | bool | Goodwife Agna Pike sold the party wakeroot for the sleepers (S3's last resort). | Silverdell_AgnaPike. | (later releases) |
| `flag.s4-after-fight` | bool | S4: the after-fight scene has played (story trigger once flag). | Story trigger. | Code/Editor/GreyboxBuilder.BurntMill.cs |
| `flag.s4-beaten` | bool | S4: the party won the Burnt Mill fight (encounter.s4-burnt-mill victoryFlag). | CombatController (victory). | Code/Editor/GreyboxBuilder.BurntMill.cs |
| `flag.s4-done` | bool | S4: Old Soldiers is finished. | S4_Done | Side/S4_OldSoldiers.yarn, Code/Editor/GreyboxBuilder.BurntMill.cs |
| `flag.s4-fight` | bool | S4: the fight at the Burnt Mill started (hides Holloway, shows the encounter). | S4_Fight | Code/Editor/GreyboxBuilder.BurntMill.cs |
| `flag.s4-offered` | bool | S4: Captain Hale offered the Burnt Mill job (false again if declined). | S4_Offer | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.s4-recruited` | bool | S4: Holloway's band went back to the Grey Company. | S4_RecruitCheck | Side/S4_OldSoldiers.yarn, Town/M7.yarn |
| `flag.s4-scattered` | bool | S4: Holloway's band left the vale. | S4_ScatterCheck | (later releases) |
| `flag.s4-wiped-out` | bool | S4: Holloway's band was killed at the Burnt Mill. | S4_AfterFight | Side/S4_OldSoldiers.yarn |
| `flag.s5-done` | bool | S5: The Witch at the Woods' Edge is finished. | S5_TurnIn, S5_Report | Town/M2.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.s5-elsa-handed` | bool | S5: Elsa Reed was turned in to Inquisitor Rook. | S5_TurnIn | (later releases) |
| `flag.s5-elsa-hidden` | bool | S5: the player hid Elsa from Rook. Rook watches them in M7 (unless the suspicion is high). | S5 (T-8). | Side/S3_TheQuietSleep.yarn, Side/S5_WitchAtTheWoodsEdge.yarn, Town/M2.yarn, Town/M7.yarn, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.s5-elsa-met` | bool | S5: the player found Elsa Reed at Reed's Hollow. | S5_Elsa | Side/S5_WitchAtTheWoodsEdge.yarn |
| `flag.s5-notes-read` | bool | S5: the player read Elsa's herb notes (R14); with them the wakeroot can be brewed for S3. | S5_Elsa | Side/S3_TheQuietSleep.yarn |
| `flag.s5-offered` | bool | S5: Rook asked the player to bring in Elsa Reed (false again if refused). Shows Elsa at Reed's Hollow. | S5_Offer | Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.s5-test-admitted` | bool | S5: the player asked, and Rook admitted the errand is a test. | S5_Offer | (later releases) |
| `flag.s6-church` | bool | S6: the player sided with the Bishop's steward. | S6_Church | Side/S6_TheTitheBarn.yarn |
| `flag.s6-done` | bool | S6: The Tithe Barn is finished. | S6_Done | Side/S6_TheTitheBarn.yarn |
| `flag.s6-farmers` | bool | S6: the player sided with Old Dell's farmers. | S6_Farmers | Side/S6_TheTitheBarn.yarn |
| `flag.s6-mediated` | bool | S6: the grant's own terms split it: the Church keeps the barn, the village keeps the mill. | S6_Mediate | (later releases) |
| `flag.tobs-left` | bool | Tobs left the party after his confrontation. | Tobs_Leaves. | (later releases) |
| `flag.tobs-secret-revealed` | bool | Whether the player knows what Tobs did before he left the Hollow Banners. | Tobs's personal quest (M5+), when he tells the player the truth or it comes out. | (later releases) |
| `flag.vance-arrived` | bool | Story gate for a person placed in Silverdell ahead of their arrival (M8a greybox). | Story content once the Collegium wizard reaches Silverdell days after the blast (not written yet). | Code/Editor/GreyboxBuilder.Books.cs, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.vance-left` | bool | Vance left the party after his confrontation. | Vance_Leaves. | (later releases) |
| `flag.vance-refused` | bool | M4: refused, Vance goes into the mine on Lady Thorne's leave, is met again in M6, and reports the mark to the Collegium (not to Rook). Read by M6, C3 and M7. | M4_VanceRefused. | Mine/M6.yarn, Code/Editor/GreyboxBuilder.Mine.cs, Code/Editor/GreyboxBuilder.Silverdell.cs |
| `flag.ward-fragment-taken` | bool | M6: the player took (or let Vance take) a fragment of an Elder ward stone. Starts C3; makes reasoning with the Vigil harder. | M6_FragmentTaken. | Companions/C3_Vance.yarn, Companions/Talk.yarn, Mine/M6.yarn, Code/Game/Story/StoryEnding.cs |
| `flag.wren-left` | bool | Wren left the party after her confrontation. | Wren_Leaves. | (later releases) |
