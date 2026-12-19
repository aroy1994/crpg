namespace Crpg.Game.Audio
{
    /// <summary>U-6: the audio cues the game asks for itself (areas name their own music and ambience in data).</summary>
    public static class AudioIds
    {
        // Music by situation.
        public const string MusicTownDay = "audio.music.town-day";
        public const string MusicTownDusk = "audio.music.town-dusk";
        public const string MusicTavern = "audio.music.lucky-strike";
        public const string MusicMine = "audio.music.mine";
        public const string MusicBreach = "audio.music.breach";
        public const string MusicCombat = "audio.music.combat";
        public const string MusicSevereCombat = "audio.music.combat-severe";
        public const string MusicDream = "audio.music.dream";
        public const string MusicTitle = "audio.music.title";
        public const string MusicVictory = "audio.music.victory";

        // Effects.
        public const string WeaponHit = "audio.sfx.weapon-hit";
        public const string WeaponCriticalHit = "audio.sfx.weapon-critical";
        public const string WeaponMiss = "audio.sfx.weapon-miss";
        public const string ShieldBlock = "audio.sfx.shield-block";
        public const string BowShot = "audio.sfx.bow-shot";
        public const string SpellCast = "audio.sfx.spell-cast";
        public const string Heal = "audio.sfx.heal";
        public const string Fall = "audio.sfx.body-fall";
        public const string Coins = "audio.sfx.coins";
        public const string UiClick = "audio.sfx.ui-click";
        public const string Door = "audio.sfx.door";
        public const string MarkWhisper = "audio.sfx.mark-whisper";

        // BB-3: footsteps by the ground underfoot (see Footsteps).
        public const string FootstepStone = "audio.sfx.footstep-stone";
        public const string FootstepWood = "audio.sfx.footstep-wood";
        public const string FootstepDirt = "audio.sfx.footstep-dirt";
        public const string FootstepMud = "audio.sfx.footstep-mud";
        public const string FootstepStraw = "audio.sfx.footstep-straw";
        public const string FootstepCobble = "audio.sfx.footstep-cobble";
        public const string FootstepMine = "audio.sfx.footstep-mine";

        // BB-3: what a creature sounds like when it is hit (creature data names its own; people use the grunt).
        public const string CreatureRat = "audio.sfx.creature-rat";
        public const string CreatureCrawler = "audio.sfx.creature-crawler";
        public const string CreatureOoze = "audio.sfx.creature-ooze";
        public const string CreatureGhost = "audio.sfx.creature-ghost";
        public const string CreatureTouched = "audio.sfx.creature-touched";
        public const string CreatureHuman = "audio.sfx.creature-human";

        // BB-3: things that happen in the game.
        public const string QuestUpdated = "audio.sfx.quest-updated";
        public const string QuestDone = "audio.sfx.quest-done";
        public const string LevelUp = "audio.sfx.level-up";
        public const string HeroPoint = "audio.sfx.hero-point";
        public const string Loot = "audio.sfx.loot";
        public const string LibraryAdd = "audio.sfx.library-add";
        public const string Chest = "audio.sfx.chest";

        // DD-11: foley for containers, pickups and searching a body.
        public const string OpenBarrel = "audio.sfx.open-barrel";
        public const string OpenDrawer = "audio.sfx.open-drawer";
        public const string OpenSack = "audio.sfx.open-sack";
        public const string PickupGlass = "audio.sfx.pickup-glass";
        public const string PickupPaper = "audio.sfx.pickup-paper";
        public const string PickupMetal = "audio.sfx.pickup-metal";
        public const string SearchBody = "audio.sfx.search-body";

        // DD-11: place sounds.
        public const string PlaceDogs = "audio.place.dogs";
        public const string PlaceChickens = "audio.place.chickens";
        public const string PlaceBakery = "audio.place.bakery";
        public const string PlaceWind = "audio.place.wind-fells";
        public const string PlaceRain = "audio.place.rain";
        public const string PlaceRainCanvas = "audio.place.rain-canvas";
        public const string PlaceMineDrip = "audio.place.mine-drip";
        public const string Lock = "audio.sfx.lock";
        public const string TrapFound = "audio.sfx.trap-found";
        public const string Rest = "audio.sfx.rest";
        public const string Morning = "audio.sfx.morning";
        public const string DoorOpen = "audio.sfx.door-open";

        // BB-3: the interface.
        public const string UiHover = "audio.sfx.ui-hover";
        public const string UiOpen = "audio.sfx.ui-open";
        public const string UiClose = "audio.sfx.ui-close";
        public const string UiError = "audio.sfx.ui-error";

        // BB-3: loops that sit at a spot in the world (the scene builders place them).
        public const string PlaceForge = "audio.place.forge";
        public const string PlaceFire = "audio.place.fire";
        public const string PlaceTorch = "audio.place.torch";
        public const string PlaceRiver = "audio.place.river";
        public const string PlaceMarket = "audio.place.market";
        public const string PlaceTavernDoor = "audio.place.tavern-door";
        public const string PlaceWardStone = "audio.place.ward-stone";

        // QB-9: more ground underfoot, and the layer of what the walker wears (played with the ground step).
        public const string FootstepGrass = "audio.sfx.footstep-grass";
        public const string FootstepGravel = "audio.sfx.footstep-gravel";
        public const string FootstepLeaves = "audio.sfx.footstep-leaves";
        public const string FootstepWater = "audio.sfx.footstep-water";
        public const string FootstepBoot = "audio.sfx.footstep-boot";
        public const string FootstepCloth = "audio.sfx.footstep-cloth";
        public const string FootstepLeather = "audio.sfx.footstep-leather";
        public const string FootstepArmour = "audio.sfx.footstep-armour";

        // QB-9: foley: gear on the move, sitting down, doors that close, creak or grind, weapons, gems.
        public const string FoleyCloth = "audio.sfx.foley-cloth";
        public const string FoleyLeather = "audio.sfx.foley-leather";
        public const string FoleyArmour = "audio.sfx.foley-armour";
        public const string Sit = "audio.sfx.sit";
        public const string DoorClose = "audio.sfx.door-close";
        public const string DoorStone = "audio.sfx.door-stone";
        public const string DoorCreak = "audio.sfx.door-creak";
        public const string WeaponDraw = "audio.sfx.weapon-draw";
        public const string WeaponSheathe = "audio.sfx.weapon-sheathe";
        public const string PickupGem = "audio.sfx.pickup-gem";

        // QB-9: layers of the soundscape placed by the scene builders (GreyboxBuilder.Sounds.cs).
        public const string PlaceStream = "audio.place.stream";
        public const string PlaceBirds = "audio.place.birds";
        public const string PlaceNightInsects = "audio.place.night-insects";
        public const string PlaceWindGust = "audio.place.wind-gust";
        public const string PlaceTreeCreak = "audio.place.tree-creak";
        public const string PlaceCrows = "audio.place.crows";
        public const string PlaceMineWork = "audio.place.mine-work";

        // QB-9: the music between exploring and fighting, and the stingers that mark the change.
        public const string MusicTension = "audio.music.tension";
        public const string MusicStingCombat = "audio.music.sting-combat";
        public const string MusicStingTension = "audio.music.sting-tension";

        /// <summary>A spell's impact sound by damage type: "audio.sfx.spell-fire", "audio.sfx.spell-cold"…</summary>
        /// Types without a cue of their own (physical damage, bleed) use force's.
        public static string SpellImpact(string damageType) => "audio.sfx.spell-" + (damageType != null && SpellImpactTypes.Contains(damageType) ? damageType : "force");

        /// <summary>The damage types with their own spell impact cue.</summary>
        public static readonly System.Collections.Generic.HashSet<string> SpellImpactTypes = new System.Collections.Generic.HashSet<string>
        {
            "acid", "cold", "electricity", "fire", "force", "mental", "poison", "sonic", "vitality", "void",
        };
    }
}
