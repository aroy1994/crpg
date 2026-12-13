# System Doc: Batch 4c, story fixes from review round 3 (2026-12-12)

An independent read of the Batch 4 Yarn ("Docs Review (Fable) - Round 3") found 34 fixes. The story passed every hard rule; these are branch bugs, Mark tuning, lore slips and voice. **Run after the Batch 5 task you are on, before the next one.** Overnight rules apply. **Every fix gets a test** (the dead-end fixes 3–8 need PlayMode tests that reach the end of the branch). Rebuild `docs/story/choices-and-flags.md` at the end. Line numbers are from the Yarn as of 6 pm 2026-12-12; search for the text if they moved.

Items marked **(owner)** follow the owner's decision in the Decisions Log ("Round-3 review decisions"). If that entry isn't there yet, build the PM default written here.

## 4c-1 Branches that break (fixes 1–10)
1. **M7 and Harrow** (`Town/M7.yarn`, `M7_VaneHarrow`): when `flag.c1-justice` or `flag.c1-duel` is set, drop Harrow's name and lines from every proof branch and the thin-proof branch.
2. **C1 after M7 (owner; PM default):** if C1 starts after the proof is given, open with a line that fits Harrow's fate. Arrested (Thorne) or in the Church's hands: Wren faces him in the cell; only justice or letting go. Left with the bank's blessing or fled: C1 closes with "He's gone. Another day." and sets `flag.c1-harrow-escaped` for release 2. Blackwood kept the proof: C1 as written.
3. **Wren and "sell to Blackwood"** (`M7_Wren`): test "recruited and hasn't left", not "in the party". If she's at camp, she hears by evening and walks into town for the same scene.
4. **Tobin and a broken cleric:** atonement becomes one option in Father Tobin's normal conversation, not a gate in front of it. The rite, S3 and everything else stay reachable.
5. **S3 can't dead-end:** tag the wakeroot brew `#retry_on_improve` (and fix its "try again" text to match); let Rook's offer be repeated; add a last resort: Goodwife Agna Pike sells wakeroot for a few crowns once Elsa's notes are read.
6. **Rook's stare** (`Silverdell_Rook`, the [The Mark] stare option): once-flag, like the other offers.
7. **Tobs's secret when benched:** while `flag.m5-tobs-named` is set and not resolved, the scene plays the next time Tobs is in the party, or when he's talked to at camp (the Talk action from Batch 5 U-1 counts). Today only a Tobs left behind in M3 gets the camp version.
8. **Companion quests close when the companion leaves:** `Wren_Leaves`, `Tobs_Leaves` and `M7_Wren` (leaving or turning) fail that companion's open quest with a journal line. Same for Vance's C3.
9. **A bribed Vettel warns Vane:** the Thorne branch tests `flag.m5-vettel-fled` **or** `flag.m5-vettel-bribed`.
10. **Town after the ending:** one post-M7 line each for Lady Thorne (by proof choice; cold if sold to Blackwood), Sir Garrick Vane (hidden unless he stays), Rook (by verdict; gone if Cleared, so S5 can't start after M7 unless Watched), Osric Penn (by exposure). Anselm and Teague are already hidden by the builder after `flag.m7-done`; keep that.

## 4c-2 The Mark adds up (fixes 11–13; owner, PM default)
- Goal (Decisions Log): always accepting on the **main quest alone** ends in **Marked** (45+), about 50–54; never accepting stays Faint; Claimed is not reachable. Add a test that sums the main-path offers.
- **Whispered Secret** (a hidden option or a secret, +3, once each): Vane's visit in M4 (the Mark names Harrow as Vane's captain and the powder buyer), Penn in M2 (it names the buyer of the debts), the M7 council (it tells the player who is bluffing). None of these need Hollow Strength.
- **Second Chance** (+3): offered after a failed main-quest check, **at most three times in the release**.
- **Cold Surge** (+3): it isn't built anywhere yet. Offer it in combat (once per fight, from the Breach on, and in the M5 hideout fight), as a prompt like the hero-point reroll. The Mark comments when it does nothing to the wardens (void doesn't hurt them).
- **The fragment offer** (`M6_Fragment`): give it a benefit: with the Mark's help, taking the fragment doesn't count against reasoning with the Vigil (the cold hides it).

## 4c-3 Lore and consistency (fixes 14–24)
14. **(owner)** Blasting powder: dialogue may call it "blasting powder" or "Compact powder"; no firearms or cannon anywhere. Vance's "printing press" line (`Town/M4.yarn` ~48): keep it (presses exist, rare and licensed) unless the log says otherwise.
15. "Kingdom" → "the Empire" (`Town/M4.yarn` ~30, 140): "the most interesting thing in the Empire", "every soul in the Empire". "A hundred miles away" (~147) → "a duke on the far side of the fells". `Mine/M6.yarn` ~372 stays.
16. Wren (`C1_Wren.yarn`): "Third year of the war" → "the seventh year of the war"; "Twenty years I've carried this" → "Near thirty years".
17. Rook's Denounced line (`M7.yarn` ~499): "I asked you twice, under this roof."
18. Vane (`M7.yarn` ~284): "No court in the Empire will believe a word." In `choices-and-flags.md`: `m7-vane-left` is "left for Ravensmoor". Line ~496 stays.
19. Elsa Reed moves `faction.greenwardens` (with a `<<meet>>` first), not `faction.hedge-mages` (`S5` ~89, ~106; `S3` ~65).
20. **(owner)** Directions: keep the built scenes and lines (camp and Burnt Mill on the Ravensmoor road south of town; Reed's Hollow south and west). The world docs will be changed to match.
21. Tobs's tags (`C2_Tobs.yarn` ~12): he gathered them in the hours before the second fall pinned him ("I went back. Then the roof came down on me, which I'd earned."). The third tag is **MERRIWEATHER** (Hobb Merriweather, Old Hamm's nephew, on R2), not HAMM; adjust Old Hamm's door scene.
22. The dead: Dace Hollin, if left in M1, is one of R2's "two more, still beneath the hill". If Pell and Marrow die in M3, add a late bark ("Eleven now. Brunna carved the names herself."). Lady Thorne's "nine" stays for the blast itself.
23. Colors: Church people (the Bishop, his clerk, Brother Osgood) in undyed white with the gold ray; Brother Kell, if he follows Rook, "in the Ashen's red-bordered grey" (`M7.yarn` ~27, 30, 170; `S6` ~28; and their model colors).
24. Small:
    - `M2.yarn` ~35: "paid a rider double" → "sent the one person I trusted".
    - `M7.yarn` ~45: branch Wren's "Thorne paid for my sword" on `flag.m2-wren-volunteered`.
    - `M2_LeadFound`: build the summary from the lead flags actually set.
    - `M5.yarn` ~11 **(owner)**: Vettel is "late of His Grace of Ravensmoor's Second Foot", turned off unpaid after the war. Make the link land once (Vane or Thorne notices it).
    - `S4` **(owner)**: "Ravensmoor" as a wartime campaign stays; say "the Ravensmoor campaign" once so it reads as a campaign, not the duchy.
    - `C2_Tobs.yarn`: Nab Fletch lit the fuse from the gate end and ran out the front (one line).
    - The ending's lamps: "the lamps the town has lit for its dead", not Corvin's Night, unless the date really is 1 Frostfall.

## 4c-4 Voice and text (fixes 25–32; owner approves as a set)
25. Rook's speaker label is "Inquisitor Rook" everywhere.
26. `C3_Vance.yarn` ~37: remove `#mark` from the narration line.
27. `M6.yarn` ~362: "There. Now we both know you can." (the epilogue keeps "I had forgotten how that is said").
28. `M2_RookQuestions`: after the hand, Rook asks "What did you see?" and, two lines later, asks it again.
29. Change one of Rook's two "rarer than you'd think" lines (S5's).
30. Tobs's "Lovely.": keep two, vary the rest.
31. `C2_Tobs.yarn`: "Go, then. Run, if that's what you need." for the option that makes Tobs leave.
32. `M6.yarn` ~291: "That is not me. Only what I spilled. You may tidy it."

## 4c-5 Owner choices (fixes 33–34; PM defaults)
33. Elsa Reed stays an old woman. Each extra preparation for the Vigil (the sign, Tobin's rite, Vance's reading) lowers the Diplomacy DC by 1. A recruited Bea Holloway (S4) is a **sixth source of proof strength** (bands stay 0–1 / 2–3 / 4–6 now: strong is 4+).
34. Reactions at the proof choice (`M7.yarn`): Wren on the Church ("A court. Fine. Just not his court."), Wren on the bank ("They'll own the vale and call it mercy."), Vance on Blackwood ("Practical. I notice you didn't ask what he'll do with it."), and one line each where Vance is silent (Thorne, the bank).

## Done when
All fixes in, tests pass (including the four Batch 4 playthroughs), the text checks pass, `choices-and-flags.md` rebuilt, pushed; a short `docs/batch-4c-summary.md`.
