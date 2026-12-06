# Creature status (4-3g)

First-release creature roster. Numbers come from the Remaster stat blocks named here (AoN creature IDs; `https://2e.aonprd.com/Monsters.aspx?ID=<n>` or `NPCs.aspx?ID=<n>`), unchanged. Names and descriptions are our own.

**Works everywhere:** level, AC, saves, Perception, skills, attributes, HP, land Speed, every Strike listed (attack, damage, weapon traits, ranges), damage immunities, resistances and weaknesses, sneak attack dice. Loot and coins.

**Engine-wide gaps** (flagged on each ability): creature spellcasting, reactions, auras, special actions in the AI, afflictions (poison, disease), condition immunities, hardness, persistent damage, extra damage of a second type on a Strike, flight (fliers use their fly Speed as land Speed), and resistance exceptions.

| ID | Source (book, AoN ID) | Level | Works | Flagged (needsEngineSupport) |
|---|---|---|---|---|
| `creature.blackwood-knight` | Palace Guard, NPC Core, 3419 | 4 | halberd, fist Strikes | Reactive Strike, Guard's Parry, Crowd Control |
| `creature.blackwood-man-at-arms` | Infantry Soldier, NPC Core, 3522 | 2 | shortsword, fist, crossbow Strikes | Reactive Strike, Shield Block, Guardian Shield, Shield |
| `creature.breach-brood-horror` | Bogwid, Monster Core, 2859 | 5 | tentacle, larval spit Strikes | Revolting Stench, Clinging Larvae, Brood Fever |
| `creature.giant-bat` | Giant Bat, Monster Core, 2849 | 2 | fangs, wing Strikes; Echolocation | Wing Thrash |
| `creature.giant-centipede` | Giant Centipede, Monster Core, 2875 | -1 | mandibles Strikes | Centipede Venom |
| `creature.giant-rat` | Giant Rat, Monster Core, 3162 | -1 | jaws Strikes | Putrid Plague |
| `creature.grey-company-veteran` | Bounty Hunter, NPC Core, 3515 | 4 | falchion, crossbow Strikes | Hunt Prey, Precision Edge, Running Reload, Posse's Edge |
| `creature.hollow-banner-archer` | Archer Sentry, NPC Core, 3552 | 2 | composite longbow, shortsword, fist Strikes | Careful Aim |
| `creature.hollow-banner-cutthroat` | original (built earlier, 2-1) | 1 | shortsword, shortbow Strikes; Sneak Attack | none |
| `creature.hollow-banner-hedge-caster` | Mage for Hire, NPC Core, 3514 (made human) | 3 | staff Strikes | Arcane Prepared Spells |
| `creature.hollow-banner-sergeant` | Watch Officer, NPC Core, 3556 | 3 | warhammer, fist, crossbow Strikes | Reactive Strike, Shield Block, Air of Authority, Bravery, Sudden Charge, Shield |
| `creature.hollow-banner-thug` | Ruffian, NPC Core, 3427 | 2 | club, fist, sling Strikes; Sneak Attack | Reactive Strike, Brutal Beating, Combat Grab |
| `creature.hunting-spider` | Hunting Spider, Monster Core, 3207 | 1 | fangs Strikes | Spider Venom, Web, Spring Upon Prey, Descend on a Web |
| `creature.pyre-zealot` | Cultist, NPC Core, 3534 | 1 | dagger, fist, thrown dagger Strikes | Zealous Frenzy |
| `creature.rook` | Lawbringer Warpriest, Monster Core, 3141 (made human: no darkvision) | 5 | greatsword, crossbow Strikes | Divine Prepared Spells, Responsive Recovery, Channel Smite |
| `creature.sump-ooze` | Sewer Ooze, Monster Core, 3125 | 1 | pseudopod Strikes | Pseudopod Acid, Ooze Immunities, Filth Wave |
| `creature.touched-hollowling` | Imp, Monster Core, 3067 | 1 | stinger Strikes | Holy Weakness, Hollowling Venom, Dark Mending, Innate Spells, Change Shape, Whispered Bargain |
| `creature.touched-sluggard` | Pusk, Monster Core, 2895 | 2 | jaws, claw Strikes | Holy and Cold Iron Weakness, Sloth, Cower, Frenzied Slashes, Vicious Criticals, Innate Spells |
| `creature.touched-wretch` | Grothlut, Monster Core, 2997 | 3 | claw, bile spew Strikes | Piteous Moan, Bursting Death, Splash |
| `creature.vigil-armor` | Animated Armor, Monster Core, 2819 | 2 | glaive, gauntlet Strikes | Construct Immunities, Construct Armor |
| `creature.vigil-phantom-knight` | Phantom Knight, Monster Core, 3135 | 4 | phantom sword, phantom bow Strikes | Incorporeal, Spirit Immunities, Phantom Touch, Walk Between |
| `creature.vigil-stone-guardian` | Animated Statue, Monster Core, 2820 | 3 | fist Strikes | Construct Immunities, Construct Armor, Grab |
| `creature.vigil-warden` | Ghost Commoner, Monster Core, 3007 | 4 | ghostly hand Strikes | Incorporeal, Spirit Immunities, Frightful Moan, Bound to the Vigil |

**Not built:** the rat swarm (Monster Core 3163): it has no Strikes, only a swarm area attack, so it can't act until swarms are supported.
