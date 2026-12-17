using System.Collections.Generic;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Unity.Content;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.Session
{
    /// <summary>
    /// The party for this play session, kept across scene loads (main menu → creation → test scene). Opening the test
    /// scene directly (or from a test) gets a fresh stand-in party each time, so runs don't leak into each other.
    /// Saving and loading replace this later (M3 section 5 / task 4-6).
    /// </summary>
    public static class GameSession
    {
        /// <summary>The M2 test party's companions, who join any new main character in the test scene.</summary>
        public static readonly IReadOnlyList<string> TestCompanionBuildIds = new[] { "build.wren-ashby", "build.tobs", "build.vance" };

        /// <summary>The stand-in main character when the test scene is opened without the menu.</summary>
        public const string TestMainCharacterBuildId = "build.hero";

        /// <summary>The ID the player's own character gets (one per save; builds in the "player" pack).</summary>
        public const string PlayerBuildId = "build.player";

        public const string PlayerPack = "player";

        /// <summary>Starting money: Player Core gives each level-1 character 15 gp; the party pools it.</summary>
        public const int StartingCopperPerMember = 15 * Purse.CopperPerGold;

        private static Scene _testPartyScene;

        public static PartyState Party { get; private set; }

        /// <summary>True when the party is the stand-in test party rather than one made from the menu.</summary>
        public static bool IsTestParty { get; private set; }

        /// <summary>Loot waiting to be picked up after a fight.</summary>
        public static LootPile Loot { get; private set; } = new LootPile();

        /// <summary>DD-3: the title of the loot window: the body or container being searched ("Loot" for the old pile).</summary>
        public static string LootTitle { get; private set; } = "Loot";

        /// <summary>DD-3: the bodies lying in the current area (cleared on leaving it; saved with the scene).</summary>
        public static BodyList Bodies { get; private set; } = new BodyList();

        /// <summary>DD-3: the loot pile to save on its own: null while it is a body's (the body saves it).</summary>
        public static LootPile LooseLoot => System.Linq.Enumerable.Any(Bodies.All, b => b.Pile == Loot) ? null : Loot;

        /// <summary>DD-3: shows this pile in the loot window (a body or a container being searched).</summary>
        public static void OpenPile(LootPile pile, string title)
        {
            Loot = pile ?? new LootPile();
            LootTitle = string.IsNullOrEmpty(title) ? "Loot" : title;
        }

        /// <summary>Where the party and camera go when the scene a save was loaded into starts (taken once).</summary>
        private static Crpg.Game.Saves.SceneState _pendingScene;

        /// <summary>Takes over a loaded save's party and loot; the scene it names loads next.</summary>
        public static void LoadGame(Crpg.Game.Saves.LoadedGame loaded)
        {
            Party = loaded.Party;
            Loot = loaded.Loot ?? new LootPile();
            LootTitle = "Loot";
            Bodies = loaded.Bodies ?? new BodyList();
            IsTestParty = false;
            _pendingScene = loaded.Scene;
        }

        private static string _pendingSpawn;
        private static string _travelTarget;

        /// <summary>
        /// M8a: goes to another scene through an exit. The party (even the test stand-in party) comes along, and
        /// arrives at the SpawnPoint with that id; arriving autosaves (SaveService).
        /// </summary>
        public static void Travel(string scene, string spawnId)
        {
            _pendingSpawn = spawnId;
            _travelTarget = Party != null ? scene : null;
            // DD-3: bodies stay only while the party is in the area (a chest's leftovers in the old pile travel along).
            if (System.Linq.Enumerable.Any(Bodies.All, b => b.Pile == Loot))
            {
                Loot = new LootPile();
                LootTitle = "Loot";
            }

            Bodies = new BodyList();
            RaiseSceneLoading(scene);
            SceneManager.LoadScene(scene);
        }

        /// <summary>V-4: a play scene is about to load (the UI shows the loading screen with a tip).</summary>
        public static event System.Action<string> SceneLoading;

        public static void RaiseSceneLoading(string scene) => SceneLoading?.Invoke(scene);

        /// <summary>B-1: after NewGame, puts the new party on the road into Silverdell.</summary>
        public static void BeginNewGame()
        {
            // P-4 fix 24: the opening's narration has the party climbing "in the last of the light", so a fresh game's
            // clock starts at dusk rather than midnight.
            if (Party != null && Party.Clock.Seconds == 0)
            {
                Party.Clock.Advance(OpeningStartMinutes);
            }

            Travel(SceneNames.NewGameScene, SceneNames.NewGameSpawn);
        }

        /// <summary>P-4 fix 24: a new game begins at 18:40 on day 1 (dusk; see TimeOfDay.DuskStarts).</summary>
        public const int OpeningStartMinutes = (18 * 60) + 40;

        /// <summary>Starts on the Ravensmoor road into Silverdell, skipping the opening (the smoke test).</summary>
        public static void BeginNewGameSkippingOpening() => Travel(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);

        /// <summary>The spawn point the starting scene should put the party at, once; null when not travelling.</summary>
        public static string TakePendingSpawn()
        {
            var spawn = _pendingSpawn;
            _pendingSpawn = null;
            return spawn;
        }

        /// <summary>The saved positions for the scene that's starting, once; null when the scene wasn't loaded from a save.</summary>
        public static Crpg.Game.Saves.SceneState TakePendingScene()
        {
            var scene = _pendingScene;
            _pendingScene = null;
            return scene;
        }

        /// <summary>True while a loaded save's scene is starting (no autosave for arriving).</summary>
        public static bool IsRestoringScene => _pendingScene != null;

        /// <summary>Forgets the current game (tests start the next one from a fresh stand-in party).</summary>
        public static void Clear()
        {
            Party = null;
            IsTestParty = false;
            _pendingScene = null;
            _pendingSpawn = null;
            _travelTarget = null;
            Loot = new LootPile();
            LootTitle = "Loot";
            Bodies = new BodyList();
        }

        /// <summary>Throws away loot nobody picked up (the test scene's Restart).</summary>
        public static void ClearLoot() => Loot = new LootPile();

        /// <summary>
        /// Starts a new game with this main character. T-3: the story starts them alone (companions join in the story);
        /// <paramref name="withTestCompanions"/> brings the three test companions along, as every new game did before.
        /// </summary>
        public static PartyState NewGame(BuildData mainCharacter, bool withTestCompanions = false)
        {
            mainCharacter.Id = PlayerBuildId;
            mainCharacter.Pack = PlayerPack;
            Party = Create(mainCharacter, withTestCompanions);

            // B-8: a new game starts at the difficulty chosen in Options (the stand-in test party stays Normal).
            Party.Difficulty = Crpg.Unity.Settings.OptionsService.Current.Gameplay.Difficulty;

            // P-4 fix 28: tutorial hints start over with each new game.
            Crpg.Unity.Settings.OptionsService.Hints.Reset();
            Crpg.Unity.Settings.OptionsService.Save();
            IsTestParty = false;
            Loot = new LootPile();
            return Party;
        }

        /// <summary>
        /// The party for the scene that's loading: the menu's party, or a fresh test party once per scene load (every
        /// component in the scene asking gets the same one).
        /// </summary>
        public static PartyState PartyForScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (_travelTarget != null && scene.name == _travelTarget)
            {
                // The test party travels with the player rather than being made afresh for the new scene. (The old
                // scene can still ask for the party in the frame the travel starts, so this waits for the target.)
                _travelTarget = null;
                _testPartyScene = scene;
            }

            if (Party == null || (IsTestParty && _testPartyScene != scene))
            {
                _testPartyScene = scene;
                var registry = ContentSource.Registry;
                Party = Create(registry.Get<BuildData>(TestMainCharacterBuildId).Clone(), withTestCompanions: true);
                IsTestParty = true;
                Loot = new LootPile();
            }

            return Party;
        }

        private static PartyState Create(BuildData mainCharacter, bool withTestCompanions)
        {
            var registry = ContentSource.Registry;
            var companions = withTestCompanions ? TestCompanionBuildIds : new string[0];
            var party = new PartyState(registry, StartingCopperPerMember * (1 + companions.Count));
            party.Add(mainCharacter);
            foreach (var id in companions)
            {
                party.Add(registry.Get<BuildData>(id).Clone());
            }

            return party;
        }
    }
}
