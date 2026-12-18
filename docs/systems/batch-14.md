# System spec: Batch 14, "Eyes and coin" (stealth and a living economy)

**Written by the PM, 2026-12-17. Owner approved (17:07): "add what you suggested to Batch 13, let's start creating future batches after 13."** Runs after Batch 13 (FF-0 to FF-18). Standing rules 1–8 from `docs/systems/batch-13.md` apply here too (setting facts, never touching CRPG-Playtest except the new build folder, data with IDs, versioned saves, text drafts listed for review, art rules, the developer switch, the performance budget, screenshots to `docs/screenshots/GG-<n>-<k>.jpg`). **Every rules number is checked on the Archives of Nethys (Remaster).**

**Run:** GG-0 to GG-9 in order, no OK needed between them (pre-approved). Commit and push after each. **Estimate: 4–6 overnight runs.** Build 0.1.8.

---

## Part A: stealth and awareness

## GG-0 Perception and awareness
1. Enemies and townsfolk have **senses**: a view cone (wider when alert), hearing by distance and surface (Batch 12's footstep surfaces: mud is quiet, cobbles loud), light levels (dim light and darkness by PF2e rules), weather (rain and fog shorten sight and hearing).
2. Awareness states: **unaware → suspicious → searching → alert**, shown above heads with small icons and a soft sound, and reflected in barks ("Who's there?").
3. PF2e rules underneath: the party's **Stealth** against observers' **Perception DCs** when Sneaking or Avoiding Notice; the existing hidden/undetected/unnoticed conditions.
**Done when:** tests for each sense and state; a debug overlay (developer switch) draws cones and hearing.

## GG-1 Sneaking out of combat
1. A **Sneak mode** (key and button): the party moves slowly, crouched, quieter; each member rolls against observers as they move (PF2e Sneak and Avoid Notice; Hide behind cover and concealment).
2. Party members can **split up**: leave one at a door, send the rogue ahead.
3. **Starting combat from stealth:** attacking from undetected follows the rules (the target is off-guard; the party rolls Stealth for initiative when sneaking, by the PF2e initiative rules).
4. Being spotted: searching, then alert (calls friends, rings a bell, runs for the watch in town).
**Done when:** a sneak-past and a sneak-attack are both playable at the Burnt Mill and the Deep Works.

## GG-2 Patrols and sleep
1. Enemy camps and lairs get **routines**: patrol routes, a guard on watch, meals around a fire, **sleep at night** (the Hollow Banners at the Burnt Mill, the Deep Works' hideout). Asleep means unaware until woken by noise or a failed check.
2. Time of approach matters: night raids are quieter, daytime has more eyes; rain and fog help.
3. Enemies who spot something investigate and give up after a time (returning to routine, warier).
**Done when:** each enemy area has a routine; a night approach is possible and tested.

## GG-3 Crime and stealth in town
1. Batch 12's theft (DD-5) uses the new senses: theft is **seen** only if someone notices by the rules.
2. **Pickpocketing** (Thievery to Steal against Perception, by the rules), lockpicking homes at night with sleeping households, and the watch's patrol routes.
3. Still **no jail** (owner): seen crimes cost standing, fines and Sergeant Moss's confrontation, as in DD-5.
**Done when:** tests for pickpocket, night break-in, and being seen.

## GG-4 Stealth in the story
Add stealth options to existing quests where they fit, each with its own consequence: slip into the Deep Works hideout unseen; listen in on Vane and Harrow; follow Nab Fletch; get into Penn's counting-house after hours for the ledger (R12) instead of the Diplomacy route; avoid the Ashen at night with a visible mark. Text drafts per the standing rules.
**Done when:** each stealth route plays to its end; the journal shows the alternative.

---

## Part B: a living economy

## GG-5 Supply, demand and the story
1. Every merchant has **stock that runs out and restocks** (by schedule and supply), **buy and sell prices** that respond to what's scarce (food after the blast, picks and lamps when the mine reopens, healing during the Quiet Sleep) and to the story (Blackwood buying up debts; the market after the council).
2. The **silver price** board at the assayer's moves with events and sets miners' moods (FF-2 barks).
3. Market day (FF-15) brings farm goods and lower food prices.
4. Prices stay within PF2e item prices (the base price is the rules price; the swing is limited, ±25% by default in settings).
**Done when:** a simulated week shows prices and stock moving; tests keep prices inside the limits.

## GG-6 Haggling and reputation
1. **Haggle** once per item per visit: Diplomacy (or Deception, Intimidation with consequences) against the merchant's DC by level; degrees of success shift the price a little (settings; modest).
2. Reputation and memory flags (FF-2) move prices: friends get better prices, thieves worse; a merchant you robbed refuses to trade until you make amends.
3. Merchants buy what suits them (the herbalist buys herbs, the smith scrap, the tavern game and fish).
**Done when:** tests for haggling degrees and reputation prices.

## GG-7 Money that matters
1. **Costs of living** (optional comfort, from FF-5): a room, meals, stabling, the bathhouse, a tithe at the chapel, the Collegium licence (2 crowns a year, if the player is an arcane caster and gets one).
2. **Banking:** House Fennimore's agent (Penn) holds coin for a fee and gives small loans with clear terms (never "interest" in writing, only spoken; lore rule); missed payments cost standing with the bank.
3. **Balance:** check total wealth by the end of release 1 against the PF2e treasure-by-level guidance with Batch 12's extra loot; report and tune.
**Done when:** a balance report in the summary (wealth by level along a full playthrough).

## GG-8 Polish and fixes from the owner's 0.1.7 playtest
Anything the owner sends from playing 0.1.7 before this task starts goes here (the PM will add it to this section). If nothing has arrived, fix whatever Batches 12–13's summaries listed as weak.

## GG-9 Build 0.1.8, checks and summary
All tests; a full scripted playthrough with a stealth route and a normal route; performance budget; build **0.1.8** to `C:\Users\antho\CRPG-Playtest\0.1.8\` with a shortcut and `PLAYTEST.txt`; `docs/batch-14-summary.md` with text IDs for review and numbered questions with recommendations. Push.
