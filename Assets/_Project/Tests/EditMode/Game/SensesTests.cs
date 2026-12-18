using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Movement;
using Crpg.Game.Sneaking;
using Crpg.Game.World;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>GG-0: each sense (sight, the view cone, light, weather, hearing by ground and gait) and each awareness state.</summary>
    public class SensesTests
    {
        private static readonly StealthSettingsData Settings = SettingsWithSurfaces();

        private static StealthSettingsData SettingsWithSurfaces()
        {
            var settings = new StealthSettingsData();
            settings.Surfaces.Add(new SurfaceNoiseData { Surface = "mud", HearingFeet = 10 });
            settings.Surfaces.Add(new SurfaceNoiseData { Surface = "cobble", HearingFeet = 35 });
            return settings;
        }

        /// <summary>A watcher at the origin facing +z, a figure at (x, z) feet, walking on dirt in bright light.</summary>
        private static SenseInput At(float x, float z, Gait gait = Gait.Walk)
        {
            return new SenseInput
            {
                Watcher = new GroundPoint(0, 0),
                FacingX = 0,
                FacingZ = 1,
                Vision = Vision.Normal,
                Figure = new GroundPoint(x, z),
                FigureLight = LightLevel.Bright,
                LineOfSight = true,
                Surface = "dirt",
                Gait = gait,
                StepScale = 1,
                Weather = WeatherKind.Clear,
            };
        }

        [Test]
        public void Sight_SeesAheadInRange_NotBeyondIt_NorThroughWalls()
        {
            Assert.AreEqual(Sensed.Seen, Senses.Sense(At(0, 50), Settings));
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(At(0, 70, Gait.Still), Settings));
            var blocked = At(0, 30, Gait.Still);
            blocked.LineOfSight = false;
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(blocked, Settings));
        }

        [Test]
        public void ViewCone_MissesThoseBehind_AndWidensWhenWary()
        {
            var beside = At(30, 5, Gait.Still); // about 80 degrees off its facing
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(beside, Settings));
            beside.Wary = true;
            Assert.AreEqual(Sensed.Seen, Senses.Sense(beside, Settings));
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(At(0, -30, Gait.Still), Settings));
        }

        [Test]
        public void CloseBy_IsNoticedWhicheverWayItFaces_UnlessSneaking()
        {
            Assert.AreEqual(Sensed.Seen, Senses.Sense(At(0, -8, Gait.Still), Settings));
            Assert.AreEqual(Sensed.Heard, Senses.Sense(At(0, -4, Gait.Sneak), Settings));
        }

        [Test]
        public void Light_DimShortensSight_DarknessHidesFromNormalVision_NotDarkvision()
        {
            var dim = At(0, 50, Gait.Still);
            dim.FigureLight = LightLevel.Dim;
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(dim, Settings), "dim light: 60 x 0.75 = 45 ft");
            dim.Vision = Vision.LowLight;
            Assert.AreEqual(Sensed.Seen, Senses.Sense(dim, Settings), "low-light vision sees in dim light");

            var dark = At(0, 20, Gait.Still);
            dark.FigureLight = LightLevel.Darkness;
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(dark, Settings));
            dark.Vision = Vision.Darkvision;
            Assert.AreEqual(Sensed.Seen, Senses.Sense(dark, Settings));
        }

        [Test]
        public void Weather_FogAndRainShortenSight_RainMuffles_NoneUnderARoof()
        {
            var fog = At(0, 30, Gait.Still);
            fog.Weather = WeatherKind.Fog;
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(fog, Settings), "fog: 60 x 0.4 = 24 ft");
            fog.Sheltered = true;
            Assert.AreEqual(Sensed.Seen, Senses.Sense(fog, Settings));

            var rain = At(0, -15);
            Assert.AreEqual(Sensed.Heard, Senses.Sense(rain, Settings), "steps on dirt carry 20 ft");
            rain.Weather = WeatherKind.Rain;
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(rain, Settings), "rain: 20 x 0.6 = 12 ft");
        }

        [Test]
        public void Hearing_ByGround_AndGait()
        {
            var behind = At(0, -25);
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(behind, Settings), "dirt: 20 ft");
            behind.Surface = "cobble";
            Assert.AreEqual(Sensed.Heard, Senses.Sense(behind, Settings), "cobbles: 35 ft");
            behind.Gait = Gait.Sneak;
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(behind, Settings), "sneaking on cobbles: 35 x 0.25");
            behind.Surface = "mud";
            behind.Gait = Gait.Run;
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(behind, Settings), "running in mud: 10 x 1.5");
            Assert.AreEqual(Sensed.Nothing, Senses.Sense(At(0, -12, Gait.Still), Settings), "standing still makes no steps");
        }

        [Test]
        public void Watcher_HeardTwice_Searches_ThenGivesUp_AndStaysWary()
        {
            var watcher = new Watcher(Settings);
            watcher.Look(0, Sign.Heard, new GroundPoint(0, -10));
            Assert.AreEqual(AlertState.Suspicious, watcher.State);
            watcher.Look(3, Sign.Heard, new GroundPoint(0, -12));
            Assert.AreEqual(AlertState.Searching, watcher.State);
            Assert.AreEqual(-12f, watcher.Clue.Value.Z);
            watcher.Look(10, Sign.None, null);
            Assert.AreEqual(AlertState.Searching, watcher.State);
            watcher.Look(3 + Settings.SearchSeconds + 1, Sign.None, null);
            Assert.AreEqual(AlertState.Unaware, watcher.State);
            Assert.IsTrue(watcher.Wary(30));
            Assert.IsFalse(watcher.Wary(30 + Settings.WarySeconds));
        }

        [Test]
        public void Watcher_SuspiciousCalmsDown_SpottedIsAlert_AlertLosesTrackToSearching()
        {
            var watcher = new Watcher(Settings);
            watcher.Look(0, Sign.Heard, null);
            watcher.Look(Settings.SuspiciousSeconds + 1, Sign.None, null);
            Assert.AreEqual(AlertState.Unaware, watcher.State);

            watcher.Look(20, Sign.Glimpsed, new GroundPoint(5, 5));
            Assert.AreEqual(AlertState.Searching, watcher.State);
            watcher.Look(21, Sign.Spotted, new GroundPoint(5, 6));
            Assert.AreEqual(AlertState.Alert, watcher.State);
            watcher.Look(21 + Settings.AlertSeconds + 1, Sign.None, null);
            Assert.AreEqual(AlertState.Searching, watcher.State);
        }

        [Test]
        public void Stealth_SneakerInView_RollsAgainstPerceptionDc()
        {
            var checks = new StealthChecks();
            var perception = StealthChecks.Flat(StandardStatistics.Perception, 5); // DC 15
            var stealth = StealthChecks.Flat("skill.stealth", 7);
            var seen = At(0, 20, Gait.Sneak);

            Assert.AreEqual(Sign.None, checks.Judge("w", "a", seen, Settings, perception, stealth, 0, new ScriptedDiceRoller(10)), "17 beats DC 15: undetected");
            Assert.AreEqual(Sign.Glimpsed, checks.Judge("w", "b", seen, Settings, perception, stealth, 0, new ScriptedDiceRoller(6)), "13 misses: hidden");
            Assert.AreEqual(Sign.Spotted, checks.Judge("w", "c", seen, Settings, perception, stealth, 0, new ScriptedDiceRoller(1)), "a natural 1: observed");
            Assert.AreEqual(Sign.None, checks.Judge("w", "a", seen, Settings, perception, stealth, 0, new ScriptedDiceRoller(1)), "the same stretch keeps its roll");
            Assert.AreEqual(Sign.Spotted, checks.Judge("w", "a", seen, Settings, perception, stealth, 1, new ScriptedDiceRoller(1)), "a new stretch rolls again");
            Assert.AreEqual(Sign.Spotted, checks.Judge("w", "d", At(0, 20), Settings, perception, stealth, 0, new ScriptedDiceRoller(20)), "not sneaking: seen");
        }

        [Test]
        public void Stealth_InDarkness_WatcherNeedsPerceptionAgainstStealthDc()
        {
            var checks = new StealthChecks();
            var perception = StealthChecks.Flat(StandardStatistics.Perception, 5);
            var stealth = StealthChecks.Flat("skill.stealth", 4); // DC 14
            var dark = At(0, 30, Gait.Still);
            dark.FigureLight = LightLevel.Darkness;
            Assert.AreEqual(Sign.None, checks.Judge("w", "a", dark, Settings, perception, stealth, 0, new ScriptedDiceRoller(5)), "10 misses DC 14");
            Assert.AreEqual(Sign.Spotted, checks.Judge("w", "b", dark, Settings, perception, stealth, 0, new ScriptedDiceRoller(12)), "17 finds them");
            dark.Gait = Gait.Sneak;
            Assert.AreEqual(Sign.None, checks.Judge("w", "c", dark, Settings, perception, stealth, 0, new ScriptedDiceRoller(12)), "a sneaker rolls Stealth: 16 beats DC 15");
            Assert.AreEqual(Sign.Glimpsed, checks.Judge("w", "d", dark, Settings, perception, stealth, 0, new ScriptedDiceRoller(1)), "in the dark the worst is hidden");
        }

        [Test]
        public void Settings_InTheData_Check()
        {
            CollectionAssert.IsEmpty(new System.Collections.Generic.List<string>(Settings.Check()));
        }

        [Test]
        public void Routine_CampSleepsAtNight_WithAWatch_AndPatrolsAndEatsByDay()
        {
            var camp = new EncounterRoutineData
            {
                Kind = EncounterRoutineData.Camp, SleepFrom = 22, SleepTo = 6, Watch = 1, Patrollers = 1,
                Patrol = { new[] { 0f, 0f }, new[] { 4f, 0f } }, Fire = new[] { 0f, 1f }, MealHours = { 12 },
            };
            CollectionAssert.IsEmpty(camp.Check());
            Assert.AreEqual(RoutineActivity.Patrol, EncounterRoutines.At(camp, 0, 2), "the watch walks the patrol at night");
            Assert.AreEqual(RoutineActivity.Sleep, EncounterRoutines.At(camp, 1, 2));
            Assert.AreEqual(RoutineActivity.Sleep, EncounterRoutines.At(camp, 2, 23.5));
            Assert.AreEqual(RoutineActivity.Stand, EncounterRoutines.At(camp, 1, 9));
            Assert.AreEqual(RoutineActivity.Eat, EncounterRoutines.At(camp, 1, 12.5));
            Assert.AreEqual(RoutineActivity.Patrol, EncounterRoutines.At(camp, 0, 12.5), "the patrol keeps walking at meals");
            Assert.AreEqual(RoutineActivity.Wander, EncounterRoutines.At(new EncounterRoutineData { Kind = EncounterRoutineData.Wander }, 0, 3));
            Assert.AreEqual(RoutineActivity.Stand, EncounterRoutines.At(null, 0, 3));
            Assert.IsNotEmpty(new EncounterRoutineData { Kind = "nap" }.Check());
            Assert.IsNotEmpty(new EncounterRoutineData { Kind = EncounterRoutineData.Camp, Patrollers = 1 }.Check(), "a patrol needs points");
        }

        [Test]
        public void Sleeper_WakesOnPerceptionMinus4_AgainstStealthDcOrNoise()
        {
            var checks = new StealthChecks();
            var perception = StealthChecks.Flat(StandardStatistics.Perception, 5);
            var stealth = StealthChecks.Flat("skill.stealth", 6); // DC 16
            var sneak = At(0, 3, Gait.Sneak); // 3 ft off: inside even a sneaker's hearing
            // 15 + 5 - 4 = 16 meets DC 16; 14 doesn't.
            Assert.IsTrue(checks.Wakes("w", "a", sneak, Settings, perception, stealth, 0, new ScriptedDiceRoller(15)));
            Assert.IsFalse(checks.Wakes("w", "b", sneak, Settings, perception, stealth, 0, new ScriptedDiceRoller(14)));
            // Walking (not quiet): the noise DC 10, so 9 + 5 - 4 = 10 wakes.
            Assert.IsTrue(checks.Wakes("w", "c", At(0, 10, Gait.Walk), Settings, perception, stealth, 0, new ScriptedDiceRoller(9)));
            Assert.IsFalse(checks.Wakes("w", "d", At(0, 200, Gait.Run), Settings, perception, stealth, 0, new ScriptedDiceRoller(20)), "out of hearing: no roll");
            Assert.AreEqual(5, EncounterRoutines.WakeDc(Settings, Gait.Run, 16));
            Assert.IsTrue(EncounterRoutines.InSpan(23, 22, 6) && EncounterRoutines.InSpan(2, 22, 6) && !EncounterRoutines.InSpan(12, 22, 6) && !EncounterRoutines.InSpan(5, 0, 0));
        }

        [Test]
        public void Watcher_SignsThatKeepComingIntoASearch_PinTheFigureDown()
        {
            var watcher = new Watcher(Settings);
            watcher.Look(0, Sign.Glimpsed, new GroundPoint(5, 5));
            Assert.AreEqual(AlertState.Searching, watcher.State);
            watcher.Look(1, Sign.Heard, null);
            Assert.AreEqual(AlertState.Searching, watcher.State);
            watcher.Look(Settings.PinDownSeconds + 0.5, Sign.Heard, null);
            Assert.AreEqual(AlertState.Alert, watcher.State);
        }
    }
}
