# Owner playtest of 0.1.9 (2026-12-18)

The owner's notes from playing 0.1.9, relayed by the main build session. The owner asked for them to be folded into the builds: they ship in 0.1.10 as task **PT-1** in TASKS.md. Each item's result is reported in the Batch 15 summary.

## Opening (M1)
1. **The fire by the tracks** at the start is a flat glowing orange disk. Make it a real fire: flames, embers, smoke and a flickering light, from particles, shader and light (no new model; a mesh, if needed, goes in the Model queue).
2. **No explosion sound** for the blast. Add one, with rumble and falling rock, plus dust and camera shake if they're missing.
3. **"How did you get in the cave if the opening collapsed?"** The character is just placed inside. Per quest-outline M1, the blast goes off on arrival and throws the player toward the deep gallery, then the way back collapses. Show it: the blast, the player thrown or falling inside, a fade to black, waking in the dark, and the way back visibly shut.
5. **The purple fade** (the Mark and dream effect, UI/Dialogue/DreamVignette.cs) looks flat and has no sound. Keep the Mark's violet (W17) but make it a real effect: frost creeping in from the screen edges, a slow cold shimmer, the scene dimming and losing colour. Add sound: a cold rush or low whisper swelling in, and a release going out.
6. **The rats are too strong** and keep killing the hero in `encounter.opening-rat` and `encounter.opening-rat-tunnel` (a level-1 hero alone). Use the PF2e weak adjustment and rate them low, and/or a one-time tutorial safety net. Check the other early rat fights against the party size at that point. Played on the default difficulty.

## Look
4. **Chests and usable objects glow.** The owner doesn't want that. Default: nothing glows on its own; on hover the cursor changes and the object's name shows; optionally, holding Alt shows a faint outline on everything usable.

Check each fix in the built game; screenshot the opening fire and the new Mark effect.

# 0.1.10-s4 (owner, 18 December 2026)
Task PT-2. Ship in 0.1.10.

7. **Facing in conversations.** Father Tobin doesn't turn to face the player when spoken to. In every conversation the NPC and the hero turn smoothly toward each other, with no snap. In barks aimed at the party and in group conversations, everyone faces whoever is speaking. Test: every speaking NPC ends up within about 20° of facing the hero.
8. **Scene changes are jarring.** "The game still just drops you in scenes." Every scene change gets a fade to black and back. The hero arrives at the matching entrance and walks in a few steps through the door, gate, ladder or road edge they used, never popping in standing still. The camera eases in, and a short place title shows. Doors and ladders play the open, climb or walk-through, then fade. Wake-up scenes (after the blast, after the chapel) open on black, then the hero gets up. The Mixamo clips Opening Door, Climbing To Top, Standing Up and Getting Up fit here.
9. **The opening still doesn't make sense.** "The opening to the mine collapses and then you end up inside the mine. How did you get in?" Fix the logic:
   - The hero starts at the mine mouth with Coombs or a miner and walks in, down the adit and into the gallery, as a short playable walk.
   - The blast goes off deeper in, and the shockwave throws the hero toward the deep gallery: the Mark moment, then black.
   - The tunnel back to the entrance comes down behind them.
   - The hero wakes in the dark inside, with the way back visibly sealed.
   - The hero is never shown outside an entrance that has collapsed, and the Yarn lines and quest text agree.

Check 7–9 in the built game. If screenshots can't be taken, list them for the QA session.
