# System Spec: Spells (4-3e) and Spellcasting (M4)

Two tasks. 4-3e adds the spell data; M4 makes casting work. Owner decisions M4-1 to M4-4 approved (2026-12-05). Follow CLAUDE.md, including "Rules accuracy" (fact-check every spell on the Archives of Nethys, Remaster versions; descriptions in your own words; "deity" becomes "saint").

## 4-3e Spell data
- **Scope (decision 4-3-2):** every spell the five first-release classes can reach: the **arcane, divine, occult and primal** lists (Sorcerer bloodlines reach all four), **cantrips and ranks 1–10**, from Player Core (and Player Core 2 where the Remaster version lives there).
- **Focus spells** for Cleric domains, Sorcerer bloodlines and Wizard schools (Remaster curriculum and school spells), plus any class-granted focus spells.
- Each spell: ID, name, rank, traditions, traits, actions (1/2/3/reaction/free/variable), components as traits (concentrate, manipulate), range, area (burst/cone/line/emanation with size), targets, duration, defense (save type, basic or not, or attack roll vs AC), heightening rules (+1/+2/specific ranks), and effects by degree of success. Effects the engine can express (damage, healing, conditions, modifiers, temp HP) go in data; anything else gets `needsEngineSupport: true`.
- Saint (deity) cleric spells: link each saint's granted spells (Religion and Magic doc's saints; drafts are fine) to real spell IDs.
- Replace earlier spell stubs (scrolls, wands, staves, bloodlines) with real IDs; keep IDs.
- Rename for the setting where a spell names a Paizo place, god or plane; keep Teen rating.
- Work in batches (cantrips, then ranks 1–2, 3–4, 5–6, 7–8, 9–10, then focus spells), committing after each.
- **Result line:** counts per rank and tradition, how many are `needsEngineSupport`, anything unconfirmed or renamed.

## M4 Spellcasting
### Casting rules (engine, plain C#)
- **Spell slots** per rank from class data; **cantrips** auto-heighten to half level rounded up; **focus points** (pool max from features, Refocus restores 1 after 10 minutes out of combat).
- **Prepared casters (Cleric, Wizard):** prepare specific spells into slots; a slot is spent when cast. Cleric **divine font** extra heal/harm slots. Wizard curriculum/school slot and arcane thesis effects (fact-check each).
- **Spontaneous caster (Sorcerer):** repertoire, slots per rank, signature spells (heighten freely), bloodline blood magic.
- **Spell attack and spell DC** from the engine; **saves** (basic save damage halving/doubling), attack rolls vs AC with MAP, degrees of success.
- **Heightening:** casting in a higher slot applies heightened effects.
- **Traits that matter now:** concentrate, manipulate (provokes Reactive Strike), attack (MAP), incapacitation (level rule), sustain (sustain action), and the four damage/energy traits.
- **Sustain** and **durations** tracked on the party clock and combat rounds; ending effects.

### M4-1 Area spells
- Before casting, show the **area on the ground** (burst circle, cone, line, emanation) following the mouse, with affected creatures highlighted (allies and enemies colored differently). Range shown too. Cones and lines aim from the caster.

### M4-2 Preparing spells
- A **Prepare Spells** screen when resting (and from the character sheet out of combat): drag spells from the spellbook (Wizard) or the divine list (Cleric) into slots per rank. Remember the last preparation as the default.

### M4-3 Saves in the log
- Saving throws against spells appear in the **combat log** with full breakdowns (d20 + modifiers vs DC, degree, damage halved/doubled), plus floating text ("Saved: 4 fire", "Failed: 9 fire").

### M4-4 Out of combat
- Healing and utility spells can be cast while exploring (from the character sheet's Spells tab or a quick-cast bar), spending slots and time on the party clock.

### UI
- The combat action bar gets a **Spells** button opening a spell list by rank (slots remaining shown); hovering a spell shows its summary, actions, range, area, defense.
- The character sheet's **Spells** tab shows slots, prepared spells or repertoire, focus points, spell attack and DC.
- Wizards get a **spellbook** view (learned spells; learning from scrolls comes later).

### Effects to implement now
- Make every spell available to a **level 1–3 party** work: cantrips and rank 1–2 spells on the four traditions' lists that the first-release classes can take, plus the level 1–3 focus spells. Clear `needsEngineSupport` on those. Higher ranks can stay flagged.
- Also revisit `docs/4-11-status.md`: feats and items that were waiting on spells (scrolls, wands, staves, spell-related feats) should now work where they're level 1–3 / item level 0–4.

### Test content
- Update the test builds so the party has casters: Vance (Wizard) prepares real spells; add a Cleric and a Sorcerer quick-start check in tests.
- Add a few enemy spellcasters or enemies with weaknesses/resistances to the test room only if needed to test saves and damage types.

### Tests
- EditMode: slot spending, cantrip heightening, heightened spells, basic saves by degree, spell attack with MAP, incapacitation, sustain/duration expiry, focus points and Refocus, divine font, signature spells, area membership (who's in a burst/cone/line).
- PlayMode: cast a spell attack and an area save spell in the test fight; prepare spells on rest.

### Screenshots (TASKS.md rule 5)
An area spell being aimed, the spell list in combat, and the Prepare Spells screen.

### Done when
The owner can play a Cleric, Sorcerer or Wizard: prepare or choose spells, cast cantrips and rank 1–2 spells in combat with area previews and save results in the log, use focus spells and Refocus, and cast healing out of combat. All tests pass; committed and pushed.
