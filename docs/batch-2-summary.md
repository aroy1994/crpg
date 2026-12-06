# Batch 2: summary

All nine tasks are done and pushed, in TASKS.md order. **Nothing is blocked.** Each task's full Result line in TASKS.md has the details. This page collects what you need to act on.

**Final test run:** EditMode 1120 passed (1 skipped: the hand-run save-fixture writer). PlayMode 52 passed, 0 failed (20 skipped: the editor-only screenshot captures, which were run separately with the editor window open).

## What got done

| Task | What it delivers | Commits |
|---|---|---|
| B-1 Review fixes | New games start in Silverdell. Rest at the Grey Company camp. Darker dreams that hide the HUD and hold toasts until they end. Per-scene hint line. Light readout ("Darkness · Wren carries a torch"). One-line turn-order names. Ally creatures in encounters. | 44f1179 |
| B-2 Windows build check | A one-click Windows build, a content-loading hang fixed (each pack ships as one archive), and a `-smoketest` that plays menu → Silverdell → mine fight → save/load on its own. PASS with and without the test DLC. | d0fb348 |
| B-3 Rules gaps | Fatigued; creature sizes, footprints and reach; Grapple and Shove follow-ups; Crawl; flat-check hero point rerolls; replacement and repaired picks; afflictions (poisons, diseases) with stages; hidden and undetected, Hide, Sneak, Seek, Avoid Notice; level-up choices for levels 4–20. | e2fc555, d684c24, d213b56, c09beec, b803131 |
| B-4 Creature abilities | Hardness, immunities, fly speeds, Strike riders, auras, creature spellcasting, activities and reactions as data, and smarter creature tactics. All 23 creatures re-checked on AoN. | 224c392, 01becee, d28bb80 |
| B-5 Spells pass 2 | All 210 spells reviewed: 27 full, 94 partly, 54 narrative, 35 flagged. New: concealment and invisibility, fortune and misfortune, wards, lingering zones, summoning, counteracting. A smoke test casts every working spell. | ebeca18, 362a602, 5f59821, d3c12c9, 0b61a7d, 5b57fb2 |
| B-6 Feats and items pass 2 | Recall Knowledge in combat (facts stored for the HUD), Assurance, Halfling Luck (daily use saved), Combat Assessment, Dubious Knowledge, Intimidating Glare, Titan Wrestler. Holy and unholy water, Invisibility Potion, Smoke Ball, and lights. | 1e342fe, 9d12e94, 1e61d42 |
| B-7 Hiding the Mark | High-collared coat, hooded traveling cloak and work gloves. A per-stage cover rule: hands at Spreading and Marked, hands and neck from Claimed. Yarn `mark_hidden()` and `mark_close_look(dc)` (Deception). Merchants as data, with a Silverdell outfitter. | a4461b5 |
| B-8 Options and hints | One Options screen (Esc menu and main menu) with Graphics, Audio, Controls (rebinding) and Gameplay tabs, saved in `options.json` outside saves. Nine once-only tutorial hints (`hint.*`), with a Hints tab in the Journal. | cddcd8d, e58f523 |
| B-9 Combat HUD in UI Toolkit | The IMGUI combat HUD is replaced and removed. Turn order with HP, conditions and known facts, the action bar, tooltips with traits (`action.*` data) and keys, number-key action slots, the Spells panel, the log, floating text and the banner. A whole fight is tested through its buttons. | 5bf66dc, c3b3cda |

**Packages:** none added (Addressables was already in).

**ProjectSettings changes:** none committed. Unity keeps adding a SENTIS define to `ProjectSettings.asset`, and B-2's builds touch URP, Graphics and UnityConnect settings. All of these were reverted before each commit.

**Save format:** additive, optional fields only, so no version bump was needed. Older saves load as "none": afflictions per member (B-3) and daily uses per member (B-6). Player options are a separate versioned file, `options.json` (B-8), not part of saves.

**New content types:** `affliction.*` (B-3), `merchant.*` (B-7), `hint.*` (B-8) and `action.*` (B-9).

**Engine changes worth knowing about** (outside each task's own scope):
- Hard-coded keys now go through Input System actions (`GameInput`), so C, I, J, Esc, Space, F5/F9, F and WASD are all rebindable (B-8).
- Enemy turn speed, roll-breakdown auto-open, autosave and hero-point-prompt defaults now come from the player's options (B-8).
- The combat HUD lives in the party screens' UI document, behind their windows. `CombatHud` is now only a host for it (B-9).
- A Silverdell rebuild with the greybox builder gives scenes new GUIDs. In B-7 I kept Silverdell's original GUID and reverted the other rebuilt scenes; the builder should probably keep GUIDs itself.

## Questions for the owner

Each question records a default I chose instead of stopping. Tell me which ones to change.

### B-1
1. If the party is down but an ally is still standing, the fight is lost (defeat is when every party member is down).
2. Neutral encounter creatures just stand aside; nothing makes them flee or turn hostile yet.
3. Allies can be healed and flanked with but take no orders. There's no "ally joins the party" link to companions.
4. The Grey Company camp is not a town area, so suspicion doesn't rise there.
5. The ally test has its own scene (Test_Allies), so the existing test fights stay unchanged.

### B-2
1. The player's company name is still Unity's "DefaultCompany", so saves live under `AppData/LocalLow/DefaultCompany/CRPG`. Set a real studio name in Player Settings; it's a ProjectSettings change, so I left it.
2. With the archive format, a DLC patch replaces a pack's whole archive rather than single files. That's fine at this size.
3. The smoke test runs by hand or from a script, not from the Unity test runner, because it needs a built player.

### B-3
1. Tiny creatures take a 5-ft footprint like Medium ones; they can't share a space.
2. The AI always grabs back on a Grapple critical failure when it can.
3. Escape with no target picks the easiest hold.
4. A weapon's injury poison coating lasts until it hits or the fight ends.
5. A virulent affliction's critical success counts as one of the two successes and drops one stage.
6. (Answered by B-7: the Silverdell outfitter sells replacement picks.)
7. Arsenic and belladonna (ingested), fungal mind oil and the breach-brood fever are still flagged.
8. Putrid plague's "can't be reduced below stage 1" isn't enforced.
9. Short-interval afflictions are fast-forwarded right after a fight, up to 10 minutes.
10. Stage conditions are replaced on each stage change, not stacked.
11. The hidden flat check is DC 11. A guess at an undetected creature counts as right within 5 ft of its last known spot. Noticing outside combat is capped at 60 ft in view.
12. Combat Flexibility and Improved Flexibility are picked at level-up, not at daily preparations.
13. Level-up spells are learned at their own rank. Learning a higher-rank copy to heighten it isn't offered.
14. The `weaponGroup` field on pre-made builds still works, and a level-5 pick overrides it.
15. One rule is from memory, not AoN: Sneak's failure leaves you hidden, and a critical failure leaves you observed.

### B-4
1. There's no difficult terrain in combat yet, so "ghosts float over difficult terrain" has nothing to act on.
2. Aura immunity after a save lasts the whole fight, not 1 minute.
3. Bravery now works for every fighter, party fighters included.
4. Immunity lists accept condition names and effect kinds as well as damage types, checked against a fixed list.
5. The AI's spell choice is simple scoring: heal, then buff, then an area spell on 2 or more foes, then a single target when it can't Strike.

### B-5
1. Summoned creatures are picked automatically (the strongest that qualifies) and run on the AI. Do you want a picker and direct control?
2. Command always gives "drop prone".
3. Resist Energy picks the damage type the target's foes deal most, falling back to fire.
4. Summon Lesser Servitor only works from rank 2, because Monster Core has nothing to call at rank 1.
5. The light cantrip is always on for anyone who knows it. Should it be a toggle?
6. Knock is narrative for now. Do you want a "Cast knock" button on the lock screen?
7. Counteracting a condition whose source isn't tracked uses the strongest foe's level.
8. Jealous Hex breaks ties Strength, then Dexterity, then Constitution, then the mental attributes.
9. Fleeing and paralyzed aren't engine conditions yet, so Clear Mind and Sure Footing skip them.

### B-6
1. Assurance is offered only when its fixed result would succeed.
2. Halfling Luck is offered on critical failures as well as failures.
3. Recall Knowledge allows one try per character per creature per fight. A critical failure's false fact names the strongest save as the weakest.
4. Smoke Ball is now a consumable (same ID) so it can be used in a fight.
5. Holy water uses the bomb rules. The Remaster calls it a simple thrown weapon, so proficiency might differ for some characters.

### B-7
1. Is it OK to add plain Work Gloves (`item.work-gloves`, 5 cp)? Without them nothing hid the Mark at level 0; the only gloves were magic.
2. Prices: the high-collared coat is 4 sp, Bulk L, matching Player Core's cold-weather clothing. The hooded cloak is 2 sp, Bulk L, between ordinary (1 sp) and cold-weather (4 sp) clothing.
3. Worn garments share the worn-item slots with invested items.
4. `mark_close_look(dc)` rolls Deception each time it's called. Content should keep the answer in a variable.
5. "Maren's Outfitters" and its stall placement are placeholders, not checked against the World Bible.
6. Garments that hide the Mark have no art or visual change yet.

### B-8
1. There's no AudioMixer asset yet. Unity can't add exposed parameters from a script, so someone has to create `Assets/Resources/Audio/GameMixer.mixer` in the editor with the five parameters named in `AudioVolumes` (MasterVolume, MusicVolume, EffectsVolume, VoiceVolume, AmbientVolume). Until then only Master has an effect, through the listener volume.
2. Hint text names the default keys (Space, J, C) and doesn't follow rebinds.
3. "Low HP" for the hint means a quarter of max HP or less.
4. Options opens on the Gameplay tab from the Esc menu and on Graphics from the main menu.
5. Difficulty in Options changes the game in progress, and on the main menu it sets the default for new games. The stand-in test party always starts at Normal.
6. Resolution and display mode only take effect in a built game, not in the editor.

### B-9
1. Delay doesn't exist in the engine yet, so there's no Delay button (the spec said "if it exists").
2. Tooltips aren't in the screenshots, because the simulated mouse in the test harness doesn't trigger UI Toolkit hover. A test covers them.
3. The bar holds 8 actions, and the rest go on the More row.
4. Number keys 1–0 are combat action slots by default (rebindable). Out of combat they still select party members.

## For the CRPG Decisions Log

Proposed entries, one line each:

- **Allies (B-1):** encounter creatures have a side (enemy, ally or neutral). Allies fight on the party's team under the AI and give and earn no XP.
- **New game start (B-1):** a new game begins on the road into Silverdell. The test fight stays on the main menu.
- **Builds (B-2):** each content pack ships as a manifest plus one content archive. Builds are checked with a `-smoketest` run, with and without the test DLC.
- **Afflictions (B-3):** poisons and diseases are `affliction.*` data with stages, onset, maximum duration and virulence, and they're saved per member.
- **Detection (B-3):** each fight tracks who is hidden from or undetected by whom. Hide, Sneak and Seek are secret checks, and the hidden flat check is DC 11.
- **Creature abilities (B-4):** creature abilities are data (auras, spellcasting, activities, reactions, hardness, immunities). Anything unsupported keeps a listed reason instead of being faked.
- **Spells (B-5):** each spell is full, partly (with `engineNotes`), narrative or flagged. `docs/M4-status.md` is generated from the data. Summons are automatic and AI-run.
- **Recall Knowledge (B-6):** the DC is level-based plus rarity, the roll is secret, and facts are revealed weakest save first. Facts stay on the creature for the HUD.
- **The Mark's coverage (B-7):** Spreading and Marked show on the hand and wrist, so gloves hide them. From Claimed the Mark reaches the neck, so it needs gloves and a high collar or hood (`mustCover` per stage). A close look takes a Deception check.
- **Merchants (B-7):** shops are `merchant.*` content (name and stock), and a scene merchant names its data.
- **Player options (B-8):** options live in `options.json`, outside saves, and apply at once. Keys are Input System actions and rebindable.
- **Tutorial hints (B-8):** `hint.*` content (trigger, text, order) shows once each and can be reread in the Journal.
- **Combat HUD (B-9):** the combat HUD is UI Toolkit in `crpg.uss`, with no IMGUI left in combat. Number keys 1–0 press the action buttons and B opens Spells. Basic actions' traits and descriptions are `action.*` data.
