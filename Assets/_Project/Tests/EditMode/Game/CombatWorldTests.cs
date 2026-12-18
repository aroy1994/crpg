using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;
using Crpg.Game.World;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>FF-16: weather in a fight (fog, rain, wind) and the things in a fight (barrel, lamp, sluice, stall), by the rules.</summary>
    public class CombatWorldTests
    {
        private const string Fighter = "build.quickstart-fighter";

        private static CombatWorldSettingsData Settings =>
            TestContent.Loaded.Registry.OfType<SettingsData>().Select(s => s.CombatWorld).First(s => s != null);

        private static StrikeAction StrikeWith(Combatant c, string weaponId) => new StrikeAction(c.Weapons.Single(w => w.Id == weaponId));

        private static CombatProp Prop(Encounter encounter, string kind, float x, float z)
        {
            var prop = new CombatProp(new CombatPropData { Id = "prop.test-" + kind, Kind = kind, Name = kind, At = new System.Collections.Generic.List<float> { x, z } }, Settings.Kind(kind), new GroundPoint(x, z));
            encounter.Props.Add(prop);
            return prop;
        }

        private static int Die(Combatant actor, int dc, DegreeOfSuccess wanted)
        {
            var penalty = actor.Creature.Turn.NextAttackPenalty(false);
            var stat = actor.Creature.GetStatistic(AthleticsManeuver.AthleticsSkill, penalty != null ? new[] { penalty } : null);
            return Enumerable.Range(2, 18).Concat(new[] { 20, 1 }).First(d => Check.Resolve(d, stat.Breakdown.Applied, dc).Degree == wanted);
        }

        [Test]
        public void FogAndRain_ConcealDistantCreatures_NotNearOnes_NotUnderARoof()
        {
            var weather = new CombatWeather { Kind = WeatherKind.Fog, Settings = Settings };
            var a = Enemy(0, 0, 0);
            var near = Enemy(0, 25, 1);
            var far = Enemy(0, 40, 2);
            Assert.AreEqual(0, weather.TargetingDc(a, near));
            Assert.AreEqual(5, weather.TargetingDc(a, far), "fog: concealed beyond 30 ft (DC 5 flat check)");
            weather.Kind = WeatherKind.Rain;
            Assert.AreEqual(0, weather.TargetingDc(a, far));
            far.Position = new GroundPoint(0, 70);
            Assert.AreEqual(5, weather.TargetingDc(a, far), "rain: concealed beyond 60 ft");
            weather.Sheltered = true;
            Assert.AreEqual(0, weather.TargetingDc(a, far), "no weather in the mine");
        }

        [Test]
        public void Fog_FlatCheckFails_TheShotGoesAstray()
        {
            var dice = new ScriptedDiceRoller();
            var tobs = Party("build.tobs", 0, 0);
            var enemy = Enemy(0, 40);
            var encounter = StartWithFirstActing(dice, null, tobs, enemy);
            encounter.Weather = new CombatWeather { Kind = WeatherKind.Fog, Settings = Settings };
            dice.Enqueue(2); // flat check 2 vs DC 5
            var outcome = encounter.Perform(StrikeWith(tobs, "item.shortbow"), ActionTarget.For(enemy), out _);
            StringAssert.Contains("can't make out", outcome.Summary);
        }

        [Test]
        public void StrongWind_RangedWeaponsTakeAPenalty_MeleeDoesNot_TorchesGoOut()
        {
            var dice = new ScriptedDiceRoller();
            var tobs = Party("build.tobs", 0, 0);
            var enemy = Enemy(0, 20);
            var encounter = StartWithFirstActing(dice, null, tobs, enemy);
            var still = StrikeWith(tobs, "item.shortbow").Preview(encounter, tobs, enemy).Attack.Modifier;
            encounter.Weather = new CombatWeather { StrongWind = true, Settings = Settings };
            Assert.AreEqual(still - Settings.WindRangedPenalty, StrikeWith(tobs, "item.shortbow").Preview(encounter, tobs, enemy).Attack.Modifier);
            var melee = tobs.Weapons.FirstOrDefault(w => !w.IsRanged);
            if (melee != null)
            {
                var calm = new Encounter(new[] { tobs, enemy }, new FakeTerrain(), dice);
                Assert.AreEqual(new StrikeAction(melee).Preview(calm, tobs, enemy).Attack.Modifier, new StrikeAction(melee).Preview(encounter, tobs, enemy).Attack.Modifier);
            }

            Assert.IsTrue(encounter.Weather.DousesHandheldFlames);
            Assert.IsTrue(new CombatWeather { Kind = WeatherKind.Rain, Settings = Settings }.DousesHandheldFlames);
            Assert.IsFalse(new CombatWeather { Kind = WeatherKind.Fog, Settings = Settings }.DousesHandheldFlames);
        }

        [Test]
        public void Barrel_AthleticsAgainstFortitude_HitsAndPushesAwayFromTheBarrel()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var enemy = Enemy(15, 0, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, enemy);
            var barrel = Prop(encounter, "barrel", 5, 0);
            StringAssert.Contains("% to hit", barrel.Action.Preview(encounter, fighter, enemy));
            var hp = enemy.Creature.HitPoints;
            dice.Enqueue(Die(fighter, enemy.Creature.GetStatistic(Crpg.Rules.Statistics.StandardStatistics.Fortitude).Dc, DegreeOfSuccess.Success), 4);
            var outcome = encounter.Perform(barrel.Action, ActionTarget.For(enemy), out var whyNot);
            Assert.IsNull(whyNot);
            Assert.AreEqual(hp - 4, enemy.Creature.HitPoints, outcome.Summary);
            Assert.AreEqual(20f, enemy.Position.X, 0.01f, "pushed 5 ft straight away from the barrel");
            Assert.IsTrue(barrel.Used);
            Assert.IsNotNull(barrel.Action.WhyNot(encounter, fighter, ActionTarget.For(enemy)), "a barrel rolls once");
        }

        [Test]
        public void Lamp_BurnsWhoIsUnderIt_LeavesBurningGround_TheSluicePutsItOut()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 12);
            var a = Enemy(0, 20, 1);
            var b = Enemy(3, 20, 2);
            var encounter = StartWithFirstActing(dice, null, fighter, a, b);
            var lamp = Prop(encounter, "lamp", 0, 20);
            StringAssert.Contains("catches 2 foes", lamp.Action.Preview(encounter, fighter, null));
            dice.Enqueue(Enumerable.Repeat(3, 40).ToArray()); // low saves, 3s on the damage dice
            var hpA = a.Creature.HitPoints;
            encounter.Perform(lamp.Action, ActionTarget.None, out var whyNot);
            Assert.IsNull(whyNot);
            Assert.Less(a.Creature.HitPoints, hpA, "the burning oil hurts who is under the lamp");
            var fire = encounter.Zones.Single(z => z.Data.TerrainTags.Contains("fire"));
            Assert.IsTrue(fire.Data.Difficult, "burning oil is difficult (and hazardous) ground");
            var sluice = Prop(encounter, "sluice", 0, 25);
            fighter.Position = new GroundPoint(0, 28);
            encounter.Perform(sluice.Action, ActionTarget.None, out whyNot);
            Assert.IsNull(whyNot);
            Assert.IsTrue(fire.IsOver, "the water puts the fire out");
            Assert.IsTrue(encounter.Zones.Any(z => !z.IsOver && z.Data.TerrainTags.Contains("water")));
        }

        [Test]
        public void Ai_UsesAPropThatCatchesFoes_NeverOneThatCatchesItsOwn()
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 12, 0);
            var fighter = Party(Fighter, 0, 20, 1);
            var encounter = StartWithFirstActing(dice, null, enemy, fighter);
            var lamp = Prop(encounter, "lamp", 0, 20);
            var choice = CombatPropRules.ForAi(encounter, enemy);
            Assert.IsNotNull(choice);
            Assert.AreSame(lamp.Action, choice.Value.Action);
            var friend = Enemy(2, 20, 2);
            var withFriend = new Encounter(new[] { enemy, fighter, friend }, new FakeTerrain(), dice);
            withFriend.Props.Add(lamp);
            Assert.IsNull(CombatPropRules.ForAi(withFriend, enemy), "not with its own under the lamp");
        }

        [Test]
        public void Stall_ToppledOnASuccess_BecomesCover()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var enemy = Enemy(0, 30, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, enemy);
            var stall = Prop(encounter, "stall", 0, 4);
            StringAssert.Contains("becomes cover", stall.Action.Preview(encounter, fighter, null));
            dice.Enqueue(Die(fighter, 15, DegreeOfSuccess.Success));
            encounter.Perform(stall.Action, ActionTarget.None, out var whyNot);
            Assert.IsNull(whyNot);
            Assert.IsTrue(stall.Used);
        }

        [Test]
        public void Settings_Check_Clean()
        {
            Assert.That(Settings.Check(), Is.Empty);
            Assert.That(Settings.Kinds.Select(k => k.Id), Is.SupersetOf(new[] { "barrel", "cart", "lamp", "brazier", "stall", "sluice" }));
        }
    }
}
