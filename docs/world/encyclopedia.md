*Repo copy of "Lore - Encyclopedia", approved by the owner 2026-12-17 (decisions 1–7 at the end), with two PM wording fixes marked "PM". For GG-E (spec `docs/systems/encyclopedia.md`). **Unlock keys map to flags in `docs/world/encyclopedia-unlocks.md`.** Where this copy and the project doc differ, the project doc wins.*

# Lore - Encyclopedia

## How to read it
- **Each entry:** a title and ID (`ency.<topic>`), **keywords** (the words that link to it; plurals and possessives are added automatically), its **unlock**, then 1–3 short paragraphs. The first sentence is the hover text.
- **Added sections** (marked **+**) unlock later and are appended in order. A section may **add keywords** (for example "Vigil" only once the story has said it).
- **Townsfolk words first:** "the ring-people", "the old watchers", "ring-stones" until the story gives the real words. The Prisoner's true name never appears. Nothing here answers a deliberate mystery.
- **Rules pages** are generated from data and are not in this doc.

---

## Places

### Westerland — `ency.westerland`
*Keywords:* Westerland, the Empire, the Holy Crown · *Unlock:* `start`
The Holy Crown of Westerland, "the Empire", is a patchwork of duchies, counties, free cities and Church lands under a weak, elected Emperor. Seven electors choose him (four great lords and three archbishops); Edmund IV of Calder, old and ailing, sits the throne now. The Empire has no fixed capital: emperors are crowned at Kingsbridge.

### The Thornvale — `ency.thornvale`
*Keywords:* Thornvale, the vale · *Unlock:* `start`
An oval basin of river valleys and farmland in the heartland of the Empire, about forty miles across, ringed by the Ironbacks, the Ravenfells and the Wealdheart. The River Avel runs east through it and leaves by the Gorge. No single lord rules it: Lady Thorne, Baron Harwick, the Church at Saint's Ford and Greywater, the town of Merrow and the disputed Pellbrook all hold pieces of it.

### Silverdell — `ency.silverdell`
*Keywords:* Silverdell · *Unlock:* `start`
A silver boomtown grown up beside an old farming village, Lady Elinor Thorne's seat. Until silver was found in the stream in the summer of 809 it was "the Dell", a few farms, a mill and a chapel. Now it is two towns in one: **Old Dell** and **the Diggings**, with the Deepdelve mine on the hill above.
**+ After the blast** (`[A]`): On 3 Leaffall 812 a blast in the mine killed miners and shut the mine. The town is in mourning, the wages have stopped, and everyone is asking who brought powder down a Compact mine.

### Old Dell — `ency.old-dell`
*Keywords:* Old Dell, the Dell · *Unlock:* `start`
The farming village that was here before the silver: the green and its well, the Chapel of St. Wendel, Thorne Manor, the tithe barn, the mill and the strip fields. Old folk still call it "the Dell". Its farmers resent the Diggings' mud and money, and the Bishop's claim on their barn.

### The Diggings — `ency.diggings`
*Keywords:* the Diggings · *Unlock:* `start`
The boomtown half of Silverdell, built in three years of mud and plank walks: Gate Street, the Market Rows, the Lucky Strike, the Compact guildhall, the Assay House, the counting-house, the shops, Shack Lane and the Tent Field. Everyone came for the silver; since the blast, many are wondering how long they can stay.

### The Deepdelve mine — `ency.deepdelve`
*Keywords:* Deepdelve, the mine · *Unlock:* `start`
Lady Thorne's silver mine on the hill above Silverdell, worked by the Deepdelve Compact under her charter of 809. Its silver pays for the town, her guards and her debts.
**+ The new deep gallery** (`[A]`): Before the blast, the miners had found strange carvings in a new deep gallery. Lady Thorne sent a sealed order to stop the digging there. It arrived too late.
**+ Three levels** (`m6`): The mine now opens on three levels: the **Upper Workings**, the flooded **Deep Works**, and below them, where the blast broke through, something much older than any mine.

### The Upper Workings — `ency.upper-workings`
*Keywords:* Upper Workings · *Unlock:* `m3`
The first level of the Deepdelve: collapsed tunnels, broken props and trapped miners after the blast. The saboteurs' fresh fuse cord and a Hollow Banner badge were found here.

### The Deep Works — `ency.deep-works`
*Keywords:* Deep Works · *Unlock:* `m5`
The flooded galleries of the mine's second level, where the saboteurs who set the blast were trapped by their own work. They hid here, short of food and silencing witnesses.
**+ The evidence** (`m5-evidence`): In the saboteurs' hideout: Blackwood's orders, Blackwood silver, a letter from Sir Garrick Vane, and a paymaster's ledger.

### The Breach — `ency.breach`
*Keywords:* the Breach · *Unlock:* `m6`
Where the blast broke through the bottom of the Deepdelve into halls that no miner dug: smooth pale stone, carved rings, and a cold that doesn't belong underground. Scholars would call it an Elder Age ruin. It was a prison, and it is broken.
**+ After the Breach** (`ward-mended` or `ward-broken`): The ward stone at its heart was mended, or broken. Either way, whatever the prison held is no longer in it.

### The blast memorial — `ency.blast-memorial`
*Keywords:* memorial, the cairn on the green · *Unlock:* `[A]`
A cairn of grey mine stones on the green below the miners' path, begun by the Compact on the day of the burying. Every miner who passes adds a stone.
**+ The names** (`[B]` or `[C]`): A board now hangs on it with the names of the dead, painted in white.
**+ The stone** (`[D]`, or when ten stones have been added): The board has become a cut stone with the names carved and a niche for a lamp: "They went down with their lamps."

### The Chapel of St. Wendel — `ency.chapel`
*Keywords:* the chapel, Chapel of St. Wendel · *Unlock:* `start`
Old Dell's chapel, dedicated to St. Wendel the Delver, patron of miners. Father Tobin keeps it; since the blast its nave has been an infirmary. The list of the dead is nailed to its door.
**+ The hearings** (`[B]`): Inquisitor Rook holds his hearings here.

### The graveyard — `ency.graveyard`
*Keywords:* graveyard, lychgate · *Unlock:* `start`
The chapel's yard, under an old yew, with a lamp in St. Corvin's niche at the lychgate so the dead can find the gate. Since the blast it has new graves in a row and a dwarf's cairn for Brannoc Stone.

### Thorne Manor — `ency.thorne-manor`
*Keywords:* Thorne Manor, the manor · *Unlock:* `start`
Lady Thorne's modest fortified house in Old Dell, with three thorns carved over the gate. Its study lamp is always lit.

### The Lucky Strike — `ency.lucky-strike`
*Keywords:* Lucky Strike · *Unlock:* `start`
The Diggings' tavern, under a sign of a pick striking a star. Barnaby Crook keeps it, Dewberry Goodbody cooks, a fiddler plays every night but Hildesday, and the dice table never empties. It is the one place in town to rent a bed.
**+ Rule four** (`seen:lucky-strike`): The first cup of the night is poured for the ones under the grass, and nobody drinks it.

### The Compact guildhall — `ency.compact-hall`
*Keywords:* guildhall, Compact hall, tag board · *Unlock:* `seen:compact-hall`
The Deepdelve Compact's hall in the Diggings, where Brunna Ironvein keeps the mine's books and the tag board: a peg and a brass tag for every miner. Since the blast, some pegs are bare. The town's notice board and the job board hang outside.

### The Assay House — `ency.assay-house`
*Keywords:* Assay House · *Unlock:* `seen:assay-house`
Where Master Ludo Brack weighs and tests the silver, with a niche of St. Isolde beside his scales. Every ounce that leaves the valley is written down here.

### The counting-house — `ency.counting-house`
*Keywords:* counting-house · *Unlock:* `seen:counting-house`
House Fennimore's office in the Diggings, kept by Master Osric Penn, with the only glass windows on Gate Street. Half the Diggings owes it money.

### Pratt's Supply — `ency.pratts-supply`
*Keywords:* Pratt's Supply · *Unlock:* `seen:pratts-supply`
The Diggings' licensed powder store, behind an earth bank: "No lamps. No pipes. No fools." Every keg sold is meant to be written in the Compact's book.
**+ Off the books** (`s1-done`): Four kegs of war-surplus powder were sold here off the books, to the pawnbroker Jem Tarrow.

### The Tent Field and Shack Lane — `ency.tent-field`
*Keywords:* Tent Field, Shack Lane · *Unlock:* `seen:tent-field`
Where the poorest of the silver rush live: tents on the field below the Diggings, and shacks along the lane beside it. Children watch thin pots boil. If the mine stays shut, many here will walk to Merrow before Frostfall.

### The Silverrun — `ency.silverrun`
*Keywords:* Silverrun, grey water · *Unlock:* `start`
The stream past Silverdell, where silver was first found. Above the mine it runs clear, with trout. Below it runs grey with the mine's waste, and nothing lives in it, all the way to the Avel.
**+ Downstream** (`met:hobb-twins` or `seen:reedbeds`): The grey water floods Brackenridge's orchards and fouls the reedbeds. The halflings and the reedfolk blame the mine.

### The Clearspring — `ency.clearspring`
*Keywords:* Clearspring, washing place · *Unlock:* `seen:washing-place`
The little clean brook where Silverdell's women beat their linen on the washing stone, before it joins the grey Silverrun. Too many hands for one small brook.

### The Dellwood — `ency.dellwood`
*Keywords:* Dellwood · *Unlock:* `seen:dellwood`
The Lady's wood south-west of town, the arm of the Wealdheart that reaches down to Silverdell: beech, oak, charcoal hearths, mushrooms, and snares that shouldn't be there.

### The Hoar Stone — `ency.hoar-stone`
*Keywords:* Hoar Stone, standing stone · *Unlock:* `seen:hoar-stone`
A leaning grey stone in the Dellwood, worn smooth on one side by hands, with ribbons and offerings at its foot. It belongs to the old faith of the Unrecorded Age: human work, older than the chapel. Nothing stranger.

### The old lead workings — `ency.old-workings`
*Keywords:* old workings, lead workings · *Unlock:* `seen:old-workings`
A boarded adit on the mine hill: lead diggings, much older than the silver, abandoned after an accident in 772. Old Hamm lost his hand there; Simkin Copley didn't come out. Plain tunnels and old rot.

### The Grey Company camp — `ency.grey-camp`
*Keywords:* Grey Company camp, Hale's camp · *Unlock:* `m2-camp`
A palisade and tents on the Ravensmoor road just south of Silverdell, where about sixty veterans under Captain Hale sell protection to whoever pays. Its drill ground rings with Sergeant Gorse's voice. A tired party can rest here.

### The Burnt Mill — `ency.burnt-mill`
*Keywords:* Burnt Mill, Dannet's Mill · *Unlock:* `lead.road`
Once Dannet's Mill on the Millbeck, burned in the war and never rebuilt; it stands at the bend where the Ravensmoor road turns west. Hollow Banners use it as a hideout.
**+ The powder** (`s1-done` or `s4`): The powder for the blast passed through here, delivered by Captain Harrow.

### Reed's Hollow — `ency.reeds-hollow`
*Keywords:* Reed's Hollow · *Unlock:* `s5`
A hidden glade a short walk south-west of Silverdell at the woods' edge, screened by holly too thick to be wild, with a hedge-witch's hut.

### The roads — `ency.roads`
*Keywords:* Ravensmoor road, Kingsbridge road, Abbey lane · *Unlock:* `start`
The Ravensmoor road leaves Silverdell south, then bends west at the Burnt Mill and climbs over the Ravenfells to Blackwood's duchy. The Kingsbridge road leaves it at the bend and runs south-east through the Gorge. The quiet Abbey lane runs north-west to Greywater and Pellbrook. Old imperial milestones mark the roads, many chipped in the war.

### The River Avel — `ency.avel`
*Keywords:* Avel, the river, Grey Meeting · *Unlock:* `start`
The Thornvale's river, flowing east through Saint's Ford and out by the Gorge. The Silverrun joins it at the Grey Meeting, a ford seven miles south of Silverdell, where Silverdell's land ends and Harwick's begins. Reedfolk live in its slow reaches above the Gorge.

### Saint's Ford — `ency.saints-ford`
*Keywords:* Saint's Ford · *Unlock:* `start`
A walled river town of about two thousand at the Avel ford, Church land and the seat of Bishop Anselm. Its Minster of St. Isolde is the vale's cathedral-church, a judges' church, and its consistory court tries Church cases. A small Ashen house stands outside its walls.

### Merrow — `ency.merrow`
*Keywords:* Merrow · *Unlock:* `start`
The Thornvale's market town of about three thousand: wool, grain, timber and river barges. Its merchants want a free city's charter, and Baron Harwick holds them back.

### Harwick Keep — `ency.harwick-keep`
*Keywords:* Harwick Keep · *Unlock:* `start`
A squat grey keep over a mill town on the Avel, seat of Baron Ranulf Harwick, who tolls every cart and would sooner eat his boots than bow to Blackwood.

### Greywater Abbey — `ency.greywater`
*Keywords:* Greywater, Greywater Abbey · *Unlock:* `start`
An abbey of St. Mara on a still lake at the Wealdheart's edge, twelve miles north-west of Silverdell, with a hospice of twenty beds. Its rule: whoever knocks is let in and fed, and not asked their name. No Ashen pass its gate without the Abbess's leave.

### Pellbrook — `ency.pellbrook`
*Keywords:* Pellbrook · *Unlock:* `start`
A manor and three hamlets in the hills north-west of Silverdell. Its lord died this summer, and a daughter and a nephew both claim it.

### Brackenridge — `ency.brackenridge`
*Keywords:* Brackenridge · *Unlock:* `start`
Halfling farms downstream of Silverdell: round doors, orchards and beehives, under Baron Harwick. In flood years the grey water drowns their orchards' roots.

### The reedbeds — `ency.reedbeds`
*Keywords:* reedbeds · *Unlock:* `start`
The slow reaches of the Avel above the Gorge, home of a few reedfolk families who fish, cut thatch and sell eels at Merrow. They pay Baron Harwick a toll in eels, when they feel like it.

### Lowmere — `ency.lowmere`
*Keywords:* Lowmere · *Unlock:* `m2-camp`
A Thorne manor by a mere at the foot of the Ravenfells, burned by Blackwood's soldiers in 783 and empty since: a ruined mill and chapel, three old-faith stones and a marker stone with forty-one names. It was Wren Ashby's home.
**+ What's next** (`[E]`): Whoever took the proof in the council offered the player Lowmere.

### The Ironbacks, the Ravenfells and the Wealdheart — `ency.thornvale-hills`
*Keywords:* Ironbacks, Ravenfells, Wealdheart · *Unlock:* `start`
The Thornvale's rim. The **Ironbacks** to the east and north hold the Compact's dwarf holds. The bare **Ravenfells** to the west are the border with Ravensmoor. The deep **Wealdheart** woods to the north are the Greenwardens' country and the home of the few elves left nearby.

### Ravensmoor — `ency.ravensmoor`
*Keywords:* Ravensmoor, Ravenhold · *Unlock:* `start`
The duchy over the Ravenfells, ruled from the castle-town of Ravenhold by Duke Roderick Blackwood: high moor, sheep, wool and soldiers. In the war the vale's lords carried the fighting into it, and the moor remembers.

### Kingsbridge — `ency.kingsbridge`
*Keywords:* Kingsbridge, Great Minster · *Unlock:* `start`
Seat of the Archbishop of Kingsbridge, head of the Church, and the city where the electors meet and emperors are crowned in the Great Minster. It is named for the king's bridge that St. Aldric held.

### Stonehaven — `ency.stonehaven`
*Keywords:* Stonehaven, Ash House · *Unlock:* `start`
A grey port on the northern sea and seat of Archbishop Holt. The Ashen Order's headquarters, the Ash House, stands beside its cathedral of St. Hilde.

### Anvilcrag — `ency.anvilcrag`
*Keywords:* Anvilcrag, Compact holds · *Unlock:* `start`
The greatest of the Compact's dwarf holds in the Ironbacks, where its moot meets. The others are Coppergate, Saltdeep and Tinmouth. The old miners' track runs to them from the Deepdelve.

---

## People

### Lady Elinor Thorne — `ency.elinor-thorne`
*Keywords:* Lady Thorne, the Lady · *Unlock:* `start`
The Free Lord who rules Silverdell, about sixty: proud, careful and short of money. She owns the Deepdelve and its charter, keeps a small guard, and owes House Fennimore more than her lands are worth. Her husband died in 801, and her only son died in the war at eighteen.
**+ Her commission** (`[A]`): She sent the player to the mine with an order that came too late, and took them into her service to find out who caused the blast. Her debts come due on the last Saints' Day.

### Father Tobin — `ency.father-tobin`
*Keywords:* Father Tobin · *Unlock:* `[A]`
Priest of the Chapel of St. Wendel, who has turned his nave into an infirmary since the blast. Patient, tired and kind, he keeps the old rites of the dead well.

### Brother Kell — `ency.brother-kell`
*Keywords:* Brother Kell · *Unlock:* `[A]`
Father Tobin's young assistant, about nineteen: frightened, eager, and very impressed by Inquisitor Rook.

### Old Hamm — `ency.old-hamm`
*Keywords:* Old Hamm · *Unlock:* `met:old-hamm`
An old miner with one hand, who keeps the lamp room and the chapel's odd jobs. His nephew Hobb Merriweather died in the blast.

### Sergeant Ada Moss — `ency.ada-moss`
*Keywords:* Ada Moss, the watch · *Unlock:* `[A]`
Sergeant of Lady Thorne's small watch: blunt, fair and overworked. She runs the watch-house on Gate Street.

### Brunna Ironvein — `ency.brunna-ironvein`
*Keywords:* Brunna, Brunna Ironvein · *Unlock:* `[A]`
Dwarf master of the Deepdelve Compact in Silverdell, about 140: the mine's keeper, its books and its conscience.
**+ Powder, not gas** (`lead.powder`): Her crews smelled blasting powder after the blast, not mine gas. It was no accident.

### Durgan Ironvein — `ency.durgan-ironvein`
*Keywords:* Durgan · *Unlock:* `met:durgan`
Dwarf smith of the Diggings and Brunna's cousin. His floor is always swept; he needs an apprentice and won't admit it.

### Gerta Stone — `ency.gerta-stone`
*Keywords:* Gerta Stone · *Unlock:* `met:gerta`
A dwarf widow whose husband Brannoc died in the blast. She adds a stone to his cairn every morning and wants to go home to Anvilcrag.

### Dace Hollin — `ency.dace-hollin`
*Keywords:* Dace Hollin · *Unlock:* `met:dace` (only if saved)
A young miner the player dug out of the rubble on the day of the blast. He is alive, and the town hasn't stopped saying so.

### Jory Coombs — `ency.jory-coombs`
*Keywords:* Jory Coombs, Foreman Coombs · *Unlock:* `[A]`
Foreman of the Deepdelve, who checked the props himself every morning. The Lady's sealed order was for him. He died in the blast, and left a widow, Hester, and a son, Pip.

### The dead of the Deepdelve — `ency.the-dead`
*Keywords:* list of the dead · *Unlock:* `[A]`
The chapel door lists the miners killed in the blast of 3 Leaffall 812: Foreman Jory Coombs, Aldo Fenn, Brannoc Stone, Will and Tam Ashworth, Hobb Merriweather, Sela Grieve, and "two still beneath the hill". Their names are on the chapel door and, in time, on the memorial.
**+ One came up** (`met:dace`): Dace Hollin was dug out alive, so the door now says "one still beneath the hill".

### Barnaby Crook — `ency.barnaby-crook`
*Keywords:* Barnaby, Barnaby Crook · *Unlock:* `met:barnaby`
The halfling keeper of the Lucky Strike, about 45: jovial, sharp-eyed, and the author of the rules on the board above his bar.

### Goodwife Agna Pike — `ency.agna-pike`
*Keywords:* Goodwife Pike, Pike's Remedies · *Unlock:* `met:pike`
Silverdell's herbalist and midwife, an elf who looks middle-aged and is very much older. She has delivered three generations of the same families, and doesn't tell them how long.
**+ Since the Ashen came** (`[B]`): She has taken her herbs in off the eaves for the first time anyone remembers.

### Master Ludo Brack — `ency.ludo-brack`
*Keywords:* Brack, Ludo Brack, assayer · *Unlock:* `met:brack`
The assayer at the Assay House, who weighs silver beautifully and secrets terribly. Frightened of something since before the blast.
**+ The figures** (`s2`): He has seen the sale figures: someone is buying up Lady Thorne's debts.

### Master Osric Penn — `ency.osric-penn`
*Keywords:* Penn, Osric Penn · *Unlock:* `met:penn`
House Fennimore's agent in Silverdell, who keeps the counting-house and the loans of half the Diggings.
**+ An offer passed on** (`s2-done`): He has been selling Lady Thorne's debts to Duke Blackwood.

### Jem Tarrow — `ency.jem-tarrow`
*Keywords:* Tarrow, Jem Tarrow · *Unlock:* `met:tarrow`
Pawnbroker of the Diggings, behind a barred window full of other people's things. He buys anything and asks nothing.
**+ The kegs** (`s1-done`): He bought four kegs of powder off the books from Pratt, for Captain Harrow.

### Fennick — `ency.fennick`
*Keywords:* Fennick · *Unlock:* `met:fennick`
The Diggings' alchemist, whose stall sells elixirs, mutagens and "bombs (for rats)", and who has blown off his own eyebrows more than once. Not to be confused with Fenwick Tully, the charm-seller.

### Lark — `ency.lark`
*Keywords:* Lark · *Unlock:* `met:lark`
A sharp, thin girl of the Diggings with no family anyone knows, who runs messages, knows every back way, and sleeps somewhere she won't say.

### Will Thatcher — `ency.will-thatcher`
*Keywords:* Will Thatcher · *Unlock:* `met:will-thatcher`
Spokesman of Old Dell's farmers, who says the tithe barn and the mill are theirs and the Bishop's man can count his own sheaves.

### Inquisitor Matthias Rook — `ency.rook`
*Keywords:* Rook, the Inquisitor · *Unlock:* `[B]`
An inquisitor of the Ashen Order, who arrived from Saint's Ford the day after the blast with a sealed commission. He questions every survivor in Father Tobin's chapel, writes everything down, and looked very closely at the player's hand.
**+ What he believes** (`s5`): Rook believes in evidence, confession and the law. He hunts hedge-witches anyway, and says plainly when he is testing someone.
**+ His verdict** (`[E]`): Cleared, Watched or Denounced; the page shows the one he gave.

### Wren Ashby — `ency.wren`
*Keywords:* Wren, Wren Ashby · *Unlock:* `m2-camp`
A Grey Company veteran of about forty, steady and dry, hired from Captain Hale's camp. She fought in the later years of the war. Blackwood's soldiers burned her village, Lowmere, when she was a girl, and she carries a charcoal rubbing of its marker stone.
**+ The officer** (`c1`): The officer who gave the order to burn Lowmere is in Silverdell: Edwin Harrow, captain of Sir Garrick Vane's guard.

### Tobs Underhill — `ency.tobs`
*Keywords:* Tobs, Tobias Underhill · *Unlock:* `tobs-joins`
A quick, funny halfling once of the Hollow Banners, found trapped in the Upper Workings by the collapse. He knows the mine far too well for a mucker of two weeks.
**+ What he did** (`tobs-secret`): He was on the crew that set the blast. He didn't know there were miners below, or what lay under them. He took the brass tags off the dead he could reach before the roof came down on him.

### Magister Aurelian Vance — `ency.vance`
*Keywords:* Vance, Magister Vance · *Unlock:* `m4`
A magister of the Collegium, sent under the Chair of Old Works to study what the blast broke open: brilliant, charming, and very interested in the player's hand. He can arrange a Collegium licence for those who need one.
**+ Refused** (`flag.vance-refused`): Refused by the player, he went down on Lady Thorne's leave anyway.

### Captain Hale — `ency.captain-hale`
*Keywords:* Captain Hale · *Unlock:* `m2-camp`
Leader of the Grey Company camp outside Silverdell. His company fought for the Stag in the Ravensmoor campaign; his brother commands the Duke's soldiers on the other side of the fells.
**+ The road** (`lead.road`): His scouts saw riders and a cart of kegs on the Ravensmoor road the night before the blast.

### Sergeant Wilmot Gorse — `ency.gorse`
*Keywords:* Gorse · *Unlock:* `m2-camp`
The Grey Company's drillmaster at Hale's camp, with a pikeman's voice and three words for every recruit: "Again. Higher. Again." He also retrains old hands for a fee.

### Sir Garrick Vane — `ency.garrick-vane`
*Keywords:* Vane, Sir Garrick · *Unlock:* `m4`
Duke Blackwood's envoy in Silverdell: polite, smiling and well dressed. He called the blast bad luck, and offered coin to stop the digging.
**+ His letter** (`m5-evidence`): A letter in his hand, marked "burn this", was in the saboteurs' hideout.

### Edwin Harrow — `ency.edwin-harrow`
*Keywords:* Harrow · *Unlock:* `m4`
Captain of Sir Garrick Vane's guard, about 55, a soldier of the old war.
**+ The ledger** (`m5-evidence`): The saboteurs' paymaster's ledger names him.
**+ Lowmere** (`c1`): He gave the order on the ground to burn Lowmere in 783, and was rewarded for it.

### Sergeant Mags Vettel — `ency.vettel`
*Keywords:* Vettel, Mags Vettel · *Unlock:* `m5`
Leader of the Hollow Banner crew in the Deep Works: lean, grey-cropped, once a sergeant of Blackwood's Second Foot, turned off unpaid after the war. She keeps what she's told to burn.

### Elsa Reed — `ency.elsa-reed`
*Keywords:* Elsa Reed · *Unlock:* `s5`
An old woman and a Greenwarden hedge-witch, long apprenticed to someone in the deep woods, hiding at Reed's Hollow from the Ashen.

### Duke Roderick Blackwood — `ency.blackwood`
*Keywords:* Blackwood, the Duke, Duke of Ravensmoor · *Unlock:* `start`
Duke of Ravensmoor and one of the seven electors, about 54: warm, reasonable and fatherly, by every account. His father claimed the throne in the Succession War and lost. His envoy is in Silverdell, and everyone says he wants the vale's silver.
**+ Behind the blast** (`m5-evidence`): His orders and his silver were in the saboteurs' hideout. He hired the Hollow Banners to ruin Lady Thorne.

### Bishop Anselm — `ency.bishop-anselm`
*Keywords:* Bishop Anselm, the Bishop · *Unlock:* `start`
Bishop of Saint's Ford, under the Archbishop of Kingsbridge. His steward, Brother Osgood, claims Old Dell's tithe barn, and the Church claims a tenth of the silver that Lady Thorne refuses to pay.

### Brother Osgood — `ency.brother-osgood`
*Keywords:* Brother Osgood · *Unlock:* `s6`
The Bishop's steward, who counts Old Dell's sheaves for the tithe and smiles while he writes things down.

### Factor Lucan Teague — `ency.lucan-teague`
*Keywords:* Teague · *Unlock:* `[D]`
House Fennimore's factor, sent by Dame Constance Fennimore for the council at the manor.

### Baron Ranulf Harwick — `ency.harwick`
*Keywords:* Harwick, Baron Harwick · *Unlock:* `start`
Free Lord of Harwick Keep, about 65 and a widower, who fought for the Stag. The Free Lords look to him when Blackwood leans.

### Edmund IV — `ency.edmund-iv`
*Keywords:* Edmund IV, the Emperor · *Unlock:* `start`
The Emperor, Edmund of Calder, about 75, old and ailing: the compromise crowned to end the Succession War in 792. He keeps his court at his family's hill town, Calder, and rules very little.

### The Hobb twins — `ency.hobb-twins`
*Keywords:* Hobb twins · *Unlock:* `met:hobb-twins`
Two halflings of Brackenridge who come to Silverdell's market to sell honey and complain about the grey water, and sing about it.

### Master Quill — `ency.master-quill`
*Keywords:* Master Quill · *Unlock:* `met:quill`
A travelling clerk of the Collegium who checks arcane licences at markets and fairs, and enjoys it.

---

## Factions

### The Church of the Most High — `ency.church`
*Keywords:* the Church, Church of the Most High · *Unlock:* `start`
Westerland's one great church, worshipping one God who has no spoken name, only titles: the Most High, the Father, the Maker. It crowned the first emperor, three of its archbishops are electors, and its clergy wear undyed white with a gold ray. It rules through three provinces: Kingsbridge, Stonehaven and Northminster. The Thornvale lies in Kingsbridge's.

### The Ashen Order — `ency.ashen-order`
*Keywords:* the Ashen, Ashen Order, Ashen inquisitor · *Unlock:* `[B]`
St. Hilde's witch-hunters, a sworn brotherhood of the Church founded at Stonehaven about 700 AC. They wear grey bordered in red, with a downward flaming sword, and their motto is "Ash is honest". They hunt primal and occult casters anywhere in the Empire.
**+ The law and the Ashen** (`[B]`): Outside Stonehaven's province an inquisitor may question, search and hold a suspect, but only a bishop's court may try them. Their boast is that they never need the rack: patience, records and the fear of being named do the work.

### The Collegium — `ency.collegium`
*Keywords:* Collegium · *Unlock:* `start`
The arcane guild of the Empire, chartered to examine, license and protect arcane magic. It is governed by the Seven Chairs from its oldest hall at Kingsbridge, under Provost Ottilie Marchbanks. Its seal is an open book with a silver key, and its motto is "Knowledge licensed is knowledge kept".
**+ The licence** (`m4` or `read:collegium-licence`): A licence costs two crowns a year after an examination called the Proving, and comes as a small bound book. Licensed casters have the Collegium's protection in lords' and Church courts; unlicensed "hedge mages" have none.

### The Deepdelve Compact — `ency.compact`
*Keywords:* the Compact, Deepdelve Compact · *Unlock:* `start`
The dwarven miners' guild of the Ironbacks, which works the Deepdelve under Lady Thorne's charter and holds the Empire's licence for blasting powder. Its moot meets at Anvilcrag; St. Wendel is its patron, though he was human. Every miner swears the Lamp Oath and wears a brass tag.
**+ Fire-tubes** (`firearms-on`): Since about 806 the Compact has also made the Empire's few firearms, and controls the powder that fires them.

### House Blackwood — `ency.house-blackwood`
*Keywords:* House Blackwood, the Raven, Raven silver · *Unlock:* `start`
The ducal house of Ravensmoor, black with a silver raven. Its duke, Roderick, is an elector; his father claimed the imperial throne in the Succession War and lost it. Its coin is "Raven silver". Its regiments include the First Foot, the Duke's Own, and the Second Foot.

### The Free Lords — `ency.free-lords`
*Keywords:* Free Lords · *Unlock:* `start`
The Thornvale's small independent lords, such as Lady Thorne and Baron Harwick, who hold their lands of no great duke and mean to keep it that way. They fought for the Stag in the war. Most of them owe House Fennimore money.

### House Fennimore — `ency.fennimore`
*Keywords:* House Fennimore, the bank · *Unlock:* `start`
A banking family of Avonmere, headed by Dame Constance Fennimore, which holds the debts of many Free Lords, Lady Thorne's among them. Its agent in Silverdell is Master Osric Penn.

### The Grey Company — `ency.grey-company`
*Keywords:* Grey Company · *Unlock:* `start`
A loose brotherhood of veterans' camps that hire out as guards to villages, towns and travellers. They wear old regimental coats with the colours torn off and one white stripe, for "the war is over".
**+ The Articles** (`m2-camp`): Every camp swears five rules: they serve who pays, and only while they pay; they don't fight for a claimant's crown; they don't take from those they guard; they bury their own and theirs; a captain is chosen by the camp and may be unchosen by it.

### The Hollow Banners — `ency.hollow-banners`
*Keywords:* Hollow Banners, Banners · *Unlock:* `start`
Veterans turned bandits: deserters and soldiers turned off unpaid after the war, who take from whoever has it what they say they're owed. They wear old soldiers' coats with the badges cut off.
**+ Hired** (`m5-evidence`): A Hollow Banner crew set the blast in the Deepdelve, hired with Blackwood's silver.

### The Second Foot — `ency.second-foot`
*Keywords:* Second Foot · *Unlock:* `m5`
"His Grace of Ravensmoor's", one of Blackwood's regiments in the Succession War. It fought through the Ravensmoor campaign, and much of it was turned off unpaid afterwards. Some of its men drifted into the Hollow Banners.

### The Greenwardens — `ency.greenwardens`
*Keywords:* Greenwardens, the old faith · *Unlock:* `seen:hoar-stone` or `s5`
Keepers of the old faith in the deep woods: druids and hedge-witches of the Wealdheart. Their sign is a twig knotted in a loop with its ends left loose, never joined. The Ashen hunt them; most country folk leave them bread.

### The Crowned Circle — `ency.crowned-circle`
*Keywords:* Crowned Circle · *Unlock:* `read:R22`
A secret heresy: followers of St. Morwen, the saint the Church struck from its rolls. They meet in small cells, each knowing only its own members. The Ashen Order was founded to destroy them, and never quite has.

### The electors — `ency.electors`
*Keywords:* electors, the seven electors · *Unlock:* `start`
The seven who choose the Emperor: four lay lords (Blackwood of Ravensmoor, Lyndhurst of the Eastmarch, Merriven of Avonmere and Ashcombe of Westholm) and three archbishops (Crane of Kingsbridge, Holt of Stonehaven and Ward of Northminster). A candidate needs four votes.

### The Crown Assessors — `ency.crown-assessors`
*Keywords:* Crown Assessors · *Unlock:* `start`
The Emperor's tax men, who collect the Crown's tenth of all silver mined in the Empire, and come to boomtowns like flies.

### The Knights of the Bridge — `ency.knights-of-the-bridge`
*Keywords:* Knights of the Bridge · *Unlock:* `start`
The one Empire-wide order of knights, sworn to St. Aldric at Kingsbridge, who guard the Electors' Hall and the coronation. Old, honourable, poor and few.

---

## Saints and Faith

### The Most High — `ency.most-high`
*Keywords:* the Most High, the Maker, the Father · *Unlock:* `start`
The one God of the Church, who has no spoken name, only titles. God is the source of holy power; the saints are the paths to it. No priest prays to the Most High "directly" for power: clerics and champions take a saint.

### The saints — `ency.saints`
*Keywords:* saints, patron saint · *Unlock:* `start`
Holy men and women of the past through whom the Most High's power flows. Everyone has a patron saint, and each of the seven recognised saints has a day of the week: Aldric, Mara, Corvin, Wendel, Isolde, Gerard and Hilde. An eighth, Morwen, was struck from the rolls.

### St. Aldric the Shield — `ency.st-aldric`
*Keywords:* St. Aldric, Aldric, on the Shield · *Unlock:* `start`
Patron of knights, oaths and guards. The Founder's sworn knight held the bridge at Kingsbridge alone through the night before the Crowning and died at dawn with his shield still raised. Oaths "on the Shield" are his, and Aldricsday is the first day of the week.

### St. Mara of the Wells — `ency.st-mara`
*Keywords:* St. Mara, Mara · *Unlock:* `start`
Patron of healers, mothers and the sick, and the oldest saint. In a plague year she walked north from village to village digging wells where the water was bad. Her niche stands by Silverdell's well, and on Marasday healers keep open doors.

### St. Corvin the Gatekeeper — `ency.st-corvin`
*Keywords:* St. Corvin, Corvin · *Unlock:* `start`
Patron of the dead and of burial, and foe of the restless dead. A gravedigger-priest who went under a hill one winter and came back at the thaw, thin and silent, carrying an iron key and knowing the rites of the dead the Church still uses. He never said where he had been. Corvinsday is for tending graves.

### St. Wendel the Delver — `ency.st-wendel`
*Keywords:* St. Wendel, Wendel · *Unlock:* `start`
Patron of miners, farmers and labourers. A human miner of the Compact's earliest charter, who went down alone after a gang trapped by a fall and led them all out three days later. Dwarves and humans both claim him. Silverdell's chapel is his.

### St. Isolde the Lantern — `ency.st-isolde`
*Keywords:* St. Isolde, Isolde · *Unlock:* `start`
Patron of scholars, judges and truth. A canon-judge of Saint's Ford who carried a lantern into court at noon "to see the truth by" and questioned false witnesses until they broke. Courts sit on Isoldesday, and Lady Thorne hears complaints then.

### St. Gerard the Pilgrim — `ency.st-gerard`
*Keywords:* St. Gerard, Gerard, Gerard's bed · *Unlock:* `start`
Patron of travellers, merchants and the poor. A rich wool merchant of Merrow who gave away everything after his son died on the road, and founded hostels a day's walk apart. Many inns keep a "Gerard's bed" for a traveller with no coin, and his wayside shrines say: leave a penny, take a penny.

### St. Hilde the Burning — `ency.st-hilde`
*Keywords:* St. Hilde, Hilde · *Unlock:* `start`
Patron of crusaders and witch-hunters. A warrior-nun who carried a hammer against a revival of a heresy, and saw in her last fever a sword of fire pointing down into the earth. Her followers took it as the Ashen Order's badge. Hildesday is the day of rest and church.

### St. Morwen the Crowned — `ency.st-morwen`
*Keywords:* St. Morwen, Morwen · *Unlock:* `read:R22` or `[B]`
A heretic saint: an abbess of the 430s who took her family's lordship and said the Most High had crowned her directly, without the Church. A council struck her from the rolls of the saints in 438. Her followers turned her crown upside down: a crown taken, not given.

### The Sevenfold Ray — `ency.sevenfold-ray`
*Keywords:* Sevenfold Ray · *Unlock:* `start`
The Church's symbol: a ring with seven rays, worn in gold on its clergy's white. No one in the Church remarks on its shape.

### The bishop's letter — `ency.bishops-letter`
*Keywords:* bishop's letter · *Unlock:* `start`
A letter under a bishop's seal that a lay divine caster is expected to carry, so that no priest asks awkward questions. Champions carry one. Oracles and the Kindled who refuse one are suspected of heresy; no bishop will sign one for a spirit-caller.
**+ Father Tobin's offer** (oracle or exemplar hero, after M2): Father Tobin can write to Bishop Anselm for a letter.

### The consistory — `ency.consistory`
*Keywords:* consistory, Church court · *Unlock:* `start`
A bishop's court: the bishop or his judge, with two canons. It tries clergy, heresy, marriages, wills and the Church's own lands. Its sentences are penance, fines, loss of office, confinement in a monastery, or "handing to the secular arm".

### The old faith — `ency.old-faith`
*Keywords:* old faith · *Unlock:* `start`
The countryside's faith from before the Church: standing stones, offerings of bread and apples, ribbons on branches, and the primal magic of the woods. Most villagers keep a little of it alongside the saints, and the Church mostly looks away.

### Corvin's Night — `ency.corvins-night`
*Keywords:* Corvin's Night · *Unlock:* `start`
1 Frostfall, the night St. Corvin went under the hill. Every house puts a lamp in the window for the year's dead.
**+ This year** (`[A]`): This year Silverdell has its own dead to light lamps for, and the ones still beneath the hill.

### Wendel's Day — `ency.wendels-day`
*Keywords:* Wendel's Day · *Unlock:* `start`
20 Reaping, St. Wendel's feast: a procession from the mine gate to the chapel, the blessing of tools, bread and cider on the green, wrestling for the Compact belt and fiddling at the Lucky Strike.
**+ 812** (`[A]`): This year's Wendel's Day was two weeks before the blast. The bunting is still up on Gate Street.

---

## History

### The Elder Age — `ency.elder-age`
*Keywords:* Elder Age · *Unlock:* `start`
The age before humans ruled, when an older power held the land. Its ruins, tombs and vaults lie scattered across the world, and treasure-hunters and the Collegium both go looking in them. How it ended, and when, no one knows. Country folk call those who built them "the ring-people", for the rings carved everywhere in their stone.

### The Unrecorded Age — `ency.unrecorded-age`
*Keywords:* Unrecorded Age · *Unlock:* `start`
Scholars' name for the long dark between the Elder Age and the first writing: tribes, hill-forts, and the old faith's standing stones, which are human work.

### The Ostrevan Empire — `ency.ostreva`
*Keywords:* Ostrevan, Ostreva · *Unlock:* `start`
The old empire of the south and east, about 1,300 to 950 years before the Crowning, which built roads and libraries and wrote in Sanctic. The faith of the Most High was born in its southern provinces. Its west fell; its east survives as the Remnant.

### The Founding — `ency.founding`
*Keywords:* the Founding, the Crowning · *Unlock:* `start`
1 AC, when a king of the west laid his sword on the altar at Kingsbridge and the Church crowned him emperor. The year count runs from it: this is 812 AC, "After the Crowning".

### The Succession War — `ency.succession-war`
*Keywords:* Succession War, the war, the Stag and the Raven, the long winter · *Unlock:* `start`
The war over the throne, 777–792 AC. When Godric II died, the electors split: Kingsbridge crowned Duke Geoffrey Ashcombe (the Stag) and Stonehaven crowned Duke Everard Blackwood (the Raven). Fifteen years of war followed, fought mostly by hired companies. Old soldiers call it "the long winter".

### Lowmere, 783 — `ency.lowmere-783`
*Keywords:* the burning of Lowmere · *Unlock:* `m2-camp`
In 783, the seventh year of the war, Blackwood's soldiers burned the Thorne manor of Lowmere, against the laws of war; forty-one names are on its marker stone. The Peace of Kingsbridge forgave it, as it forgave everything done under orders.

### The Ravensmoor campaign — `ency.ravensmoor-campaign`
*Keywords:* Ravensmoor campaign, Tarnside · *Unlock:* `start`
The hardest campaign of the war, 789–791, when the Stag's lords carried the fighting over the Ravenfells into Ravensmoor. Lady Thorne's son Rowan died in it. It ended at Tarnside in 791.

### The Peace of Kingsbridge — `ency.peace-of-kingsbridge`
*Keywords:* Peace of Kingsbridge · *Unlock:* `start`
The settlement of 792 that ended the war: both claims renounced, Edmund of Calder crowned as a compromise, and an amnesty for acts of war done under arms and under orders. It left burned villages, unpaid soldiers and old grudges.

### The silver rush — `ency.silver-rush`
*Keywords:* silver rush · *Unlock:* `start`
In the summer of 809 silver was found in the stream at the Dell. Within three years the Dell became Silverdell, the Compact opened the Deepdelve under Lady Thorne's charter, and miners, lords, bankers, the Church and the Emperor's tax men all came for their share.

### The blast — `ency.the-blast`
*Keywords:* the blast · *Unlock:* `[A]`
On 3 Leaffall 812, a blast in the Deepdelve's new deep gallery brought down the workings and killed miners. The player was at the mine gate with Lady Thorne's order to stop the digging there, and arrived just too late.
**+ No accident** (`lead.powder`): The miners smelled blasting powder, not mine gas.
**+ Who and why** (`m5-evidence`): A Hollow Banner crew, paid with Blackwood's silver, set it to ruin Lady Thorne. They doubled the charge on a "soft wall", and brought down their own way out.

---

## Creatures

### Tunnel rats — `ency.tunnel-rats`
*Keywords:* tunnel rat, giant rat · *Unlock:* `fought:tunnel-rat`
Rats the size of dogs that live in every mine and cellar, and grow bold when the miners leave. The Lucky Strike pays to have them cleared.

### Rubble crawlers — `ency.rubble-crawlers`
*Keywords:* rubble crawler · *Unlock:* `fought:rubble-crawler`
Long, many-legged things like great centipedes that live in fallen rock and come out when a mine goes quiet.

### Sump slime — `ency.sump-slime`
*Keywords:* sump slime · *Unlock:* `fought:sump-slime`
A grey jelly of the flooded galleries that eats what the water brings it. Miners scrape it off the sump boards and swear at it.

### The Touched — `ency.touched`
*Keywords:* the Touched · *Unlock:* `fought:touched` (any)
Creatures changed by something that passed through the deep: violet frost on fur and stone, unnatural stillness, and a wrongness that has nothing to do with wounds. They are not a plague, and no one knows how far the change has spread.
**+ What touched them** (`ward-mended` or `ward-broken`): Whatever left the prison passed this way. The frost goes where it went.

### Touched rats — `ency.touched-rats`
*Keywords:* Touched rat · *Unlock:* `fought:touched-rat`
Rats brushed by the cold from below. Cold doesn't hurt them, and their bite can carry a wasting fever.

### Hollowlings — `ency.hollowlings`
*Keywords:* hollowling · *Unlock:* `fought:hollowling`
Cave bats changed by the cold, which murmur words they don't understand.

### Sluggards — `ency.sluggards`
*Keywords:* sluggard · *Unlock:* `fought:sluggard`
Rubble crawlers grown heavy and slow with frost.

### The Stood-Up — `ency.stood-up`
*Keywords:* the Stood-Up · *Unlock:* `fought:touched-wretch`
A miner's coat, a coil of rope and broken pit-props, stood up by the cold and walking. Nothing is inside them.

### Ward-wraiths — `ency.ward-wraiths`
*Keywords:* ward-wraith · *Unlock:* `m6` and `fought:ward-wraith`
Cold blue-white shapes that gather where the old wards have broken.

### The Ward-frame — `ency.ward-frame`
*Keywords:* Ward-frame · *Unlock:* `fought:vigil-armor`
Bands of pale alloy in the outline of a standing figure, with nothing inside, still guarding halls whose makers are long gone.

### The brood-mother — `ency.brood-mother`
*Keywords:* brood-mother · *Unlock:* `fought:breach-brood-horror`
The great crawler at the heart of the rubble crawlers' nest, mother of the brood.

### The Touched horror — `ency.touched-horror`
*Keywords:* Touched horror · *Unlock:* `m6` and `fought:touched-horror`
A great thing changed by the cold, found feeding on a broken ring-stone at the heart of the Breach.

---

## Customs and Daily Life

### The calendar — `ency.calendar`
*Keywords:* calendar, AC, After the Crowning · *Unlock:* `start`
Years are counted from the Crowning: this is 812 AC. The year has twelve months (Deepwinter, Thawing, Sowing, Greening, Blossom, Midsummer, Haying, Harvest, Reaping, Leaffall, Frostfall and Darkening) and five Saints' Days at midwinter that belong to no month. The great holidays are Mara's Wells, Midsummer Fires, Wendel's Day, Corvin's Night, Crowning Day and the Saints' Days.

### The week — `ency.week`
*Keywords:* Aldricsday, Marasday, Corvinsday, Wendelsday, Isoldesday, Gerardsday, Hildesday · *Unlock:* `start`
Each day is a saint's. In Silverdell, **Hildesday** is for rest and church; **Wendelsday** is market day and the miners' day off; **Isoldesday** is court day, when Lady Thorne hears complaints; healers keep open doors on **Marasday**; and **Corvinsday** is for tending graves.

### Coin — `ency.coin`
*Keywords:* penny, pennies, shilling, crown, sovereign · *Unlock:* `start`
Four coins: the copper **penny**, the silver **shilling** (ten pennies, and a labourer's pay for a day), the gold **crown** and the **sovereign**. A cup of ale is a penny and a rented bed a shilling. Blackwood's coin, stamped with a raven, is called **Raven silver**.
**+ Since the mine shut** (`[A]`): Bread is two pennies now. It used to be one.

### Brass tags — `ency.brass-tags`
*Keywords:* brass tag, tag board · *Unlock:* `start`
Every Compact miner wears a brass tag stamped with their name, and hangs it on the tag board when they go down. A tag left hanging at the end of a shift means someone didn't come up.
**+ Since the blast** (`seen:compact-hall`): Some pegs on Silverdell's board are bare. Two still hold tags whose miners are on the list of the dead.

### The Lamp Oath — `ency.lamp-oath`
*Keywords:* Lamp Oath · *Unlock:* `read:lamp-oath`
The oath every Compact miner swears when they first go down. Its words are in the Library.

### The first cup — `ency.first-cup`
*Keywords:* the first cup, the ones under the grass · *Unlock:* `start`
An old soldiers' custom the whole Empire has borrowed: the first cup of the night is poured for "the ones under the grass" and left untouched. Veterans also won't say the name of a lord who left them unpaid.

### The list of the dead — `ency.list-of-the-dead`
*Keywords:* the list on the chapel door · *Unlock:* `[A]`
Miners lost underground are named on the chapel door until they are found and buried. Candle wax runs down the door below Silverdell's list.

### Corvin's lamps and chalked lamps — `ency.lamps`
*Keywords:* chalked lamp · *Unlock:* `start`
On Corvin's Night every house sets a lamp in the window for the year's dead. A lamp on the lychgate guides the newly dead.
**+ A new custom** (`ward-mended` or `ward-broken`): Since the digging-out, some Silverdell houses chalk a small lamp over the door. Folk say it tells the old watchers the house is keeping the watch.

### Mourning — `ency.mourning`
*Keywords:* black armband, mourning ribbon · *Unlock:* `[A]`
Mourners wear a black armband or ribbon until the year's mind, and graves are hung with black ribbon. After the blast, Dorcas Heron the weaver cut armbands for the whole town and wouldn't take a penny.

### Gerard's shrines — `ency.gerard-shrine`
*Keywords:* wayside shrine · *Unlock:* `seen:gerard-shrine`
Little roofed posts of St. Gerard along the roads, with a ledge of pennies and a cup. The rule: leave a penny, take a penny if you need it. Almost nobody steals from them.

### Lords and Ladders — `ency.lords-and-ladders`
*Keywords:* Lords and Ladders · *Unlock:* `start`
The board game everyone knows: pegs on a painted board, climbing toward the crown and falling back down. Rich houses play with carved pieces; children play in the dirt. There's a board scratched into the bench on Silverdell's green.

### Dice and tavern games — `ency.tavern-games`
*Keywords:* dice, arm-wrestling · *Unlock:* `start`
Dice and cards in every tavern, arm-wrestling for pride, ninepins on the green, and wrestling for the Compact belt on Wendel's Day. The Lucky Strike's fiddler is said to cheat at both dice and cards.

### Market day — `ency.market-day`
*Keywords:* market day, Market Rows · *Unlock:* `start`
On Wendelsday the Market Rows fill with stalls: turnips and pies, butter and eggs, cloth, honey from Brackenridge and a tinker's pans. Since the blast there is more looking than buying.

### Food and drink — `ency.food`
*Keywords:* stew, cider, ale · *Unlock:* `start`
Plain fare in the Thornvale: mutton and barley stew, bread and dripping, Dell cheese, apples, trout from the clean Silverrun, rabbit pie, Merrow ale and Old Dell cider. A good meal leaves a traveller well fed; a good bed leaves them well rested.

### "May your name be struck" — `ency.name-struck`
*Keywords:* May your name be struck · *Unlock:* `start`
The worst curse in the Empire, worse than any wish of death. No one remembers where it comes from.

### The king with no name (the rhyme) — `ency.rhyme`
*Keywords:* king with no name · *Unlock:* `start`
Every child in the Empire knows a rhyme about a king who lost his name. It's sung for fun and nobody thinks about the words. *(See also "The voice", once the story allows.)*

---

## Magic and the Law

### The four traditions — `ency.traditions`
*Keywords:* divine, arcane, primal, occult, tradition · *Unlock:* `start`
The law sorts magic by where it comes from. **Divine** magic, the Church's, is sanctioned. **Arcane** magic is legal with a Collegium licence. **Primal** magic, the old faith's, is lawful on a lord's land if he allows it and forbidden on Church land. **Occult** magic is forbidden: practising it is heresy.

### The Collegium licence — `ency.licence`
*Keywords:* licence, licensed, Proving · *Unlock:* `start`
Anyone who works arcane magic "by book, by blood or by any other means" needs a Collegium licence, born sorcerers included: two crowns a year, after an examination. The licence is a little bound book with a page for each year's fee. Losing it is embarrassing; forging it is a serious crime.

### Hedge mages — `ency.hedge-mages`
*Keywords:* hedge mage · *Unlock:* `start`
Unlicensed arcane casters. They have no protection in any court, and the Ashen count them a step from heresy.

### Heresy and the occult — `ency.heresy`
*Keywords:* heresy, heretic · *Unlock:* `start`
Practising occult magic is heresy. The Church's lawyers hold that someone born with an occult gift who never uses it has done nothing wrong; the Ashen hold that such a person is "a door left open" and should be watched. Both say so in public.

### Elder study and the law — `ency.elder-study`
*Keywords:* Elder study · *Unlock:* `m4`
Studying Elder remains is legal for a licensed Collegium magister, who may read, measure, copy and collect them. The Ashen hold that study always leads to practice, which is the root of their feud with the Collegium, and why inquisitors and magisters distrust each other on sight.

### Every calling and the law — `ency.callings`
*Keywords:* sanctioned, tolerated · *Unlock:* `start`
Every calling has a standing in law: **sanctioned** (the Church's), **licensed** (arcane), **tolerated** (primal, or no magic but frowned on) or **heresy** (occult). Champions serve a saint; magi and wizards need a licence; druids, rangers and kineticists are tolerated; psychics are hunted. Inventors, alchemists and anyone with powder need the Compact's licence.

### Bards and the law — `ency.bards-law`
*Keywords:* bardic · *Unlock:* `start`
A bard's magic is occult, so casting it openly is heresy. In practice the Church ignores a good song; it's the spells it can't ignore.

### Oracles, the Kindled and the law — `ency.oracles-law`
*Keywords:* oracle, the Kindled · *Unlock:* `start`
Oracles and the Kindled claim power from the Most High without the Church, which is exactly what St. Morwen claimed. So the Church asks them to take a patron saint and carry a bishop's letter. Those who do are honoured; those who refuse are suspected of heresy.

### Spirit-callers and the law — `ency.animists-law`
*Keywords:* animist, spirit-caller · *Unlock:* `start`
Spirit-callers share their bodies with spirits of places and memories. Their magic is divine, but St. Corvin forbids bargaining with a spirit for power, so no bishop will sign a letter for them. Corvin's priests oppose them on sight.

### Witches and their patrons — `ency.witches`
*Keywords:* witch, patron, hedge-witch · *Unlock:* `start`
Hedge-witches learned their craft from something they call a patron: the Hearth-Keeper, the Written Hand, the Grudge, the Winter Hush, the Spinner, the Starless Dark or the Wildwood Keeper. The law judges a witch by the kind of magic their patron gives. The Church calls them all heretics. What a patron is, no one knows.

### Blasting powder — `ency.blasting-powder`
*Keywords:* blasting powder, powder · *Unlock:* `start`
Powder for mining and siege work, made and sold only under the Deepdelve Compact's licence. Buying it without a licence, or for anything else, is a serious crime. War-grade powder left over from the war still turns up on the black market.

### Firearms — `ency.firearms`
*Keywords:* firearm, fire-tube, handgonne, powder tag · *Unlock:* `firearms-on`
Hand-held guns, new and rare: the Compact's Powder Hall at Anvilcrag first made them about 806, and there are perhaps a few hundred in the Empire. Firing powder is sold only to holders of a Compact powder tag, and a gun without a proof-mark is illegal to sell. There are no cannon: the Compact has sworn never to cast one. Knights despise guns; the Knights of the Bridge forbid them; the Church hasn't ruled.

### Lords' justice — `ency.lords-justice`
*Keywords:* lord's court, the secular arm · *Unlock:* `start`
Each lord judges crimes on their own land; Lady Thorne hears complaints on Isoldesday, and her sergeant keeps the peace. Disputes between lords go to the Emperor's court. The Church tries its own cases, and hands the guilty it can't punish to "the secular arm", a lord's justice.

---

## The Mark

### The mark — `ency.the-mark`
*Keywords:* the mark, your hand · *Unlock:* `[A]`
Since the blast, a faint violet-grey frost has lain on the back of your hand. It doesn't melt, doesn't hurt, and shows on a close look. You were closest to the breach when it opened.
**+ Spreading** (`mark:spreading`): It has spread up your wrist. It shows now to anyone who looks.
**+ Marked** (`mark:marked`): It has climbed past your wrist. Gloves and a long sleeve still hide it, but not for long. *(PM: matches the owner's 2026-12-06 rule that all gloves hide the mark.)*
**+ Hiding it** (`[B]`): Gloves, collars and hoods hide it, and a good lie hides the rest. It can be weakened. Nothing you have found removes it.

### The voice — `ency.the-voice`
*Keywords:* the voice, [The Mark] · *Unlock:* first [The Mark] line
Sometimes, in a conversation, something speaks through the mark: a quiet, courteous voice that offers a better answer, a secret, a little help. You can always refuse.
**+ What scholars call him** (`m4`): Father Tobin and Magister Vance both use an old phrase from Church and Collegium books, **"the Unwritten King"**: a king whose name was struck from every record. *(Adds keyword "Unwritten King".)*
**+ Where he was** (`m6`): The halls under the Deepdelve were a prison, and the wardens who built it bound someone there. Their carvings never say his name. Something left the prison when the blast broke it.

### Dreams and bargains — `ency.dreams`
*Keywords:* dream, bargain · *Unlock:* `dream-1`
When you rest, the voice sometimes comes in a dream and offers a bargain: a lasting gift, for a price that isn't stated plainly. You can refuse, and the honest road is harder but never closed.

### Favours and gifts — `ency.favours-and-gifts`
*Keywords:* Mark favour, Mark gift · *Unlock:* first Mark favour offered
The voice offers small favours often (a second try, a whispered secret, a surge of cold strength) and lasting gifts rarely. Each one you accept deepens the mark. Clerics of some saints are warned before they accept, because their saint forbids such bargains.
**+ Clerics and the mark** (cleric hero and first favour accepted): A cleric of St. Corvin or St. Hilde who keeps accepting will lose their saint's gifts until they atone. Father Tobin offers the atonement.

### Suspicion — `ency.suspicion`
*Keywords:* suspicion · *Unlock:* `[B]`
Inquisitor Rook watches the marked survivor, and his suspicion grows with what he sees and hears: Unaware, Curious, Suspicious, Hunting. Close looks, rumours and choices move it. Gloves help; a cleared name helps more.

### The ring-people — `ency.ring-people`
*Keywords:* ring-people, old watchers · *Unlock:* `start`
In Thornvale folk tales, the ring-people were the old ones who carved rings into stone before anyone could write. Some stories say they built places under hills and stayed to watch them; some say they still keep watch. Mothers tell children the old watchers see who's been bad.
**+ The Vigil** (`m6`): In the Breach their carvings, and Father Tobin's reading of them, give their true name: **the Vigil**, wardens who gave their lives to keep a prison shut. Their ghosts still guard its halls, cold blue-white figures in masks, and they took the marked one for a servant of the thing they guarded. Their sign is a ring closed by a bar. Whether any of them still keep watch anywhere, alive, no one can say. *(Adds keywords "Vigil", "wardens".)*

### Ring-stones — `ency.ring-stones`
*Keywords:* ring-stone · *Unlock:* `start`
Townsfolk say the old stones with rings carved on them are "ring-stones", and that you don't put your hand on one.
**+ Ward stones** (`m6`): In the Breach, the great ring-stones hold the prison's wards. Scholars call them ward stones. One stands at the heart of the Breach, and something has been feeding on it. *(Adds keyword "ward stone".)*
**+ Mended** (`ward-mended`): You mended it. The cold went out of the air, and the mark weakened.
**+ Broken** (`ward-broken`): You broke it for its power. That power is in you now, and the mark has grown with it. *(PM: reworded so it doesn't suggest the prisoner himself is in the player.)*

### The closed ring — `ency.closed-ring`
*Keywords:* closed ring, closed-ring sign · *Unlock:* `m6` or `s5`
A ring with its one gap sealed by a bar: the wardens' sign. Showing it, or a priest's rite of St. Corvin, can let the ghosts in the Breach understand that you are no servant of what they guard.

### The Vigil's Blessing — `ency.vigils-blessing`
*Keywords:* Vigil's Blessing · *Unlock:* `ward-mended` or St. Corvin's rite performed
What the wardens' ghosts give to one who mends their ward or keeps their rite: a blessing against the cold, and a weaker mark.

### The Quiet Sleep — `ency.quiet-sleep`
*Keywords:* Quiet Sleep, the sleepers · *Unlock:* `s3`
After the blast, three miners who worked nearest the deep gallery (Bell, young Carrow and Ossie) fell into a sleep they don't wake from, cold to the touch. Father Tobin nurses them in the chapel. Rook wants them locked away.
**+ The cure** (`s3-done`): It was the cold of something's passing, and it could be cured: by St. Corvin's rite, or by an old remedy from the woods' edge.

### Rook's verdict — `ency.rooks-verdict`
*Keywords:* verdict, Denounced · *Unlock:* `[E]`
Before he left, or didn't, Rook gave his verdict on the marked survivor. **Cleared:** he left, unconvinced. **Watched:** he stays in the vale. **Denounced:** he named you a witch, and you stay free only under the protection of whoever took the proof. The page shows the one he gave.

---

## Decisions (approved by the owner 2026-12-17)
1. **Unlock keys:** the PM maps each key to its flag in `docs/world/encyclopedia-unlocks.md`.
2. **172 world pages** (plus generated rules pages). Townsfolk-only people are left to the People tab. More pages come in release 2.
3. **Mysteries grow:**
   - The Vigil's page starts as the folk tale and gains "the Vigil" only in the Breach.
   - The voice's page gains "the Unwritten King" in M4 and "a prison" in M6.
   - No page says what he was, links him to the curse, or names him.
4. **Spoiler unlocks as written.** Osgood's Circle and Sister Clare are not in release 1.
5. **The rhyme** gets a paraphrase only.
6. **Dell Valley fix:** `camp.mark-marked`'s line becomes "It's past the wrist now." (Applied in `docs/world/dell-valley.md`.)
7. **The firearms page** shows only with `settings.firearms` on.
