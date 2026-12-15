using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Movement;
using Crpg.Game.Settings;
using Crpg.Game.Spells;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// BB-4: which effect a spell shows is decided from its data (damage type, area, attack roll), never from its ID.
    /// (A spell's look doesn't change with level, so there are no level 1 and level 20 cases; rank only changes the
    /// area's size, which is passed straight through.)
    /// </summary>
    public class SpellEffectPlannerTests
    {
        [Test]
        public void EveryDamageType_HasALook_InEveryShape()
        {
            Assert.AreEqual(10, SpellEffectPlanner.SpellDamageTypes.Count);
            foreach (var type in SpellEffectPlanner.SpellDamageTypes)
            {
                var look = SpellEffectPlanner.LookFor(type);
                Assert.AreEqual(type, look.Element, "its own look, not a stand-in");
                foreach (var (area, attack, shape) in new (AreaShape?, bool, SpellEffectShape)[]
                {
                    (null, true, SpellEffectShape.Bolt), (null, false, SpellEffectShape.Ray), (AreaShape.Line, false, SpellEffectShape.Ray),
                    (AreaShape.Cone, false, SpellEffectShape.Cone), (AreaShape.Burst, false, SpellEffectShape.Burst), (AreaShape.Emanation, false, SpellEffectShape.Burst),
                })
                {
                    var plan = SpellEffectPlanner.Plan(type, area, 20f, attack);
                    Assert.AreEqual(shape, plan.Shape, $"{type} {area}");
                    Assert.AreSame(look, plan.Look);
                }
            }

            var motifs = SpellEffectPlanner.SpellDamageTypes.Select(t => SpellEffectPlanner.LookFor(t).Motif).Distinct().Count();
            Assert.AreEqual(10, motifs, "each element behaves its own way, not just a different color");
        }

        [Test]
        public void TheEffectIsSizedToTheSpellsArea()
        {
            var cone = SpellEffectPlanner.Plan(DamageTypes.Fire, AreaShape.Cone, 15f, false);
            Assert.AreEqual(15f, cone.SizeFeet);
            Assert.AreEqual(SpellArea.ConeHalfAngleDegrees, cone.HalfAngleDegrees);
            var line = SpellEffectPlanner.Plan(DamageTypes.Electricity, AreaShape.Line, 60f, false);
            Assert.AreEqual(60f, line.SizeFeet);
            Assert.AreEqual(SpellArea.LineWidthFeet, line.WidthFeet, "a line is as wide as the rules say");
            var burst = SpellEffectPlanner.Plan(DamageTypes.Fire, AreaShape.Burst, 20f, false);
            Assert.AreEqual(20f, burst.SizeFeet);
            Assert.IsFalse(burst.AroundCaster);
            Assert.IsTrue(SpellEffectPlanner.Plan(DamageTypes.Sonic, AreaShape.Emanation, 10f, false).AroundCaster);
            var ray = SpellEffectPlanner.Plan(DamageTypes.Cold, null, 99f, false);
            Assert.AreEqual(0f, ray.SizeFeet, "a spell at one creature has no area");
            Assert.AreEqual(SpellEffectPlanner.TargetRayWidthFeet, ray.WidthFeet);
            Assert.AreEqual(0f, SpellEffectPlanner.Plan(DamageTypes.Cold, null, 0f, true).WidthFeet);
        }

        [Test]
        public void OddDamageTypes_StillGetALook()
        {
            Assert.AreEqual(DamageTypes.Sonic, SpellEffectPlanner.Element("sound"), "the old name for sonic");
            Assert.AreEqual(SpellEffectPlanner.Physical, SpellEffectPlanner.Element(null));
            Assert.AreEqual(SpellEffectPlanner.Physical, SpellEffectPlanner.Element(DamageTypes.Slashing));
            Assert.AreEqual(SpellEffectPlanner.Physical, SpellEffectPlanner.Element("a type from a later pack"));
            Assert.AreEqual(DamageTypes.Vitality, SpellEffectPlanner.Element(null, healing: true));
            Assert.AreEqual(DamageTypes.Spirit, SpellEffectPlanner.Element(DamageTypes.Spirit));
            Assert.AreEqual(SpellEffectShape.Bolt, SpellEffectPlanner.Plan(null, null, 0f, false, healing: true).Shape, "healing is sent gently, not as a beam");
        }

        /// <summary>W17: violet is for the Touched and the Mark. No spell element may read as violet or purple.</summary>
        [Test]
        public void NoSpellElementIsViolet()
        {
            foreach (var type in SpellEffectPlanner.SpellDamageTypes.Concat(new[] { SpellEffectPlanner.Physical, DamageTypes.Spirit, DamageTypes.Bleed }))
            {
                var look = SpellEffectPlanner.LookFor(type);
                var violet = look.B > look.G * 1.25f && look.R > look.G * 1.1f && look.B > 0.4f;
                Assert.IsFalse(violet, $"{type} is violet ({look.R}, {look.G}, {look.B})");
            }

            Assert.IsTrue(SpellEffectPlanner.LookFor(DamageTypes.Void).Dark, "void is shadow, not purple light");
        }

        [Test]
        public void EverySpellInTheGame_GetsTheEffectItsDataCallsFor()
        {
            var spells = TestContent.Loaded.Registry.OfType<SpellData>().ToList();
            Assert.Greater(spells.Count, 20);
            foreach (var spell in spells)
            {
                AreaShape? area = null;
                if (spell.Area != null && SpellArea.TryParseShape(spell.Area.Shape, out var parsed))
                {
                    area = parsed;
                }

                var attack = spell.Defense == "ac" || spell.Traits.Contains("trait.attack");
                var plan = SpellEffectPlanner.Plan(null, area, spell.Area?.SizeFeet ?? 0, attack);
                Assert.IsNotNull(plan.Look, spell.Id);
                switch (area)
                {
                    case AreaShape.Cone: Assert.AreEqual(SpellEffectShape.Cone, plan.Shape, spell.Id); break;
                    case AreaShape.Line: Assert.AreEqual(SpellEffectShape.Ray, plan.Shape, spell.Id); break;
                    case AreaShape.Burst:
                    case AreaShape.Emanation: Assert.AreEqual(SpellEffectShape.Burst, plan.Shape, spell.Id); break;
                    default: Assert.AreEqual(attack ? SpellEffectShape.Bolt : SpellEffectShape.Ray, plan.Shape, spell.Id); break;
                }
            }
        }

        [Test]
        public void ACastThroughTheRules_CarriesWhatThePlannerNeeds()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 10, 1);
            var encounter = StartWithFirstActing(dice, null, vance, foe);
            var registry = TestContent.Loaded.Registry;

            // A cone: Breathe Fire.
            encounter.Log.DrainFx();
            dice.Enqueue(Enumerable.Repeat(1, 20).ToArray());
            SpellResolver.Cast(encounter, vance, new SpellCastOption(SpellSourceKind.Cantrip, registry.Get<SpellData>("spell.breathe-fire"), 1) { Dc = 17 }, 2, ActionTarget.At(new GroundPoint(0, 10)));
            var cone = SpellEffectPlanner.Plan(encounter.Log.DrainFx().First(f => f.Kind == CombatFxKind.SpellCast));
            Assert.AreEqual(SpellEffectShape.Cone, cone.Shape);
            Assert.AreEqual(DamageTypes.Fire, cone.Look.Element);
            Assert.AreEqual(15f, cone.SizeFeet, "Breathe Fire is a 15-foot cone");

            // A spell attack roll: Ignition is thrown as a bolt.
            dice.Enqueue(Enumerable.Repeat(10, 20).ToArray());
            SpellResolver.Cast(encounter, vance, new SpellCastOption(SpellSourceKind.Cantrip, registry.Get<SpellData>("spell.ignition"), 1) { Dc = 17 }, 2, ActionTarget.For(foe));
            var cast = encounter.Log.DrainFx().First(f => f.Kind == CombatFxKind.SpellCast);
            Assert.IsTrue(cast.IsAttack, "the cast says it's an attack roll");
            var bolt = SpellEffectPlanner.Plan(cast);
            Assert.AreEqual(SpellEffectShape.Bolt, bolt.Shape);
            Assert.AreEqual(DamageTypes.Fire, bolt.Look.Element);

            // A save at one creature: Daze arrives as a beam, in mental's look.
            dice.Enqueue(Enumerable.Repeat(10, 20).ToArray());
            SpellResolver.Cast(encounter, vance, new SpellCastOption(SpellSourceKind.Cantrip, registry.Get<SpellData>("spell.daze"), 1) { Dc = 17 }, 2, ActionTarget.For(foe));
            cast = encounter.Log.DrainFx().First(f => f.Kind == CombatFxKind.SpellCast);
            Assert.IsFalse(cast.IsAttack);
            var ray = SpellEffectPlanner.Plan(cast);
            Assert.AreEqual(SpellEffectShape.Ray, ray.Shape);
            Assert.AreEqual(DamageTypes.Mental, ray.Look.Element);
        }

        [Test]
        public void CameraShakeOnCriticalHits_IsOnByDefault()
        {
            Assert.IsTrue(new PlayerOptions().Gameplay.CameraShake, "on for a new player");
            Assert.IsTrue(new GameplayOptionsData().CameraShake, "and for an options file written before the toggle existed");
        }
    }
}
