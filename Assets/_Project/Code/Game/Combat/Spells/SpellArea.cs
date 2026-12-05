using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Movement;

namespace Crpg.Game.Combat.Spells
{
    public enum AreaShape
    {
        Burst,
        Cone,
        Line,
        Emanation,
    }

    /// <summary>
    /// Who is inside a spell's area. The game has no grid, so a creature counts as inside when its centre is within
    /// the shape (plus the usual half-foot tolerance). A burst is centred on the aimed point; a cone (a quarter
    /// circle, 90°) and a 5-foot-wide line start at the caster and point at the aimed point; an emanation surrounds
    /// the caster.
    /// </summary>
    public sealed class SpellArea
    {
        public const float ConeHalfAngleDegrees = 45f;
        public const float LineWidthFeet = 5f;

        public SpellArea(AreaShape shape, float sizeFeet, GroundPoint origin, GroundPoint aim)
        {
            Shape = shape;
            SizeFeet = sizeFeet;
            Origin = origin;
            Aim = aim;
        }

        public AreaShape Shape { get; }

        public float SizeFeet { get; }

        /// <summary>The caster's position.</summary>
        public GroundPoint Origin { get; }

        /// <summary>The burst's centre, or the point a cone or line points toward.</summary>
        public GroundPoint Aim { get; }

        public static bool TryParseShape(string shape, out AreaShape result)
        {
            return Enum.TryParse(shape, true, out result) && Enum.IsDefined(typeof(AreaShape), result);
        }

        public bool Contains(GroundPoint point)
        {
            var size = SizeFeet + CombatGeometry.ToleranceFeet;
            switch (Shape)
            {
                case AreaShape.Burst:
                    return GroundPoint.Distance(Aim, point) <= size;
                case AreaShape.Emanation:
                    return GroundPoint.Distance(Origin, point) <= size;
                case AreaShape.Cone:
                    var distance = GroundPoint.Distance(Origin, point);
                    if (distance < 0.01f)
                    {
                        return false; // the caster isn't in their own cone
                    }

                    return distance <= size && CombatGeometry.AngleAt(Origin, Aim, point) <= ConeHalfAngleDegrees + 0.01f;
                default:
                    return InLine(point, size);
            }
        }

        public IEnumerable<Combatant> Affected(IEnumerable<Combatant> combatants) => combatants.Where(c => !c.IsRemoved && Contains(c.Position));

        private bool InLine(GroundPoint point, float length)
        {
            var dx = Aim.X - Origin.X;
            var dz = Aim.Z - Origin.Z;
            var norm = (float)Math.Sqrt((dx * dx) + (dz * dz));
            if (norm < 0.01f)
            {
                return false;
            }

            dx /= norm;
            dz /= norm;
            var px = point.X - Origin.X;
            var pz = point.Z - Origin.Z;
            var along = (px * dx) + (pz * dz);
            var across = Math.Abs((px * dz) - (pz * dx));
            return along > 0.01f && along <= length && across <= (LineWidthFeet / 2f) + CombatGeometry.ToleranceFeet;
        }
    }
}
