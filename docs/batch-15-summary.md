# Batch 15 summary (HH-0 to HH-15, PT-1, PT-2)

Spec: `docs/systems/batch-15.md`. **Renumbered:** the spec says build 0.1.9, but Batch 14 built 0.1.9, so this batch is **0.1.10**. The stage builds were 0.1.10-s2 (after HH-3; the planned s1 was folded into it), s3 (after HH-4) and s4 (after HH-5).

## Build
- **0.1.10**, made 18 December 2026: `Builds\ChroniclesOfTellune-TheUnwrittenDoor-0.1.10-win64.zip` (1,622 MB; 3.3 GB unpacked). UMA's Resources add about 510 MB over s4.
- Smoke test: **SMOKE PASS**.
- Playtest copy: `C:\Users\antho\CRPG-Playtest\0.1.10\` with `PLAYTEST.txt`, and a desktop shortcut "CRPG 0.1.10 playtest" that passes `-logFile`.
- Tests: **EditMode 2,663** (2,660 passed, 3 skipped, 0 failed). **PlayMode 320** (238 passed, 0 failed after the last fix, 82 skipped: 71 milestone screenshots run by name, 10 real-click tests that need a screen, 1 portrait test that needs graphics). UMA builder: 0 errors, 8 expected warnings (tattoo and paint recipes not made yet).
- fps: **not measured** (see Skipped checks).

## What was built
- **HH-0 to HH-6, classes and ancestries.** Every build-now ancestry, versatile heritage and background. Classes: bard, druid, ranger and witch (HH-3); alchemist, barbarian, champion, investigator, monk, oracle and swashbuckler (HH-4); kineticist, animist, exemplar, commander, guardian, thaumaturge, psychic, magus, summoner and inventor (HH-5, with coded level-1 moves for six of them). The summoner isn't pickable (no eidolon). HH-6 needed no work: every class has an ORC version.
- **HH-7, firearms (part).** `settings.firearms` (off) and a gate that hides every firearms class, subclass, feat and item. The gunslinger, 16 guns, rounds and black powder are in as data (137 files). The gun rules slip past 1.0 (owner): misfire, kickback, scatter, concussive, capacity, double barrel, the ways' deeds and reloads.
- **HH-8 to HH-13, the character generator on UMA.** Bodies for 16 ancestries × 2 body types, 35 face and 9 body sliders with per-ancestry ranges, swatches, 18 hairstyles, 16 beards, 12 brows, scars, ages, a generator screen (turn, zoom, face close-up, randomise, undo, presets, portrait from the model), looks saved as data with a save migration (version 3), Hesketh's mirror (5 sp), and generated looks for the Quick Start heroes.
- **HH-12, every creation choice (owner requirement).** Subclass versions, one-of skills, subclass feat slots, inventor modifications by innovation, voluntary flaws, Languages, Kit and Money, Voice, pronouns and age; level-up offers later subclass choices. `CreationCompletenessTests` walks every pickable class, subclass, ancestry, heritage and background.
- **PT-1 (0.1.9 notes).** Camp fire, blast sound with dust and shake, the Mark as violet frost with sound, no glow on usable things (cursor and name on hover, Alt outline), weaker opening rats.
- **PT-2 (0.1.10-s4 notes).** People turn to face each other in conversations and barks; every scene change fades, walks the party in through the entrance, eases the camera and shows the place name; the opening now starts at the mine mouth, you walk in with Coombs, the blast goes off deeper in, and the adit falls behind you. Coombs dies in the adit, not at the gate.
- **The owner's approved answers.** F1 "More" opens the encyclopedia page under the pointer; Barnaby at the Lucky Strike sells meals and buys food, game and fish; a chapel offering box (5 cp a day, +1 church standing); 15 extras recast onto better Meshy models (the rest queued as MQ-14); the four names made final. The calendar already matched.
- **Art.** The 27 Meshy animals (MQ-1, MQ-7, MQ-13): companions, town dogs, cat and hens, the wildlife. 88 Mixamo life clips on use spots (sit, lean, work, drink, sleep, sneak). The MQ-12 wicket gate at the Old Dell.
- **HH-15, the start-up freeze.** Not fixed. See below.

## HH-15 evidence
- My cold starts all passed `-logFile` and `-saveRoot`: 0.1.9 0 of 20 froze; XInput 0 of 20 (one NVIDIA driver crash); XInput again 0 of 20, no crashes.
- Starts from the owner's shortcut with no arguments: about 5 of 7 froze (0.1.9 and s4), after "Using XInput" or "Using Windows.Gaming.Input" and before "before splash screen", with a "CRPG" window that stops responding. Every start with `-logFile` worked.
- So the input backend wasn't the cause: `windowsGamepadBackendHint` is back to 0 (owner OK), and PlayStation pads work again without Steam.
- Shipped instead: `Start CRPG.cmd` in the release and a `-logFile` shortcut. The owner-way test couldn't run (see Skipped checks).

## Skipped checks (for the 0.1.10 QA session)
- **Cold starts the owner's way (no `-logFile`), HH-15.** The owner's frozen launch (PID 34628, CRPG-Playtest) is still open, and the harness won't start beside a running Crpg.exe.
- **fps with 4 generated heroes in Silverdell on High (HH-14).** Same reason; the screen also wasn't free.
- **12 hero screenshots (HH-14), PT-1 fire and Mark screenshots, PT-2 opening screenshots.** Screen captures came out empty (laptop locked or display off).
- **Checking PT-1 and PT-2 by hand in the built game.**
- **82 PlayMode tests that need a screen**: the milestone screenshots and the real-click tests (`PlaytestReproTests`, `PlaytestFiveSceneTests`, `PlaytestMapKeyTests`, `HomeMadeJourneyTests`, `PortraitSceneTests`).

## Not supported yet (named in `CreationCompletenessTests.NotSupportedYet`)
1. Feats and spells marked `needsEngineSupport` (hidden, except the alchemist's level-1 class feats, which are offered marked "rules not automated yet" so the slot can be filled).
2. An optional deity for classes that don't need one.
3. Buying gear with the 15 gp instead of the class kit.
4. The oracle's saint (decision pending).
5. The exemplar's three ikons.
6. The commander's tactics folio.
7. The kineticist dual gate's second element.
8. The animist's second apparition.
9. The alchemist's starting formulas.
10. The witch's familiar abilities.
11. The inventor's innovation item (weapon, armour or construct).
Also not pickable: the summoner (no eidolon) and the gunslinger (firearms off).

## Decisions for the Decisions Log
- UMA is the character generator; it stays in this project but out of git (`Assets/UMA/` ignored, `Tools/Setup/install-uma.ps1` fetches the same release) (owner, 18 Dec).
- No more Git LFS; large art is laptop-only and backed up with backup-art.ps1 (owner, 18 Dec).
- Unity's Timeline package added for UMA; the `UMAIgnore` tag added (owner, 18 Dec).
- `windowsGamepadBackendHint` back to 0 (owner, 18 Dec).
- The opening enters the mine before the blast; Coombs dies in the adit.
- A check that can't run is skipped and listed, never waited on (owner, 18 Dec).
- Batch 13 and 14 questions, "approve all recommendations" (owner, 18 Dec): quick-start heroes get generated looks; full moon day 5, frost from day 18; day 1 (3 Leaffall) is a Marasday; Kit Varley, Dunstan Pole, Wenna Hollis, Ezra Coyle; extras recast; the FF-16 weather rulings stay; the F1 encyclopedia key; the Lucky Strike merchant; the chapel offering box now (bathhouse and licence later); loans stay 5, 10 and 20 crowns; the market lamp was fine; the Diggings draw calls before 1.0 (left for Batch 16: the tents fade, so they can't simply be batched); MQ-12 by the art pass; crouch and lie clips from the Mixamo download; the eidolon and gun rules after 1.0; the Meshy animal oddities wait for the owner's look at the contact sheet.

- **Owner's answers to the Batch 15 questions (18 Dec):** UMA's own clothing per armour category is fine for now; beards only on body type 1, yes; 5 sp per change at Hesketh's mirror, yes; cutting UMA's sample content from the build is to be decided (listed for Batch 16); tattoos, face paint and non-human features are to be made (Model queue MQ-15 to MQ-17, and a Batch 16 item); the gunslinger names are approved.

## Questions for the owner (answered 18 Dec; see the Decisions above)
- **Outfits:** generated bodies wear UMA's own clothing per armour category; our Meshy armour can't go on them. Acceptable for now?
- **Beards:** UMA's beards fit body type 1 only. Acceptable?
- **Mirror fee:** 5 sp a change at Hesketh's. Right?
- **Build size:** UMA adds about 510 MB to the zip. Should a later batch trim UMA's sample content out of the build?
- **Art wanted:** tattoos and face paint, and the non-human features (muzzles, beaks, tails, tusks, fur, scales, leshy foliage).
- **Names to review:** Handgonne, Firearm Rounds / Heavy Firearm Rounds, clan pistol, dwarven scattergun and jezail (gunslinger data); plus the earlier ones still open (Inner Well, keepsake, the Kindled, Chain of Office, the Quick Start names, Psychic Detonation).
- **Oracle and exemplar:** should they choose a saint?
- Unconfirmed rules numbers: Fling Magic 3d4 and Explode scaling.
- The synthetic fire, blast and Mark sounds are placeholders.

## Left for Batch 16
- Cutting UMA's sample content out of the build (owner: to be decided).
- The art for tattoos, face paint and non-human features (MQ-15 to MQ-17), then showing them in the generator.
- **Q-7 (owner, 19 Dec, from the 0.1.10 QA):** track down the "Failed to create agent because there is no valid NavMesh" warnings. 0.1.10's smoke run logged 41: 19 on arriving in Silverdell, and 11 each on entering the Upper Workings and on loading the quicksave there. Log which objects they are, then move them onto the walkable mesh. Details in `docs/qa-0.1.10.md`.
- **Q-11 (owner, 19 Dec, from the 0.1.10 QA):** look into the arrival stutter on High. The worst frame fell to 3–4 fps once in the Chapel (both fps tours) and once in the Breach (the 0.1.10.1 tour). Medium and Low don't have it; probably a one-time shader or texture load.

G4 battle forms, familiars, focus cantrips and lessons, the eidolon, the firearm rules, the Diggings draw-call pass, door-opening clips (the Mixamo ones walk 2 m), arm-wrestling, dance and children's clips, and death clips for rigged animals. (The HH-15 freeze was fixed by the QA session in 0.1.10.1: see `docs/qa-0.1.10.md`.)
