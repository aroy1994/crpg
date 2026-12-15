*(Repo copy of the project doc "Lore - Bestiary Lore", synced 2026-12-14 after W20. The project doc wins if they differ.)*

# Lore - Bestiary Lore

**Status: approved by the owner 2026-12-12 (Core - Decisions Log W14); review fixes and the Ashen Order rename (W15) applied 2026-12-12 by the project manager; the six W17 creatures added 2026-12-14 by the world-building chat. Updated 2026-12-14 to match what the build places (tunnel rats are single giant rats, rubble crawlers are many-legged; the hollowling, sluggard and Stood-Up added). All entries approved 2026-12-14 (W20), with the PM review's fact rewrites matched to the stat blocks and the "Ward-frame" replacing "Vigil armour".** The repo keeps a copy at `docs/world/bestiary-lore.md`.

In-world descriptions and **Recall Knowledge** facts for first-release creatures, plus the creatures approved for later releases. Stats stay as built in 4-3g. **Show creatures in the HUD by these in-world names** (display names only; IDs never change). Teen rule: menace and wrongness, never gore.

**Recall Knowledge:** the first fact on any success, the next on further successes or a critical success.

**Look rule (W17):** ring carvings, seamless dark stone, cold blue-white light and violet frost belong **only** to the Elder Age, the Vigil and the Touched. No other creature borrows them.

**Facts and stats:** a fact must never promise something the stat block doesn't do. If a fact and the built creature disagree, change the fact, not the stats.

## Placed in the first release: coverage
| Built creature | Entry here | HUD name |
|---|---|---|
| giant rat | Tunnel rats | Tunnel Rat |
| rubble crawler (`creature.giant-centipede` stats) | Rubble crawlers | Rubble Crawler |
| sump ooze | Sump slime | Sump Slime |
| Hollow Banner thug, cutthroat, archer, sergeant | Hollow Banners | as built |
| Mags Vettel | Sergeant Mags Vettel | Mags Vettel |
| Blackwood man-at-arms | Blackwood soldiers | as built |
| Edwin Harrow | Captain Edwin Harrow | Edwin Harrow |
| Touched rat | Touched rats and crawlers | Touched Rat |
| Touched hollowling (`creature.touched-hollowling`) | Hollowling | Hollowling |
| Touched sluggard (`creature.touched-sluggard`) | Sluggard | Sluggard |
| Touched wretch (`creature.touched-wretch`) | The Stood-Up | the Stood-Up |
| Touched horror | The Touched horror | as built |
| Vigil warden | The Vigil wardens | as built |
| Vigil armor (`creature.vigil-armor`) | The Ward-frame | Ward-Frame |
| ward-wraith | Ward-wraiths | as built |

## Mine vermin (Upper Workings and Deep Works)
### Tunnel rats
- Fat grey rats grown as big as terriers, bold since the blast left food and no miners. They hunt the rubble in packs.
- **Skill:** Nature. **Facts:** (1) They panic in bright light and scatter from torches. (2) One alone is weak; they come in numbers and go for whoever is already hurt. (3) Rats this bold mean nothing bigger has eaten them yet.

### Rubble crawlers
- Pale, many-legged crawlers as long as a man, built like giant centipedes, driven up from deep cracks by the blast. Their backs are plated; their undersides are soft.
- **Skill:** Nature. **Facts:** (1) Hard on top, soft underneath. (2) Nearly blind; hunt by vibration; moving carefully helps. (3) They came up from below the mine. Something deeper woke them.

### Sump slime
- A grey, slow slime that lives in the flooded sumps of the Deep Works, thick with mine tailings and old lamp oil. In still water it lies flat and looks like scum on the surface. Miners called it "sump-grease" and kept their boots out of the low galleries.
- **Look:** dull grey-brown, glossy, with flecks of grit and silver tailings in it. No eyes, no mouth, no gore. Plain mine colours; nothing Elder about it.
- **Skill:** Nature. **Facts:** (1) Mindless: it can't be talked to, frightened or tricked. (2) It feels movement, not light: darkness and hiding don't fool it. (3) Stay more than 20 feet off; it is slow and you can walk away.

### The brood-mother (data ID `creature.breach-brood-horror`; kept for later)
- **What it is:** the mother of the rubble crawlers, from far down under the Ironbacks. It is the "something deeper" that the crawler facts hint at. Miners' grandmothers tell of a "pale queen of the deep" that lays in warm rock; few believed it.
- **Look:** the crawlers' long, many-legged body, but **much bigger, broader and more hunched**, so the two never read as the same thing: a body as broad as a cart, heavy plates across its back, dozens of thick legs, a small blind head, feelers always moving. Its **egg clusters** are smooth, pale and pearl-like, packed in a warm hollow behind it. No gore, no wet flesh. Plain cave colours (bone, chalk, dull ochre). **Not Touched**, so no violet frost, unless the build places it beside a broken ward stone; then it follows the Touched look.
- **Size note for the build:** the Meshy model is about 10 m long and 4 m tall by default. **Recommend about 6 m long and 2.5 m tall** (it should fill a cave chamber, not a cathedral). Set the final scale in Unity to match the creature's size in the data.
- **Skill:** Nature (Occultism if Touched). **Facts:** (1) It guards its eggs above all; threaten the clutch and it turns from anyone else to defend it. (2) Like its young, its back turns blades and its belly does not; it must rear up to strike, and that is the moment. (3) Kill or drive off the mother and the crawlers of that deep scatter and stop coming up.

## People
### Hollow Banners (thugs, cutthroats, archers and sergeants)
- Hard-faced Succession War veterans in mismatched armor, war banners cut hollow. Fight dirty, in pairs; the archers hang back and the sergeants shout the orders.
- **Skill:** Society (or Warfare Lore). **Facts:** (1) Ex-soldiers: they flank, focus the weakest and retreat when a fight turns. (2) Most were abandoned by their lords, unpaid; some can be talked down with coin or a fair offer. (3) Mags Vettel's crew carries army-grade blasting powder.

### Sergeant Mags Vettel
- A **lean, grey-cropped** woman in her forties in a Second Foot sergeant's coat with the raven torn off the shoulder. She leads from the front and speaks to her crew the way she did on the fells.
- **Skill:** Society (or Warfare Lore). **Facts:** (1) Once a sergeant of Blackwood's own Second Foot, turned off unpaid after the war; she hates the Duke as much as anyone in the vale. (2) Talk first: she can be argued into yielding. In a fight she charges and blocks with her shield. (3) Taken alive, she is worth more than dead: sergeants keep their orders.

### Blackwood soldiers
- Disciplined men-at-arms in black tabards with the silver raven. Only where Blackwood's hand is openly shown.
- **Skill:** Society (or Heraldry Lore). **Facts:** (1) Well drilled; hold a line; use shields. (2) Answer to Sir Garrick Vane and Captain Edwin Harrow in Silverdell. (3) Killing one openly is an act Blackwood can call war on the Free Lords.

### Captain Edwin Harrow
- About 55, grey-bearded, thick through the shoulders, in good plain armour under a black surcoat with a small silver raven. Polite, tired, careful with his words. Captain of Sir Garrick Vane's guard.
- **Skill:** Society (or Warfare Lore). **Facts:** (1) His halberd has reach, and he uses it to put you where he wants you: close in fast or stay well back. (2) He served Ravensmoor's regiments through the Succession War and has been Blackwood's man ever since. (3) Some Grey Company veterans won't stay in the same room as him, and won't say why.
- *(Fact 3 hints at Lowmere without naming it, so C1 isn't spoiled.)*

### Inquisitor Matthias Rook
- A cold, plainly dressed warpriest of St. Hilde with an unhurried voice.
- **Skill:** Religion or Society. **Facts:** (1) Inquisitor of the Ashen Order, divine caster of St. Hilde. (2) Never known to burn anyone without a confession; he gets confessions. (3) Archbishop Holt protects him; harming him brings the Order down on the whole vale.

## The Touched (the Breach and near it)
Living things, and some old things, that **the escaping Prisoner brushed past** (internal note: Vaelthas; never name him to the player). Miners call them "the Touched". Whether he made them on purpose is never stated.
- **Look:** violet frost on fur, shell or skin; eyes that reflect violet; long stillness then sudden movement; a faint whisper only the marked can hear. **Wrong, not wounded:** no open flesh, no gore.
- **They are not a plague.** The Touched spread only where he passes, never from one creature to another.

### Touched rats and crawlers
- **Skill:** Occultism (or Nature at a higher DC). **Facts:** (1) Cold doesn't hurt them; fire and holy power do. *(PM: confirm against the Touched rat's stat block.)* (2) Drawn to the marked player above anyone else. (3) The frost fades slowly away from the Breach; it is not a plague.

### Hollowling (`creature.touched-hollowling`, level 1)
- A cave bat the cold has **hollowed out**: thin as paper, violet frost along the wing-bones, eyes that throw back violet light. It hangs **too still** for too long, then drops all at once. As it flies it **murmurs words it doesn't understand**, in a whisper like dry leaves.
- **Writers' rule:** the words are never the Prisoner's name, never readable, and never the same twice. At most the marked player catches a fragment like "...come down..." or "...open...". Nothing it says is a clue to anything.
- **Wrong, not wounded:** no torn wings, no gore; it looks emptied, not hurt.
- **Skill:** Occultism (or Nature at a higher DC). **Facts:** (1) Holy power hurts it; poison barely does. (2) It can turn invisible; listen for the murmur. (3) It is only a cave bat. What it murmurs is not its own, and it has no idea what it is saying.

### Sluggard (`creature.touched-sluggard`, level 2)
- A rubble crawler gone **heavy and frost-rimed**: its plates thick with violet hoarfrost, its legs moving as if through cold honey. **Some turns it barely stirs.** Hurt, it **cowers, then lashes out in a sudden flurry**, then sinks back into stillness.
- **Wrong, not wounded:** no cracks or gore; just too much frost and too little life.
- **Skill:** Occultism (or Nature at a higher DC). **Facts:** (1) Holy power and cold iron hurt it. (2) It moves in fits. Hurt, it cowers, then lashes out in a flurry. (3) Like any crawler, its back is hard and its underside is soft, frost or no frost.

### The Stood-Up (`creature.touched-wretch`, level 3; HUD name "the Stood-Up")
- **What it is:** a miner's coat, a coil of rope and a few broken pit-props that the cold has **stood up on their feet**, soaked through with sump water. The props are its legs and spine; the rope binds them; the empty coat hangs where a body would be. **There is no one inside it.** Its timbers groan like a roof about to go.
- **Look:** violet frost along the wet timber and the coat's seams; sump water dripping steadily from the hem; the coat's sleeves swinging heavy and empty. It moves in jerks, like props settling. Teen: it is cloth and wood, never a body; no face, no hands, no remains.
- **Miners' name:** the old hands call it "the Stood-Up", the way they'd talk about a prop that won't sit right. They don't like to say whose coat it was. *(Whose coat it is is never stated.)*
- **Skill:** Occultism (or Crafting at a higher DC). **Facts:** (1) Mindless: it can't be talked to, frightened or tricked. (2) Acid and fear do nothing to it. (3) When it falls it bursts apart in a spray of sump water; step back first.

### Ward-wraiths (lantern-shades)
- Dim, flickering shapes of a broken ward's light and the cold, drifting near cracked ward stones; some shaped like a miner's lantern.
- **Skill:** Occultism or Religion. **Facts:** (1) Bound to broken wards; won't stray far. (2) Holy power and an intact ward's steady light unmake them. (3) Mending a ward stone ends the wraiths near it.

### The Touched horror (M6 final fight)
- A large thing fattened on the power leaking from a broken ward stone: a knot of frost, shadow and stolen ward-light around a crawler's shell.
- **Skill:** Occultism. **Facts:** (1) Cutting it off from the stone weakens it. (2) Slow to turn: attackers on two sides do well. (3) It is not the thing that escaped, only something it left behind.

### Touched boar (release 2: the wider Thornvale)
- A wild boar of the Thornvale woods that crossed the Prisoner's path somewhere outside the mine. Patches of violet frost on its bristles, eyes that throw back violet light; it stands perfectly still for a long time, then charges without warning. **Wrong, not wounded:** no injuries, no gore. Shows that the Touched appear wherever he has passed, beyond the hill.
- **Skill:** Nature or Occultism. **Facts:** (1) It does not tire or flee like a natural boar; it charges until stopped. (2) Cold doesn't hurt it; fire and holy power do. (3) Its trail of frosted ground points back toward where the thing that touched it passed.

## The Vigil wardens (ghosts)
- Tall robed figures in smooth, eyeless masks, ring-topped staffs, ward-light blue-white (see "Lore - Elder Age Look").
- **Skill:** Religion or Occultism (Father Tobin's help gives a bonus). **Facts:** (1) Guardians, not hungry dead: they attack only what they judge the Prisoner's servant. (2) They respond to the closed-ring sign and to St. Corvin's rites; showing either can pause a fight. (3) They sense the mark; the more it has grown, the harder they are to reason with.
- **No check ever reveals:** who the Vigil were, whether any still live, or what lies behind the masks.

### The Ward-frame (`creature.vigil-armor`; HUD name "Ward-Frame")
- **Bands of pale alloy in the outline of a standing figure, turning slowly, holding a ring-bladed staff.** Cold blue-white light shows between the bands. No helm, no face, no body: only the shape of a guard, drawn in turning metal. It never speaks.
- **It is not a ghost.** Elder work, moved the way the ward holds the prison doors shut. Never rigged: rigid parts moved by code, plus the light.
- **Skill:** Occultism or Crafting. **Facts:** (1) Made, not living: no fear, no pain, and rites for the dead don't move it. (2) Its bands turn blows until enough break; then it is far easier to hurt. (3) It guards one doorway and won't follow.
- **No check ever reveals** who made it, or what shape it was drawn from.
- *(Not to be confused with the Stood-Up: the Ward-frame is Elder work, blue-white light, no frost; the Stood-Up is a miner's coat moved by the cold, violet frost.)*

## Later releases: Ravensmoor
### Moor hound
- An ordinary dog of the high moor, bred by Ravensmoor's shepherds and huntsmen: long-legged, lean, shaggy grey coat matted by wind. Wary rather than savage. Blackwood's huntsmen keep packs of them, and soldiers use them to track deserters.
- **Skill:** Nature. **Facts:** (1) Pack hunters: they circle and pull down the straggler. (2) They follow scent for miles over wet ground; running water or strong smells throw them off. (3) A moor hound loyal to a shepherd can be calmed by someone who knows the shepherds' whistles.

### Ravenhold raven
- A raven of Ravenhold's towers: larger than a common raven, slate-dark, clever and watchful. **An ordinary bird.** It is protected by law in Ravenhold, and killing one there is a crime. It steals shiny things, follows armies for scraps, and learns faces.
- **Never** a messenger, spy or vessel of the Unwritten King, and never Touched by default.
- **Skill:** Nature (or Society for the law). **Facts:** (1) Clever enough to open latches and remember who threw stones. (2) In Ravenhold the Duke's law protects them; harming one turns the town against you. (3) Folk say that if the ravens ever leave Ravenhold, the house of Blackwood will fall. (A saying, nothing more.)

## Later releases: the Skarn north
### Howe-guard
- The grave-guard of an ancient Skarn king, raised by the dead king's will and the old Skarn rites to keep his howe. It wears old Skarn armour: a closed bronze helm with no face behind it, mail gone dark with age, a round shield and a notched sword. **White hoarfrost** creeps over it and a **dull grey-green glow** shows through the helm's eye-slits and the gaps in the mail. No body is seen inside.
- **Not Vigil, and never hinted to be.** No rings, no blue-white light, no violet frost.
- **Size and model note:** about **2.5 m tall** (a king's champion, a head taller than a living man). The Meshy model has empty hands; its sword and shield are separate props that the build attaches.
- **Skill:** Religion (or Skarn Lore). **Facts:** (1) It never leaves the barrow's ground; step past the boundary stones and it stops. (2) Offerings left at the right distance make it pause, and Skarn mourners say it "takes the toll". (3) It is bound to the king's grave-goods; returning what was stolen can lay it to rest.

### Long seal
- A sea animal of the Skarn fjords: long and seal-like, as long as a small boat, with a ridged back and pale, patient eyes. It follows fishing boats for the catch and sometimes overturns one. **Nothing Elder** about it: it is a beast of cold deep water, and Skarn fishers know its habits as well as the tides'.
- **Skill:** Nature. **Facts:** (1) It hunts from below and takes what falls overboard; stay low in the boat. (2) It hates fire and loud noise; Skarn fishers bang the gunwales to drive it off. (3) In winter it comes far up the fjords after the herring, close to the villages.

## Built as data but not placed (no lore yet)
Bewitched broom, bone sentry, giant bat, hunting spider, kindle wisp, thornling, Touched crawler, Vigil phantom knight, Vigil stone guardian, Hollow Banner hedge-caster, Ashen zealot, Blackwood knight, Grey Company veteran. Entries come when a release places them. Any Vigil creature follows the wardens' rules above (nothing reveals who they were); the Ashen zealot and the Grey Company veteran follow their factions' dress in "Lore - Heraldry and Symbols". *(If the giant bat is ever placed, it is the ordinary cave bat the hollowling was before the cold reached it.)*

## Notes for writers
- Facts are useful in a fight first, lore second.
- Never let a fact resolve a deliberate mystery. "No one knows" is a valid fact.
- Never let a fact spoil a quest the player hasn't finished (Harrow's fact 3 hints at Lowmere; it doesn't name it).
- Nothing the Touched say or murmur is ever the Prisoner's name, or a real clue.
- The later-release creatures (moor hound, Ravenhold raven, howe-guard, long seal, Touched boar) are lore and art references now; give them data when their release is built.
