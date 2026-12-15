# Creature status (4-3g, updated B-4)

First-release creature roster. Numbers come from the Remaster stat blocks named here (AoN creature IDs; `https://2e.aonprd.com/Monsters.aspx?ID=<n>` or `NPCs.aspx?ID=<n>`), unchanged. Names and descriptions are our own.

**Works everywhere:** level, AC, saves, Perception, skills, attributes, HP, Speeds (fly-only creatures move by their fly Speed), every Strike listed (attack, damage, weapon traits, ranges, extra/persistent/splash damage, on-hit conditions), damage, condition and effect immunities, resistances with exceptions (incorporeal: doubled against non-magical), weaknesses, hardness and broken armor, shields, sneak attack dice. Loot and coins.

**Since B-4:** creature spellcasting (innate and prepared, with uses per day), auras (always on, or switched on), death effects, special Strikes, Grab, Hunt Prey, once-per-round/minute effects, Sloth, granted feats and features (Reactive Strike, Shield Block, Bravery, Sudden Charge, Brutal Beating), creature reactions (Wing Thrash, Responsive Recovery), and the AI uses all of these (`CreatureTactics`).

**Still flagged** (each ability carries an `engineSupportReason`): see the last column. Spells the AI can't cast yet are the ones still flagged in the spell data (B-5).

| ID | Source (book, AoN ID) | Level | Works | Still flagged (reason in the data) |
|---|---|---|---|---|
| `creature.blackwood-knight` | Palace Guard, NPC Core, 3419 | 4 | halberd, fist Strikes; Reactive Strike | Guard's Parry, Crowd Control |
| `creature.blackwood-man-at-arms` | Infantry Soldier, NPC Core, 3522 | 2 | shortsword, fist, crossbow Strikes; Reactive Strike; Shield Block; Shield | Guardian Shield |
| `creature.breach-brood-horror` | Bogwid, Monster Core, 2859 | 5 | tentacle, larval spit Strikes; Revolting Stench; afflictions: brood-fever | Clinging Larvae (drained only), Brood Fever (bleed-DC stages) |
| `creature.giant-bat` | Giant Bat, Monster Core, 2849 | 2 | fangs, wing Strikes; Echolocation; Wing Thrash | none |
| `creature.giant-centipede` | Giant Centipede, Monster Core, 2875 | -1 | mandibles Strikes; Centipede Venom; afflictions: giant-centipede-bite | none |
| `creature.giant-rat` | Giant Rat, Monster Core, 3162 | -1 | jaws Strikes; Putrid Plague; afflictions: putrid-plague | none |
| `creature.grey-company-veteran` | Bounty Hunter, NPC Core, 3515 | 4 | falchion, crossbow Strikes; Hunt Prey; Precision Edge | Running Reload, Posse's Edge |
| `creature.hollow-banner-archer` | Archer Sentry, NPC Core, 3552 | 2 | composite longbow, shortsword, fist Strikes; Careful Aim | none |
| `creature.hollow-banner-cutthroat` | original (built earlier, 2-1) | 1 | shortsword, shortbow Strikes; Sneak Attack | none |
| `creature.hollow-banner-hedge-caster` | Mage for Hire, NPC Core, 3514 (made human) | 3 | staff Strikes; Arcane Prepared Spells | none |
| `creature.hollow-banner-sergeant` | Watch Officer, NPC Core, 3556 | 3 | warhammer, fist, crossbow Strikes; Reactive Strike; Shield Block; Bravery; Sudden Charge; Shield | Air of Authority |
| `creature.hollow-banner-thug` | Ruffian, NPC Core, 3427 | 2 | club, fist, sling Strikes; Sneak Attack; Reactive Strike; Brutal Beating; Combat Grab | none |
| `creature.hunting-spider` | Hunting Spider, Monster Core, 3207 | 1 | fangs, web Strikes; Spider Venom; Web; afflictions: hunting-spider-venom | Spring Upon Prey, Descend on a Web |
| `creature.pyre-zealot` | Cultist, NPC Core, 3534 | 1 | dagger, fist, thrown dagger Strikes; Zealous Frenzy | none |
| `creature.rook` | Lawbringer Warpriest, Monster Core, 3141 (made human: no darkvision) | 5 | greatsword, crossbow Strikes; Divine Prepared Spells; Responsive Recovery; Channel Smite | none |
| `creature.sump-ooze` | Sewer Ooze, Monster Core, 3125 | 1 | pseudopod Strikes; Pseudopod Acid; Ooze Immunities; Filth Wave | none |
| `creature.touched-hollowling` | Imp, Monster Core, 3067 | 1 | stinger Strikes; Hollowling Venom; Dark Mending; Innate Spells; afflictions: hollowling-venom | Holy Weakness, Change Shape, Whispered Bargain |
| `creature.touched-sluggard` | Pusk, Monster Core, 2895 | 2 | jaws, claw Strikes; Sloth; Cower; Frenzied Slashes; Vicious Criticals; Innate Spells | Holy and Cold Iron Weakness |
| `creature.touched-wretch` | Grothlut, Monster Core, 2997 | 3 | claw, bile spew Strikes; Piteous Moan; Bursting Death; Splash | none |
| `creature.vigil-armor` | Animated Armor, Monster Core, 2819 | 2 | glaive, gauntlet Strikes; Construct Immunities; Construct Armor | none |
| `creature.vigil-phantom-knight` | Phantom Knight, Monster Core, 3135 | 4 | phantom sword, phantom bow Strikes; Incorporeal; Spirit Immunities; Phantom Touch | Walk Between |
| `creature.vigil-stone-guardian` | Animated Statue, Monster Core, 2820 | 3 | fist Strikes; Construct Immunities; Construct Armor; Grab | none |
| `creature.vigil-warden` | Ghost Commoner, Monster Core, 3007 | 4 | ghostly hand Strikes; Incorporeal; Spirit Immunities; Frightful Moan | Bound to the Vigil |
| `creature.hired-sword` | BB-2: the same numbers as `creature.blackwood-man-at-arms` (Infantry Soldier, NPC Core, 3522) under a plain name, no faction | 2 | as the man-at-arms | Guardian Shield |
| `creature.town-watchman` | BB-2: the same numbers as `creature.blackwood-man-at-arms` (Infantry Soldier, NPC Core, 3522); an ally on the night before the council | 2 | as the man-at-arms | Guardian Shield |
| `creature.hired-captain` | BB-2: the same numbers as `creature.hollow-banner-sergeant` (Watch Officer, NPC Core, 3556) under a plain name; leads the night raid only if C1 already dealt with Harrow | 3 | as the sergeant | Air of Authority |
| `creature.ada-moss` | BB-2: the same numbers as `creature.hollow-banner-sergeant` (Watch Officer, NPC Core, 3556); an ally on the night before the council | 3 | as the sergeant | Air of Authority |
| `creature.compact-miner` | BB-2: original, on the numbers of `creature.hollow-banner-cutthroat` (level 1) without Sneak Attack; pick handle and thrown stone in place of the blades; an ally on the night before the council | 1 | pick handle, thrown stone Strikes | none |

**Not built:** the rat swarm (Monster Core 3163): it has no Strikes, only a swarm area attack, so it can't act until swarms are supported.
