# Task 4-11 status: level 1–3 feats and level 0–4 items

Generated at the end of task 4-11; counts and lists refreshed in A-4 and BB-7. Scope: every level 1–3 feat a first-release character can take (general and skill
feats, Fighter/Rogue/Cleric/Sorcerer/Wizard class feats, Human/Dwarf/Elf/Halfling ancestry feats) and every item of
level 0–4.

| | Working | Still flagged (`needsEngineSupport`) | Total |
|---|---|---|---|
| Feats | 76 | 112 | 188 |
| Items | 248 | 143 | 391 |

"Working" means the engine applies the rules the game can use today. Some of those have a part that isn't modeled yet;
they're listed under **Partly implemented** below. Everything else that's still flagged is listed with the reason.

## Revisited in 4-2h (conditions and Athletics attacks)

4-2h added blinded, dazzled, timed stunned, the grabbed and restrained limits, and the Grapple, Escape, Trip, Shove and Stand actions. No feat on this list needed *only* those, so none moved to Working. The forced-movement and Grapple feats below still need their own effects built. Their Remaster text couldn't be confirmed on the Archives of Nethys during the overnight batch (the feat pages didn't load), so they were left alone.

## Revisited in M4 (spellcasting)

Spellcasting (M4) made these work. Scrolls and wands hold one chosen spell per copy (written `item.1st-rank-scroll@spell.heal` in build and loot data). The spell must be on the caster's tradition list, and the caster's own spell attack and DC are used.

| ID | Notes |
|---|---|
| `feat.domain-initiate` | Grants the domain's initial focus spell; character creation asks for the domain. |
| `feat.reach-spell` | A toggle in the combat spell list: +30 ft range (touch becomes 30 ft), +1 action. |
| `feat.widen-spell` | A toggle in the combat spell list: bigger burst, cone or line (spells without a duration), +1 action. |
| `feat.cantrip-expansion` | Prepared casters prepare 2 more cantrips; spontaneous casters pick 2 cantrips for the repertoire. |
| `item.1st-rank-scroll`, `item.2nd-rank-scroll` | Cast at the scroll's rank, then used up (a scroll read in a fight leaves the pack when the fight ends). Merchants can't sell a scroll with a chosen spell yet. |
| `item.magic-wand-1st-rank-spell` | Once a day, back after a rest. Overcharging isn't in. |
| `item.wand-of-widening-1st-rank-spell` | As a magic wand, with Widen Spell applied (+1 action). |
| `item.staff-of-fire`, `item.mentalists-staff`, `item.animal-staff`, `item.staff-of-healing` | Prepared during the rest by the first caster who carries one and has one of its spells on their list: charges equal their highest slot rank. Spells cost charges equal to their rank, and cantrips are free. A staff only has to be carried, not held. Not in yet: a spontaneous caster spending 1 charge plus a slot, the staff of healing's +1 to heal, and staff spells the engine can't cast (runic body, summon animal, know the way, mindlink); see docs/M4-status.md. |

## Revisited in B-6 (feats and items pass 2)

| ID | Notes |
|---|---|
| `feat.assurance` | Pick a skill. When its fixed result (10 + proficiency bonus) would succeed, a prompt offers it instead of rolling; the AI and allies without a prompt take it. Only checks with a known DC in a fight are covered. |
| `feat.halfling-luck` | Once a day (reset by resting), after a failed or critically failed skill check or save in a fight, a prompt offers the reroll. As a fortune effect, it rules out a hero point reroll on the same check. |
| `feat.combat-assessment` | A melee Strike; on a hit, Recall Knowledge about the target (+2 on a critical hit). Once per target per fight (the rules say 1 day). |
| `feat.dubious-knowledge` | A failed Recall Knowledge gives one true and one false fact, in no telling order. |
| `feat.intimidating-glare` | Works: languages aren't modelled, so Demoralize never takes the language penalty anyway. |
| `feat.titan-wrestler` | Athletics maneuvers reach two sizes larger (three when legendary in Athletics). |
| `item.torch`, `item.everlight-crystal`, `item.glow-rod` | Held lights in exploration (M7 lighting). The glow rod counts as lit whenever it's held. |
| `item.holy-water`, `item.unholy-water` | Thrown like a bomb: 1d6 spirit and 1 spirit splash, only to unholy (holy) creatures. |
| `item.invisibility-potion` | Drinking it gives rank 2 invisibility. |
| `item.smoke-ball-lesser` | A 5-foot concealing burst around the user for 1 minute. (It is now a consumable, so it shows up in the combat pack.) |

**Recall Knowledge** (new action, Player Core): 1 action against an enemy. The skill comes from the creature's traits (the best of them for the character), the DC is the GM Core level-based DC (+2 uncommon, +5 rare, +10 unique), and the roll is secret (no hero point prompt). Success: one fact (weakest save, then weaknesses, resistances, immunities, strongest save); critical success: two; critical failure: a false fact that looks like a true one. One try per character per creature per fight.

## Revisited in A-4 (feats and items pass 3)

| ID | Notes |
|---|---|
| `feat.forlorn` | +1 circumstance to saves against emotion effects, and a success against one is a critical success. Spells carry their traits, so this works for any emotion spell. |
| `feat.unwavering-mien` | A foe's mental spell effect that lasts 2 rounds or more is 1 round shorter; saves against sleep effects are a degree better. |
| `feat.haughty-obstinacy` | A success against a mental spell that takes control of you is a critical success. Which spells count is a list in the feat's data (Command, Charm, Dominate, Suggestion, Subconscious Suggestion). The Coerce part isn't in: nobody Coerces the party yet. |
| `feat.feather-step` | You may Step into difficult terrain (not greater). It still costs the extra movement. |
| `feat.rock-runner` | Ignores difficult terrain tagged stone, earth or rubble. The Balance part waits for Balance (no balancing in the game yet). |
| `feat.fast-recovery` | A success against an ongoing poison or disease lowers its stage by 2 (1 if virulent, and every success counts), a critical success by 3 (2 if virulent). Resting gives twice the HP and lowers drained by 2. |
| `item.darkvision-elixir-lesser`, `item.darkvision-elixir-moderate` | Darkvision for 10 minutes or 1 hour, in exploration lighting and in fights. |
| `item.antidote-lesser`, `item.antiplague-lesser` | +2 item bonus to Fortitude saves against poisons (6 hours) or diseases (24 hours), including the saves at the end of each stage. |

**Saves that know their effect's traits** (new): feats and elixirs carry save rules (the traits they cover, a bonus, success becomes critical success, a degree better, shorter mental effects). Spell saves read the spell's traits; affliction saves read the affliction's kind.

## Revisited in BB-7 (rules content for levels 1–3)

| ID | Notes |
|---|---|
| `feat.cooperative-nature` | +4 circumstance bonus to the check to Aid. Aid is new: 1 action, an ally within 30 feet, DC 15, rolled at once with your weapon's attack modifier, and it uses your reaction; the ally's next attack roll before your next turn gets +1 (+2 on a critical success, +3 if you're a master, +4 if legendary) or −1 on a critical failure. Only attack rolls can be Aided so far. |
| `feat.dwarven-lore`, `feat.elven-lore`, `feat.halfling-lore` | The two skills, plus the ancestry's Lore as Additional Lore (trained, expert at 3rd, master at 7th, legendary at 15th). If you were already trained in one of the two skills you don't get a replacement pick. |
| `feat.healing-hands`, `feat.harming-hands` | Heal (or harm) rolls d10s instead of d8s, in and out of combat, for healing and for the damage. |
| `feat.sap-life` | When your harm damages at least one living creature, you regain HP equal to the spell's rank. |
| `feat.communal-healing` | When heal restores HP to one creature (the 1- and 2-action versions), the most wounded other living ally within the spell's range, you included, regains HP equal to the spell's rank. The game picks who. |
| `feat.panic-the-dead` | Undead that fail the save against your heal are frightened 1; on a critical failure they also flee until the start of your next turn. Heal against undead now gives the basic Fortitude save on every version (it was missing on the 1- and 2-action versions). |
| `feat.untrained-improvisation` | Untrained skill checks add your level −2 (level −1 from 5th, full level from 7th) instead of +0. |
| `feat.combat-grab` | A 1-action press Strike with a one-handed melee weapon and a free hand; a hit leaves the target grabbed until the end of your next turn or until it Escapes. |
| `feat.brutish-shove` | A 1-action press Strike with a two-handed melee weapon. A hit on a target your size or smaller makes it off-guard until the end of your turn and Shoves it 5 feet (10 on a critical hit), and you may follow; a failure still makes it off-guard until the end of your turn. |
| `feat.intimidating-prowess` | +1 circumstance to Intimidation checks, +2 with Strength +5 and master Intimidation. It applies to every Intimidation check (Demoralize and intimidation in dialogue); the "you can physically menace" condition and the language penalty aren't modelled. |
| `feat.warpriests-armor` | Trained in heavy armor, expert at 13th when the warpriest's medium armor rises. The "1 Bulk lighter" part isn't modelled. |

**Feats that change a spell** (new): a feat can carry spell rules in its data (which spells, a bigger healing die, HP back to the caster, HP to a second ally, extra outcomes by save for those the spell harms). **Feats that add a Strike** (new): a feat can carry a Strike in its data (press, free hand or two-handed weapon, grab, shove or off-guard on a hit or a failure). **Reaction spells** (new): see `docs/M4-status.md`.

## Partly implemented

| ID | What isn't modeled yet |
|---|---|
| `feat.battle-medicine` | Works. Player Core gives no range; it targets you or an adjacent ally, like First Aid. The best-average DC tier is chosen for you. |
| `feat.distracting-feint` | Works. The Reflex part matters once Reflex saves are rolled in combat (spells, M4). |
| `feat.double-slice` | Works. The two hits are applied one at a time, so a resistance applies to each instead of once. |
| `feat.lunge` | Works for Strikes. Shove and Trip exist since 4-2h, but the Lunge versions of them aren't built yet. |
| `feat.natural-medicine` | Works (Nature for Treat Wounds when it is better). The GM-judged +2 in the wilderness is not in. |
| `feat.sudden-charge` | Works. You pick the enemy; the move goes straight at it, stopping in reach. |
| `feat.ward-medic` | Works. Each patient gets their own Medicine check. |
| `feat.youre-next` | Works. The legendary-Intimidation free-action use (level 15+) is not in. |
| `item.blasting-stone-lesser` | The deafening Fortitude save isn't rolled (deafened has no effect in combat yet). |
| `item.blasting-stone-moderate` | The deafening Fortitude save isn't rolled (deafened has no effect in combat yet). |
| `item.bracelet-of-dashing` | The +1 Acrobatics bonus works; the once-a-day +10 ft Speed activation isn't an action yet. |
| `item.bravos-brew-lesser` | The higher bonus against fear isn't modeled (saves don't know their effect's traits yet). |
| `item.charlatans-gloves` | The +1 Thievery bonus works; the telekinetic hand spell waits for spells (M4). |
| `item.cognitive-mutagen-lesser` | Recall Knowledge bonus and crit-fail protection, and the Bulk limit drawback, aren't modeled. |
| `item.cognitive-mutagen-moderate` | Recall Knowledge bonus and crit-fail protection, and the Bulk limit drawback, aren't modeled. |
| `item.coyote-cloak` | The +1 Survival bonus works; feeding extra creatures when Subsisting isn't modeled (no Subsist). |
| `item.crafters-eyepiece` | The +1 Crafting bonus works; the bigger Repair isn't modeled (no Repair). |
| `item.demon-mask` | The +1 Intimidation bonus works; the fear spell activation waits for spells (M4). |
| `item.eagle-eye-elixir-lesser` | The higher bonus to find secret doors and traps isn't modeled (no searching yet). |
| `item.elixir-of-life-minor` | Healing works in and out of combat. The +1 item bonus to saves against disease and poison waits for diseases and poisons in play. |
| `item.glue-bomb-lesser` | Immobilized on a critical hit and the Escape DC aren't modeled. |
| `item.glue-bomb-moderate` | Immobilized on a critical hit and the Escape DC aren't modeled. |
| `item.healers-gloves` | The +1 Medicine bonus works; the once-a-day healing touch activation isn't an action yet. |
| `item.healers-toolkit-expanded` | The +1 applies to all Medicine checks while carried, not only the ones that use the toolkit. |
| `item.juggernaut-mutagen-lesser` | Regaining the temporary HP after a minute at full HP isn't modeled. |
| `item.juggernaut-mutagen-moderate` | Regaining the temporary HP after a minute at full HP isn't modeled. |
| `item.lifting-belt` | The +1 Athletics bonus works; the higher Bulk limits and the lift activation aren't modeled. |
| `item.mages-hat` | The +1 Arcana bonus works; the prestidigitation cantrip waits for spells (M4). |
| `item.quicksilver-mutagen-lesser` | The rule that the HP it costs can't be healed while it lasts isn't modeled. |
| `item.quicksilver-mutagen-moderate` | The rule that the HP it costs can't be healed while it lasts isn't modeled. |
| `item.ventriloquists-ring` | The +1 Deception bonus works; the ventriloquism activation waits for spells (M4). |

## Feats still flagged

**A social skill use (dialogue checks, Coerce, Make an Impression, Lie, Perform); dialogue checks aren't built yet.** (25)

- Charming Liar (`feat.charming-liar`, skill 1)
- Confabulator (`feat.confabulator`, skill 2)
- Courtly Graces (`feat.courtly-graces`, skill 1)
- Experienced Smuggler (`feat.experienced-smuggler`, skill 1)
- Fascinating Performance (`feat.fascinating-performance`, skill 1)
- Folksy Patter (`feat.folksy-patter`, ancestry 1, halfling)
- Glad-Hand (`feat.glad-hand`, skill 2)
- Group Coercion (`feat.group-coercion`, skill 1)
- Group Impression (`feat.group-impression`, skill 1)
- Hobnobber (`feat.hobnobber`, skill 1)
- Impressive Performance (`feat.impressive-performance`, skill 1)
- Lasting Coercion (`feat.lasting-coercion`, skill 2)
- Lengthy Diversion (`feat.lengthy-diversion`, skill 1)
- Lie to Me (`feat.lie-to-me`, skill 1)
- No Cause for Alarm (`feat.no-cause-for-alarm`, skill 1)
- Pickpocket (`feat.pickpocket`, skill 1)
- Plant Evidence (`feat.plant-evidence`, class 1, rogue)
- Quick Coercion (`feat.quick-coercion`, skill 1)
- Quick Disguise (`feat.quick-disguise`, skill 2)
- Schooled in Secrets (`feat.schooled-in-secrets`, skill 1)
- Seasoned (`feat.seasoned`, skill 1)
- Streetwise (`feat.streetwise`, skill 1)
- Student of the Canon (`feat.student-of-the-canon`, skill 1)
- Subtle Theft (`feat.subtle-theft`, skill 1)
- Virtuosic Performer (`feat.virtuosic-performer`, skill 1)

**Spell-related, still not automated after M4 (reactions, counteracting, metamagic beyond Reach/Widen, blood magic, item tricks).** (17)

- Adapted Cantrip (`feat.adapted-cantrip`, ancestry 1, human)
- Anoint Ally (`feat.anoint-ally`, class 2, sorcerer)
- Arcane Sense (`feat.arcane-sense`, skill 1)
- Bleed Out (`feat.bleed-out`, class 2, sorcerer)
- Blood Rising (`feat.blood-rising`, class 1, sorcerer)
- Conceal Spell (`feat.conceal-spell`, class 2, wizard)
- Counterspell (`feat.counterspell`, class 1, wizard)
- Divine Castigation (`feat.divine-castigation`, class 1, cleric)
- Energy Ablation (`feat.energy-ablation`, class 2, wizard)
- Nonlethal Spell (`feat.nonlethal-spell`, class 2, wizard)
- Otherworldly Magic (`feat.otherworldly-magic`, ancestry 1, elf)
- Propelling Sorcery (`feat.propelling-sorcery`, class 2, sorcerer)
- Recognize Spell (`feat.recognize-spell`, skill 1)
- Spellbook Prodigy (`feat.spellbook-prodigy`, class 1, wizard)
- Tap Into Blood (`feat.tap-into-blood`, class 1, sorcerer)
- Trick Magic Item (`feat.trick-magic-item`, skill 1)
- Versatile Font (`feat.versatile-font`, class 2, cleric)

**A downtime activity (crafting, earning income, identifying, repairing); downtime isn't built yet.** (10)

- Alchemical Crafting (`feat.alchemical-crafting`, skill 1)
- Bargain Hunter (`feat.bargain-hunter`, skill 1)
- Communal Crafting (`feat.communal-crafting`, skill 2)
- Experienced Professional (`feat.experienced-professional`, skill 1)
- Inventor (`feat.inventor`, skill 2)
- Magical Crafting (`feat.magical-crafting`, skill 2)
- Magical Shorthand (`feat.magical-shorthand`, skill 2)
- Quick Identification (`feat.quick-identification`, skill 1)
- Quick Repair (`feat.quick-repair`, skill 1)
- Specialty Crafting (`feat.specialty-crafting`, skill 1)

**Needs climbing, jumping, balancing or falling, which movement doesn't have.** (9)

- Cat Fall (`feat.cat-fall`, skill 1)
- Combat Climber (`feat.combat-climber`, skill 1)
- Nimble Crawl (`feat.nimble-crawl`, skill 2)
- Powerful Leap (`feat.powerful-leap`, skill 2)
- Quick Jump (`feat.quick-jump`, skill 1)
- Quick Squeeze (`feat.quick-squeeze`, skill 1)
- Rapid Mantel (`feat.rapid-mantel`, skill 2)
- Steady Balance (`feat.steady-balance`, skill 1)
- Sure Feet (`feat.sure-feet`, ancestry 1, halfling)

**An exploration activity (searching, travel, tracking, foraging); exploration mode isn't built yet.** (6)

- Experienced Tracker (`feat.experienced-tracker`, skill 1)
- Forager (`feat.forager`, skill 1)
- Prescient Planner (`feat.prescient-planner`, general 3)
- Stonemason's Eye (`feat.stonemasons-eye`, ancestry 1, dwarf)
- Survey Wildlife (`feat.survey-wildlife`, skill 1)
- Terrain Stalker (`feat.terrain-stalker`, skill 1)

**Recall Knowledge exists since B-6; these feats' own effects (free or reaction uses, Lore and identification) aren't built yet.** (4)

- Automatic Knowledge (`feat.automatic-knowledge`, skill 2)
- Clever Gambit (`feat.clever-gambit`, class 2, rogue)
- Oddity Identification (`feat.oddity-identification`, skill 1)
- Unmistakable Lore (`feat.unmistakable-lore`, skill 2)

**Difficult terrain exists since A-3; these need water, swimming or terrain types the game doesn't have.** (3)

- Breath Control (`feat.breath-control`, general 1)
- Terrain Expertise (`feat.terrain-expertise`, skill 1)
- Underwater Marauder (`feat.underwater-marauder`, skill 1)

**Needs Hide, Sneak and stealth in combat.** (4)

- Distracting Shadows (`feat.distracting-shadows`, ancestry 1, halfling)
- Quiet Allies (`feat.quiet-allies`, skill 2)
- Tumble Behind (`feat.tumble-behind-rogue`, class 1, rogue)
- Underhanded Assault (`feat.underhanded-assault`, class 2, rogue)

**Saves know their effect's traits since A-4; this needs Sense Motive and Aid against enchantment.** (1)

- Watchful Halfling (`feat.watchful-halfling`, ancestry 1, halfling)

**Needs forced movement. Shove and Grapple exist since 4-2h; Reposition and these feats' own effects aren't built yet.** (3)

- Aggressive Block (`feat.aggressive-block`, class 2, fighter)
- Blade Brake (`feat.blade-brake`, class 2, fighter)
- Sleek Reposition (`feat.sleek-reposition`, class 2, fighter)

**Grapple, grabbed and Escape exist since 4-2h; these feats' own effects aren't built yet (sizes exist since B-3; Titan Wrestler's larger limit isn't applied yet).** (1)

- Unfettered Halfling (`feat.unfettered-halfling`, ancestry 1, halfling)

**Needs traps and hazards.** (3)

- Premonition of Avoidance (`feat.premonition-of-avoidance`, class 1, cleric)
- Trap Finder (`feat.trap-finder`, class 1, rogue)
- Wary Disarmament (`feat.wary-disarmament`, skill 2)

**Needs draw, stow and swap weapon actions (weapons are always at hand now).** (3)

- Lightning Swap (`feat.lightning-swap`, class 2, fighter)
- Quick Draw (`feat.quick-draw`, class 2, rogue)
- Rebounding Toss (`feat.rebounding-toss`, class 2, fighter)

**Afflictions exist since B-3; these need Treat Disease and Treat Poison, which aren't actions yet.** (2)

- Robust Recovery (`feat.robust-recovery`, skill 2)
- Unusual Treatment (`feat.unusual-treatment`, skill 2)

**Needs animal companions or pets.** (3)

- Bonded Animal (`feat.bonded-animal`, skill 2)
- Pet (`feat.pet`, general 1)
- Train Animal (`feat.train-animal`, skill 1)

**Languages and communication aren't modeled.** (3)

- Multilingual (`feat.multilingual`, skill 1)
- Read Lips (`feat.read-lips`, skill 1)
- Sign Language (`feat.sign-language`, skill 1)

**Needs the Aid action.** (1)

- Assisting Shot (`feat.assisting-shot`, class 2, fighter)

**Needs a roll prompt (choose before rolling or reroll), which the UI doesn't have.** (0)


**Needs damage that depends on the target's creature traits (giants, Large foes...).** (2)

- Mountain Strategy (`feat.mountain-strategy`, ancestry 1, dwarf)
- Titan Slinger (`feat.titan-slinger`, ancestry 1, halfling)

**Needs mounts.** (2)

- Prairie Rider (`feat.prairie-rider`, ancestry 1, halfling)
- Ride (`feat.ride`, general 1)

**Needs familiars (a companion creature system).** (2)

- Enhanced Familiar (`feat.enhanced-familiar`, class 2, sorcerer,wizard)
- Familiar (`feat.familiar`, class 1, sorcerer,wizard)

**Needs daily preparations.** (1)

- Ancestral Longevity (`feat.ancestral-longevity`, ancestry 1, elf)

**No saint in the setting has a simple favored weapon yet, so it never applies.** (1)

- Deadly Simplicity (`feat.deadly-simplicity`, class 1, cleric)

**Needs a 10-minute item activity and per-item effects.** (1)

- Emblazon Armament (`feat.emblazon-armament`, class 2, cleric)

**Needs a reaction trigger for an ally falling unconscious.** (1)

- Rapid Response (`feat.rapid-response`, class 2, cleric)

**Depends on the cleric doctrine's armor training, which isn't modeled yet.** (0)


**Changes the untrained proficiency math; the engine has no hook for it yet.** (0)


## Items still flagged

**Its effect is an activation (or a narrow situation) that the item-activation system doesn't support yet.** (42)

- Caltrops (`item.caltrops`, level 0)
- Dueling Cape (`item.dueling-cape`, level 0)
- Net (`item.net`, level 0)
- Parrying Scabbard (`item.parrying-scabbard`, level 0)
- Aeon Stone (Consumed) (`item.aeon-stone-consumed`, level 1)
- Marvelous Miniature (Campfire) (`item.marvelous-miniature-campfire`, level 1)
- Marvelous Miniature (Ladder) (`item.marvelous-miniature-ladder`, level 1)
- Nectar of Purification (`item.nectar-of-purification`, level 1)
- Oil of Unlife (Minor) (`item.oil-of-unlife-minor`, level 1)
- Ring of Sigils (`item.ring-of-sigils`, level 1)
- Runestone (`item.runestone`, level 1)
- Snake Oil (`item.snake-oil`, level 1)
- Walking Cauldron (`item.walking-cauldron`, level 1)
- Comprehension Elixir (Lesser) (`item.comprehension-elixir-lesser`, level 2)
- Masquerade Scarf (`item.masquerade-scarf`, level 2)
- Oil of Potency (`item.oil-of-potency`, level 2)
- Oil of Weightlessness (`item.oil-of-weightlessness`, level 2)
- Silver Salve (`item.silver-salve`, level 2)
- Waystone Compass (`item.waystone-compass`, level 2)
- Bracers of Missile Deflection (`item.bracers-of-missile-deflection`, level 3)
- Channel Protection Amulet (`item.channel-protection-amulet`, level 3)
- Concealed Sheath (`item.concealed-sheath`, level 3)
- Dancing Scarf (`item.dancing-scarf`, level 3)
- Doubling Rings (`item.doubling-rings`, level 3)
- Fighter's Fork (`item.fighters-fork`, level 3)
- Maestro's Instrument (Lesser) (`item.maestros-instrument-lesser`, level 3)
- Marvelous Miniature (Chest) (`item.marvelous-miniature-chest`, level 3)
- Oil of Mending (`item.oil-of-mending`, level 3)
- Oil of Unlife (Lesser) (`item.oil-of-unlife-lesser`, level 3)
- Pendant of the Occult (`item.pendant-of-the-occult`, level 3)
- Persona Mask (`item.persona-mask`, level 3)
- Retribution Axe (`item.retribution-axe`, level 3)
- Shining Symbol (`item.shining-symbol`, level 3)
- Thurible of Revelation (Lesser) (`item.thurible-of-revelation-lesser`, level 3)
- Tracker's Goggles (`item.trackers-goggles`, level 3)
- Bag of Weasels (`item.bag-of-weasels`, level 4)
- Cooling Elixir (Lesser) (`item.cooling-elixir-lesser`, level 4)
- Frostwolf Elixir (Lesser) (`item.frostwolf-elixir-lesser`, level 4)
- Marvelous Miniature (Horse) (`item.marvelous-miniature-horse`, level 4)
- Stone Fist Elixir (`item.stone-fist-elixir`, level 4)
- Symbol of Conflict (`item.symbol-of-conflict`, level 4)
- Timeless Salts (`item.timeless-salts`, level 4)

**Exploration or utility gear with no combat effect yet (exploration mode isn't built).** (17)

- Brass Ear (`item.brass-ear`, level 0)
- Cane (`item.cane`, level 0)
- Climbing Kit (`item.climbing-kit`, level 0)
- Compass (`item.compass`, level 0)
- Crowbar (`item.crowbar`, level 0)
- Crutch (`item.crutch`, level 0)
- Grappling Hook (`item.grappling-hook`, level 0)
- Hearing Aid (`item.hearing-aid`, level 0)
- Hearing Aid (Magical) (`item.hearing-aid-magical`, level 0)
- Prosthesis (`item.prosthesis`, level 0)
- Wheelchair (`item.wheelchair`, level 0)
- Wheelchair (Chair Storage) (`item.wheelchair-chair-storage`, level 0)
- Wheelchair (Traveler's Chair) (`item.wheelchair-travelers-chair`, level 0)
- Forensic Dye (`item.forensic-dye`, level 1)
- Ghost Ink (`item.ghost-ink`, level 1)
- Scholarly Journal (`item.scholarly-journal`, level 3)
- Survey Map (`item.survey-map`, level 3)

**Talisman: needs affixing talismans to armor and weapons.** (16)

- Potency Crystal (`item.potency-crystal`, level 1)
- Predator's Claw (`item.predators-claw`, level 1)
- Wolf Fang (`item.wolf-fang`, level 1)
- Bronze Bull Pendant (`item.bronze-bull-pendant`, level 2)
- Crying Angel Pendant (`item.crying-angel-pendant`, level 2)
- Effervescent Ampoule (`item.effervescent-ampoule`, level 2)
- Jade Cat (`item.jade-cat`, level 2)
- Mesmerizing Opal (`item.mesmerizing-opal`, level 2)
- Monkey Pin (`item.monkey-pin`, level 2)
- Onyx Panther (`item.onyx-panther`, level 2)
- Savior Spike (`item.savior-spike`, level 2)
- Alloy Orb (Low-Grade) (`item.alloy-orb-low-grade`, level 3)
- Feather Step Stone (`item.feather-step-stone`, level 3)
- Bloodseeker Beak (`item.bloodseeker-beak`, level 4)
- Dragon Turtle Scale (`item.dragon-turtle-scale`, level 4)
- Fear Gem (`item.fear-gem`, level 4)

**A precious material: needs creature weaknesses to silver and cold iron in combat and crafting with materials.** (12)

- Cold Iron Buckler (Low-Grade) (`item.cold-iron-buckler-low-grade`, level 2)
- Cold Iron Chunk (`item.cold-iron-chunk`, level 2)
- Cold Iron Ingot (`item.cold-iron-ingot`, level 2)
- Cold Iron Object (Low-Grade) (`item.cold-iron-object-low-grade`, level 2)
- Cold Iron Shield (Low-Grade) (`item.cold-iron-shield-low-grade`, level 2)
- Cold Iron Weapon (Low-Grade) (`item.cold-iron-weapon-low-grade`, level 2)
- Silver Buckler (Low-Grade) (`item.silver-buckler-low-grade`, level 2)
- Silver Chunk (`item.silver-chunk`, level 2)
- Silver Ingot (`item.silver-ingot`, level 2)
- Silver Object (Low-Grade) (`item.silver-object-low-grade`, level 2)
- Silver Shield (Low-Grade) (`item.silver-shield-low-grade`, level 2)
- Silver Weapon (Low-Grade) (`item.silver-weapon-low-grade`, level 2)

**A tool whose bonus applies only to an exploration or downtime use that isn't built yet.** (12)

- Alchemist's Lab (Expanded) (`item.alchemists-lab-expanded`, level 3)
- Artisan's Toolkit (Sterling) (`item.artisans-toolkit-sterling`, level 3)
- Climbing Kit (Extreme) (`item.climbing-kit-extreme`, level 3)
- Compass (Lensatic) (`item.compass-lensatic`, level 3)
- Crowbar (Levered) (`item.crowbar-levered`, level 3)
- Detective's Kit (`item.detectives-kit`, level 3)
- Disguise Kit (Elite) (`item.disguise-kit-elite`, level 3)
- Fishing Tackle (Professional) (`item.fishing-tackle-professional`, level 3)
- Magnifying Glass (`item.magnifying-glass`, level 3)
- Repair Toolkit (Superb) (`item.repair-toolkit-superb`, level 3)
- Thieves' Toolkit (Infiltrator) (`item.thieves-toolkit-infiltrator`, level 3)
- Spyglass (Fine) (`item.spyglass-fine`, level 4)

**Needs vision and light rules (darkness, darkvision, concealment).** (5)

- Corrective Lenses (`item.corrective-lenses`, level 0)
- Oil (`item.oil`, level 0)
- Matchstick (`item.matchstick`, level 1)
- Cat's Eye Elixir (`item.cats-eye-elixir`, level 2)
- Mistform Elixir (Lesser) (`item.mistform-elixir-lesser`, level 4)

**Poison: needs afflictions and applying poison to weapons.** (5)

- Arsenic (`item.arsenic`, level 1)
- Belladonna (`item.belladonna`, level 2)
- Fungal Mind Oil (`item.fungal-mind-oil`, level 3)
- Fearflower Nectar (`item.fearflower-nectar`, level 4)
- Leadenleg (`item.leadenleg`, level 4)

**Needs extra rules: new unarmed attacks, an AC override, a chosen untrained skill, or a per-die damage penalty.** (8)

- Bestial Mutagen (Lesser) (`item.bestial-mutagen-lesser`, level 1)
- Drakeheart Mutagen (Lesser) (`item.drakeheart-mutagen-lesser`, level 1)
- Serene Mutagen (Lesser) (`item.serene-mutagen-lesser`, level 1)
- Silvertongue Mutagen (Lesser) (`item.silvertongue-mutagen-lesser`, level 1)
- Bestial Mutagen (Moderate) (`item.bestial-mutagen-moderate`, level 3)
- Drakeheart Mutagen (Moderate) (`item.drakeheart-mutagen-moderate`, level 3)
- Serene Mutagen (Moderate) (`item.serene-mutagen-moderate`, level 3)
- Silvertongue Mutagen (Moderate) (`item.silvertongue-mutagen-moderate`, level 3)

**Needs the potion's special effect (invisibility, size change, water breathing...).** (6)

- Gecko Potion (`item.gecko-potion`, level 1)
- Potion of Emergency Escape (`item.potion-of-emergency-escape`, level 1)
- Potion of Shared Memories (`item.potion-of-shared-memories`, level 1)
- Potion of Water Breathing (`item.potion-of-water-breathing`, level 3)
- Oak Potion (`item.oak-potion`, level 4)
- Shrinking Potion (`item.shrinking-potion`, level 4)

**Special ammunition: needs its own effect on a hit (light, vines, climbing line, spellstrike).** (5)

- Shining Ammunition (`item.shining-ammunition`, level 1)
- Beacon Shot (`item.beacon-shot`, level 3)
- Spellstrike Ammunition (Type I) (`item.spellstrike-ammunition-type-i`, level 3)
- Vine Arrow (`item.vine-arrow`, level 3)
- Climbing Bolt (`item.climbing-bolt`, level 4)

**Needs counteract checks against conditions and effects.** (4)

- Bottled Catharsis (Minor) (`item.bottled-catharsis-minor`, level 2)
- Surging Serum (Minor) (`item.surging-serum-minor`, level 2)
- Bottled Catharsis (Lesser) (`item.bottled-catharsis-lesser`, level 4)
- Surging Serum (Lesser) (`item.surging-serum-lesser`, level 4)

**Needs this property rune's effect (returning thrown weapons, incorporeal targets or shield runes).** (3)

- Returning (`item.returning`, level 3)
- Ghost Touch (`item.ghost-touch`, level 4)
- Reinforcing Rune (Minor) (`item.reinforcing-rune-minor`, level 4)

**Protects against afflictions (built in A-4).** (0)


**Changes appearance only; no character appearance editing yet.** (2)

- Elixir of Gender Transformation (Lesser) (`item.elixir-of-gender-transformation-lesser`, level 1)
- Elixir of Gender Transformation (Moderate) (`item.elixir-of-gender-transformation-moderate`, level 3)

**Holy and unholy water: needs damage to creatures with holiness traits (none in the first release).** (0)


**Needs runes on unarmed attacks.** (2)

- Handwraps of Mighty Blows (+1) (`item.handwraps-of-mighty-blows-1`, level 2)
- Handwraps of Mighty Blows (+1 striking) (`item.handwraps-of-mighty-blows-1-striking`, level 4)

**Extra-dimensional storage: needs inventory containers.** (2)

- Sleeves of Storage (`item.sleeves-of-storage`, level 4)
- Spacious Pouch (Type I) (`item.spacious-pouch-type-i`, level 4)

**Needs cover rules for bombs (cover penalties aren't applied yet).** (1)

- Bomber's Eye Elixir (Lesser) (`item.bombers-eye-elixir-lesser`, level 4)

**Needs specific magic shields (stats that replace the base shield).** (1)

- Sturdy Shield (Minor) (`item.sturdy-shield-minor`, level 4)
