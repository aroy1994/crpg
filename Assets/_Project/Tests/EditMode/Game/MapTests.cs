using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Maps;
using Crpg.Game.Party;
using Crpg.Game.Settings;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// BB-6: the map's plain parts: world-to-map positions, the edge marker's placing, which objective is followed and
    /// where it is, the "Objective markers" option, the map data itself, and the ink-and-parchment drawing.
    /// </summary>
    public class MapTests
    {
        private const string MainQuest = "quest.unwritten-door";
        private const string SideQuest = "quest.test-missing-patrol";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static PartyState Party()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            return party;
        }

        [TearDown]
        public void RestoreDefaults() => GameplayOptions.Apply(new GameplayOptionsData());

        // ---- World positions and map positions ----

        [Test]
        public void Projection_PutsNorthAtTheTop_AndEastOnTheRight()
        {
            var map = new MapProjection(-60f, -40f, 60f, 40f);
            Assert.AreEqual((0f, 0f), map.ToMap(-60f, 40f), "the north-west corner is the picture's top-left");
            Assert.AreEqual((1f, 1f), map.ToMap(60f, -40f), "the south-east corner is its bottom-right");
            var (u, v) = map.ToMap(0f, 0f);
            Assert.AreEqual(0.5f, u, 0.0001f);
            Assert.AreEqual(0.5f, v, 0.0001f);
            (u, v) = map.ToMap(30f, 20f);
            Assert.AreEqual(0.75f, u, 0.0001f, "east is right");
            Assert.AreEqual(0.25f, v, 0.0001f, "north is up");
        }

        [Test]
        public void Projection_RoundTrips_AndKnowsWhatItCovers()
        {
            var map = new MapProjection(-5f, -38f, 87f, 26f);
            foreach (var (x, z) in new[] { (-5f, -38f), (12.5f, 3f), (87f, 26f), (40f, -37.9f) })
            {
                var (u, v) = map.ToMap(x, z);
                var (backX, backZ) = map.ToWorld(u, v);
                Assert.AreEqual(x, backX, 0.001f);
                Assert.AreEqual(z, backZ, 0.001f);
                Assert.IsTrue(map.Contains(x, z));
            }

            Assert.IsFalse(map.Contains(88f, 0f));
            Assert.Throws<System.ArgumentException>(() => new MapProjection(0f, 0f, 0f, 10f), "a rectangle with no width is a data mistake");
        }

        [Test]
        public void Projection_PictureKeepsTheRectanglesShape()
        {
            Assert.AreEqual((1024, 683), new MapProjection(-60f, -40f, 60f, 40f).PixelSize(1024), "a wide town");
            Assert.AreEqual((512, 1024), new MapProjection(0f, 0f, 10f, 20f).PixelSize(1024), "a tall one");
            Assert.AreEqual((1024, 16), new MapProjection(0f, 0f, 1000f, 1f).PixelSize(1024), "a corridor still gets a picture");
        }

        [Test]
        public void ClockAngle_IsFromNorthOnAMap_AndFromTheCamerasHeadingOnScreen()
        {
            Assert.AreEqual(0f, MapProjection.ClockAngle(0f, 5f), 0.001f, "north is up");
            Assert.AreEqual(90f, MapProjection.ClockAngle(5f, 0f), 0.001f, "east is right");
            Assert.AreEqual(180f, MapProjection.ClockAngle(0f, -5f), 0.001f);
            Assert.AreEqual(270f, MapProjection.ClockAngle(-5f, 0f), 0.001f);

            // The game camera looks north-east (heading 45): something north-east of the party is straight up the screen.
            Assert.AreEqual(0f, MapProjection.ClockAngle(3f, 3f, 45f), 0.001f);
            Assert.AreEqual(315f, MapProjection.ClockAngle(0f, 5f, 45f), 0.001f, "north is up and to the left, as the compass draws it");
        }

        // ---- The marker at the screen edge ----

        [Test]
        public void EdgeMarker_IsNotShown_WhileTheObjectiveIsOnScreen()
        {
            Assert.IsFalse(EdgeMarker.Place(960f, 540f, false, 1920f, 1080f, 30f, 114f, 30f, 86f).Shown);
            Assert.IsFalse(EdgeMarker.Place(5f, 1075f, false, 1920f, 1080f, 30f, 114f, 30f, 86f).Shown, "in a corner is still on screen");
        }

        [Test]
        public void EdgeMarker_SitsOnTheSideTheObjectiveIsOff_AndPointsAtIt()
        {
            var right = EdgeMarker.Place(4000f, 540f, false, 1920f, 1080f, 30f, 114f, 30f, 86f);
            Assert.IsTrue(right.Shown);
            Assert.AreEqual(1890f, right.X, 0.01f, "the side margin in from the right edge");
            Assert.AreEqual(540f, right.Y, 0.01f);
            Assert.AreEqual(90f, right.Angle, 0.01f, "pointing right");

            var up = EdgeMarker.Place(960f, -2000f, false, 1920f, 1080f, 30f, 114f, 30f, 86f);
            Assert.AreEqual(960f, up.X, 0.01f);
            Assert.AreEqual(114f, up.Y, 0.01f, "below the HUD's top band");
            Assert.AreEqual(0f, up.Angle, 0.01f, "pointing up");

            var down = EdgeMarker.Place(960f, 5000f, false, 1920f, 1080f, 30f, 114f, 30f, 86f);
            Assert.AreEqual(1080f - 86f, down.Y, 0.01f, "above the HUD's bottom band");
            Assert.AreEqual(180f, down.Angle, 0.01f);
        }

        [Test]
        public void EdgeMarker_OffACorner_StaysInsideTheClearRectangle()
        {
            var spot = EdgeMarker.Place(-3000f, -3000f, false, 1920f, 1080f, 30f, 114f, 30f, 86f);
            Assert.IsTrue(spot.Shown);
            Assert.GreaterOrEqual(spot.X, 30f - 0.01f);
            Assert.GreaterOrEqual(spot.Y, 114f - 0.01f);
            Assert.LessOrEqual(spot.X, 1890f + 0.01f);
            Assert.LessOrEqual(spot.Y, 994f + 0.01f);
            Assert.Greater(spot.Angle, 270f, "up and to the left");
            Assert.Less(spot.Angle, 360f);
        }

        [Test]
        public void EdgeMarker_BehindTheCamera_IsShownOnTheOppositeSide()
        {
            // A point behind the camera projects mirrored: "right of centre" there means it is really to the left.
            var spot = EdgeMarker.Place(1200f, 540f, true, 1920f, 1080f, 30f, 114f, 30f, 86f);
            Assert.IsTrue(spot.Shown, "never 'on screen' when it is behind the camera");
            Assert.AreEqual(30f, spot.X, 0.01f);
            Assert.AreEqual(270f, spot.Angle, 0.01f);
        }

        // ---- What is followed ----

        [Test]
        public void WithNoChoice_TheMainQuestIsFollowed_AtItsFirstOpenObjective()
        {
            var party = Party();
            Assert.IsNull(QuestTracker.Current(party.Quests, Registry), "no quests yet");
            party.Quests.Start(SideQuest);
            Assert.AreEqual(SideQuest, QuestTracker.Current(party.Quests, Registry).Quest.Id, "the only quest there is");
            party.Quests.Start(MainQuest);

            var goal = QuestTracker.Current(party.Quests, Registry);
            Assert.AreEqual(MainQuest, goal.Quest.Id, "the main quest wins over a side quest");
            Assert.IsFalse(goal.Chosen);
            Assert.AreEqual(Registry.Get<QuestData>(MainQuest).Stages[0].Objectives[0].Id, goal.Objective.Id);
            Assert.AreEqual(party.Quests.StageOf(MainQuest), goal.StageId);
        }

        [Test]
        public void ThePlayersChoiceWins_UntilThatQuestEnds()
        {
            var party = Party();
            party.Quests.Start(MainQuest);
            party.Quests.Start(SideQuest);
            party.Quests.Track(SideQuest, "find-hiding-place");

            var goal = QuestTracker.Current(party.Quests, Registry);
            Assert.AreEqual(SideQuest, goal.Quest.Id);
            Assert.IsTrue(goal.Chosen);
            Assert.AreEqual("find-hiding-place", goal.Objective.Id, "the objective picked, not the first one");
            Assert.IsTrue(QuestTracker.IsTracked(goal, SideQuest, "find-hiding-place"));
            Assert.IsFalse(QuestTracker.IsTracked(goal, SideQuest, "open-box"));

            // Once the picked objective is done, the quest's next open one is followed.
            party.Quests.CompleteObjective(SideQuest, "find-hiding-place");
            Assert.AreEqual("open-box", QuestTracker.Current(party.Quests, Registry).Objective.Id);

            party.Quests.Complete(SideQuest);
            Assert.AreEqual(MainQuest, QuestTracker.Current(party.Quests, Registry).Quest.Id, "back to the main quest when the chosen one is over");
        }

        [Test]
        public void TheChoice_IsSaved_AndASaveWithoutOneStillLoads()
        {
            var party = Party();
            party.Quests.Start(MainQuest);
            party.Quests.Start(SideQuest);
            Assert.IsNull(party.Quests.Export()["trackedQuest"], "nothing is written until the player chooses");

            party.Quests.Track(SideQuest, "open-box");
            var copy = Party();
            copy.Quests.Import(party.Quests.Export());
            Assert.AreEqual(SideQuest, copy.Quests.TrackedQuest);
            Assert.AreEqual("open-box", copy.Quests.TrackedObjective);

            party.Quests.Track(null);
            copy.Quests.Import(party.Quests.Export());
            Assert.IsNull(copy.Quests.TrackedQuest, "an older save, or one with no choice");
            Assert.IsNull(copy.Quests.TrackedObjective);
        }

        // ---- Where an objective is ----

        private static MapData TestMap(string id, string scene, params MapObjectiveData[] links)
        {
            return new MapData
            {
                Id = id, Name = id, Scene = scene,
                Bounds = new MapBoundsData { XMin = 0f, ZMin = 0f, XMax = 100f, ZMax = 100f },
                Objectives = links.ToList(),
            };
        }

        private static MapObjectiveData Link(string objective, string target, string stage = null) =>
            new MapObjectiveData { Quest = SideQuest, Objective = objective, Target = target, Stage = stage };

        /// <summary>Three scenes in a row: town, then a cellar, then a vault under it.</summary>
        private static MapAtlas ThreeScenes()
        {
            var town = TestMap("map.t-town", "Town", Link("report-to-marsh", "person.marsh"), Link("open-box", "place.far"), Link("open-box", "place.near"));
            town.Places.Add(new MapSpotData { Id = "place.far", Name = "Far", X = 90f, Z = 90f });
            town.Places.Add(new MapSpotData { Id = "place.near", Name = "Near", X = 12f, Z = 10f });
            town.Points.Add(new MapSpotData { Id = "person.marsh", Name = "Sergeant Marsh", X = 40f, Z = 60f });
            town.Exits.Add(new MapExitData { Id = "exit.cellar-door", Name = "Cellar door", X = 5f, Z = 50f, ToScene = "Cellar" });
            town.Exits.Add(new MapExitData { Id = "exit.road", Name = "Road", X = 95f, Z = 50f, ToScene = "Nowhere" });

            var cellar = TestMap("map.t-cellar", "Cellar");
            cellar.Exits.Add(new MapExitData { Id = "exit.up", Name = "Stairs up", X = 1f, Z = 1f, ToScene = "Town" });
            cellar.Exits.Add(new MapExitData { Id = "exit.down", Name = "Trapdoor", X = 30f, Z = 30f, ToScene = "Vault" });

            var vault = TestMap("map.t-vault", "Vault", Link("find-hiding-place", "trigger.hiding-place", "find"), Link("find-hiding-place", "trigger.missing"));
            vault.Points.Add(new MapSpotData { Id = "trigger.hiding-place", Name = "Hiding place", X = 70f, Z = 20f });
            vault.Exits.Add(new MapExitData { Id = "exit.ladder", Name = "Ladder", X = 2f, Z = 2f, ToScene = "Cellar" });
            return new MapAtlas(new[] { vault, town, cellar });
        }

        private static TrackedGoal Follow(PartyState party, string objective)
        {
            party.Quests.Track(SideQuest, objective);
            return QuestTracker.Current(party.Quests, Registry);
        }

        [Test]
        public void AnObjectivesSpot_ComesFromTheMapsLinks_NearestFirst()
        {
            var atlas = ThreeScenes();
            var party = Party();
            party.Quests.Start(SideQuest);
            var goal = Follow(party, "open-box");

            Assert.AreEqual(2, atlas.Pins(goal.Quest, goal.StageId, goal.Objective).Count, "an objective can be in more than one place");
            var guide = atlas.Guide("Town", goal, 10f, 10f);
            Assert.AreEqual("Near", guide.Name);
            Assert.IsFalse(guide.IsExit);
            Assert.AreEqual("Far", atlas.Guide("Town", goal, 80f, 80f).Name, "whichever is nearer to the party");
            Assert.AreEqual("map.t-town", atlas.ForScene("Town").Id);
            Assert.IsNull(atlas.ForScene("Somewhere else"));
        }

        [Test]
        public void AnObjectiveInAnotherScene_PointsAtTheWayOutThatLeadsThere()
        {
            var atlas = ThreeScenes();
            var party = Party();
            party.Quests.Start(SideQuest);

            // The hiding place is in the vault, two scenes from town: go to the cellar door, not the road.
            var goal = Follow(party, "find-hiding-place");
            var fromTown = atlas.Guide("Town", goal, 50f, 50f);
            Assert.IsTrue(fromTown.IsExit);
            Assert.AreEqual("Cellar door", fromTown.Name);
            Assert.AreEqual(5f, fromTown.X);

            var fromCellar = atlas.Guide("Cellar", goal, 0f, 0f);
            Assert.AreEqual("Trapdoor", fromCellar.Name);

            var inVault = atlas.Guide("Vault", goal, 0f, 0f);
            Assert.IsFalse(inVault.IsExit);
            Assert.AreEqual("Hiding place", inVault.Name, "the link whose target isn't in the scene is left out, not an error");
            Assert.AreEqual(1, atlas.Pins(goal.Quest, goal.StageId, goal.Objective).Count);
        }

        [Test]
        public void WithNoLink_OrNoWayThere_NothingIsShown()
        {
            var atlas = ThreeScenes();
            var party = Party();
            party.Quests.Start(SideQuest);

            Assert.IsNull(atlas.Guide("Town", null, 0f, 0f), "nothing followed");
            var goal = Follow(party, "open-box");
            Assert.IsNull(atlas.Guide("Unmapped", goal, 0f, 0f), "a scene with no map has no exits to point at");
            Assert.IsNull(atlas.ExitToward("Town", new HashSet<string> { "Island" }), "no chain of exits gets there");
            Assert.IsNull(atlas.ExitToward("Town", new HashSet<string> { "Town" }), "already there");

            // A link for another stage of the quest doesn't count.
            party.Quests.SetStage(SideQuest, "report");
            var wrongStage = new MapAtlas(new[] { TestMap("map.t-x", "Town", Link("report-to-marsh", "place.x", "find")) });
            wrongStage.Maps[0].Places.Add(new MapSpotData { Id = "place.x", Name = "X", X = 1f, Z = 1f });
            Assert.IsNull(wrongStage.Guide("Town", QuestTracker.Current(party.Quests, Registry), 0f, 0f));
        }

        [Test]
        public void OpenPins_AreTheOpenObjectivesOfActiveQuests()
        {
            var atlas = ThreeScenes();
            var party = Party();
            Assert.AreEqual(0, atlas.OpenPins(party.Quests, Registry).Count);
            party.Quests.Start(SideQuest);

            // Stage "find": open-box (two spots in town) and find-hiding-place (one in the vault).
            Assert.AreEqual(3, atlas.OpenPins(party.Quests, Registry).Count);
            party.Quests.CompleteObjective(SideQuest, "find-hiding-place");
            var pins = atlas.OpenPins(party.Quests, Registry);
            Assert.AreEqual(2, pins.Count, "a finished objective loses its pin");
            Assert.IsTrue(pins.All(p => p.Map.Scene == "Town" && p.Objective.Id == "open-box"));

            // Finishing the stage's last needed objective moves the quest on: the new stage's objective is pinned.
            party.Quests.CompleteObjective(SideQuest, "open-box");
            pins = atlas.OpenPins(party.Quests, Registry);
            Assert.AreEqual(1, pins.Count);
            Assert.AreEqual("Sergeant Marsh", pins[0].Spot.Name);
        }

        // ---- The option ----

        [Test]
        public void ObjectiveMarkers_AreOnByDefault_AndRoundTripThroughTheOptionsFile()
        {
            Assert.IsTrue(new PlayerOptions().Gameplay.ObjectiveMarkers);
            Assert.IsTrue(PlayerOptions.Parse("{}").Gameplay.ObjectiveMarkers, "an options file from before the option existed");
            Assert.IsTrue(PlayerOptions.Parse("{\"gameplay\":{\"hints\":false}}").Gameplay.ObjectiveMarkers);

            var options = new PlayerOptions();
            options.Gameplay.ObjectiveMarkers = false;
            var back = PlayerOptions.Parse(options.ToJson());
            Assert.IsFalse(back.Gameplay.ObjectiveMarkers);

            GameplayOptions.Apply(back.Gameplay);
            Assert.IsFalse(GameplayOptions.ObjectiveMarkers);
            GameplayOptions.Apply(new GameplayOptionsData());
            Assert.IsTrue(GameplayOptions.ObjectiveMarkers);
        }

        // ---- The map data ----

        private static IEnumerable<MapData> Maps => Registry.OfType<MapData>();

        [Test]
        public void EverySceneWithAnArea_HasAMapEntry_AndNoSceneHasTwo()
        {
            // A scene with no picture still has an entry (style "none"), so "no map here" is a decision, not a gap.
            var mapped = Maps.Select(m => m.Scene).ToList();
            CollectionAssert.AllItemsAreUnique(mapped, "one map per scene");
            foreach (var area in Registry.OfType<AreaData>().Where(a => !string.IsNullOrEmpty(a.Scene)))
            {
                CollectionAssert.Contains(mapped, area.Scene, $"{area.Id} is in {area.Scene}, which has no map file in Data/Maps");
            }
        }

        [Test]
        public void TheStoryAreas_GetTheMapsTheTaskAskedFor()
        {
            var atlas = new MapAtlas(Registry);
            Assert.AreEqual(MapData.Render, atlas.ForScene("Silverdell").Style, "the town is rendered");
            Assert.AreEqual(MapData.Render, atlas.ForScene("Road_BurntMill").Style, "so is the road");
            foreach (var level in new[] { "Mine_UpperWorkings", "Mine_DeepWorks", "Mine_Breach" })
            {
                Assert.AreEqual(MapData.Plan, atlas.ForScene(level).Style, $"{level} is a floor plan");
            }

            // Every area of the town is on the town's one map.
            foreach (var id in new[] { "area.silverdell-old-dell", "area.silverdell-diggings", "area.silverdell-outskirts", "area.grey-company-camp" })
            {
                Assert.AreEqual("Silverdell", Registry.Get<AreaData>(id).Scene);
            }

            // The scenes listed as having no map, each with a reason in its description.
            var none = Maps.Where(m => !m.HasPicture).Select(m => m.Scene).OrderBy(s => s).ToList();
            CollectionAssert.AreEqual(new[] { "Chapel_StWendel", "Test_Movement" }, none);
        }

        [Test]
        public void EveryObjectiveLink_NamesARealObjective_AndOnceBaked_ARealSpot()
        {
            foreach (var map in Maps)
            {
                // Before the first bake a map has no spots at all; after it, every link must land on one.
                var baked = map.Places.Count + map.Points.Count + map.Exits.Count > 0;
                foreach (var link in map.Objectives)
                {
                    var quest = Registry.Get<QuestData>(link.Quest);
                    var stages = quest.Stages.Where(s => string.IsNullOrEmpty(link.Stage) || s.Id == link.Stage).ToList();
                    Assert.IsTrue(stages.Any(s => s.Objectives.Any(o => o.Id == link.Objective)),
                        $"{map.Id}: {link.Quest} has no objective \"{link.Objective}\"{(string.IsNullOrEmpty(link.Stage) ? string.Empty : $" in stage \"{link.Stage}\"")}");
                    if (baked)
                    {
                        Assert.IsNotNull(map.Spot(link.Target), $"{map.Id}: {link.Quest} / {link.Objective} points at \"{link.Target}\", which the bake didn't find in {map.Scene}");
                    }
                }
            }
        }

        [Test]
        public void BakedMaps_AreInsideTheirOwnRectangle_AndExitsLeadToMappedScenes()
        {
            var scenes = new HashSet<string>(Maps.Select(m => m.Scene));
            foreach (var map in Maps.Where(m => m.Bounds.IsSet))
            {
                var projection = new MapProjection(map.Bounds);
                foreach (var place in map.Places)
                {
                    Assert.IsTrue(projection.Contains(place.X, place.Z), $"{map.Id}: {place.Id} is off the map");
                }

                foreach (var exit in map.Exits)
                {
                    CollectionAssert.Contains(scenes, exit.ToScene, $"{map.Id}: {exit.Id} leads to a scene with no map entry");
                }
            }
        }

        [Test]
        public void TheMapPictures_StayUnderTheirSizeBudget()
        {
            var folder = Path.Combine(TestContent.DataRoot, "..", "Art", "Maps", "Resources", "Maps");
            if (!Directory.Exists(folder))
            {
                Assert.Pass("No pictures baked yet.");
            }

            var total = Directory.GetFiles(folder, "*.png").Sum(f => new FileInfo(f).Length);
            Assert.Less(total, 4L * 1024L * 1024L, "all the map pictures together (Git LFS budget)");
        }

        [Test]
        public void AMapFile_WithABrokenLinkOrStyle_IsReported()
        {
            var map = TestMap("map.t-bad", "Town", new MapObjectiveData { Quest = SideQuest, Objective = string.Empty, Target = "place.x" });
            map.Style = "sketch";
            map.Places.Add(new MapSpotData { Id = "place.x", Name = "X" });
            map.Points.Add(new MapSpotData { Id = "place.x", Name = "X again" });
            var problems = map.CheckFields().ToList();
            Assert.IsTrue(problems.Any(p => p.Contains("style")));
            Assert.IsTrue(problems.Any(p => p.Contains("listed twice")));
            Assert.IsTrue(problems.Any(p => p.Contains("objective link")));
            Assert.IsEmpty(TestMap("map.t-good", "Town").CheckFields().ToList());
        }

        // ---- Ink on parchment ----

        private static int Brightness(byte[] rgb, int width, int x, int y)
        {
            var i = ((y * width) + x) * 3;
            return rgb[i] + rgb[i + 1] + rgb[i + 2];
        }

        [Test]
        public void ARender_BecomesParchmentWithInkAtItsEdges_DarkerTowardsTheCorners()
        {
            const int width = 96, height = 64;
            var photo = new byte[width * height * 3];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    // Bright ground with one dark building in the middle.
                    var building = x >= 40 && x < 56 && y >= 24 && y < 40;
                    var i = ((y * width) + x) * 3;
                    photo[i] = photo[i + 1] = photo[i + 2] = (byte)(building ? 40 : 200);
                }
            }

            Assert.IsFalse(MapInk.LooksEmpty(photo, width, height));
            var style = new MapInkStyle();
            var map = MapInk.FromRender(photo, width, height, style);
            Assert.AreEqual(photo.Length, map.Length);

            var ground = Brightness(map, width, 30, 32);
            Assert.Greater(map[(((32 * width) + 30) * 3)], map[(((32 * width) + 30) * 3) + 2], "parchment is warm: more red than blue");
            Assert.Less(Brightness(map, width, 48, 32), ground, "the dark building takes the wash");
            Assert.Less(Brightness(map, width, 40, 32), Brightness(map, width, 48, 32), "its outline is inked darker than its inside");
            Assert.Less(Brightness(map, width, 2, 2), ground, "the corners are darker");
            Assert.Less(Brightness(map, width, style.FrameInset, 32), ground, "the ruled frame");
            Assert.IsTrue(map.All(b => b % style.ColourStep == 0 || b == 255), "colours are rounded so the PNG packs well");
        }

        [Test]
        public void AFlatRender_LooksEmpty_SoTheBakeFallsBackToAFloorPlan()
        {
            var flat = Enumerable.Repeat((byte)107, 32 * 32 * 3).ToArray();
            Assert.IsTrue(MapInk.LooksEmpty(flat, 32, 32));
        }

        [Test]
        public void AFloorPlan_HasPaleFloor_DarkerRock_AndAnInkWallBetween()
        {
            const int width = 80, height = 60;
            var mask = new bool[width * height];
            MapInk.FillTriangle(mask, width, height, 20f, 20f, 60f, 20f, 60f, 40f);
            MapInk.FillTriangle(mask, width, height, 20f, 20f, 60f, 40f, 20f, 40f);
            Assert.IsTrue(mask[(30 * width) + 40], "inside the two triangles");
            Assert.IsTrue(mask[(30 * width) + 39] && mask[(29 * width) + 41], "no seam along the edge they share");
            Assert.IsFalse(mask[(10 * width) + 40]);
            Assert.AreEqual(40 * 20, mask.Count(m => m), 45, "about the rectangle's area");

            var plan = MapInk.FromPlan(mask, width, height, new MapInkStyle { VignetteStrength = 0f, FrameInset = 0 });
            var floor = Brightness(plan, width, 40, 30);
            Assert.Less(Brightness(plan, width, 40, 50), floor, "rock is darker than floor");
            Assert.Less(Brightness(plan, width, 40, 41), Brightness(plan, width, 40, 50), "the wall line is the darkest");
        }
    }
}
