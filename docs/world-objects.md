# World objects (DD-4)

Every pickup and container placed by hand in the seven story scenes, with who left it and why. The data lives in `Assets/_Project/Data/WorldObjects/worldobjects.<scene>.json` (one file per scene); the editor places the objects (Crpg > World > Place World Objects) by snapping each `offset` (a world position [x, z] in meters) to the nearest walkable ground. IDs are permanent: saves record what was taken by ID.

Rules followed: no random loot; each object belongs to someone or something in the story. Things in homes, shops, stalls, the chapel stores, the manor and the Grey Company camp have an owner (DD-5 adds stealing); things in the mine, on the road, in bandit caches and on the dead have none. Magic is rare: five minor healing potions, one lesser healing potion and three 1st-rank scrolls in the whole release, most of them tucked away.

| Scene | Pickups | Containers | Locked | Value |
|---|---|---|---|---|
| Opening_Deepdelve | 14 | 7 | 0 | 5.56 gp |
| Silverdell | 56 | 30 | 7 | 61.86 gp |
| Chapel_StWendel | 12 | 6 | 2 | 13.56 gp |
| Road_BurntMill | 16 | 8 | 2 | 21.24 gp |
| Mine_UpperWorkings | 20 | 12 | 2 | 30.14 gp |
| Mine_DeepWorks | 18 | 10 | 2 | 34.92 gp |
| Mine_Breach | 14 | 8 | 1 | 29.38 gp |
| **Total** | **150** | **81** | **16** | **196.66 gp** |

## Opening_Deepdelve

| ID | What | Why |
|---|---|---|
| `wo.opening.mess-tent-crate` | **Mess Tent Crate.** Container (`crate_small`): Scraps of Food ×2, Tin Cup. Owner: `faction.deepdelve-compact` (the mine camp cook). | The camp cook keeps the day's bread and the spare cups here, by the mess tent door. |
| `wo.opening.mess-tent-loaf` | **Heel of Bread.** Pickup (`loaf_round`): Scraps of Food. Owner: `faction.deepdelve-compact` (the mine camp). | Left on a crate by a miner who was called to the gate before he finished breakfast. |
| `wo.opening.campfire-tin-cup` | **Miner's Tin Cup.** Pickup (`mug_pewter`): Tin Cup. Owner: `faction.deepdelve-compact` (the miner by the fire). | The miner by the fire set his cup down to warm his hands and has forgotten it. |
| `wo.opening.tool-rack-whetstone` | **Whetstone.** Pickup (`file_rasp`): Whetstone. Owner: `faction.deepdelve-compact` (the mine crews). | The crews sharpen their picks at the tool rack before a shift; the stone lives on the end of it. |
| `wo.opening.ore-wagon-toolbox` | **Ore Wagon Toolbox.** Container (`crate_small`): Crowbar, Bag of Nails. Owner: `faction.deepdelve-compact` (the ore carter). | The carter keeps a bar and nails under the wagon seat for jammed wheels and split boards. |
| `wo.opening.ladder-hoist-sack` | **Hoist Sack.** Container (`sack_tied`): Rope, Candle. | The hoist crew at the foot of the ladder keeps a spare rope and a candle for the climb. |
| `wo.opening.dropped-waterskin` | **Dropped Waterskin.** Pickup (`waterskin`): Waterskin. | Dropped by a miner scrambling for the ladder when the roof came down. |
| `wo.opening.shift-dice` | **Bone Dice.** Pickup (`coin_copper`): Bone Dice. | The night shift diced in this narrow stretch where the overseer could not see them; the dice were left when the blast hit. |
| `wo.opening.old-working-lamp-oil` | **Lamp-Oil Flask.** Pickup (`flask_stoneware`): Oil. | Kept beside the old working lamp so the lamp boy did not have to walk back to the surface to fill it. |
| `wo.opening.rat-nest-coins` | **Coins in the Rat Nest.** Pickup (`coin_copper`): 6 cp. | Giant rats drag anything shiny back to the nest; these coins fell out of miners' pockets over many weeks. |
| `wo.opening.luck-token` | **Snapped Luck Token.** Pickup (`pouch_cloth`): Saint's Token. | A cutter's luck token; its cord snapped as he ran for the ladder. |
| `wo.opening.old-working-satchel` | **First-Aid Satchel.** Container (`satchel`): Healing Potion (Minor), Linen Bandages. | The old working crew hung their first-aid satchel by the lamp, where anyone hurt could find it in the dark. |
| `wo.opening.old-working-crate` | **Old Working Supply Crate.** Container (`crate_small`): Torch ×2, Oil. | Spare torches and oil for the old working, stacked by the prop-setters before the shift. |
| `wo.opening.tunnel-candle` | **Candle Stub.** Pickup (`candle_dish_clay`): Candle. | A candle in a clay dish, set on a ledge to light the track where the lantern did not reach. |
| `wo.opening.shift-strongbox-key` | **Shift Strongbox Key.** Pickup (`padlock_key`): Shift Strongbox Key. | The deep gallery's shift boss carried the key to the shift strongbox and lost it on the track when he ran; the box itself waits in the Upper Workings. |
| `wo.opening.gallery-tool-crate` | **Gallery Tool Crate.** Container (`crate_open`): Hammer, Chalk. | The cutters working the new gallery kept their hammers and marking chalk at the work face. |
| `wo.opening.gallery-candle` | **Guttering Candle.** Pickup (`candle_dish_clay`): Candle. | One of the candles the miners said burned low by the carved wall. |
| `wo.opening.cutters-chalk` | **Cutter's Chalk.** Pickup (`chisel`): Chalk. | The cutters chalked the strange rings on the wall to show the foreman; the stick lies where it was dropped. |
| `wo.opening.gallery-snap-basket` | **Miner's Snap Basket.** Container (`basket_lidded`): Scraps of Food, Letter Home. | A cutter brought his lunch down with a letter he meant to post after the shift. |
| `wo.opening.gallery-tin-cup` | **Cutter's Tin Cup.** Pickup (`mug_pewter`): Tin Cup. | Set on a ledge by the shovel by a man who meant to come back for it. |
| `wo.opening.spilled-wages` | **Spilled Coins.** Pickup (`coin_heap_copper`): 8 cp. | A cutter's coins, spilled when the timbers came down beside him. |

## Silverdell

| ID | What | Why |
|---|---|---|
| `wo.silverdell.hesketh-stock-crate` | **Hesketh's Stock Crate.** Container (`crate_small`): Rope, Candle ×2, Torch. Owner: `faction.free-lords` (Nell Hesketh). | Nell Hesketh keeps her back stock in a crate behind her stall, so she never has to leave the counter. |
| `wo.silverdell.hesketh-candles` | **Bundle of Candles.** Pickup (`candle_dish_clay`): Candle ×2. Owner: `faction.free-lords` (Nell Hesketh). | Two of Nell's candles, set out on the end of her stall for sale. |
| `wo.silverdell.pratt-strongbox` | **Pratt's Strongbox.** Container (`strongbox_iron`): Flint and Steel, Chalk, 150 cp. Owner: `faction.free-lords` (J. Pratt). Lock: simple. | J. Pratt locks his licence fees and his fuse-lighting kit away from the market crowd. |
| `wo.silverdell.pike-herb-shelf` | **Pike's Herb Shelf.** Container (`shelf_unit`): Bundle of Dried Herbs ×2, Antidote (Lesser). Owner: `individual.agna-pike`. | Goodwife Pike dries and stores her herbs on the shelf behind her stall. |
| `wo.silverdell.pike-drying-herbs` | **Drying Herbs.** Pickup (`herb_bundle`): Bundle of Dried Herbs. Owner: `individual.agna-pike`. | A bundle hung on the stall post to finish drying in the wind. |
| `wo.silverdell.pike-remedy` | **Stoppered Remedy.** Pickup (`potion_round_red`): Healing Potion (Minor). Owner: `individual.agna-pike`. | One of Goodwife Pike's healing draughts, set aside for a customer who has not come back for it. |
| `wo.silverdell.market-change` | **Stallholder's Change.** Pickup (`coin_copper`): 6 cp. Owner: `faction.free-lords` (a market stallholder). | A stallholder keeps a few coppers on the counter edge to make change. |
| `wo.silverdell.market-copper` | **Dropped Copper.** Pickup (`coin_copper`): 3 cp. | Dropped in the mud between the stalls on a busy market morning. |
| `wo.silverdell.gutter-food` | **Bruised Apples.** Pickup (`apples_three`): Scraps of Food. | Fell from a cart and rolled into the gutter; the stallholder has given them up. |
| `wo.silverdell.peddlers-charm` | **Lucky Silver Charm.** Pickup (`coin_silver`): Lucky Silver Charm. Owner: `faction.free-lords` (Fenwick Tully). | Fenwick Tully sells these lucky silver charms from the end stall; one has fallen off his tray. |
| `wo.silverdell.fennick-flask` | **Unlabelled Flask.** Pickup (`bottle_clear`): Alchemist's Fire (Lesser). Owner: `faction.free-lords` (Fennick). | Fennick set a finished batch on the end of his table to cool and forgot to label it. |
| `wo.silverdell.fennick-reagent-crate` | **Fennick's Reagent Crate.** Container (`crate_open`): Oil ×2, Chalk. Owner: `faction.free-lords` (Fennick). | Fennick buys his reagents through Pratt and keeps the overflow in a crate beside his stall. |
| `wo.silverdell.mud-silver` | **Silver Piece in the Mud.** Pickup (`coin_silver`): 10 cp. | A miner dropped it in the Diggings mud and never found it again. |
| `wo.silverdell.prospector-waterskin` | **Prospector's Waterskin.** Pickup (`waterskin`): Waterskin. Owner: `faction.free-lords` (the prospector). | Hung on the tent pole by the prospector who sleeps here. |
| `wo.silverdell.prospector-coffer` | **Coffer under the Bedroll.** Container (`coin_box`): Saint's Token, 100 cp. Owner: `faction.free-lords` (the prospector). Lock: poor. | The prospector hides his savings in a coffer under his bedroll, the only safe he can afford. |
| `wo.silverdell.tarrow-trinket` | **Brooch on the Doorstep.** Pickup (`pouch_cloth`): Stolen Trinkets. Owner: `faction.free-lords` (Jem Tarrow). | Jem Tarrow was valuing a parcel of trinkets on his step and set one down. |
| `wo.silverdell.tarrow-pawn-chest` | **Pawned Goods Chest.** Container (`chest_wood`): Stolen Trinkets, Religious Symbol (Silver), Compass, 150 cp. Owner: `faction.free-lords` (Jem Tarrow). Lock: simple. | Jem Tarrow keeps pledges in a locked chest by his door, and does not ask where any of it came from. |
| `wo.silverdell.lark-stash` | **Hidden Pennies.** Pickup (`coin_copper`): 11 cp. Owner: `faction.free-lords` (Lark). | Lark the message runner hides her pennies under the plank stack. |
| `wo.silverdell.shack-footlocker` | **Blast Victim's Footlocker.** Container (`chest_wood`): Letter Home, Tin Cup, Clothing (Ordinary), 35 cp. Owner: `faction.deepdelve-compact` (the dead miner's kin). | A miner killed in the blast lived in this shack; the Compact keeps his footlocker for his kin. |
| `wo.silverdell.shack-tin-cup` | **Miner's Tin Cup.** Pickup (`mug_pewter`): Tin Cup. Owner: `faction.deepdelve-compact` (a Diggings miner). | Left on the shack step by a miner waiting for the gate to reopen. |
| `wo.silverdell.shack-pipe` | **Clay Pipe.** Pickup (`coin_copper`): Clay Pipe. Owner: `faction.deepdelve-compact` (a Diggings miner). | A miner smokes on his step every evening and leaves the pipe on the sill. |
| `wo.silverdell.washing-line-shirt` | **Miner's Shirt.** Pickup (`sack_slumped`): Clothing (Ordinary). Owner: `faction.deepdelve-compact` (a Diggings miner). | Fell from the Diggings washing line in the wind. |
| `wo.silverdell.smith-whetstone` | **Whetstone.** Pickup (`file_rasp`): Whetstone. Owner: `faction.deepdelve-compact` (Durgan Ironvein). | Durgan Ironvein's spare stone, kept by the grindstone. |
| `wo.silverdell.smith-nails` | **Bent Nails.** Pickup (`spikes_bundle`): Bag of Nails. Owner: `faction.deepdelve-compact` (Durgan Ironvein). | A handful of nails Durgan pulled from a cart board, set aside to straighten. |
| `wo.silverdell.smith-nail-crate` | **Smith's Nail Crate.** Container (`crate_small`): Bag of Nails ×2, Scrap Iron. Owner: `faction.deepdelve-compact` (Durgan Ironvein). | Durgan keeps nails for sale and scrap for the forge in the crate by his anvil. |
| `wo.silverdell.store-tent-crate` | **Compact Stores Crate.** Container (`crate_large`): Rations ×2, Torch ×2, Rope. Owner: `faction.deepdelve-compact`. | The Compact stores food and light for the rescue crews in the store tent. |
| `wo.silverdell.store-tent-torch` | **Spare Torch.** Pickup (`torch_unlit`): Torch. Owner: `faction.deepdelve-compact`. | Dropped by a rescue crew loading up at the store tent. |
| `wo.silverdell.lucky-coin` | **Coin under the Bench.** Pickup (`coin_silver`): 10 cp. Owner: `faction.free-lords` (Barnaby Crook). | A drinker's silver piece rolled under the bench; Barnaby sweeps up what the floor collects. |
| `wo.silverdell.lucky-pipe` | **Clay Pipe.** Pickup (`coin_copper`): Clay Pipe. Owner: `faction.free-lords` (Barnaby Crook). | Left on the west table by a regular; Barnaby keeps such things behind the bar. |
| `wo.silverdell.lucky-dice` | **Bone Dice.** Pickup (`coin_copper`): Bone Dice. Owner: `faction.free-lords` (Barnaby Crook). | The house dice, for any game Barnaby allows. |
| `wo.silverdell.lucky-cheese` | **Cheese Rind.** Pickup (`cheese_wedge`): Scraps of Food. Owner: `faction.free-lords` (Barnaby Crook). | What is left of a supper on the east table. |
| `wo.silverdell.lucky-mug` | **Pewter Mug.** Pickup (`mug_pewter`): Mug. Owner: `faction.free-lords` (Barnaby Crook). | A tavern mug left on the stool by the hearth. |
| `wo.silverdell.lucky-pantry` | **Tavern Pantry Shelf.** Container (`shelf_unit`): Scraps of Food, Rations, Candle ×2. Owner: `faction.free-lords` (Barnaby Crook). | Barnaby's pantry shelf by the cellar barrels. |
| `wo.silverdell.lucky-strongbox` | **Strongbox behind the Bar.** Container (`strongbox_iron`): Signal Whistle, 300 cp. Owner: `faction.free-lords` (Barnaby Crook). Lock: simple. | Barnaby locks the night's takings and his tab book behind the bar. |
| `wo.silverdell.hitching-copper` | **Dropped Copper.** Pickup (`coin_copper`): 4 cp. | A carter dropped it while tying up at the rail outside the Lucky Strike. |
| `wo.silverdell.assay-copper` | **Spilled Assay Copper.** Pickup (`coin_copper`): 6 cp. Owner: `faction.free-lords` (Ludo Brack). | Fell from Master Brack's weighing tray as he carried it to the door. |
| `wo.silverdell.assay-desk` | **Assayer's Desk.** Container (`writing_desk`): Chalk, Writing Set (Extra Ink and Paper), 120 cp. Owner: `faction.free-lords` (Ludo Brack). | Master Brack weighs samples and writes up his slips at a desk by the door, where the light is good. |
| `wo.silverdell.counting-house-copper` | **Dropped Copper.** Pickup (`coin_copper`): 4 cp. | Dropped by a customer leaving the counting-house in a hurry. |
| `wo.silverdell.counting-house-strongbox` | **Money-Changer's Strongbox.** Container (`strongbox_iron`): 700 cp. Owner: `individual.osric-penn`. Lock: average. | Penn's day's takings from changing money, locked by the door until he banks it in the back room. |
| `wo.silverdell.guildhall-chalk` | **Tally Chalk.** Pickup (`chisel`): Chalk. Owner: `faction.deepdelve-compact`. | Used to chalk the rescue roster on the guildhall board. |
| `wo.silverdell.guildhall-rat-bounty` | **Rat-Bounty Box.** Container (`coin_box`): Rat Tail ×2, 90 cp. Owner: `faction.deepdelve-compact`. | The Compact pays a bounty for giant rat tails; the tails go in this box and the coin comes out of it. |
| `wo.silverdell.guildhall-tool-chest` | **Compact Tool Chest.** Container (`chest_wood`): Hammer, Piton, Rope. Owner: `faction.deepdelve-compact`. | Spare tools for the crews clearing the mine gate. |
| `wo.silverdell.gate-snap-loaf` | **Miner's Lunch.** Pickup (`loaf_round`): Scraps of Food. Owner: `faction.deepdelve-compact` (the miner's family). | Left at the gate the morning of the blast by a man who never came back up. |
| `wo.silverdell.ore-cart-copper` | **Dropped Copper.** Pickup (`coin_copper`): 5 cp. | A carter's coin, dropped while loading ore before the blast. |
| `wo.silverdell.lamp-room-oil` | **Lamp-Oil Flask.** Pickup (`flask_stoneware`): Oil. Owner: `faction.deepdelve-compact` (Old Hamm). | Old Hamm filled the lamps here every morning; a flask is still on the step. |
| `wo.silverdell.lamp-room-shelf` | **Lamp Room Shelf.** Container (`shelf_unit`): Lantern (Hooded), Oil ×2, Candle ×2. Owner: `faction.deepdelve-compact` (Old Hamm). | Old Hamm's lamp room at the pit-head: every lamp the crews took down came off this shelf. |
| `wo.silverdell.windlass-candle` | **Candle Dish.** Pickup (`candle_dish_clay`): Candle. Owner: `faction.deepdelve-compact`. | The windlass crew's candle for the early shift. |
| `wo.silverdell.chapel-step-token` | **Saint's Token on the Step.** Pickup (`pouch_cloth`): Saint's Token. Owner: `faction.church`. | Left on the chapel step under the list of the dead, for one of the names. |
| `wo.silverdell.mourners-rosemary` | **Mourner's Rosemary.** Pickup (`herb_bundle`): Bundle of Dried Herbs. Owner: `faction.church`. | Rosemary for remembrance, laid by the steps for the dead. |
| `wo.silverdell.chapel-candle-stub` | **Candle Stub.** Pickup (`candle_dish_clay`): Candle. Owner: `faction.church`. | One of the chapel's outdoor candles, burned down and replaced. |
| `wo.silverdell.hamm-pipe` | **Old Hamm's Pipe.** Pickup (`coin_copper`): Clay Pipe. Owner: `faction.deepdelve-compact` (Old Hamm). | Old Hamm sits on the chapel steps all day; he sets his pipe down when he talks about the singing. |
| `wo.silverdell.chapel-stores-cupboard` | **Chapel Stores Cupboard.** Container (`shelf_unit`): Holy Water, Candle ×3, Linen Bandages ×2. Owner: `faction.church` (the lay sister (Church)). | The lay sister's stock for the infirmary and for sale: candles, bandages and blessed water. |
| `wo.silverdell.hamm-chest` | **Old Hamm's Chest.** Container (`chest_wood`): Oil, Candle ×2, 55 cp. Owner: `faction.deepdelve-compact` (Old Hamm). | Old Hamm brought home the lamp room's spares out of habit and keeps them with his savings. |
| `wo.silverdell.manor-strongbox` | **Steward's Strongbox.** Container (`strongbox_iron`): 400 cp. Owner: `individual.elinor-thorne`. Lock: average. | What is left of Lady Thorne's household money, kept locked in the yard office. |
| `wo.silverdell.manor-linen-chest` | **Manor Linen Chest.** Container (`chest_wood`): Clothing (Fine), Candle ×2, Soap. Owner: `individual.elinor-thorne`. | The household linen and candles, aired in the yard on dry days. |
| `wo.silverdell.manor-whetstone` | **Guard's Whetstone.** Pickup (`file_rasp`): Whetstone. Owner: `individual.elinor-thorne` (Sergeant Ada Moss). | Sergeant Moss's guards sharpen their blades by the west wall. |
| `wo.silverdell.manor-candlestick` | **Candle.** Pickup (`candlestick_iron`): Candle. Owner: `individual.elinor-thorne`. | Set out for the evening by the manor door. |
| `wo.silverdell.manor-guard-dice` | **Guard's Dice.** Pickup (`coin_copper`): Bone Dice. Owner: `individual.elinor-thorne` (Sergeant Ada Moss). | The gate guard's dice, for the long night watches. |
| `wo.silverdell.manor-watch-lantern` | **Watchman's Lantern.** Pickup (`lantern_iron`): Lantern (Hooded). Owner: `individual.elinor-thorne` (Sergeant Ada Moss). | The night watch's lantern, left by the yard gate for whoever walks the main street. |
| `wo.silverdell.hettie-pennies` | **Hettie's Pennies.** Pickup (`coin_copper`): 9 cp. Owner: `faction.free-lords` (Hettie Larch). | The pennies Hettie Larch earns selling gossip, stacked where she sits. |
| `wo.silverdell.larch-laundry-basket` | **Hettie's Laundry Basket.** Container (`basket_lidded`): Clothing (Ordinary), Soap, 15 cp. Owner: `faction.free-lords` (Hettie Larch). | Hettie Larch takes in washing; this basket is waiting to go back to its owners. |
| `wo.silverdell.larch-soap` | **Bar of Soap.** Pickup (`pouch_cloth`): Soap. Owner: `faction.free-lords` (Hettie Larch). | Left on the post at the end of Hettie's washing line. |
| `wo.silverdell.garden-gloves` | **Gardener's Gloves.** Pickup (`pouch_cloth`): Work Gloves. Owner: `faction.free-lords` (the Old Dell gardener). | Left on the fence post by the cabbage beds. |
| `wo.silverdell.coombs-cupboard` | **Coombs Family Cupboard.** Container (`shelf_unit`): Scraps of Food, Candle, Soap. Owner: `faction.deepdelve-compact` (Hester Coombs). | Hester Coombs keeps the house going on very little since the foreman died. |
| `wo.silverdell.pips-whistle` | **Pip's Whistle.** Pickup (`pouch_cloth`): Signal Whistle. Owner: `faction.deepdelve-compact` (Pip Coombs). | Foreman Coombs gave his son a signal whistle; Pip left it on the step. |
| `wo.silverdell.thatcher-tool-crate` | **Thatcher's Tool Crate.** Container (`crate_small`): Tool (Short), Work Gloves. Owner: `faction.free-lords` (Will Thatcher). | Will Thatcher keeps his hand tools in a crate by the door. |
| `wo.silverdell.thatcher-egg-money` | **Egg-Money Jar.** Pickup (`jar_clay_lidded`): 24 cp. Owner: `faction.free-lords` (Will Thatcher). | The Thatchers keep their egg money in a jar by the door. |
| `wo.silverdell.gerta-chest` | **Gerta Stone's Chest.** Container (`chest_wood`): Hammer, Tool (Short), 70 cp. Owner: `faction.deepdelve-compact` (Gerta Stone). | Gerta keeps her late husband's tools and a little money in this chest; she will not sell them. |
| `wo.silverdell.mill-meal` | **Spilled Meal.** Pickup (`sack_slumped`): Scraps of Food. Owner: `faction.free-lords` (the miller). | Meal spilled from a split sack by the mill. |
| `wo.silverdell.osgood-satchel` | **Brother Osgood's Satchel.** Container (`satchel`): Writing Set (Extra Ink and Paper), Religious Text, 60 cp. Owner: `faction.church` (Brother Osgood). | The Bishop's steward keeps his writing kit and the tithe papers in his satchel while he argues at the barn. |
| `wo.silverdell.thatcher-lunch` | **Farmer's Lunch.** Pickup (`loaf_round`): Scraps of Food. Owner: `faction.free-lords` (Will Thatcher). | Will Thatcher brought his lunch to the barn and forgot it while arguing with the steward. |
| `wo.silverdell.well-coin` | **Wishing Coin.** Pickup (`coin_copper`): 3 cp. | Tossed at the well for luck by a child, and it missed. |
| `wo.silverdell.bench-purse` | **Forgotten Purse.** Pickup (`pouch_cloth`): 18 cp. | Left on the green bench by someone who sat down to rest. |
| `wo.silverdell.camp-pay-chest` | **Company Pay Chest.** Container (`chest_wood`): 500 cp. Owner: `individual.captain-hale`. Lock: average. | Captain Hale keeps the company's pay in a locked chest on the wagon. |
| `wo.silverdell.camp-supply-crate` | **Company Supply Crate.** Container (`crate_large`): Rations ×2, Oil, Torch ×2. Owner: `faction.grey-company`. | The company's stores, unloaded from the wagon. |
| `wo.silverdell.camp-soldier-pack` | **Soldier's Pack.** Container (`backpack`): Rations, Flint and Steel, 25 cp. Owner: `faction.grey-company`. | A Grey Company soldier's pack, left by his tent. |
| `wo.silverdell.camp-dice` | **Bone Dice.** Pickup (`coin_copper`): Bone Dice. Owner: `faction.grey-company`. | The company dice for the evening game. |
| `wo.silverdell.camp-tankard` | **Camp Mug.** Pickup (`tankard_wood`): Mug. Owner: `faction.grey-company`. | Left by the fire after the evening meal. |
| `wo.silverdell.camp-whetstone` | **Whetstone.** Pickup (`file_rasp`): Whetstone. Owner: `faction.grey-company`. | A soldier sharpens his sword by the fire every night. |
| `wo.silverdell.camp-letter` | **Letter Home.** Pickup (`letter_sealed`): Letter Home. Owner: `faction.grey-company`. | A veteran's letter home, written and never sent. |
| `wo.silverdell.camp-arrows` | **Arrows.** Pickup (`rope_coil`): Arrows. Owner: `faction.grey-company`. | Fresh-fletched arrows set to dry by the tent. |
| `wo.silverdell.elsa-roots` | **Roots on a Cloth.** Pickup (`roots_on_cloth`): Bundle of Dried Herbs. Owner: `faction.greenwardens` (Elsa Reed). | Elsa Reed sets out roots to dry on a cloth by her herb sacks. |
| `wo.silverdell.elsa-remedy-basket` | **Elsa's Remedy Basket.** Container (`basket_lidded`): Bundle of Dried Herbs ×2, Antidote (Lesser). Owner: `faction.greenwardens` (Elsa Reed). | Elsa Reed's remedies, packed so she can leave in a hurry if the Ashen come. |
| `wo.silverdell.broken-cart-sack` | **Spilled Cart Sack.** Container (`sack_slumped`): Scraps of Food, Rope. | The carter left the broken cart and what it carried when the axle split. |
| `wo.silverdell.lost-waterskin` | **Lost Waterskin.** Pickup (`waterskin`): Waterskin. | Dropped by a traveler on the Ravensmoor road. |
| `wo.silverdell.signpost-copper` | **Dropped Copper.** Pickup (`coin_copper`): 5 cp. | A traveler dropped it reading the signpost. |

## Chapel_StWendel

| ID | What | Why |
|---|---|---|
| `wo.chapel.offering-box` | **Offering Box.** Container (`coin_box`): 85 cp. Owner: `faction.church` (Father Tobin, for the chapel). Lock: simple. | Alms for the families of the men killed in the blast, kept locked by the door. |
| `wo.chapel.font-holy-water` | **Flask of Holy Water.** Pickup (`bottle_clear`): Holy Water. Owner: `faction.church`. | Father Tobin fills flasks at the font to bless the injured; this one is ready for the next. |
| `wo.chapel.tinderbox` | **Tinderbox.** Pickup (`pouch_cloth`): Flint and Steel. Owner: `faction.church`. | Kept by the firewood to light the chapel stove and the candles. |
| `wo.chapel.cot-tin-cup` | **Miner's Tin Cup.** Pickup (`mug_pewter`): Tin Cup. Owner: `faction.deepdelve-compact` (the injured miners). | An injured miner's cup, set by his cot so he can reach it. |
| `wo.chapel.injured-miner-satchel` | **Injured Miner's Satchel.** Container (`satchel`): Letter Home, Scraps of Food, 12 cp. Owner: `faction.deepdelve-compact` (the injured miners). | A wounded miner was carried in with his satchel; his letter home is still unsent. |
| `wo.chapel.linen-basket` | **Linen Basket.** Container (`basket_lidded`): Linen Bandages ×2, Soap. Owner: `faction.church`. | The lay sister keeps clean bandages and soap here for the infirmary. |
| `wo.chapel.cot-bandages` | **Linen Bandages.** Pickup (`pouch_cloth`): Linen Bandages. Owner: `faction.church`. | A roll set out by the basin for the next change of dressings. |
| `wo.chapel.feverfew-bundle` | **Bundle of Feverfew.** Pickup (`herb_bundle`): Bundle of Dried Herbs. Owner: `faction.church`. | Goodwife Pike sends herbs for the fevers; this bundle is waiting to be steeped. |
| `wo.chapel.aisle-copper` | **Dropped Copper.** Pickup (`coin_copper`): 3 cp. | Fell from a mourner's purse in the aisle; nobody has noticed it. |
| `wo.chapel.miner-pipe` | **Clay Pipe.** Pickup (`coin_copper`): Clay Pipe. Owner: `faction.deepdelve-compact` (the injured miners). | An injured miner's pipe; Father Tobin will not let him smoke it indoors. |
| `wo.chapel.miners-pack` | **Miner's Pack.** Container (`backpack`): Rations, Flint and Steel, 20 cp. Owner: `faction.deepdelve-compact` (the injured miners). | A miner's pack, brought in with him from the mine gate. |
| `wo.chapel.cot-luck-token` | **Saint's Token.** Pickup (`pouch_cloth`): Saint's Token. Owner: `faction.deepdelve-compact` (the injured miners). | A miner's luck token, hung on his cot by his wife. |
| `wo.chapel.candle-stub` | **Candle Stub.** Pickup (`candle_dish_clay`): Candle. Owner: `faction.church`. | One of the night candles kept burning between the cots. |
| `wo.chapel.tobin-coffer` | **Father Tobin's Coffer.** Container (`coin_box`): 1st-rank Scroll (bless), 140 cp. Owner: `individual.father-tobin`. Lock: simple. | Father Tobin keeps his small savings and a blessing scroll by his desk, locked against the crowds in the infirmary. |
| `wo.chapel.rosemary-sprig` | **Sprig of Rosemary.** Pickup (`herb_bundle`): Bundle of Dried Herbs. Owner: `faction.church`. | Mourners lay rosemary before the altar for the dead. |
| `wo.chapel.vestry-cupboard` | **Vestry Cupboard.** Container (`shelf_unit`): Candle ×3, Holy Water. Owner: `faction.church`. | The chapel's candles and blessed water, kept in the cupboard by the prayer board. |
| `wo.chapel.mourners-coins` | **Coins for the Dead.** Pickup (`coin_pile_mixed`): 14 cp. Owner: `faction.church`. | Mourners leave coins on the pew for prayers for the men under the hill. |
| `wo.chapel.carved-pick` | **Carved Wooden Pick.** Pickup (`book_small`): Religious Symbol (Wooden). Owner: `faction.church`. | A miner carved St. Wendel's pick and left it in the apse as a thank-offering for coming up alive. |

## Road_BurntMill

| ID | What | Why |
|---|---|---|
| `wo.burnt-mill.toll-strongbox` | **Toll Strongbox.** Container (`strongbox_iron`): Stolen Trinkets ×2, 700 cp. Lock: simple. | Holloway's band locks the tolls they take from carts on the road in this box by the stream. |
| `wo.burnt-mill.taken-cart-load` | **Taken Cart's Load.** Container (`crate_large`): Rations ×2, Clothing (Ordinary). | The band took this cart on the Ravensmoor road; part of the carter's load is still aboard. |
| `wo.burnt-mill.deserter-pack` | **Deserter's Pack.** Container (`backpack`): Rations, Flint and Steel, 35 cp. | One of Holloway's deserters sleeps by the fire with his pack for a pillow. |
| `wo.burnt-mill.holloway-tent-chest` | **Sergeant's Tent Chest.** Container (`chest_wood`): Antidote (Lesser), Whetstone, 150 cp. | Holloway keeps her share and the band's few medicines at the mouth of her tent. |
| `wo.burnt-mill.scorched-crate` | **Scorched Crate.** Container (`crate_small`): Scrap Iron, Bag of Nails. | What is left of the miller's stores after the fire; only the iron survived. |
| `wo.burnt-mill.millers-strongbox` | **Miller's Strongbox.** Container (`strongbox_iron`): 260 cp. Lock: poor. | The miller's box was buried when the roof came down, and no one ever dug it out. |
| `wo.burnt-mill.shrine-box` | **Wayside Shrine Box.** Container (`coin_box`): 30 cp. Owner: `faction.church` (the wayside shrine (Church)). | Travelers drop a coin in the shrine box for a safe road. |
| `wo.burnt-mill.barricade-sack` | **Lookout's Sack.** Container (`sack_tied`): Scraps of Food, Bone Dice, 8 cp. | The band's lookout at the north barricade passes the watch with bread and dice. |
| `wo.burnt-mill.toll-purse` | **Road Toll Purse.** Pickup (`purse_open`): 60 cp. | Today's take from the road, not yet locked away. |
| `wo.burnt-mill.deserter-tin-cup` | **Deserter's Tin Cup.** Pickup (`mug_pewter`): Tin Cup. | An old soldier's cup, rinsed and left by his bedroll. |
| `wo.burnt-mill.axe-whetstone` | **Whetstone.** Pickup (`file_rasp`): Whetstone. | Used on the felling axe that cuts the band's firewood. |
| `wo.burnt-mill.cart-copper` | **Dropped Copper.** Pickup (`coin_copper`): 7 cp. | Fell from the carter's purse when the band stopped his cart. |
| `wo.burnt-mill.carters-pipe` | **Carter's Pipe.** Pickup (`coin_copper`): Clay Pipe. | The carter lost his pipe when he was pulled from his seat. |
| `wo.burnt-mill.fallen-turnips` | **Spilled Food.** Pickup (`basket_open`): Scraps of Food. | Fell from the taken cart when the band dragged it off the road. |
| `wo.burnt-mill.shrine-candle` | **Votive Candle.** Pickup (`candle_dish_clay`): Candle. Owner: `faction.church` (the wayside shrine (Church)). | A traveler's candle for the saint of the road, left unlit. |
| `wo.burnt-mill.roadside-waterskin` | **Dropped Waterskin.** Pickup (`waterskin`): Waterskin. | A carter ran from the band and dropped his waterskin by the fence. |
| `wo.burnt-mill.oak-herbs` | **Bundle of Wild Herbs.** Pickup (`herb_bundle`): Bundle of Dried Herbs. | A herb-gatherer from Silverdell cut these by the oak and fled when the band came up the road. |
| `wo.burnt-mill.charred-coins` | **Charred Coins.** Pickup (`coin_heap_copper`): 18 cp. | The miller's loose change, blackened in the fire that gave the mill its name. |
| `wo.burnt-mill.millers-lantern` | **Miller's Lantern.** Pickup (`lantern_iron`): Lantern (Hooded). | The miller's lantern, scorched but whole, in the ashes by the door. |
| `wo.burnt-mill.fishing-tackle` | **Fishing Tackle.** Pickup (`rope_coil`): Fishing Tackle. | The deserters fish the mill stream when the road is quiet. |
| `wo.burnt-mill.deserter-token` | **Saint's Token.** Pickup (`pouch_cloth`): Saint's Token. | An old soldier's token from the war, dropped near the mill. |
| `wo.burnt-mill.torn-purse` | **Torn Purse.** Pickup (`pouch_cloth`): 22 cp. | A carter's purse, torn off in the struggle and missed by the band. |
| `wo.burnt-mill.spent-arrows` | **Spent Arrows.** Pickup (`rope_coil`): Arrows. | The band's archer shoots at the fallen log for practice and does not always fetch the arrows. |
| `wo.burnt-mill.lookout-pouch` | **Lookout's Pouch.** Pickup (`pouch_cloth`): 12 cp. | The lookout's own coin, dropped in the grass behind the barricade. |

## Mine_UpperWorkings

| ID | What | Why |
|---|---|---|
| `wo.mine-upper.shift-strongbox` | **Shift Pay Strongbox.** Container (`strongbox_iron`): Chalk, 800 cp. Lock: average (key `item.shift-strongbox-key`). | The week's wages for the deep gallery crew, locked in the shift box at the mouth of the mine and never paid out; the key was lost in the deep gallery. |
| `wo.mine-upper.entrance-lamp-oil` | **Lamp-Oil Flask.** Pickup (`flask_stoneware`): Oil. | The lamp boy kept a flask by the entrance lamp to top it up. |
| `wo.mine-upper.spare-lamp-chest` | **Spare Lamp Chest.** Container (`chest_wood`): Lantern (Hooded), Candle ×2. | Spare lamps and candles from Old Hamm's lamp room, sent down for the crews to take as they went in. |
| `wo.mine-upper.gate-crew-tools` | **Gate Crew's Tool Crate.** Container (`crate_open`): Crowbar, Piton. | The crew that shored the entrance gallery left their bar and spikes by the hand cart. |
| `wo.mine-upper.corridor-candle` | **Candle Stub.** Pickup (`candle_dish_clay`): Candle. | Set on a prop footing to light the track, and still standing after the blast. |
| `wo.mine-upper.cutters-chisel` | **Cutter's Chisel.** Pickup (`chisel`): Tool (Short). | Dropped by a cutter running for daylight past the rockfall. |
| `wo.mine-upper.lucky-charm` | **Lucky Silver Charm.** Pickup (`coin_silver`): Lucky Silver Charm. | A miner bought it in the market for luck and lost it in the dark. |
| `wo.mine-upper.cutters-satchel` | **Cutter's Satchel.** Container (`satchel`): Work Gloves, Scraps of Food, 15 cp. | A cutter dropped his satchel when his mates pulled him clear of the west collapse. |
| `wo.mine-upper.chamber-tin-cup` | **Miner's Tin Cup.** Pickup (`mug_pewter`): Tin Cup. | Knocked off a cart in the blast and rolled against the wall. |
| `wo.mine-upper.chamber-copper` | **Scattered Coins.** Pickup (`coin_heap_copper`): 12 cp. | A miner's pay, scattered when the wrecked cart overturned. |
| `wo.mine-upper.rat-gnawed-pouch` | **Rat-Gnawed Pouch.** Pickup (`pouch_cloth`): 9 cp. | The rats dragged this purse toward their nest by the east collapse. |
| `wo.mine-upper.splintered-crate` | **Splintered Crate.** Container (`crate_small`): Torch, Rations. | A hand-cart load of stores for the north crews, thrown off by the blast. |
| `wo.mine-upper.prop-setters-sack` | **Prop-Setter's Sack.** Container (`sack_tied`): Bag of Nails, Hammer. | The prop-setters were shoring the north passage when the blast came; their nails and hammer are still here. |
| `wo.mine-upper.north-torch` | **Spare Torch.** Pickup (`torch_unlit`): Torch. | Dropped by the miners as they fell back north to the dead end. |
| `wo.mine-upper.north-candle` | **Candle End.** Pickup (`candle_dish_clay`): Candle. | The trapped crew burned their candles one at a time; this one went out on the way in. |
| `wo.mine-upper.crew-snap-basket` | **The Crew's Snap Basket.** Container (`basket_lidded`): Scraps of Food ×2, Waterskin. | The trapped crew pooled their food here and rationed it while they waited to be dug out. |
| `wo.mine-upper.miners-hidden-tin` | **A Miner's Hidden Tin.** Container (`jar_clay_lidded`): Silver Chunk. | A cutter pocketed a little silver ore at a time and hid the lump in a tin behind the props; he did not get out to fetch it. |
| `wo.mine-upper.bunk-tin-cup` | **Miner's Tin Cup.** Pickup (`mug_pewter`): Tin Cup. | A trapped miner's cup, set on the rock he slept against. |
| `wo.mine-upper.letter-home` | **Letter Home.** Pickup (`letter_sealed`): Letter Home. | A trapped miner wrote to his family by the last candle, in case no one came. |
| `wo.mine-upper.crew-luck-token` | **Saint's Token.** Pickup (`pouch_cloth`): Saint's Token. | The trapped crew hung their tokens on a prop and prayed; one fell. |
| `wo.mine-upper.crew-pewter-mug` | **Pewter Mug.** Pickup (`mug_pewter`): Mug. | Passed from hand to hand when the water ran short. |
| `wo.mine-upper.south-crust` | **Rat-Gnawed Crust.** Pickup (`loaf_round`): Scraps of Food. | Dropped by the muckers as they hurried south; the rats found it first. |
| `wo.mine-upper.mucker-store-crate` | **Mucker's Store Crate.** Container (`crate_small`): Rations, Candle ×2. | The muckers kept a crate of stores at the south end; it is all that fed the man trapped here. |
| `wo.mine-upper.south-lamp-oil` | **Lamp Oil.** Pickup (`flask_stoneware`): Oil. | The south crew's last flask of lamp oil. |
| `wo.mine-upper.muckers-dice` | **Bone Dice.** Pickup (`coin_copper`): Bone Dice. | The muckers diced away their breaks at the south end. |
| `wo.mine-upper.night-shift-strongbox` | **Night-Shift Strongbox.** Container (`strongbox_iron`): 180 cp. Lock: simple. | The night shift's tally box for the south workings, locked by the shift boss and left when the roof fell. |
| `wo.mine-upper.banner-whistle` | **Signal Whistle.** Pickup (`pouch_cloth`): Signal Whistle. | A saboteur's whistle for calling the crew, dropped in the dark of the east tunnel. |
| `wo.mine-upper.saboteur-potion` | **Tucked-Away Potion.** Pickup (`potion_round_red`): Healing Potion (Minor). | A saboteur hid a healing draught in his bedroll so the others would not drink it. |
| `wo.mine-upper.saboteur-purse` | **Saboteur's Purse.** Pickup (`purse_open`): 45 cp. | Part of the coin the Banners were paid in advance, left by the bottles. |
| `wo.mine-upper.saboteur-pack` | **Saboteur's Pack.** Container (`backpack`): Stolen Trinkets, Flint and Steel, 60 cp. | A Hollow Banner's pack, with things he stole from the miners' camp before the blast. |
| `wo.mine-upper.banner-cache-key` | **Notched Iron Key.** Pickup (`padlock_key`): Notched Iron Key. | The saboteurs carried a key to their sergeant's strongbox in the Deep Works; this one fell when they cleared out. |
| `wo.mine-upper.saboteurs-stores` | **Saboteurs' Stores.** Container (`crate_large`): Rations, Rope, Torch. | Supplies the saboteurs brought up from below while covering their tracks. |

## Mine_DeepWorks

| ID | What | Why |
|---|---|---|
| `wo.mine-deep.pump-crew-toolbox` | **Pump Crew's Toolbox.** Container (`crate_open`): Hammer, Bag of Nails, Scrap Iron. | The pump crew kept their tools at the shaft foot to mend the pumps that kept the galleries dry. |
| `wo.mine-deep.pump-mans-lantern` | **Pump Man's Lantern.** Pickup (`lantern_iron`): Lantern (Hooded). | The pump man left his lantern at the landing when he ran for the ladder. |
| `wo.mine-deep.pump-mans-pipe` | **Pump Man's Pipe.** Pickup (`coin_copper`): Clay Pipe. | Set on the hand cart during a smoke and never collected. |
| `wo.mine-deep.shaft-landing-crate` | **Shaft Landing Crate.** Container (`crate_small`): Rope, Candle ×2. | Rope and candles for the crews going down into the flooded galleries. |
| `wo.mine-deep.floating-waterskin` | **Waterskin.** Pickup (`waterskin`): Waterskin. | Washed against the wall when the galleries flooded. |
| `wo.mine-deep.gallery-copper` | **Dropped Copper.** Pickup (`coin_copper`): 9 cp. | Fell from a Banner's pocket on his rounds of the gallery. |
| `wo.mine-deep.gallery-luck-token` | **Saint's Token.** Pickup (`pouch_cloth`): Saint's Token. | A pump man's token, lost when the water rose. |
| `wo.mine-deep.pump-mans-tin-cup` | **Pump Man's Tin Cup.** Pickup (`mug_pewter`): Tin Cup. | Hung on a shoring nail by the pump man and knocked down by the flood. |
| `wo.mine-deep.sump-spares-crate` | **Sump Crew's Crate.** Container (`crate_small`): Scrap Iron, Bag of Nails. | Pump spares for the sump, kept above the waterline by the east shoring. |
| `wo.mine-deep.corridor-charm` | **Lucky Silver Charm.** Pickup (`coin_silver`): Lucky Silver Charm. | A Banner took it off a miner, found it was not silver, and threw it away. |
| `wo.mine-deep.corridor-copper` | **Dropped Copper.** Pickup (`coin_copper`): 6 cp. | Dropped by the crew hauling stores to the hideout. |
| `wo.mine-deep.banner-bedroll-pack` | **Cutthroat's Pack.** Container (`backpack`): Stolen Trinkets, Flint and Steel, 30 cp. | One of Vettel's cutthroats keeps what he has stolen on the road in his pack. |
| `wo.mine-deep.banner-dice` | **Bone Dice.** Pickup (`coin_copper`): Bone Dice. | The trapped crew dice for the last of the food. |
| `wo.mine-deep.banner-whetstone` | **Whetstone.** Pickup (`file_rasp`): Whetstone. | The cutthroats keep their blades sharp while they wait for a way out. |
| `wo.mine-deep.vettels-kit-bag` | **Vettel's Kit Bag.** Container (`satchel`): Healer's Toolkit, Linen Bandages. | Vettel kept the crew's field kit herself, the way she did in the Second Foot. |
| `wo.mine-deep.banner-food-stores` | **Banner Food Stores.** Container (`crate_large`): Rations, Scraps of Food. | The last of the crew's food, rationed since the blast closed the old shaft. |
| `wo.mine-deep.escape-gear-sack` | **Escape Gear Sack.** Container (`sack_slumped`): Grappling Hook, Rope. | The crew tried to climb out by the old shaft and gave up; the hook and rope are packed away again. |
| `wo.mine-deep.sergeants-strongbox` | **Sergeant's Strongbox.** Container (`strongbox_iron`): Stolen Trinkets ×2, 1st-rank Scroll (force barrage), 900 cp. Lock: average (key `item.banner-cache-key`). | Vettel locks the crew's road plunder in her own strongbox; each Banner on the job carried a key. |
| `wo.mine-deep.road-toll-purse` | **Purse of Road Tolls.** Pickup (`purse_open`): 140 cp. | Tolls the crew took on the Ravensmoor road before the job, not yet split. |
| `wo.mine-deep.vettels-potion` | **Vettel's Potion.** Pickup (`potion_round_amber`): Healing Potion (Minor). | Vettel hid one healing draught in the corner behind her strongbox, for herself. |
| `wo.mine-deep.hideout-tin-cup` | **Tin Cup.** Pickup (`mug_pewter`): Tin Cup. | A cup taken from the miners' camp before the job. |
| `wo.mine-deep.hideout-lamp-oil` | **Lamp Oil.** Pickup (`flask_stoneware`): Oil. | Kept by the hideout lantern; the crew are running low. |
| `wo.mine-deep.paymaster-coin-box` | **Paymaster's Coin Box.** Container (`coin_box`): 200 cp. Lock: simple. | The paymaster kept small coin for the crew's pay beside his ledger table. |
| `wo.mine-deep.paymaster-ink` | **Ink and Paper.** Pickup (`book_small`): Writing Set (Extra Ink and Paper). | The paymaster's spare ink and paper for keeping his ledger. |
| `wo.mine-deep.evidence-candle` | **Candle Stub.** Pickup (`candle_dish_clay`): Candle. | A spare for the candle the paymaster wrote by. |
| `wo.mine-deep.passage-candle` | **Candle Stub.** Pickup (`candle_dish_clay`): Candle. | Set down by the scout on his way to the crack. |
| `wo.mine-deep.scouts-pack` | **Scout's Pack.** Container (`satchel`): Antidote (Lesser), Torch, 25 cp. | Vettel sent a scout down the crack to look for a way out; he left his pack at the top and did not come back for it. |
| `wo.mine-deep.scouts-chalk` | **Scout's Chalk.** Pickup (`chisel`): Chalk. | The scout chalked his way to the crack and dropped the stick at the edge. |

## Mine_Breach

| ID | What | Why |
|---|---|---|
| `wo.mine-breach.miners-lamp` | **Miner's Lamp.** Pickup (`lantern_iron`): Lantern (Hooded). | A deep gallery lamp that fell through the crack when the floor split. |
| `wo.mine-breach.blast-thrown-crate` | **Blast-Thrown Crate.** Container (`crate_small`): Torch ×2, Oil. | A supply crate from the deep gallery above, thrown down the crack by the blast. |
| `wo.mine-breach.hall-candle` | **Candle Stub.** Pickup (`candle_dish_clay`): Candle. | Someone came this far with a candle, set it down and did not pick it up again. |
| `wo.mine-breach.sealed-niche-jar` | **Sealed Niche Jar.** Container (`jar_clay_lidded`): 150 cp. | A sealed jar in the warden's alcove, full of tarnished coins of a stamp no one in the vale knows; they are worth their silver. |
| `wo.mine-breach.wandering-miners-satchel` | **Miner's Satchel.** Container (`satchel`): Letter Home, Scraps of Food, 18 cp. | A miner who climbed down after the blast, looking for his mates, set his satchel down here. |
| `wo.mine-breach.lucky-charm` | **Lucky Silver Charm.** Pickup (`coin_silver`): Lucky Silver Charm. | Dropped by the same lost miner, or another like him. |
| `wo.mine-breach.frosted-tin-cup` | **Frost-Rimed Tin Cup.** Pickup (`mug_pewter`): Tin Cup. | A miner's cup, rimed with a frost that should not form this deep. |
| `wo.mine-breach.frost-cracked-mug` | **Frost-Cracked Mug.** Pickup (`mug_pewter`): Mug. | Carried down from the gallery and dropped by the cartouche. |
| `wo.mine-breach.bent-lamp-hook` | **Bent Lamp Hook.** Pickup (`spikes_bundle`): Scrap Iron. | A lamp bracket from the deep gallery, twisted in the blast and thrown down here. |
| `wo.mine-breach.rat-hoard` | **Touched Rats' Hoard.** Pickup (`coin_heap_copper`): 16 cp. | The Touched rats still hoard bright things the way ordinary rats do. |
| `wo.mine-breach.banner-scouts-pack` | **Banner Scout's Pack.** Container (`backpack`): Thieves' Toolkit, 40 cp. | The scout Vettel sent down the crack got this far before something found him. |
| `wo.mine-breach.chalk-arrows` | **Dropped Chalk.** Pickup (`chisel`): Chalk. | Someone chalked arrows on the pillars to find the way back, then stopped. |
| `wo.mine-breach.passage-token` | **Saint's Token.** Pickup (`pouch_cloth`): Saint's Token. | A miner's luck token, dropped where the ward stones begin. |
| `wo.mine-breach.lost-tinderbox` | **Tinderbox.** Pickup (`pouch_cloth`): Flint and Steel. | Dropped by the Banner scout as he went on toward the far hall. |
| `wo.mine-breach.tally-strongbox` | **Cracked Tally Box.** Container (`strongbox_iron`): 220 cp. Lock: poor. | The deep gallery's tally box fell through the crack and slid into the far hall; it is dented but still locked. |
| `wo.mine-breach.sleepers-bundle` | **Sleeper's Bundle.** Container (`sack_slumped`): Scraps of Food, Flint and Steel, 22 cp. | A miner who came down after the blast fell into the quiet sleep here and was carried out without his bundle. |
| `wo.mine-breach.far-hall-waterskin` | **Waterskin.** Pickup (`waterskin`): Waterskin. | Left by the lost miner when the cold grew too much. |
| `wo.mine-breach.far-hall-whetstone` | **Whetstone.** Pickup (`file_rasp`): Whetstone. | The Banner scout's whetstone, the last thing of his that anyone will find. |
| `wo.mine-breach.ring-coin` | **Tarnished Ring-Coin.** Pickup (`coin_silver`): 25 cp. | A coin of no stamp anyone in the vale knows, ringed like the floor; worth its silver. |
| `wo.mine-breach.stoppered-vial` | **Stoppered Vial.** Pickup (`potion_round_amber`): Healing Potion (Minor). | A healing draught from the deep gallery's medicine bag, which split open when something dragged it this far. |
| `wo.mine-breach.gallery-medicine-bag` | **Gallery Medicine Bag.** Container (`satchel`): Healing Potion (Lesser), 1st-rank Scroll (heal), Linen Bandages. | The deep gallery crew's medicine bag, with a scroll Father Tobin blessed for them; it fell through the crack and something dragged it to the far corner. |
| `wo.mine-breach.frost-rimed-sack` | **Frost-Rimed Sack.** Container (`sack_tied`): Scraps of Food ×2, Rations. | The Touched rats dragged the deep gallery's food sack into the farthest corner. |

## New items (draft text)

Plain gear, level 0, one grid cell. Prices are our own (these everyday things have no Archives entry). Text is draft for the owner to edit.

| ID | Name | Price | Bulk | Text |
|---|---|---|---|---|
| `item.tin-cup` | Tin Cup | 1 cp | - | A dented tin cup with a wire handle, the kind every miner carries on his belt. Somebody scratched his initials into the base. |
| `item.nails` | Bag of Nails | 2 cp | L | A small cloth bag of square-cut iron nails, a few of them bent. A smith sells them by the handful. |
| `item.scrap-iron` | Scrap Iron | 3 cp | L | Offcuts, broken hoops and a bent bracket, saved for the forge. Worth a few coppers to any smith. |
| `item.dried-herbs` | Bundle of Dried Herbs | 2 cp | - | Feverfew, yarrow and sage tied with thread and hung to dry. Good for a tea, a poultice or a sickroom that needs to smell better. |
| `item.stolen-trinkets` | Stolen Trinkets | 100 cp | - | A twist of cloth holding a brooch, two silver buckles and a plain ring. None of it belonged to whoever had it last. |
| `item.food-scraps` | Scraps of Food | 1 cp | - | A heel of bread, a rind of cheese and a wrinkled apple. Not a meal, but better than nothing. |
| `item.clay-pipe` | Clay Pipe | 2 cp | - | A short clay pipe, its bowl black from use. The stem has been bitten nearly through. |
| `item.lucky-charm` | Lucky Silver Charm | 1 cp | - | A cheap pewter charm sold in the Diggings market as lucky silver. It is not silver, and it did not bring much luck. |
| `item.linen-bandages` | Linen Bandages | 1 cp | - | A roll of boiled linen strips, cut from old sheets for the sickroom. |
| `item.shift-strongbox-key` | Shift Strongbox Key | 0 cp | - | A small brass key on a loop of leather, stamped with the Compact's pick. It opens the shift strongbox at the mouth of the Upper Workings. |
| `item.banner-cache-key` | Notched Iron Key | 0 cp | - | A plain iron key with a notch filed in the bow, carried by the Hollow Banner crew. It opens their sergeant's strongbox in the Deep Works. |

## Key trails

1. **The shift strongbox.** `item.shift-strongbox-key` lies on the track of the escape tunnel in the opening (`wo.opening.shift-strongbox-key`), dropped by the deep gallery's shift boss. It opens the **Shift Pay Strongbox** at the mouth of the Upper Workings (`wo.mine-upper.shift-strongbox`, average lock, 8 gp of unpaid wages). Without the key: Thievery against an average lock, or Knock.
2. **The sergeant's strongbox.** `item.banner-cache-key` (the Notched Iron Key) lies in the saboteurs' working in the Upper Workings (`wo.mine-upper.banner-cache-key`). It opens **Vettel's strongbox** in the Deep Works hideout (`wo.mine-deep.sergeants-strongbox`, average lock: road plunder, a force barrage scroll and 9 gp).

## Owners to add

No individual ID exists yet for these people, so their things carry a faction ID for now. If DD-5 needs per-person owners, add `individual.*` entries and swap them in.

| Person | Faction used | Objects |
|---|---|---|
| the mine camp cook | `faction.deepdelve-compact` | `wo.opening.mess-tent-crate` |
| the mine camp | `faction.deepdelve-compact` | `wo.opening.mess-tent-loaf` |
| the miner by the fire | `faction.deepdelve-compact` | `wo.opening.campfire-tin-cup` |
| the mine crews | `faction.deepdelve-compact` | `wo.opening.tool-rack-whetstone` |
| the ore carter | `faction.deepdelve-compact` | `wo.opening.ore-wagon-toolbox` |
| Nell Hesketh | `faction.free-lords` | `wo.silverdell.hesketh-stock-crate`, `wo.silverdell.hesketh-candles` |
| J. Pratt | `faction.free-lords` | `wo.silverdell.pratt-strongbox` |
| a market stallholder | `faction.free-lords` | `wo.silverdell.market-change` |
| Fenwick Tully | `faction.free-lords` | `wo.silverdell.peddlers-charm` |
| Fennick | `faction.free-lords` | `wo.silverdell.fennick-flask`, `wo.silverdell.fennick-reagent-crate` |
| the prospector | `faction.free-lords` | `wo.silverdell.prospector-waterskin`, `wo.silverdell.prospector-coffer` |
| Jem Tarrow | `faction.free-lords` | `wo.silverdell.tarrow-trinket`, `wo.silverdell.tarrow-pawn-chest` |
| Lark | `faction.free-lords` | `wo.silverdell.lark-stash` |
| the dead miner's kin | `faction.deepdelve-compact` | `wo.silverdell.shack-footlocker` |
| a Diggings miner | `faction.deepdelve-compact` | `wo.silverdell.shack-tin-cup`, `wo.silverdell.shack-pipe`, `wo.silverdell.washing-line-shirt` |
| Durgan Ironvein | `faction.deepdelve-compact` | `wo.silverdell.smith-whetstone`, `wo.silverdell.smith-nails`, `wo.silverdell.smith-nail-crate` |
| Barnaby Crook | `faction.free-lords` | `wo.silverdell.lucky-coin`, `wo.silverdell.lucky-pipe`, `wo.silverdell.lucky-dice`, `wo.silverdell.lucky-cheese`, `wo.silverdell.lucky-mug`, `wo.silverdell.lucky-pantry`, `wo.silverdell.lucky-strongbox` |
| Ludo Brack | `faction.free-lords` | `wo.silverdell.assay-copper`, `wo.silverdell.assay-desk` |
| the miner's family | `faction.deepdelve-compact` | `wo.silverdell.gate-snap-loaf` |
| Old Hamm | `faction.deepdelve-compact` | `wo.silverdell.lamp-room-oil`, `wo.silverdell.lamp-room-shelf`, `wo.silverdell.hamm-pipe`, `wo.silverdell.hamm-chest` |
| Hettie Larch | `faction.free-lords` | `wo.silverdell.hettie-pennies`, `wo.silverdell.larch-laundry-basket`, `wo.silverdell.larch-soap` |
| the Old Dell gardener | `faction.free-lords` | `wo.silverdell.garden-gloves` |
| Hester Coombs | `faction.deepdelve-compact` | `wo.silverdell.coombs-cupboard` |
| Pip Coombs | `faction.deepdelve-compact` | `wo.silverdell.pips-whistle` |
| Will Thatcher | `faction.free-lords` | `wo.silverdell.thatcher-tool-crate`, `wo.silverdell.thatcher-egg-money`, `wo.silverdell.thatcher-lunch` |
| Gerta Stone | `faction.deepdelve-compact` | `wo.silverdell.gerta-chest` |
| the miller | `faction.free-lords` | `wo.silverdell.mill-meal` |
| Brother Osgood | `faction.church` | `wo.silverdell.osgood-satchel` |
| Elsa Reed | `faction.greenwardens` | `wo.silverdell.elsa-roots`, `wo.silverdell.elsa-remedy-basket` |
| the injured miners | `faction.deepdelve-compact` | `wo.chapel.cot-tin-cup`, `wo.chapel.injured-miner-satchel`, `wo.chapel.miner-pipe`, `wo.chapel.miners-pack`, `wo.chapel.cot-luck-token` |

Sergeant Ada Moss's guards' things use `individual.elinor-thorne` (they are the manor's).

## Wealth

Worked out with a script (not kept in the repo). Prices are item `priceCopper` at full value; 100 cp = 1 gp. **Sold gear brings half**, so the spendable gain from selling is lower than these figures for both columns alike.

**(a) A release-1 playthrough today, fighting everything and taking every reward: about 560 gp.**
- Creature loot (every creature's `loot` at full price plus `lootCopper`, every non-test encounter, enemies only): **444.8 gp**. Most of it is the gear of Harrow (C1, 124.4 gp), Vettel's hideout (114.8), the night-before raiders (81.8), Holloway's band (53.2) and the two cutthroat pairs (35 each). Left out: the test encounters, Wren's M7 fight (only on the sell-to-Blackwood path) and Harrow's place in the night-before roster (only one captain ever fights).
- Existing chests and caches in the story scenes: **0 gp**. The only `LockedContainer`/`HiddenSpot` with contents are in the test scene's cellar; the Deep Works evidence strongbox gives story items through dialogue (the raven silver is priced 0).
- Rewards: Lady Thorne's purse in M2 (15 gp), S1 (20 gp), S4 (20 gp) and M7 given to Lady Thorne with solid or strong proof (60 gp): **115 gp**. Other paths change this: Vane's M4 bribe +50, S2 blackmail +50 or Penn's cut +30, and M7 pays 20 to 400 gp by patron and proof.

**(b) Placed by DD-4: 196.66 gp** (35% of (a)). Of that, 75.19 gp sits in owned places (homes, shops, the chapel, the manor, the Grey Company camp) and only comes with stealing; the unowned part, free to take, is 121.47 gp (22% of (a)). The biggest finds: Vettel's strongbox (15 gp with its scroll), the toll strongbox at the Burnt Mill (9 gp), the shift strongbox (8 gp), the lump of silver in the trapped miners' gallery (10 gp), the Breach medicine bag (16 gp) and Penn's money-changing box (7 gp, owned).

## Set dressing (DD-7)

**Draft for the world-building chat.** Vignettes are small clusters of props placed with a reason (who lives or works there), plus wear on the ground and walls. The data lives in `Assets/_Project/Data/Dressing/dressing.<scene>.json`; the editor places it (Crpg > World > Place Set Dressing). Pure looks: no colliders and no NavMesh change. Each vignette centre keeps 3 m from ways out, spawns, doors and routine spots, 1.5 m from every world object above and 4 m from other vignettes.

### Opening_Deepdelve

| ID | Name | Why | Pieces |
|---|---|---|---|
| `vignette.opening.mess-cook-fire` | Mess cook's fire | The camp cook works outside the mess tent so the smoke stays out of the canvas: pot on the tripod, wood stacked, water to hand. | tripod_pot, coal_heap, firewood_stack, barrel, bucket, ladle_iron |
| `vignette.opening.tent-laundry` | Washing behind the tents | Miners' shirts dry on a line strung behind the tents, out of the dust from the track. | washing_posts, washing_shirt, washing_sheet, washing_trousers, basket_open |
| `vignette.opening.fireside-seats` | Off-shift seats | Off-shift miners sit near the fire on whatever is to hand; a crate serves as the table for a mug and a heel of cheese. | stool ×2, crate_small, tankard_wood, cheese_wedge, backpack |
| `vignette.opening.wagon-repair` | Ore wagon repair | The ore wagon's axle is cracked; the carpenter's tools and a spare timber are laid out beside it, waiting for him to find the time. | log, saw, mallet, plane_wood, crate_open, sledge |
| `vignette.opening.shot-firer-kit` | Shot-firer's kit | The shot-firer keeps his powder away from the fire and the tents, with a pail of water beside it the way the Compact rules say. | powder_keg ×2, fuse_coil, mine_crate_small, bucket |
| `vignette.opening.lamp-bench` | Lamp bench | Every lamp that goes down the mine is trimmed and filled at this bench beside the tool rack, and counted back at the shift's end. | work_table, lantern_iron ×2, oil_lamp_clay, barrel, stool |
| `vignette.opening.camp-woodpile` | Camp woodpile | Firewood for the camp is split here at the yard edge, well away from the powder. | firewood_stack, stump, axe_felling, log, basket_open |
| `vignette.opening.ore-sorting` | Ore sorting | Ore is picked over here before it goes in the wagon: good rock in the baskets, waste on the heap. | rubble_medium, rubble_small, basket_open ×2, shovel, pickaxe |
| `vignette.opening.old-working-cache` | Old working cache | The old working was left in a hurry years ago: a crate, a torch and a coil of rope still wait for a crew that never came back. | mine_crate_small, torch_unlit, rope_coil, rubble_small, bucket |
| `vignette.opening.gallery-snap-spot` | Cutters' snap spot | The gallery cutters eat where the air is best, on a crate by the wall, picks laid down beside them. | mine_crate_small, cheese_wedge, tankard_wood, pickaxe, rope_coil, stool |

Wear: 15 patches (path 3, mud 2, ruts 2, puddle 3, moss 2, soot 3).

### Silverdell

| ID | Name | Why | Pieces |
|---|---|---|---|
| `vignette.silverdell.mill-bakehouse` | Mill bakehouse | The baker works the mill ovens: loaves cool on a trestle beside the flour sacks before the morning carry to the market. The stool by the warm wall is where the mill cat sleeps (no cat model yet). | work_table, loaf_round ×2, cooling_rack, sack_tied, sack_slumped, stool |
| `vignette.silverdell.thatcher-hens` | Thatchers' hen corner | The Thatchers keep hens by their west wall; the egg money in the jar by the door comes from here. A crate stands in for the coop, with grain and a water dish (no hen or coop model yet). | hen_coop, sack_seeds, basket_open, bucket, bowl_wood |
| `vignette.silverdell.larch-doorstep` | Larch child's step | Hettie Larch's youngest plays on the step while her mother takes in washing: the wooden horse on its cord, the rag doll and the hoop, and a basket of windfall apples. | stool, bowl_clay, basket_open, apples_three, toy_horse, toy_rag_doll, toy_hoop |
| `vignette.silverdell.corvin-shrine` | St. Corvin's shrine | Inside the lychgate, where the bearers set the coffin down: St. Corvin's stone shrine with his key, and the stubs of the candles the families leave. | graveyard_shrine, candle_dish_clay |
| `vignette.silverdell.long-cottage-step` | Mending on the step | Whoever lives in the long cottage sits out on the front step to mend in the light; the rain barrel catches what runs off the roof. | stool, broom, basket_lidded, barrel, bucket |
| `vignette.silverdell.chapel-yard-tools` | Chapel yard tools | Behind the chapel, where the burials are dug: the spade, rope and lantern of whoever keeps the chapel yard, out of sight of the mourners. | tools_rack, shovel, rope_coil, bucket, lantern_iron |
| `vignette.silverdell.coombs-side-door` | Coombs's side door | The Coombs house is a miner's house: the foreman's spare pick and lamp wait by the side door, his flask on the stool, ready for the first shift. | pickaxe, lantern_iron, stool, waterskin, bucket |
| `vignette.silverdell.tithe-cart` | Tithe cart on the green | Farmers bring the tithe in by cart and wait on the green for the steward's count: sacks half off-loaded, hay for the ox. | cart, sack_tied ×2, hay_bale, pitchfork |
| `vignette.silverdell.elsa-drying-frame` | Elsa's drying frame | Elsa Reed dries her roots and leaves in the open beside her hut; the little cauldron is for the brews she sells to people who can't pay the chapel. | drying_rack, herbs_hanging, basket_open, stool, mortar_pestle, cauldron_small |
| `vignette.silverdell.field-edge` | Gleaners' baskets | Where the fields meet the cottages, the day's pickings wait in baskets with a hoe dropped beside them. | hoe, basket_open, carrots_bunch, sack_slumped, cabbage ×2 |
| `vignette.silverdell.tavern-stable-corner` | Tavern stable corner | Riders who stop at the Lucky Strike tie up at the rail and their horses are fed here, beside the inn's west wall: hay, a trough and the pot-boy's pitchfork. | hay_bale ×2, trough, pitchfork, horseshoe, bucket |
| `vignette.silverdell.race-rinsing` | Rinsing at the race | Old Dell rinses its linen at the head of the mill race, upstream of the wheel; the wet sheets go home in the basket. | basin_stone, basket_lidded, bucket, sack_slumped, pouch_cloth |
| `vignette.silverdell.pike-drying-rack` | Pike's drying rack | Goodwife Pike dries her herbs on a rack behind the stalls, where the afternoon sun reaches; the jars are what she has already ground. | drying_rack, herb_bundle, basket_lidded, crate_small, jar_herbs_glass |
| `vignette.silverdell.tinker-pitch` | Tinker's pitch | A travelling tinker mends pots at the market's south end, away from the stallholders' counters: a stool, his hammer and a heap of dented ironware. | stool, hammer, pot_iron, pan_iron, kettle_copper, sack_tied |
| `vignette.silverdell.market-scraps` | Spoiled greens | Where the stallholders throw what will not sell; the Diggings children pick it over at closing. | crate_open, cabbage, sack_slumped, basket_open, carrots_bunch, apples_three |
| `vignette.silverdell.smithy-back-yard` | Smithy back yard | Ironvein's yard behind the forge: a cart waiting for a new wheel, and the scrap pile that every smith keeps for when iron runs short. | cart_wheel_off, bar_stock, chain_length, hinge_strap, horseshoe, sledge, cart_wheel_loose |
| `vignette.silverdell.diggings-laundry` | Washing between the tents | The prospectors and pawnbroker's people share a line strung between the tents; anything left out overnight is fair game in the Diggings. | washing_posts, washing_shirt, washing_trousers, washing_cloth_red, basket_lidded, bucket |
| `vignette.silverdell.miners-snap` | Miner's lunch on a crate | A miner waiting for the shift bell eats by the track: bread, cheese and a mug on a crate, pick and lamp to hand. | crate_small, loaf_round, cheese_wedge, mug_pewter, pickaxe, lantern_iron |
| `vignette.silverdell.assay-samples` | Ore waiting for the assay | Prospectors leave their samples at the assay house side door in sacks and baskets, each tagged, until Master Brack weighs them. | mine_crate_small, balance_scale, sack_tied ×2, rubble_small, basket_open |
| `vignette.silverdell.tavern-empties` | Tavern empties | The Lucky Strike rolls its empty barrels out the side for the carter; somebody always leaves a tankard on top. | barrel ×2, tankard_wood, crate_open, bottle_wine_green, bottle_wicker |
| `vignette.silverdell.fennimore-freight` | Fennimore freight | House Fennimore's crates wait under the counting-house eaves for the Ravensmoor wagon, roped and tagged. | crate_large, crate_small ×2, parchment_sheet, rope_coil |
| `vignette.silverdell.compact-blunt-picks` | Blunt picks for the smith | The Compact collects worn picks and hammers outside the guildhall each week and sends them to Ironvein's forge for dressing. | mine_crate_small, hammer, pickaxe ×2, sledge, bucket |
| `vignette.silverdell.headframe-ropes` | Headframe ropes | Spare winding rope and the bailing buckets are kept at the foot of the headframe, with timber for the next repair. | rope_coil ×2, bucket ×2, mine_timber_box, lantern_iron |
| `vignette.silverdell.gate-spoil-heap` | Spoil heap | Waste rock barrowed out of the gate is tipped here to be carted away; the shovel and pick are never put back. | rubble_medium, rubble_small, shovel, wheelbarrow_spoil, pickaxe |
| `vignette.silverdell.ore-mule-feed` | Ore mules' feed | The ore carts are pulled to the assay house by mules, which are watered and fed here at the bottom of the track. | trough, hay_bale, bucket, sack_seeds, pitchfork |
| `vignette.silverdell.company-cook-fire` | Company cook fire | The Grey Company's cook keeps his own fire away from the soldiers' one: a pot on the tripod, the woodpile, and a trestle for chopping. | tripod_pot, coal_heap, firewood_stack, work_table, cabbage, carrots_bunch, barrel |
| `vignette.silverdell.company-spear-racks` | Stacked spears | The Company stands its spears in racks by the supply wagon, points up and out of the mud, where the sergeant can count them: spears in their stands under the Company's grey banner. | spear_stand ×2, crate_large, grindstone, bucket, banner_grey_company |
| `vignette.silverdell.company-horse-lines` | Horse lines | The officers' horses are picketed at the camp's north edge with a trough and hay; the farrier's spare shoes hang about. | trough, hay_bale ×2, bucket, horseshoes_pair |
| `vignette.silverdell.company-wash-stand` | Soldiers' wash-stand | Every soldier shaves here before muster: a wash-stand with its mirror, razor and jug, a pail beside it, at the back of the tents. | wash_stand_shaving, bucket, pouch_cloth |
| `vignette.silverdell.broken-cart-load` | Broken cart's load | The broken cart's load, dragged clear of the road to wait for the smith's new wheel; some of the apples did not wait. | crate_small, crate_open, sack_slumped, apples_three ×2 |
| `vignette.silverdell.wayfarers-rest` | Wayfarers' rest | Travellers coming up from Ravensmoor stop at the signpost to rest their feet before the climb into town. | log, mug_pewter, backpack, bedroll, stump |

Wear: 38 patches (path 12, mud 4, straw 4, ruts 4, puddle 4, moss 4, soot 6).

### Chapel_StWendel

| ID | Name | Why | Pieces |
|---|---|---|---|
| `vignette.chapel.sweeping-corner` | Sweeping corner | Father Tobin's mop pail and rags wait in the corner by the door; with the sick laid in the nave the floor is washed twice a day. | bucket, mop_bucket, broom |
| `vignette.chapel.vestry-stock` | Vestry stock | Candles, oil and spare linen kept by the vestry cupboard, so nobody has to go out to the stores at night. | crate_small, candlestick_iron, jar_clay_tall, basket_lidded |
| `vignette.chapel.sick-water` | Water for the sick | Tobin keeps a full jug and a pail by his own stool so he can give the injured a drink without leaving the nave. | jug_stoneware, bucket, basket_open |

Wear: 7 patches (path 2, mud 1, moss 1, soot 3).

### Road_BurntMill

| ID | Name | Why | Pieces |
|---|---|---|---|
| `vignette.burnt-mill.barricade-sentry` | Sentry's post | Whoever has the watch at the barricade sits here with a torch ready to light and a drink to keep awake. | stool, crate_small, tankard_wood, torch_unlit, lantern_iron |
| `vignette.burnt-mill.deserters-laundry` | Deserters' washing | The deserters wash in the mill stream and dry their shirts on a line between the tent and the water; it's the closest thing to drill they still keep. | washing_posts, washing_shirt, washing_trousers, washing_cloth_red, bucket |
| `vignette.burnt-mill.oak-woodcutting` | Woodcutting at the oak | The camp's firewood comes from the deadfall under the oak; a stump serves as the chopping block. | stump, saw, log, firewood_stack, mallet |
| `vignette.burnt-mill.carters-goods` | Carter's goods | What the toll took from the last carter, pulled off his cart and picked over: what wasn't worth carrying is left in the grass. | sack_tied ×2, crate_small, cabbage, basket_open |
| `vignette.burnt-mill.saved-from-fire` | Saved from the fire | What the miller dragged out of the burning mill before he ran: a scorched barrel, a crate and a sack, still sitting where he dropped them. | barrel, crate_small, sack_slumped, rubble_small |
| `vignette.burnt-mill.eel-traps` | Miller's eel traps | The miller set wicker traps off his landing; nobody has emptied them since the fire. | eel_trap ×2, rope_coil, bucket, fish_on_board |
| `vignette.burnt-mill.carters-fire-ring` | Carters' old fire ring | Carters used to stop overnight on this side of the road, before the toll; their stone ring and a sitting log are still here. | campfire_ring, log |
| `vignette.burnt-mill.deserters-spears` | Deserters' spear rack | They deserted the Company but kept its habits: spears stood in a rack beside the road, ready for whoever argues with the toll. | spear_stack, crate_large, bucket, rope_coil |

Wear: 13 patches (ruts 2, path 3, mud 3, puddle 2, soot 2, moss 1).

### Mine_UpperWorkings

| ID | Name | Why | Pieces |
|---|---|---|---|
| `vignette.mine-upper.tally-post` | Shift tally post | The shift boss chalks the tubs on a slate at the adit mouth: every full cart that passes is a mark against a crew's name. | crate_small, slate_tablet, stool, lantern_iron, mug_pewter |
| `vignette.mine-upper.muckers-barrow` | Muckers' barrow | Muckers barrow waste out of the chamber to the track; the hand cart is left where the last load was tipped. | wheelbarrow_spoil, shovel, rubble_small, bucket |
| `vignette.mine-upper.timber-store` | Timber store | Props and wedges for shoring the chamber are stored against the wall, with the saw and mallet to cut them to length. | mine_timber_box, mine_beam, saw, mallet, spikes_bundle |
| `vignette.mine-upper.night-crew-water` | Night crew's water | The night crew keeps a barrel of drinking water in the north chamber; the ladle hangs on the rim. | barrel, ladle_iron, bucket, tankard_wood, stool |
| `vignette.mine-upper.crew-bunks` | Crew bunks | Double shifts mean sleeping underground: bedrolls laid on the driest ground, packs for pillows. | bedroll ×2, backpack, lantern_iron |
| `vignette.mine-upper.muckers-shovels` | Muckers' tools | The south chamber crew stacks its crates and shovels by the passage, ready for the next fall to clear. | mine_crate_stack, shovel ×2, pickaxe, bucket |
| `vignette.mine-upper.saboteurs-supper` | Saboteurs' cold supper | The saboteurs eat cold, with no fire so near their powder: bread and sausage on a crate, a bottle passed round. | crate_small, loaf_round, sausages_string, bottle_wine_green, sack_slumped |
| `vignette.mine-upper.saboteurs-tools` | Saboteurs' tools | What the saboteurs brought to bring the roof down: a sledge, rope and fuse, dropped by an open crate. | crate_open, sledge, rope_coil, fuse_coil |

Wear: 13 patches (ruts 1, mud 5, puddle 3, soot 4).

### Mine_DeepWorks

| ID | Name | Why | Pieces |
|---|---|---|---|
| `vignette.mine-deep.pump-spares` | Pump crew's spares | The pump crew fights the water every shift; spare buckets, rope and a mallet for the pump stays are kept by the cart stop. | crate_small, bucket ×2, rope_coil, mallet |
| `vignette.mine-deep.cage-landing-bench` | Landing bench | Men wait here for their turn up the shaft ladder, lamps out to save oil. | bench, lantern_iron, tankard_wood, pickaxe |
| `vignette.mine-deep.bailing-gear` | Bailing gear | Bailing buckets and a water barrel, left behind when the gallery flooded past what buckets could hold. | barrel, bucket ×2, rope_coil |
| `vignette.mine-deep.sump-props` | Sump-side props | Timbers stacked ready to shore the sump, never used once the water rose. | mine_timber_box, mine_beam, rubble_small, mallet |
| `vignette.mine-deep.pump-mans-perch` | Pump-man's perch | The pump-man sits up out of the wet on a crate by the wall, where he can hear the pump falter. | stool, crate_small, lantern_iron, bucket |
| `vignette.mine-deep.banner-spears` | Hollow Banner spears | The Banner men stand their spears in racks by their stores, near the hideout crates, ready for a fight in the tunnels. | spear_stand, spear_stack, crate_large, grindstone |
| `vignette.mine-deep.scouts-staging` | Scouts' staging | The Banner's scouts kit up here before going down the crack: rope, a lamp and a torch for when the oil runs out. | mine_crate_small, rope_coil, lantern_iron, torch_unlit |
| `vignette.mine-deep.crack-cache` | Miners' cache by the crack | The crew who found the crack left their tools in a crate beside it before they went in. | mine_crate_small, sledge, rubble_small, bucket |

Wear: 12 patches (ruts 1, mud 5, puddle 3, soot 3).

### Mine_Breach

| ID | Name | Why | Pieces |
|---|---|---|---|
| `vignette.mine-breach.blasting-kit` | Blasting crew's leavings | The crew that blew the crack open left their empty kegs and fuse in the rubble and did not come back for them. | powder_keg, fuse_coil, mine_crate_small, bucket, rubble_small |
| `vignette.mine-breach.shoring-brought-in` | Shoring brought in | Timber carried down to shore the crack, stacked and waiting; nobody would go further in to set it. | mine_timber_box, mine_beam, saw, mallet |
| `vignette.mine-breach.fallen-ceiling` | Fallen ceiling | Where the ward failed the hall roof is giving way; the stone that came down lies where it fell. | rubble_medium, rubble_small ×2, rock_b |
| `vignette.mine-breach.lost-miners-tools` | Lost miners' tools | Two miners wandered this far before the cold turned them back; they dropped what slowed them. | pickaxe, lantern_iron, rope_coil, bucket |
| `vignette.mine-breach.scouts-marker` | Scouts' marker | The Banner's scouts marked the way to the inner hall with a crate, a rope and a torch, so the others could follow. | mine_crate_small, torch_unlit, rope_coil, lantern_iron |
| `vignette.mine-breach.scouts-cold-camp` | Scouts' cold camp | The scouts slept here without a fire, a bedroll each and their food on a crate. | bedroll ×2, mine_crate_small, tankard_wood, sack_tied |
| `vignette.mine-breach.frost-split-stone` | Frost-split stone | The cold from the broken ward has split the floor stones here; frost has lifted the slabs out of their beds. | rubble_medium, rubble_small, rock_c, rock_a |
| `vignette.mine-breach.elder-offering-bowls` | Elder offering bowls | Clay bowls and a jar left at the foot of the hall wall by whoever kept this place, so long ago that the rubble has half buried them. | bowl_clay ×2, jar_clay_tall, rubble_small, rock_a |

Wear: 11 patches (mud 2, path 2, puddle 4, soot 2, moss 1).

### Missing models (draft)

These would make the vignettes read better; each is stood in for by an existing prop today. FF-18 imported the r3 builds of most of them (see the Model queue): the toys, hen coop, spears, cooling rack, cart wheels, broom and mop, wheelbarrow, shaving stand, eel traps and campfire ring now stand in their vignettes. The cat, the dog and the hens came with MQ-7 (Meshy, 2026-12-18); the bread oven is built but not yet placed.

- **Cat** (asleep, and sitting): the mill bakehouse stool is where it should be.
- **Dog** (lying): for the Lucky Strike stable corner and the Grey Company horse lines.
- **Hens and a coop**: the Thatchers' hen corner uses an open crate, a grain sack and a water dish.
- **Child's toys** (wooden horse, rag doll, hoop): the Larch doorstep uses a basket of apples and a wooden spoon.
- **Spears** (single, and a spear stack or stand): the Grey Company, the deserters at the Burnt Mill and the Hollow Banner use `tools_rack`.
- **Bread oven** (a domed outdoor oven for the mill bakehouse) and **cooling racks**: the baker uses a work table.
- **Cart wheel** (loose, and a cart with a wheel off): the smithy's cart waiting for repair is a whole cart; the Silverdell kit's cartwheel is not in the Blender sets.
- **Broom and mop**: the chapel sweeping corner and the doorsteps.
- **Wheelbarrow**: the mine spoil heap and the muckers use buckets and a hand cart.
- **Shaving mirror and razor**: the soldiers' wash-stand.
- **Eel trap / fish trap**: the miller's traps use lidded baskets.
- **Campfire ring with ash**: the carters' old fire ring is three rocks and a coal heap.

## Found stories (FF-10)

Ten small stories in the Dell valley with no quest marker, found by looking (docs/world/dell-valley.md section 5). Data: `Data/FoundStories/found.*.json` (built into Silverdell's "Town States" group by Crpg > World > Place Town States, shown and hidden like a town state); text: `Dialogue/Town/Found.yarn`. Each has one thing to click (hover name in bold) that opens its node and sets its flag; the rest of the tie is in people's topics, unlocked by the flag. Pieces are existing clutter, b2 and fence models; no new models.

| ID | Where (x, z) | Click | Shown | What triggers what |
|---|---|---|---|---|
| `found.banner-lookout` | 26, -48 | **A hollow in the gorse** (`Found_BannerLookout`, sets `flag.found-banner-lookout`) | always | Opens Found_BannerLookout: the tally (book.lookout-tally). Wren and Tobs each have a line here (bark.wren.banner-lookout, bark.tobs.banner-lookout). Not proof of who paid them. |
| `found.first-shift-beech` | 64, 41.4 | **Letters cut in a beech** (`Found_FirstShiftBeech`, sets `flag.found-first-shift-beech`) | always | Opens Found_FirstShiftBeech. Bodvar (topic "the beech by the path") gives one quiet line; Hester (topic "Jory's letters on the beech") asks the party to show Pip. |
| `found.fox-earth` | -93, -50 | **A sandy bank** (`Found_FoxEarth`, sets `flag.found-fox-earth`) | always | Opens Found_FoxEarth. Telling Quince Hayward or Nicolas Coldwell (topic "the fox's earth") clears the children (flag.geese-cleared, mem.dell.geese-cleared on each). |
| `found.gully-adit` | 89, 42.6 | **A slate in the fallen adit** (`Found_GullyAdit`, sets `flag.found-copley-slate`) | always | Opens Found_GullyAdit: Copley's slate (book.copley-slate). Old Hamm (topic "Simkin's slate") reads it twice and asks that Father Tobin keep it (topic "Copley's slate", flag.copley-slate-given, Hamm's and Tobin's thanks). Old lead workings, nothing Elder. |
| `found.hoar-stone` | -100.5, 19.6 | **Offerings at the Hoar Stone** (`Found_HoarStone`, sets `flag.found-hoar-stone`) | always | Opens Found_HoarStone: the ribbon (examine.hoar-ribbon). Leaving bread or an apple raises the Greenwardens a little (flag.hoar-offering-left); Brother Kell, once Rook has come, disapproves (topic "the Hoar Stone", mem.brother-kell.hoar-ashamed). |
| `found.lark-den` | -92, -26 | **A hollow under a fallen beech** (`Found_LarkDen`, sets `flag.found-lark-den-seen`) | after flag.found-lark-den | Shown after Lark's topic "her den" (flag.found-lark-den). Opens Found_LarkDen: her page of letters (book.lark-letters). Taking her charm sets mem.lark.den-robbed and she never trusts the party again. |
| `found.lost-dog` | 51.5, 36 | **A small brown dog** (`Found_LostDog`, sets `flag.lost-dog-found`) | until flag.lost-dog-found | Opens Found_LostDog: fetch Old Hamm up to the gate (the favour): flag.lost-dog-found takes down the LOST notice and Hamm remembers it (mem.old-hamm.tinker-kind). Tinker is the Meshy dog (MQ-7), lying on her side by the gate. |
| `found.overturned-cart` | 7.5, -55 | **An overturned cart** (`Found_OverturnedCart`, sets `flag.found-overturned-cart`) | always | Opens Found_OverturnedCart: read the miller's letter (book.merrow-miller-letter, bread prices, Banners on the road). Telling Nicolas Coldwell (topic "the cart in the ditch") earns his thanks (mem.nicolas-coldwell.salt-kind). |
| `found.snare-line` | -110, 9 | **A hidden camp** (`Found_SnareLine`, sets `flag.found-snare-line`) | always | Opens Found_SnareLine: Rafe Cotterill's brass tag. Tell Sergeant Moss (topic "snares in the wood", flag.snares-reported) or keep quiet and tell Rafe (topic "your snares", his trust). |
| `found.survey-stakes` | -40, -44 | **A stake with a paper tag** (`Found_SurveyStakes`, sets `flag.found-survey-stakes`) | until flag.m7-sale-cancelled | Opens Found_SurveyStakes: the tag (examine.survey-tag). Will Thatcher (topic "the stakes in the strips") and Lady Thorne (topic "the surveyor's stakes") react. The stakes are gone once the sale is cancelled and stay if it goes ahead. |

## Interiors (FF-14)

| Room | Door | Keeper | Hours | Why it looks like this (draft) |
|---|---|---|---|---|
| Ironvein Smithy | 42, -3 | durgan-ironvein | 7-18 | Durgan works the forge at the back; bar stock and ingots wait, the coal is in reach of the bellows, a quench trough by the fire. |
| Hesketh's Wares | -11, -7 | nell-hesketh | 8-18 | Nell's stock on shelves and the counter: cloaks, packs, rope, lamps; the scales and the cash box on the counter where she can watch both. |
| Pratt's Supply (back room) | 8.2, -7 | j-pratt | 8-18 | Pratt's stock behind the tool stall: picks and sledges for the miners, rope and spikes, and a jar of powder he shouldn't keep this near a brazier. |
| Pike's Remedies (back room) | 8.2, -10.2 | agna-pike | 8-19 | Agna's still-room: herbs drying over the brazier, the mortar out on the table, roots laid on a cloth, the small cauldron for tinctures. |
| The Assay House | 32, 5 | ludo-brack | 8-17 | Brack's scales at the bench, the crucible and tongs beside them, ingots stacked by weight, his ledgers and the strongbox where he can see it. |
| The Mill Bakehouse | -52, -4 | nicolas-coldwell | 5-14 | Bread cooling on the table before the market, flour sacks from the mill next door, the wood for the oven stacked by the hearth. |
| The Compact Hall | 26, 20.5 | brunna-ironvein | 6-22 | The moot table with the clan chief's chair at its head, the Compact banner, tankards from the last argument and the shift slate. |
| The Guardhouse | -14, 5 | ada-moss | always | Sergeant Moss's watch-house: the rota pinned up, two cots for the night watch, the spears in their rack, a chain and padlock for whoever's drunk. |
| The Chapel Vestry | -18, 26 | father-tobin | 6-22 | Father Tobin's vestry: the parish books on his desk, the vestment chest, the candle stand for the dead, the chalice set out for the morning. |
| St. Wendel's Stores (store room) | -32, 16.5 | lay-sister | 7-20 | The chapel's stores: candles and lamp oil, sacks of meal for the poor box, spare bedding for the cots in the nave. |
| Thorne Manor: the hall | -46, 18.5 | prudence-eastley | 7-21 | Lady Thorne's hall: the long table half bare (the silver is being sold), the Thorne banners either side of the hearth, a sealed letter waiting for a rider. |
| Thorne Manor: the study | in Thorne Manor: the hall |  | always | Her study: letters to Fennimore and to the other Free Lords on the desk, the estate books, the strongbox she no longer needs a key for. |
| Thorne Manor: the kitchen | in Thorne Manor: the hall |  | always | Prudence's kitchen: a plain supper for the household (meat only on feast days now), the pot over the fire, the water fetched. |
| Thorne Manor: private rooms | in Thorne Manor: the hall |  | locked | The family's rooms upstairs stay private (the spec: private rooms locked). |
| The Lucky Strike, upstairs | 21, 10 | barnaby-crook | always | The rooms Barnaby lets: straw beds for travellers, a basin and jug, a chest that locks, someone's pack left by the door. |
| The Larch Home | -9, 23 | hettie-larch | always | Hettie's washing hung indoors to dry, baskets of other folk's linen, a table for the gossip. |
| Thatcher Farmhouse | -31, 32 | will-thatcher | always | The Thatchers: beds for the family and the children, the farm tools by the door, the cheese from Faith's dairy, the seed sack kept dry for spring. |

## Model queue

Owner decision (2026-12-18): feature batches no longer make their own 3D models. A batch that needs a model uses the Blender 2 pieces (`Art/Generated/Blender/b2-*`) or a pack, or places a sized placeholder named `PH_<what>`, and queues the model here. A separate art session builds the queue at the Blender 2 standard into `C:\Users\antho\CRPG-blender-out\r3\` (see `r3\SUMMARY.md`), and each batch build imports what is finished, keeping names, sizes and pivots. Material names are from the Blender 2 library (`CRPG-blender-out\materials\library.json`).

**Imported in FF-18 (build 0.1.8, 2026-12-18):** everything r3 finished. The 12 ground-cover pieces (`gc_*`) replace the old ones in place, on a painted atlas the ground-cover shader now samples and cuts at 0.5, bending by each card's sway colour (moss never sways). The 22 props and banners and MQ-2 to MQ-6, the lychgate and St. Corvin's shrine are Blender 2 pieces in `b2-props` (prefabs in `Prefabs/Blender2/Props`). Where they stand: the lychgate, the five street lamps (`lantern_post`, its panes lit or dark with the light), the Old Dell field gate (`field_gate_hinged`, swinging on its own hinge), the open shutters beside each closed pair, the job board and the memorial's painted board in Silverdell (`Crpg.Editor.R3Placer`); the toys, wash-stand, hen coop, cart with a wheel off and loose wheel, cooling rack, broom, mop bucket, wheelbarrows, eel traps, campfire ring, spear stands and stacks and the Grey Company banner in the vignettes below; St. Corvin's shrine as a new vignette inside the lychgate. Not placed yet: `bread_oven` (the bakehouse yard has no clear spot), the single `spear`, `mop`, `wheelbarrow` (empty), `hollow_banner_hanging` and `hollow_banner_strip` (they need a beam or a tent pole to hang from), and the two shutter leaves (for a swinging shutter later). MQ-1, MQ-7 and MQ-13 were imported from Meshy afterwards (see their rows).

| ID | What | Scene | Size (m, x × y up × z) | Pivot | Materials | Why |
|---|---|---|---|---|---|---|
| MQ-1 (done, MQ import 2026-12-18) | **Done:** the eight Meshy wildlife (r3/meshy, SUMMARY 5) were copied over the old FBX with the same names (the .meta GUIDs and AnimalLife's `Wildlife/<name>` paths hold); `Crpg.Editor.MeshyAnimalImport` points their `M_<name>` / `M_<name>_Wing` materials at painted ones in `Wildlife/Painted`, and AnimalLife keeps those instead of the old vertex-colour material. Left: the folded wings stay visible in flight; the chicken's comb has a thin spike; the squirrel has only a `Tail` part (no `Head`). Was: Wildlife set made by FF-1 in a hurry (`Tools/Blender/Models/wildlife/wildlife.py`): crow, sparrow, owl, chicken, heron, squirrel, fish, frog. Rebuild at the Blender 2 standard; keep the names and the part names `Head`, `WingL`, `WingR` and `Tail`, which the animal code moves. | Silverdell, the roads | about the current FBX sizes: crow 0.46 long, sparrow 0.15, owl 0.4 tall, chicken 0.42, heron 1.0 tall, squirrel 0.4 with tail, fish 0.35, frog 0.1 | feet (base centre) on the ground; fish at body centre | painted feathers and fur (no library match: new painted maps) | Batch-made (FF-1); rough next to the Blender 2 props. Files: `Assets/_Project/Art/Generated/Wildlife/Resources/Wildlife/*.fbx`. |
| MQ-2 (done, FF-18) | House shutters, open: the pair folded back against the wall either side of a 1.0 × 1.2 m window (the closed pair is `house_shutters` in the house-interior kit). | Silverdell | 2.0 × 1.2 × 0.08 | window centre, sill height (same origin as `house_shutters`) | oak_weathered, iron_worn | FF-6 closes the shutters in the rain; today "open" just hides the closed pair. |
| MQ-3 (done, FF-18) | Lantern post with a glass that reads lit or dark: two material slots, one for the glass that the game swaps. | Silverdell | 0.5 × 2.6 × 0.5 | base centre | oak_weathered, iron_worn, brass | FF-6 lets the party put out street lamps; the post's glass doesn't change today, only the light. |
| MQ-4 (done, FF-18) | Field gate, hinged: a five-bar gate with the pivot on the hinge post's axis, so it can swing. | Silverdell (Old Dell fields) | 3.0 × 1.2 × 0.12 | hinge axis at the ground, gate running to +x | oak_weathered, iron_worn | FF-6 swings `wood-fence-gate` on a hinge worked out from its bounds. |
| MQ-5 (done, FF-18) | Job board: a roofed board on two posts with pinned papers. | Silverdell | 1.6 × 2.2 × 0.4 | base centre | oak_weathered, linen | FF-4 built it from three boxes and a fence post. |
| MQ-6 (done, FF-18) | Memorial board, painted: a dark painted board pegged to the cairn. | Silverdell | 0.9 × 1.3 × 0.1 | base centre | oak_weathered | FF-4 built the board as a box (`Memorial Board Paint`). |
| MQ-7 (done, MQ import 2026-12-18) | **Done:** Meshy models (r3/meshy, SUMMARY 5) imported by `Crpg.Editor.MeshyAnimalImport` into `Art/Generated/Meshy/Animals` (prefabs in `Meshy/Animals/Prefabs`, named in data as `meshy-animals/<name>`). The dog is rigged (idle, walk, lie, wag): the three town dogs (and so the FF-6 stray) wear it and walk with its clips; `dog_lying` (held in its lie clip) lies in the tavern stable corner, at the Grey Company horse lines and as Tinker in `found.lost-dog` (no more sack). The cats and hens are static: the bakery cat sits and the chapel cat sleeps (both tethered in their spot), a sleeping cat is on the bakehouse stool, and two hens and a pecking hen are in the Thatchers' hen corner. Left: the dog's lie is on its side with its head up; the hen_pecking texture has a few light seams. Was: Cat (asleep, and sitting), dog (lying, and standing), hen (standing, pecking). | Silverdell, the roads | cat 0.45 long, dog 0.8 long, hen 0.4 | feet on the ground | painted fur and feathers | DD-7 and FF-6 need them (the stray dog that follows is a box stand-in today). r3 skipped them "as asked": the owner says whether they come from Blender or Meshy. |
| MQ-8 | Fresh grave mound: a heaped earth mound with a wooden marker, a little sunken, with spade marks. Replace the six "Fresh Grave" boxes. | Silverdell (graveyard) | 0.9 × 0.3 × 1.9 | base centre | mud_packed, oak_weathered | FF-7's burying and flowered graves sit on flat brown boxes (greybox). |
| MQ-9 | Mourning cloth: a length of black cloth swagged over a door lintel, ends hanging. | Silverdell | 1.4 × 0.8 × 0.1 | top centre (the lintel) | linen (dyed black) | FF-7's mourning state uses only candles; the funeral notice gives black cloth to every household. |

| MQ-10 | Sluice gate: a timber gate in a stone or timber frame across a channel, with a lifting wheel or windlass on top, in two parts so the gate can rise. | Mine_DeepWorks (flooded gallery) | 1.6 × 1.8 × 0.35 | base centre, gate facing +z | timber_dark, iron_worn, wet_stone | FF-16: the party can open it in a fight to flood the floor and put out fire. Today `PH_sluice_gate`, a box of that size. |
| MQ-11 | Toppled and fallen states: a market stall on its side, a dropped lantern with spilt glass, a brazier on its side with spilled coals. | Silverdell, Road_BurntMill, the mine | as the standing pieces (`work_table`, `mine_lantern_post`, `brazier_iron`) | as the standing pieces | as the standing pieces | FF-16 tips the standing model over in code; a proper fallen model would read better. |
| MQ-12 (done, 2026-12-18) | **Done:** r3's `field_gate_wicket` (the leaf) and `field_gate_wicket_posts`, sharing one origin on the hinge axis, copied into `Art/Generated/Blender/b2-props` (git-ignored FBX and maps; laptop-only). `Crpg.Editor.R3Placer.OldDellWicket` (run by the Silverdell rebuild, and by CRPG > Art > Place r3 Pieces in Silverdell on the scene as it is) hangs the pair against the manor wall's east face at (-35.53, 13), running east, and takes the old bot gate out (it stood across the wall's end). The gap there was only the wall-to-fence 0.7 m, with no gate posts, so the pair takes 1.7 m from the yard's picket fence: its first post goes and its first 2 m panel is cut to 1 m, ending at the shutting post. The leaf swings on GateTouch like MQ-4 (pushed open when the leader walks into it, clicked to open or shut); the posts stay put and block. Was: Narrow field gate (a wicket): a three-bar gate for a 1.35 m gap, hinged like MQ-4, with its own pair of posts. | Silverdell (Old Dell fields, -36.7, 13) | 1.35 × 1.1 × 0.1 | hinge axis at the ground, running to +x | oak_weathered, iron_worn | FF-18 put MQ-4's 3 m five-bar gate in the old 1.35 m gap, squeezed to 0.44 of its length; the bars crowd together. |
| MQ-13 (done, MQ import 2026-12-18) | **Done:** the 14 companions imported by `Crpg.Editor.MeshyAnimalImport` (prefabs in `Meshy/Animals/Prefabs`); each `animal-companion.*` has `"model": "meshy-animals/<name>"` and its combatant wears that model instead of a copy of its master (`AnimalCompanionFigure`). Rigged (wolf, bear, lynx, boar, badger, crocodile, horse, drake: Generic; ape: Humanoid) play idle, walk, attack and hit through `FigureAnimator`; the static hawk, bat, snake, scorpion and dromaeosaur are breathed, slid, lunged and flinched by `CreatureMotion` (the bat flaps its `WingL`/`WingR`). Left: the crocodile's mouth is open; the drake has stiff folded wings the rig doesn't move; the horse's attack is a jump and every quadruped's hit is a cower; walks are in place (no root motion); no death clips (the body tips over as before); judge all from the game camera. Was: Animal companions (rigged, Mixamo-style quadruped or bird rigs with idle, walk, attack and hit): wolf, bear, cat (lynx), bird (hawk), boar, badger, ape, bat, snake, crocodile, dromaeosaur, horse, riding drake, scorpion. Characters, so Meshy rather than Blender. | Every fight with a druid or ranger hero | young companions are Small (horse Medium, drake Large) | base centre, facing +z | painted hide and fur | HH-1 (G3): a companion fights beside its master; today its figure is a scaled copy of the master's (the summoned-creature fallback). |
| MQ-14 | Townsfolk the existing Meshy set can't play (owner, 2026-12-18: extras recast from the existing set now, the rest queued here). Characters, so Meshy. (a) A halfling woman in plain working clothes: Nettle Tumblebank (extra 26, wears the human `weaver`). (b) A halfling man in farm or carter's clothes, and the same in a guard's leather and tabard: Quince Hayward (extra 7), the Hobb twins (34) and Wilber Tumblebank (36), who wear the tavern's `innkeeper` and `halfling-cook` today. (c) An older human woman, about 55, plain and dark-clad: Lettice Ashworth (13, wears `weaver`). (d) A woman of the watch in a guard's coat and Thorne green: Sergeant Ada Moss (37, wears `laborer`). (e) Children, human and halfling, 5 to 11: Ned and Bess Thatcher, Poppy Hayward, Lark and Pip Coombs (extras 16 to 19 and 41), on Polytope figures today. | Silverdell | human adult 1.6 to 1.8 tall; halfling about 1.0; children 1.1 to 1.4 | feet (base centre), facing +z | painted cloth and leather, as the Wave 1 townsfolk | Batch 13 question 7. Each extra's row in `Art/Generated/Characters/meshy-characters.json` (`townsfolk`) is the only thing to change when the model lands. |
| MQ-15 | Tattoos and face paint for generated (UMA) heroes (owner, 2026-12-18). Overlay textures on UMA's body and head UV layout: 6 tattoo designs (arm band, forearm sleeve, back and shoulder, neck, face lines, a clan mark) and 6 face paints (war stripes, mask band, ash smear, dots, half face, brow line), each a greyscale mask the generator tints. Textures, not meshes. | Character creation, Hesketh's mirror | UMA HumanMale/HumanFemale 2k UVs | n/a | painted, soft edges | HH-11: the `tattoo.*` and `paint.*` look data exists but is hidden (`notYetShown`); the UMA builder warns on the 8 empty recipes. |
| MQ-16 | Non-human head features as UMA wardrobe slots (owner, 2026-12-18): a cat muzzle and ears (catfolk), a hyena head and muzzle (kholo), a crow beak (tengu), a frog head and mouth (reedfolk), snouts for kobold and lizardfolk, a rat muzzle and ears (ratfolk), tusks (orc), leshy growth (leaves, bark, roots, fungus), webbed hands and feet (reedfolk), and fur, spotted fur, scale and feather overlays for head and body. The exact list per ancestry is each `appearance.*.json` `notYetShown`. Rigged to UMA's head bones so face sliders still move them. | Every generated hero of those ancestries | sized to UMA heads per ancestry height | head bone | painted, matching the skin swatch tint | HH-9: these ancestries look human today; each profile lists the missing parts in `notYetShown`. |
| MQ-17 | Tails as UMA wardrobe slots (owner, 2026-12-18): cat (catfolk), lizard (lizardfolk, kobold) and rat (ratfolk), each on a short bone chain from the hips so it sways with the idle. | Every generated hero of those ancestries | about 0.6–1.0 m long | hip bone | painted, tinted by skin | HH-9, as MQ-16. |
