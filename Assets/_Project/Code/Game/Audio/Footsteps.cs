using System;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Audio
{
    /// <summary>
    /// BB-3: which footstep a walker makes and when. The ground comes from the area the walker stands in (its
    /// <see cref="AreaData.Surface"/>: stone, wood or dirt), so the mine rings, the tavern floor knocks and the town's
    /// mud thuds. Steps are counted from the distance walked, so they keep time with any figure and any speed.
    /// </summary>
    public static class Footsteps
    {
        public const string Stone = "stone";
        public const string Wood = "wood";
        public const string Dirt = "dirt";

        /// <summary>DD-11: more grounds: wet mud (by gates and stables), straw, cobbles, and the mine's gravel and rock.</summary>
        public const string Mud = "mud";

        public const string Straw = "straw";

        public const string Cobble = "cobble";

        public const string Mine = "mine";

        /// <summary>QB-9: what the painted ground and the rivers add: turf, gravel and spoil, wading, and the woods' leaf litter.</summary>
        public const string Grass = "grass";

        public const string Gravel = "gravel";

        public const string Water = "water";

        public const string Leaves = "leaves";

        /// <summary>QB-9: what a walker wears, for the step layer and the rustle of gear (see <see cref="WearOf"/>).</summary>
        public const string Cloth = "cloth";

        public const string Leather = "leather";

        public const string Armour = "armour";

        private static readonly string[] LeatherArmour = { "leather", "hide", "padded", "studded", "quilted", "gambeson" };

        /// <summary>
        /// QB-9: what a walker wears, from its armour: no armour is cloth; leather, hide and padded armour (and any other
        /// light armour) creak like leather; mail and plate (any other medium or heavy armour) jingle like metal.
        /// </summary>
        public static string WearOf(string armourName, string proficiencyKey)
        {
            if (string.IsNullOrEmpty(proficiencyKey) || proficiencyKey == Crpg.Rules.Statistics.ProficiencyKeys.Unarmored)
            {
                return Cloth;
            }

            var name = (armourName ?? string.Empty).ToLowerInvariant();
            if (LeatherArmour.Any(name.Contains) || proficiencyKey == Crpg.Rules.Statistics.ProficiencyKeys.LightArmor)
            {
                return Leather;
            }

            return Armour;
        }

        /// <summary>QB-9: the step layer for what the walker wears, played under the ground's own step.</summary>
        public static string WearStepCue(string wear)
        {
            switch (wear)
            {
                case Leather: return AudioIds.FootstepLeather;
                case Armour: return AudioIds.FootstepArmour;
                default: return AudioIds.FootstepCloth;
            }
        }

        /// <summary>QB-9: the rustle, creak or jingle of the walker's gear every few steps.</summary>
        public static string WearFoleyCue(string wear)
        {
            switch (wear)
            {
                case Leather: return AudioIds.FoleyLeather;
                case Armour: return AudioIds.FoleyArmour;
                default: return AudioIds.FoleyCloth;
            }
        }

        /// <summary>
        /// QB-9: how a walker steps. The ancestry's own profile when the data has one; else the profile whose usual
        /// figure size is nearest this figure's; else a human's (no change).
        /// </summary>
        public static WalkerSizeData SizeOf(FootstepSettingsData settings, string ancestryId, float figureScale)
        {
            var sizes = settings?.Sizes;
            if (sizes == null || sizes.Count == 0)
            {
                return new WalkerSizeData();
            }

            var own = ancestryId == null ? null : sizes.FirstOrDefault(s => s.Ancestry == ancestryId);
            if (own != null)
            {
                return own;
            }

            return sizes.OrderBy(s => Math.Abs(s.Scale - figureScale)).First();
        }

        /// <summary>QB-9: the lowest and highest pitch a walker's steps play at: its size's pitch, spread by the cue's variation.</summary>
        public static (float low, float high) PitchRange(WalkerSizeData size, double cueVariation)
        {
            var pitch = (float)(size?.Pitch ?? 1);
            return (pitch * (1f - (float)cueVariation), pitch * (1f + (float)cueVariation));
        }

        /// <summary>DD-11: how loud a walker's steps are for its size and armour: small folk (halflings) tread lightly; heavy armour clanks.</summary>
        public static float GearScale(Crpg.Rules.Creatures.CreatureSize size, string armorProficiency)
        {
            var scale = size <= Crpg.Rules.Creatures.CreatureSize.Small ? 0.6f : 1f;
            switch (armorProficiency)
            {
                case Crpg.Rules.Statistics.ProficiencyKeys.HeavyArmor:
                    return scale * 1.3f;
                case Crpg.Rules.Statistics.ProficiencyKeys.MediumArmor:
                    return scale * 1.15f;
                default:
                    return scale;
            }
        }

        /// <summary>How loud the party's own steps are, and everyone else's against them (the owner: townsfolk quieter).</summary>
        public const float PartyVolume = 1f;

        public const float FighterVolume = 0.8f;
        public const float TownsfolkVolume = 0.4f;

        /// <summary>Metres between footfalls for a 1.8 m figure: a walk, and the longer stride of a run.</summary>
        public const float WalkStride = 0.75f;

        public const float RunStride = 1.15f;

        /// <summary>Above this speed (m/s, for a 1.8 m figure) the stride is a run's. The same line LocomotionPlanner draws.</summary>
        public const float RunAbove = 2.6f;

        /// <summary>The ground of an area: what its data says, else dirt outdoors and stone under a roof; dirt with no area.</summary>
        public static string SurfaceOf(AreaData area)
        {
            if (area == null)
            {
                return Dirt;
            }

            if (!string.IsNullOrEmpty(area.Surface))
            {
                return area.Surface;
            }

            return area.Outdoors ? Dirt : Stone;
        }

        /// <summary>The footstep cue for a kind of ground (anything unknown walks on dirt).</summary>
        public static string CueFor(string surface)
        {
            switch (surface)
            {
                case Stone: return AudioIds.FootstepStone;
                case Wood: return AudioIds.FootstepWood;
                case Mud: return AudioIds.FootstepMud;
                case Straw: return AudioIds.FootstepStraw;
                case Cobble: return AudioIds.FootstepCobble;
                case Mine: return AudioIds.FootstepMine;
                case Grass: return AudioIds.FootstepGrass;
                case Gravel: return AudioIds.FootstepGravel;
                case Water: return AudioIds.FootstepWater;
                case Leaves: return AudioIds.FootstepLeaves;
                default: return AudioIds.FootstepDirt;
            }
        }

        public static string CueFor(AreaData area) => CueFor(SurfaceOf(area));
    }

    /// <summary>BB-3: counts one walker's footfalls from how far it has moved.</summary>
    public sealed class FootstepCadence
    {
        private float _sinceStep;
        private bool _moving;

        /// <summary>
        /// Call every frame. Returns how many footfalls landed in this frame (0 or 1 at walking speeds).
        /// </summary>
        /// <param name="speed">Metres a second over the ground.</param>
        /// <param name="scale">The figure's size (1 = a 1.8 m adult; a halfling's short legs step more often).</param>
        public int Advance(float speed, float scale, float deltaTime)
        {
            scale = Math.Max(0.1f, scale);
            speed = Math.Abs(speed);
            if (speed < 0.2f * scale || deltaTime <= 0f)
            {
                // Standing (an agent settling on its spot still creeps): the next move starts with a fresh step.
                _moving = false;
                _sinceStep = 0f;
                return 0;
            }

            var stride = (speed > Footsteps.RunAbove * scale ? Footsteps.RunStride : Footsteps.WalkStride) * scale;
            var steps = 0;
            if (!_moving)
            {
                // Setting off: the first foot lands half a stride in, not a whole one.
                _moving = true;
                _sinceStep = stride * 0.5f;
            }

            _sinceStep += speed * deltaTime;
            while (_sinceStep >= stride)
            {
                _sinceStep -= stride;
                steps++;
            }

            return steps;
        }
    }
}
