# M4 status: which spells the engine runs

Generated from the spell data (B-5): a spell's state comes from its JSON. `needsEngineSupport: true` means not modelled; an `effect` with `narrative: true` means casting is the whole effect in this game; `engineNotes` lists what a built spell leaves out.

Scope (M4 spec): every cantrip and rank 1–2 spell on the arcane, divine, occult and primal lists, plus the focus spells a level 1–3 character can have: 210 spells.

| | Count |
|---|---|
| Fully modelled | 27 |
| Narrative (casting is the whole effect in this game) | 54 |
| Partly modelled (main effect works; see notes) | 99 |
| Not modelled yet (`needsEngineSupport: true`) | 30 |
| Outside M4 scope (ranks 3–10), not reviewed | 285 (3 of them built) |

How the engine places things: a creature is inside an area when its centre is (there's no grid); cones are 90°; lines are 5 feet wide. Spells that take several targets hit the chosen creature plus the nearest others on the same side within range. Heightened effects follow the data but were only checked for ranks a level 1–3 party can reach.

## Engine simplifications (M4)

- **Areas:** a creature counts as inside an area when its centre is (there's no grid). Cones are 90° wide and lines are 5 feet wide. Walls and other "other" areas can't be placed yet. Scatter Scree's two cubes act on one target.
- **Several targets:** the chosen creature, plus the nearest valid others within range. Force Barrage sends all its missiles at one target.
- **Sleep:** the rank 4 heightened version isn't modelled.
- **Spout:** off-guard on a critical failure ends at the start of the caster's next turn, not the end.
- **Spider Sting:** since B-3 the spider venom affliction runs with all its stages (using the caster's spell DC).
- **Divine font:** a cleric whose saint grants "either" font can prepare both heal and harm.
- **Level-up spells (B-3):** sorcerers pick new repertoire spells and a signature spell per new rank; wizards add two spellbook spells each level and a curriculum spell per new rank. Spells are learned at their own rank (learning a higher-rank copy to heighten it isn't offered).
- **Wizard:** curriculum cantrips don't need to be in the spellbook. Drain Bonded Item isn't an action yet. Learning spells from scrolls comes later.
- **Sorcerer:** blood magic effects aren't in yet.
- **Staves:** they only need to be carried, not held. A spontaneous caster can't spend 1 charge plus a slot. The Staff of Healing's +1 bonus to heal isn't in.
- **Wands:** overcharging isn't in.
- **Merchants:** they can't sell a scroll or wand that holds a chosen spell yet. Use build or loot data (`item.1st-rank-scroll@spell.heal`).
- **Quick-start cleric (BB-7):** their domain spell (Protector's Sacrifice) is a reaction spell. Reaction spells are cast for you when their trigger comes (there's no button and no on/off switch on the sheet yet); they show in the spell list marked "reaction".
- **Summoning (B-5):** the strongest creature with a matching trait within the rank's level limit is picked for you; it acts under the AI (2 actions on the casting and on each Sustain) and gets no turn of its own.
- **Counteracting (B-5):** against a condition from an untracked source, the strongest foe's level sets the DC and rank.
- **Counteracting conditions (A-3):** Clear Mind, Sound Body and Sure Footing suppress the condition until the start of the caster's next turn when the check would have worked against an effect 2 ranks lower; the effect's duration pauses meanwhile. Their heightened lists are in, except conditions the engine doesn't have (confused, controlled, petrified).
- **Difficult terrain (A-3):** spell zones and the level's terrain areas, difficult or greater, are measured along the straight line of a move. Fliers and incorporeal creatures pass over ground terrain (Web hinders them too). Fear's critical failure now adds fleeing.
- **Summoning (B-5):** the strongest creature with a matching trait within the rank's level limit is picked for you; it acts under the AI (2 actions on the casting and on each Sustain) and gets no turn of its own.
- **Counteracting (B-5):** against a condition from an untracked source, the strongest foe's level sets the DC and rank.
- **Summoning (B-5):** the strongest creature with a matching trait within the rank's level limit is picked for you; it acts under the AI (2 actions on the casting and on each Sustain) and gets no turn of its own.
- **Counteracting (B-5):** against a condition from an untracked source, the strongest foe's level sets the DC and rank.

## Fully modelled
- Blazing Bolt (`spell.blazing-bolt`), rank 2
- Bless (`spell.bless`), rank 1
- Breathe Fire (`spell.breathe-fire`), rank 1
- Chilling Spray (`spell.chilling-spray`), rank 1
- Daze (`spell.daze`), rank 0
- Divine Lance (`spell.divine-lance`), rank 0
- Electric Arc (`spell.electric-arc`), rank 0
- Enfeeble (`spell.enfeeble`), rank 1
- False Vitality (`spell.false-vitality`), rank 2
- Fear (`spell.fear`), rank 1
- Fleet Step (`spell.fleet-step`), rank 1
- Force Barrage (`spell.force-barrage`), rank 1
- Force Bolt (`spell.force-bolt`), rank 1
- Grim Tendrils (`spell.grim-tendrils`), rank 1
- Heal (`spell.heal`), rank 1
- Healer's Blessing (`spell.healers-blessing`), rank 1
- Ill Omen (`spell.ill-omen`), rank 1
- Puff of Poison (`spell.puff-of-poison`), rank 0
- Sanctuary (`spell.sanctuary`), rank 1
- Sleep (`spell.sleep`), rank 1
- Spider Sting (`spell.spider-sting`), rank 1
- Spout (`spell.spout`), rank 0
- Stabilize (`spell.stabilize`), rank 0
- Stupefy (`spell.stupefy`), rank 2
- Telekinetic Projectile (`spell.telekinetic-projectile`), rank 0
- Void Warp (`spell.void-warp`), rank 0
- Vomit Swarm (`spell.vomit-swarm`), rank 2

## Narrative
- Alarm (`spell.alarm`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Animal Messenger (`spell.animal-messenger`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Ant Haul (`spell.ant-haul`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Augury (`spell.augury`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Bullhorn (`spell.bullhorn`), rank 0 — Out of combat, no system for it yet: casting it is narrative only.
- Carryall (`spell.carryall`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Cleanse Cuisine (`spell.cleanse-cuisine`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Create Food (`spell.create-food`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Create Water (`spell.create-water`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Darkvision (`spell.darkvision`), rank 2 — Narrative for now: exploration vision comes from ancestry; a timed darkvision from a spell isn't tracked.
- Detect Magic (`spell.detect-magic`), rank 0 — Works in exploration as the Detect Magic activity: the member senses magical hidden things nearby (traps, caches). Reading the school of an aura isn't built.
- Detect Poison (`spell.detect-poison`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Disguise Magic (`spell.disguise-magic`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Dismantle (`spell.dismantle`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Embed Message (`spell.embed-message`), rank 2
- Environmental Endurance (`spell.environmental-endurance`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Everlight (`spell.everlight`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Figment (`spell.figment`), rank 0
- Ghostly Carrier (`spell.ghostly-carrier`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Illusory Disguise (`spell.illusory-disguise`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Illusory Object (`spell.illusory-object`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Imprint Message (`spell.imprint-message`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Invisible Item (`spell.invisible-item`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Item Facade (`spell.item-facade`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Knock (`spell.knock`), rank 2 — A-2: the lock screen offers Cast Knock to a party member who has it prepared or known (or on a scroll, wand or staff): it spends the slot, gives the lock +4 status to Pick a Lock and Force Open while the party is there, and makes the Thievery check that comes with the casting (level added even if untrained). In combat it stays narrative; there is no lock spell for it to counteract yet.
- Know the Way (`spell.know-the-way`), rank 0 — Out of combat, no system for it yet: casting it is narrative only.
- Light (`spell.light`), rank 0 — Works in exploration: a party member who knows the cantrip always counts as carrying a light orb (20 ft bright, 20 ft more dim), as if holding a torch. Moving the orb and attaching it to others aren't built.
- Lock (`spell.lock`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Marvelous Mount (`spell.marvelous-mount`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Mending (`spell.mending`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Message (`spell.message`), rank 0
- Mindlink (`spell.mindlink`), rank 1
- Object Reading (`spell.object-reading`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- One with Plants (`spell.one-with-plants`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Peaceful Rest (`spell.peaceful-rest`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Pet Cache (`spell.pet-cache`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Prestidigitation (`spell.prestidigitation`), rank 0
- Read Aura (`spell.read-aura`), rank 0 — Out of combat, no system for it yet: casting it is narrative only.
- Shape Wood (`spell.shape-wood`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Shatter (`spell.shatter`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Sigil (`spell.sigil`), rank 0
- Speak with Animals (`spell.speak-with-animals`), rank 2
- Spirit Sense (`spell.spirit-sense`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Status (`spell.status`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Summon Instrument (`spell.summon-instrument`), rank 0 — Out of combat, no system for it yet: casting it is narrative only.
- Telekinetic Hand (`spell.telekinetic-hand`), rank 0 — Out of combat, no system for it yet: casting it is narrative only.
- Thoughtful Gift (`spell.thoughtful-gift`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Translate (`spell.translate`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Vanishing Tracks (`spell.vanishing-tracks`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Ventriloquism (`spell.ventriloquism`), rank 1
- Water Breathing (`spell.water-breathing`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Water Walk (`spell.water-walk`), rank 2 — Out of combat, no system for it yet: casting it is narrative only.
- Whispering Quiet (`spell.whispering-quiet`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.
- Word of Truth (`spell.word-of-truth`), rank 1 — Out of combat, no system for it yet: casting it is narrative only.

## Partly modelled
- Acid Grip (`spell.acid-grip`), rank 2 — the claw's forced movement (5/10/20 ft) is left out; persistent damage is doubled on a critical failure by the engine but the source says full (not doubled); the -10 ft Speed penalty is applied as lasting rather than tied to the persistent damage ending.
- Agile Feet (`spell.agile-feet`), rank 1 — The +5 ft Speed bonus and ignoring difficult terrain (A-3) last 1 round instead of until the end of the current turn; the free Step/Stride/Tumble Through while casting is left out.
- Angelic Halo (`spell.angelic-halo`), rank 1 — Allies within 15 feet of the caster when they're healed by heal gain double heal's rank in extra HP.
- Animated Assault (`spell.animated-assault`), rank 2 — only the initial 2d10 is modelled; the 1d10 damage on later sustained rounds (and its +1d10 per heightened step) is left out.
- Athletic Rush (`spell.athletic-rush`), rank 1 — the +10 ft Speed bonus is modelled; the +2 status bonus to Athletics checks (no Athletics-only tag exists) and the free Stride/Leap/Climb/Swim are left out.
- Bane (`spell.bane`), rank 1 — the penalty is applied once on a failed save for the spell duration; it is not tied to staying in the emanation, and the Sustain widening of the emanation (+10 ft, new saves) and counteracting bless are left out.
- Bit of Luck (`spell.bit-of-luck`), rank 1 — The 24-hour immunity isn't tracked.
- Blistering Invective (`spell.blistering-invective`), rank 2 — persistent damage is applied only on a failure (doubled on critical failure); the half persistent damage on a success is left out; the +4 circumstance bonus to the save when the target can't understand the language is left out.
- Blood Vendetta (`spell.blood-vendetta`), rank 2 — Cast by itself (reaction) when a foe within 30 feet damages the caster with a piercing or slashing Strike. Persistent bleed damage from a foe doesn't set it off. On a success the target takes half the dice (not half of each roll). The weakness lasts 1 minute instead of until the bleeding stops. 'You can bleed' isn't checked.
- Blur (`spell.blur`), rank 2 — The target can't use the concealment to Hide or Sneak isn't enforced (Hide only checks cover in combat).
- Caustic Blast (`spell.caustic-blast`), rank 0 — the 1 persistent acid damage on a critical failure (and its +1 per heightened step) is left out, since the engine would also apply persistent damage on a plain failure.
- Charming Push (`spell.charming-push`), rank 1 — only stunned 1 on a critical failure; the success effects (no hostile actions or a penalty against you) aren't modelled.
- Cleanse Affliction (`spell.cleanse-affliction`), rank 2 — Lowers the target's worst affliction by one stage, once per case. The rank 3+ counteract attempt isn't built.
- Clear Mind (`spell.clear-mind`), rank 2 — Counteracts the worst listed condition (highest value). Against a tracked spell it uses that spell's DC and rank; otherwise the strongest foe's level sets the DC (GM Core table) and rank. A-3: fleeing is now a condition and is on the list; a miss that would have worked against an effect 2 ranks lower suppresses it until the start of the caster's next turn (its duration pauses). Heightened: slowed (4th), doomed (6th), stunned (8th) are added; confused and controlled aren't conditions in the engine yet.
- Command (`spell.command`), rank 1 — The command is always "drop prone" (it falls prone now and spends the actions obeying at the start of its next turn). Approach, run away, release and stand in place aren't offered yet.
- Concordant Choir (`spell.concordant-choir`), rank 1 — All three versions work. The 2- and 3-action versions hit everyone in the area, allies included; the caster is left out of the emanation.
- Darkness (`spell.darkness`), rank 2 — Darkvision sees through it (as the rank 2 spell allows); creatures without it treat targets inside, or outside when they're inside, as their vision in darkness allows. Suppressing light sources in the scene isn't shown.
- Dazzling Flash (`spell.dazzling-flash`), rank 1 — dazzled and blinded by degree; rubbing your eyes (an Interact) to end blinded isn't offered; only enemies in the cone are affected
- Deafness (`spell.deafness`), rank 2 — The 1-minute immunity after the save isn't tracked; deafened's "can't hear" effects beyond the Perception and initiative penalty aren't modelled.
- Diabolic Edict (`spell.diabolic-edict`), rank 1 — +1 status bonus applies only to attacks and skill checks toward the commanded task (modelled as all attack/skill checks for 1 round); the -1 status penalty if the target refuses the task is left out
- Dispel Magic (`spell.dispel-magic`), rank 2 — In combat it targets a creature: it tries to end the strongest spell a foe placed on it (or banish a foe's summoned creature). Dispelling magic items and spells on the ground isn't built.
- Dizzying Colors (`spell.dizzying-colors`), rank 1 — all four results modelled since 4-2h (dazzled, blinded, stunned 1, and stunned for 1 round as the timed stunned condition); only enemies in the cone are affected
- Earthworks (`spell.earthworks`), rank 1 — Clearing a square with an Interact isn't offered. A-3: fliers and incorporeal creatures pass over it; the 4th-rank version (difficult for fliers too) isn't modelled.
- Eject Soul (`spell.eject-soul`), rank 1 — spirit-form (incorporeal, invisible, flying soul) left out; the critical failure's stunned for 1 round uses the timed stunned condition (4-2h); allies choosing their degree of success not modelled
- Elemental Toss (`spell.elemental-toss`), rank 1 — damage type is fixed as fire (real type follows the sorcerer's elemental bloodline)
- Enlarge (`spell.enlarge`), rank 2 — size, reach increase, melee-only limit on the damage bonus, and 4th/6th rank heightened versions left out (bonusValue would wrongly change clumsy too)
- Entangling Flora (`spell.entangling-flora`), rank 2 — The Speed penalty counts as a status penalty (the rules say circumstance). Escaping the plants isn't offered; leaving the area ends the penalty.
- Faerie Dust (`spell.faerie-dust`), rank 1 — 'can't use reactions' left out; +3 heightened radius increase not modelled; area uses byActions bursts of 5/10/15 ft
- Final Sacrifice (`spell.final-sacrifice`), rank 2 — Always fire damage; the cold variant for cold or water minions isn't built.
- Fire Ray (`spell.fire-ray`), rank 1 — burning ground in the target's space (1d6 fire to creatures ending turn there, +1d6 per heightened step) left out
- Floating Flame (`spell.floating-flame`), rank 2 — sustain movement of the flame and repeated damage each Sustain left out; only the initial damage is modelled
- Flurry of Claws (`spell.flurry-of-claws`), rank 1 — additional 1d4 damage type is fixed as force (really set by bloodline tradition); the two attacks counting as one multiple attack penalty step not modelled
- Forbidding Ward (`spell.forbidding-ward`), rank 0 — bonus applies against all creatures instead of only the chosen enemy; the enemy target is not modelled
- Fortify Summoning (`spell.fortify-summoning`), rank 1 — The bonus covers attacks, AC, saves, skills and Perception; the minion's own ability DCs aren't raised.
- Frostbite (`spell.frostbite`), rank 0 — weakness 1 to bludgeoning on a critical failure (and its heightened increase) is left out
- Fungal Infestation (`spell.fungal-infestation`), rank 2 — the weakness to fire and slashing while taking the persistent damage is left out; areaAffects enemy assumed
- Gale Blast (`spell.gale-blast`), rank 0 — the 5-foot push on failure and 10-foot push on critical failure are left out
- Ghoulish Cravings (`spell.ghoulish-cravings`), rank 2 — the rule that sickened can't drop below 1 (or 2 on a critical failure) until the target eats raw meat is left out
- Glutton's Jaws (`spell.gluttons-jaws`), rank 1 — the caster's 1d4 temporary HP (heightened +1d4) is dice-based and tempHp is flat only, so it is left out
- Goblin Pox (`spell.goblin-pox`), rank 1 — disease progression (stages 1-3, stage 3 can't reduce sickened, goblin immunity) is left out; only the stage 1 or 2 conditions for 1 round are applied
- Gouging Claw (`spell.gouging-claw`), rank 0 — damage type is fixed as slashing (caster may choose piercing)
- Grease (`spell.grease`), rank 1 — Only the area version (a 5-foot burst, which covers 4 squares); the object version isn't offered. Creatures always roll Reflex (not the better of Reflex and Acrobatics). Entering means ending a move inside it.
- Guidance (`spell.guidance`), rank 0 — The bonus goes on the target's next attack, Perception, save or skill roll (the target doesn't choose which). The 1-hour immunity isn't tracked.
- Gust of Wind (`spell.gust-of-wind`), rank 1 — wind pushing 30 feet on critical failure, no moving against the wind on success, the lingering gust, size limits, and extinguishing fires are left out; areaAffects enemy assumed
- Harm (`spell.harm`), rank 1 — healing of willing undead is modelled as vitality-style healing with healingHarms living; the 2-action +8 bonus heightening is applied via healingBonus only to that version if the engine scopes it; willing undead taking no save is not modelled
- Haunting Hymn (`spell.haunting-hymn`), rank 0 — deafened for 1 minute on critical failure is left out (condition not available)
- Hurtling Stone (`spell.hurtling-stone`), rank 1 — optional 5-foot push on success and 10-foot push on critical success are left out
- Hydraulic Push (`spell.hydraulic-push`), rank 1 — knockback (5 ft, 10 ft on crit) left out
- Ignition (`spell.ignition`), rank 0 — persistent fire on a critical hit only (1d4, +1d4 per step) left out because engine persistence also applies on a normal hit; melee option (d6 dice) left out
- Infuse Vitality (`spell.infuse-vitality`), rank 1 — The holy trait option and the heightened 2d4/3d4 aren't modelled.
- Invisibility (`spell.invisibility`), rank 2 — Invisible counts as hidden to everyone (DC 11 flat check, off-guard to its attacks); finding it with Seek isn't separate. The rank 4 version (1 minute, survives hostile actions) isn't modelled.
- Jealous Hex (`spell.jealous-hex`), rank 1 — On a tie between attributes the engine picks Strength, then Dexterity, then Constitution, then the mental ones (the rules let the target choose).
- Laughing Fit (`spell.laughing-fit`), rank 2 — no-reactions effect (success and failure) and critical failure's lost actions for 1 round left out
- Leaden Steps (`spell.leaden-steps`), rank 1 — On a success it lasts until the start of the caster's next turn (the rules say the end). The heightened +1 weakness per rank isn't added.
- Live Wire (`spell.live-wire`), rank 0 — on a miss the electricity damage should still apply (engine does nothing on a miss); persistent electricity 1d4 on a crit left out
- Mist (`spell.mist`), rank 2 — Dismissing the cloud isn't offered.
- Mud Pit (`spell.mud-pit`), rank 1 — Difficult terrain is measured along the straight line of a move.
- Mystic Armor (`spell.mystic-armor`), rank 1 — Dex cap and unarmored-proficiency AC rule left out; heightened item bonus to saves (4th+) not modelled; step 4 adds nothing to AC so has no entry
- Noise Blast (`spell.noise-blast`), rank 2 — deafened (1 round on failure, 1 minute on critical failure) not applicable; stunned 1 on critical failure is modelled
- Noxious Vapors (`spell.noxious-vapors`), rank 1 — concealment of creatures in and around the smoke left out
- Oaken Resilience (`spell.oaken-resilience`), rank 2 — Dismissing it after taking fire damage and the heightened increases aren't modelled.
- Phantom Pain (`spell.phantom-pain`), rank 1 — persistent damage ends when sickened ends (not modelled); engine may double persistent on critical failure although source does not
- Protection (`spell.protection`), rank 1 — heightened (3rd) extension of bonuses to allies in a 10-foot emanation not modelled
- Protective Wards (`spell.protective-wards`), rank 1 — emanation growth by 5 feet each Sustain (to 30 feet) not modelled; fixed at 5 feet
- Protector's Sacrifice (`spell.protectors-sacrifice`), rank 1 — Cast by itself (reaction, 1 Focus Point) when an ally within 30 feet is about to take damage from a Strike or a spell, if that damage is at least what the spell moves or would drop the ally, and the caster has more HP than the amount moved. Damage from lingering areas, persistent damage and afflictions doesn't set it off. There's no on/off switch for it on the sheet yet.
- Pummeling Rubble (`spell.pummeling-rubble`), rank 1 — push 5 ft (failure) / 10 ft (critical failure) not modelled
- Resist Energy (`spell.resist-energy`), rank 2 — The energy type is chosen automatically: the one the target's foes deal most (fire if none). The rank 4 and 7 versions aren't modelled.
- Revealing Light (`spell.revealing-light`), rank 2 — dazzled for 2 rounds / 1 minute / 10 minutes by degree; the light itself and its effect on invisible or concealed creatures aren't modelled; only enemies are affected
- Runic Body (`spell.runic-body`), rank 1 — The rank 6 and 9 versions aren't modelled.
- Runic Weapon (`spell.runic-weapon`), rank 1 — It affects all of the target's weapons (not one chosen weapon), and the rank 6 and 9 versions aren't modelled.
- Scatter Scree (`spell.scatter-scree`), rank 0 — area is 'other' (two contiguous 5-foot cubes), engine may not resolve it; difficult terrain and clearing it not modelled
- Schadenfreude (`spell.schadenfreude`), rank 1 — Cast by itself (reaction) when the caster critically fails a save against a foe's spell and that foe is within 30 feet. Saves against afflictions and creature abilities that aren't spells don't set it off.
- Scramble Body (`spell.scramble-body`), rank 1 — slowed 1 should last only while sickened; modelled as lasting
- See the Unseen (`spell.see-the-unseen`), rank 2 — Seeing incorporeal creatures through objects and the +2 to disbelieve illusions aren't modelled.
- Shield (`spell.shield`), rank 0 — Shield Block reaction, Hardness 5, ending on block, 10-minute lockout and heightened Hardness not modelled; only the +1 circumstance AC bonus
- Soothe (`spell.soothe`), rank 1 — +2 status bonus applies to all Will saves, not only against mental effects
- Soothing Words (`spell.soothing-words`), rank 1 — the extra +1 against emotion effects and the counteract option are left out
- Sound Body (`spell.sound-body`), rank 2 — Counteracts the worst listed condition (highest value). Against a tracked spell it uses that spell's DC and rank; otherwise the strongest foe's level sets the DC (GM Core table) and rank. A-3: a miss that would have worked against an effect 2 ranks lower suppresses it until the start of the caster's next turn (its duration pauses). Heightened: drained and slowed (4th) and stunned (8th) are added; petrified isn't a condition in the engine yet.
- Spirit Link (`spell.spirit-link`), rank 1 — The caster won't drop below 1 HP from the transfer. Blocking the caster's own regeneration and fast healing isn't built.
- Spiritual Armament (`spell.spiritual-armament`), rank 2 — damage type is fixed as spirit (real type follows the copied weapon); sanctified trait left out
- Sudden Blight (`spell.sudden-blight`), rank 2 — the -2 circumstance penalty for diseased creatures and the plant-withering part are left out
- Summon Animal (`spell.summon-animal`), rank 1 — The creature is picked automatically (the strongest that qualifies) and fights under the AI, using its 2 actions when the spell is cast and on each Sustain. (Minions get no reactions; that limit isn't applied yet.)
- Summon Construct (`spell.summon-construct`), rank 1 — The creature is picked automatically (the strongest that qualifies) and fights under the AI, using its 2 actions when the spell is cast and on each Sustain. (Minions get no reactions; that limit isn't applied yet.)
- Summon Elemental (`spell.summon-elemental`), rank 2 — The creature is picked automatically (the strongest that qualifies) and fights under the AI, using its 2 actions when the spell is cast and on each Sustain. (Minions get no reactions; that limit isn't applied yet.)
- Summon Fey (`spell.summon-fey`), rank 1 — The creature is picked automatically (the strongest that qualifies) and fights under the AI, using its 2 actions when the spell is cast and on each Sustain. (Minions get no reactions; that limit isn't applied yet.)
- Summon Lesser Servitor (`spell.summon-lesser-servitor`), rank 1 — The creature is picked automatically (the strongest that qualifies) and fights under the AI, using its 2 actions when the spell is cast and on each Sustain. (Minions get no reactions; that limit isn't applied yet.) At rank 1 there is nothing to call: Monster Core has no level −1 celestial, fiend or monitor.
- Summon Plant or Fungus (`spell.summon-plant-or-fungus`), rank 1 — The creature is picked automatically (the strongest that qualifies) and fights under the AI, using its 2 actions when the spell is cast and on each Sustain. (Minions get no reactions; that limit isn't applied yet.)
- Summon Undead (`spell.summon-undead`), rank 1 — The creature is picked automatically (the strongest that qualifies) and fights under the AI, using its 2 actions when the spell is cast and on each Sustain. (Minions get no reactions; that limit isn't applied yet.)
- Sure Footing (`spell.sure-footing`), rank 2 — Counteracts the worst listed condition (highest value). Against a tracked spell it uses that spell's DC and rank; otherwise the strongest foe's level sets the DC (GM Core table) and rank. A-3: paralyzed is now a condition and is on the list; a miss that would have worked against an effect 2 ranks lower suppresses it until the start of the caster's next turn (its duration pauses). Heightened: immobilized, restrained and slowed (4th) and stunned (8th) are added; petrified isn't a condition in the engine yet.
- Sure Strike (`spell.sure-strike`), rank 1 — Ignoring circumstance penalties to the attack isn't modelled, and the 10-minute immunity isn't tracked. Lasts until the start of the caster's next turn rather than the end of this one.
- Tailwind (`spell.tailwind`), rank 1 — heightened 2nd (duration 8 hours) not modelled, heighten has no duration field
- Tangle Vine (`spell.tangle-vine`), rank 0 — immobilized on critical success and the Escape option left out (immobilized not available); penalty is circumstance in source but modelled as speedPenalty; heightened duration (2 rounds, 1 minute) not modelled
- Telekinetic Maneuver (`spell.telekinetic-maneuver`), rank 2 — Trips a standing target or shoves a prone one, with the spell attack in place of Athletics. Disarm and Reposition aren't offered.
- Thunderstrike (`spell.thunderstrike`), rank 1 — -1 circumstance save penalty and clumsy 1 for 1 round against metal targets left out (engine can't tell metal creatures or armor)
- Touch of Obedience (`spell.touch-of-obedience`), rank 1 — 1 hour temporary immunity after the save is left out; damage-less spell with no area
- Unimpeded Stride (`spell.unimpeded-stride`), rank 1 — A-3: magical effects of this rank or lower that hold the caster immobilized, grabbed or restrained end with no check, then a free Stride (offered as "Stride (free)") at the caster's Speed without penalties, ignoring difficult terrain. Being restrained also counts, as it includes immobilized.
- Vitality Lash (`spell.vitality-lash`), rank 0 — non-undead creatures with void healing are not covered (onlyCreatures undead only)
- Weapon Surge (`spell.weapon-surge`), rank 1 — only the +1 status attack bonus is modelled (until caster's next turn); the extra 1d6 spirit damage (2d6 at 5th, 3d6 at 9th) on the next Strike and the sanctified trait are left out, and the bonus is not consumed after one Strike
- Web (`spell.web`), rank 2 — Creatures roll Reflex (not the better of Reflex and Athletics) when they enter the web or start a turn in it (the rules say each time they begin a move inside). Clearing squares with slashing or fire damage isn't modelled.

## Not modelled yet
- Air Bubble (`spell.air-bubble`), rank 1 — Cast as a reaction: the engine has no spell reactions yet.
- Ancestral Memories (`spell.ancestral-memories`), rank 1 — Choose-one bonuses to the next skill or attack; the choice UI isn't built.
- Animal Form (`spell.animal-form`), rank 2 — Polymorph / battle form: the engine can't swap a creature's statistics for a form's yet.
- Calm (`spell.calm`), rank 2 — Mind control and attitude changes (no hostile actions, forced actions) aren't modelled in combat.
- Charitable Urge (`spell.charitable-urge`), rank 2 — Mind control and attitude changes (no hostile actions, forced actions) aren't modelled in combat.
- Charm (`spell.charm`), rank 1 — Mind control and attitude changes (no hostile actions, forced actions) aren't modelled in combat.
- Death's Call (`spell.deaths-call`), rank 1 — Cast as a reaction: the engine has no spell reactions yet.
- Déjà Vu (`spell.deja-vu`), rank 1 — Mind control and attitude changes (no hostile actions, forced actions) aren't modelled in combat.
- Gecko Grip (`spell.gecko-grip`), rank 2 — Grants a climb Speed; the engine has no climbing.
- Gentle Landing (`spell.gentle-landing`), rank 1 — Cast as a reaction: the engine has no spell reactions yet.
- Hand of the Apprentice (`spell.hand-of-the-apprentice`), rank 1 — Uses the thrown weapon's damage and critical specialization; spells can't read a held weapon yet.
- Humanoid Form (`spell.humanoid-form`), rank 2 — Polymorph / battle form: the engine can't swap a creature's statistics for a form's yet.
- Ignite Ambition (`spell.ignite-ambition`), rank 1 — Cast as a reaction: the engine has no spell reactions yet.
- Illusory Creature (`spell.illusory-creature`), rank 2 — An illusion that fights as a creature, disbelieved on a Will save; illusion disbelief isn't modelled.
- Jump (`spell.jump`), rank 1 — A magical Leap: the engine has no jumping or vertical movement.
- Paranoia (`spell.paranoia`), rank 2 — Mind control and attitude changes (no hostile actions, forced actions) aren't modelled in combat.
- Pest Form (`spell.pest-form`), rank 1 — Polymorph / battle form: the engine can't swap a creature's statistics for a form's yet.
- Phantasmal Minion (`spell.phantasmal-minion`), rank 1 — Summons a fixed phantasmal minion stat block that isn't in the content yet.
- Phantasmal Treasure (`spell.phantasmal-treasure`), rank 2 — Fascination tied to an illusory object, with Will saves to look away; illusion disbelief isn't modelled.
- Practice Makes Perfect (`spell.practice-makes-perfect`), rank 1 — Cast as a reaction: the engine has no spell reactions yet.
- Protector Tree (`spell.protector-tree`), rank 1 — Creates a tree that takes hits for adjacent allies; terrain objects with HP aren't modelled.
- Reaper’s Lantern (`spell.reapers-lantern`), rank 2 — Halved healing in an area and saves remembered per creature aren't modelled.
- Scholarly Recollection (`spell.scholarly-recollection`), rank 1 — Cast as a reaction: the engine has no spell reactions yet.
- Share Burden (`spell.share-burden`), rank 1 — Cast as a reaction: the engine has no spell reactions yet.
- Share Life (`spell.share-life`), rank 2 — Splitting incoming damage between two creatures isn't modelled.
- Shrink (`spell.shrink`), rank 2 — Polymorph / battle form: the engine can't swap a creature's statistics for a form's yet.
- Silence (`spell.silence`), rank 2 — Needs sound to block spellcasting and auditory actions, which the engine doesn't track.
- Swear Oath (`spell.swear-oath`), rank 1 — A conditional bonus on a readied reaction, plus a Focus Point refund; not modelled.
- Tentacular Limbs (`spell.tentacular-limbs`), rank 1 — Polymorph / battle form: the engine can't swap a creature's statistics for a form's yet.
- Undeath's Blessing (`spell.undeaths-blessing`), rank 1 — Makes heal and harm treat the target as undead; no hook for that yet.
