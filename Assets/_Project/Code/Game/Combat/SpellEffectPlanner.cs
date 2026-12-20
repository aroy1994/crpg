using System.Collections.Generic;
using Crpg.Game.Combat.Spells;
using Crpg.Rules.Damage;

namespace Crpg.Game.Combat
{
    /// <summary>BB-4: the four ways a spell crosses the battlefield.</summary>
    public enum SpellEffectShape
    {
        /// <summary>A thing thrown at one creature: it flies there and strikes (spell attack rolls).</summary>
        Bolt,

        /// <summary>A beam, there at once: a line area, or a spell one creature must save against.</summary>
        Ray,

        /// <summary>A spray from the caster's hands, a quarter circle wide.</summary>
        Cone,

        /// <summary>A circle on the ground: a burst where it's aimed, or an emanation around the caster.</summary>
        Burst,
    }

    /// <summary>BB-4: how an element's particles behave, so fire and acid differ by more than color.</summary>
    public enum EffectMotif
    {
        /// <summary>Thrown-off sparks that fall (weapons, anything unknown).</summary>
        Sparks,

        /// <summary>Fire: embers that climb and die.</summary>
        Embers,

        /// <summary>Cold: small hard flecks that drift down.</summary>
        Shards,

        /// <summary>Electricity: jagged lines that jump and are gone.</summary>
        Arcs,

        /// <summary>Acid: heavy drops.</summary>
        Drips,

        /// <summary>Force: one clean push, no drift.</summary>
        Pulse,

        /// <summary>Mental: motes that circle.</summary>
        Spirals,

        /// <summary>Poison: a slow, thin haze near the ground.</summary>
        Cloud,

        /// <summary>Sonic: rings that spread one after another.</summary>
        Rings,

        /// <summary>Vitality and healing: warm motes that rise.</summary>
        Motes,

        /// <summary>Void: dark smoke that pulls inward, with a pale edge.</summary>
        Shade,
    }

    /// <summary>BB-4: one element's look. Color is 0 to 1; the rest scale the shared particle recipe.</summary>
    public sealed class ElementLook
    {
        public ElementLook(string element, float r, float g, float b, EffectMotif motif)
        {
            Element = element;
            R = r;
            G = g;
            B = b;
            Motif = motif;
        }

        /// <summary>The damage type this is for ("physical" for weapons).</summary>
        public string Element { get; }

        public float R { get; }

        public float G { get; }

        public float B { get; }

        public EffectMotif Motif { get; }

        /// <summary>Positive falls, negative rises.</summary>
        public float Gravity { get; set; }

        public float Speed { get; set; } = 1f;

        public float Size { get; set; } = 1f;

        public float Life { get; set; } = 1f;

        /// <summary>How many particles, against the plain recipe (hazes use few and large, sparks many and small).</summary>
        public float Count { get; set; } = 1f;

        /// <summary>Turns per second around the effect's axis.</summary>
        public float Swirl { get; set; }

        /// <summary>Drawn as shadow (blended dark) instead of light.</summary>
        public bool Dark { get; set; }
    }

    /// <summary>BB-4: everything Unity needs to draw one spell: its shape, its element and its size in feet.</summary>
    public sealed class SpellEffectPlan
    {
        public SpellEffectShape Shape { get; set; }

        public ElementLook Look { get; set; }

        /// <summary>A burst's radius, or a cone's or line's length, in feet (0 for a bolt or a ray at one creature).</summary>
        public float SizeFeet { get; set; }

        /// <summary>A ray's width in feet.</summary>
        public float WidthFeet { get; set; }

        /// <summary>A cone's half angle.</summary>
        public float HalfAngleDegrees { get; set; }

        /// <summary>The effect is centred on the caster (an emanation) rather than where it was aimed.</summary>
        public bool AroundCaster { get; set; }

        public bool Healing { get; set; }
    }

    /// <summary>
    /// BB-4: decides which effect a spell shows from its data alone (its damage type, its area and whether it's an
    /// attack roll), never from a list of spell IDs, so a new spell gets the right effect without code.
    /// </summary>
    public static class SpellEffectPlanner
    {
        public const string Physical = DamageTypes.Physical;

        /// <summary>A beam at one creature is drawn this wide (feet); a line area uses the rules' own width.</summary>
        public const float TargetRayWidthFeet = 1f;

        /// <summary>The ten spell damage types every shape has a look for.</summary>
        public static readonly IReadOnlyList<string> SpellDamageTypes = new[]
        {
            DamageTypes.Fire, DamageTypes.Cold, DamageTypes.Electricity, DamageTypes.Acid, DamageTypes.Force,
            DamageTypes.Mental, DamageTypes.Poison, DamageTypes.Sonic, DamageTypes.Vitality, DamageTypes.Void,
        };

        // W17 colour rules: violet belongs to the Touched and the Mark, so no spell element is violet (void is shadow
        // with a pale edge, mental is rose). Blue-white is the Vigil's and the wards'; cold and electricity stay icy and
        // sharp blue, and force is silver so it isn't mistaken for ward-light.
        private static readonly Dictionary<string, ElementLook> Looks = new Dictionary<string, ElementLook>
        {
            [Physical] = new ElementLook(Physical, 0.95f, 0.92f, 0.85f, EffectMotif.Sparks) { Gravity = 1f, Speed = 1.3f, Size = 0.6f, Life = 0.7f },
            [DamageTypes.Fire] = new ElementLook(DamageTypes.Fire, 1f, 0.48f, 0.15f, EffectMotif.Embers) { Gravity = -0.35f, Life = 1.1f },
            [DamageTypes.Cold] = new ElementLook(DamageTypes.Cold, 0.6f, 0.85f, 1f, EffectMotif.Shards) { Gravity = 0.35f, Size = 0.7f, Speed = 1.1f },
            [DamageTypes.Electricity] = new ElementLook(DamageTypes.Electricity, 0.55f, 0.8f, 1f, EffectMotif.Arcs) { Speed = 1.6f, Size = 0.5f, Life = 0.5f },
            [DamageTypes.Acid] = new ElementLook(DamageTypes.Acid, 0.55f, 0.95f, 0.3f, EffectMotif.Drips) { Gravity = 1.6f, Size = 0.8f },
            [DamageTypes.Force] = new ElementLook(DamageTypes.Force, 0.9f, 0.9f, 0.95f, EffectMotif.Pulse) { Speed = 1.4f, Size = 0.8f, Life = 0.6f, Count = 0.7f },
            [DamageTypes.Mental] = new ElementLook(DamageTypes.Mental, 1f, 0.5f, 0.62f, EffectMotif.Spirals) { Swirl = 1.2f, Speed = 0.7f, Size = 0.7f, Life = 1.2f, Count = 0.7f },
            [DamageTypes.Poison] = new ElementLook(DamageTypes.Poison, 0.62f, 0.78f, 0.22f, EffectMotif.Cloud) { Gravity = 0.05f, Speed = 0.45f, Size = 2.2f, Life = 1.6f, Count = 0.35f },
            [DamageTypes.Sonic] = new ElementLook(DamageTypes.Sonic, 1f, 0.95f, 0.75f, EffectMotif.Rings) { Speed = 1.5f, Size = 0.6f, Life = 0.6f, Count = 0.6f },
            [DamageTypes.Vitality] = new ElementLook(DamageTypes.Vitality, 1f, 0.9f, 0.55f, EffectMotif.Motes) { Gravity = -0.4f, Speed = 0.6f, Life = 1.3f },
            [DamageTypes.Void] = new ElementLook(DamageTypes.Void, 0.62f, 0.66f, 0.7f, EffectMotif.Shade) { Dark = true, Speed = 0.6f, Size = 1.6f, Life = 1.2f, Count = 0.6f },
            [DamageTypes.Spirit] = new ElementLook(DamageTypes.Spirit, 0.5f, 0.95f, 0.9f, EffectMotif.Motes) { Gravity = -0.2f, Speed = 0.8f },
            [DamageTypes.Bleed] = new ElementLook(DamageTypes.Bleed, 0.32f, 0.24f, 0.22f, // QB-6: dark and muted, never blood-red (Teen)
                EffectMotif.Sparks) { Gravity = 1f, Size = 0.5f, Life = 0.6f },
        };

        /// <summary>
        /// The element a damage type is drawn as: weapon damage (and none at all) is "physical", healing is vitality,
        /// and the old spelling "sound" means sonic.
        /// </summary>
        public static string Element(string damageType, bool healing = false)
        {
            if (healing)
            {
                return DamageTypes.Vitality;
            }

            if (string.IsNullOrEmpty(damageType) || damageType == DamageTypes.Slashing || damageType == DamageTypes.Piercing || damageType == DamageTypes.Bludgeoning)
            {
                return Physical;
            }

            if (damageType == "sound")
            {
                return DamageTypes.Sonic;
            }

            return Looks.ContainsKey(damageType) ? damageType : Physical;
        }

        public static ElementLook LookFor(string damageType, bool healing = false) => Looks[Element(damageType, healing)];

        /// <summary>The shape for a spell's area, or for one creature when it has none.</summary>
        public static SpellEffectShape ShapeFor(AreaShape? area, bool attackRoll, bool healing = false)
        {
            switch (area)
            {
                case AreaShape.Cone: return SpellEffectShape.Cone;
                case AreaShape.Line: return SpellEffectShape.Ray;
                case AreaShape.Burst:
                case AreaShape.Emanation: return SpellEffectShape.Burst;
                default: return attackRoll || healing ? SpellEffectShape.Bolt : SpellEffectShape.Ray;
            }
        }

        /// <summary>The effect for a spell leaving its caster (a <see cref="CombatFxKind.SpellCast"/> beat).</summary>
        public static SpellEffectPlan Plan(CombatFx cast)
        {
            var area = cast?.Area;
            return Plan(cast?.DamageType, area?.Shape, area?.SizeFeet ?? 0f, cast != null && cast.IsAttack, cast != null && cast.Healing);
        }

        public static SpellEffectPlan Plan(string damageType, AreaShape? area, float sizeFeet, bool attackRoll, bool healing = false)
        {
            var shape = ShapeFor(area, attackRoll, healing);
            return new SpellEffectPlan
            {
                Shape = shape,
                Look = LookFor(damageType, healing),
                SizeFeet = area.HasValue ? sizeFeet : 0f,
                WidthFeet = shape != SpellEffectShape.Ray ? 0f : area == AreaShape.Line ? SpellArea.LineWidthFeet : TargetRayWidthFeet,
                HalfAngleDegrees = shape == SpellEffectShape.Cone ? SpellArea.ConeHalfAngleDegrees : 0f,
                AroundCaster = area == AreaShape.Emanation,
                Healing = healing,
            };
        }
    }
}
