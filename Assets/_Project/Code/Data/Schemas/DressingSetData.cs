using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// DD-7: a scene's set dressing, as vignettes: small clusters of props placed with a reason (the smithy's quench tub
    /// and scrap pile, a miner's lunch on a crate), plus wear on the ground (paths, mud, straw, soot, moss). The editor
    /// placer (Crpg > World > Place Set Dressing) builds them into the scene, grounded, each piece turned, scaled and
    /// tinted a little differently. Pure looks: no colliders, so the NavMesh is untouched.
    /// </summary>
    public sealed class DressingSetData : ContentItem
    {
        public static readonly IReadOnlyCollection<string> WearKinds = new[] { "path", "mud", "straw", "soot", "moss", "ruts", "puddle", "frost", "splash", "streak", "patch", "swept" };

        /// <summary>The scene's name, such as "Silverdell".</summary>
        public string Scene { get; set; }

        public List<VignetteData> Vignettes { get; set; } = new List<VignetteData>();

        public List<WearData> Wear { get; set; } = new List<WearData>();

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Scene))
            {
                yield return "a dressing set needs a scene";
            }

            foreach (var v in Vignettes)
            {
                if (string.IsNullOrWhiteSpace(v.Id) || !v.Id.StartsWith("vignette."))
                {
                    yield return $"vignette \"{v.Id}\": ids start with vignette.";
                }

                if (v.At == null || v.At.Count != 2)
                {
                    yield return $"{v.Id}: at is [x, z]";
                }

                if (v.Pieces.Count == 0)
                {
                    yield return $"{v.Id}: needs pieces";
                }

                foreach (var p in v.Pieces.Where(p => string.IsNullOrWhiteSpace(p.Model) || !p.Model.Contains("/") || p.Offset == null || p.Offset.Count != 2))
                {
                    yield return $"{v.Id}: piece \"{p.Model}\" needs a model \"set/name\" and an offset [x, z]";
                }
            }

            foreach (var w in Wear.Where(w => !WearKinds.Contains(w.Kind) || w.At == null || w.At.Count != 2 || w.Size == null || w.Size.Count != 2))
            {
                yield return $"wear \"{w.Kind}\": kind must be {string.Join(", ", WearKinds)}, with at [x, z] and size [w, l]";
            }
        }
    }

    public sealed class VignetteData
    {
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>Who lives or works here and what the props say (for docs/world-objects.md).</summary>
        public string Why { get; set; }

        /// <summary>World position [x, z] of the vignette's centre.</summary>
        public List<float> At { get; set; }

        /// <summary>Turns the whole cluster (degrees).</summary>
        public float Yaw { get; set; }

        public List<DressingPieceData> Pieces { get; set; } = new List<DressingPieceData>();
    }

    public sealed class DressingPieceData
    {
        /// <summary>
        /// "set/name": Art/Generated/Blender/&lt;set&gt;/Models/&lt;name&gt;.fbx, such as "clutter/barrel"; or a Meshy
        /// animal prefab, "meshy-animals/dog_lying" (MQ-7).
        /// </summary>
        public string Model { get; set; }

        /// <summary>[x, z] from the vignette's centre, before the cluster's yaw.</summary>
        public List<float> Offset { get; set; }

        public float Yaw { get; set; }

        /// <summary>Scale (1: as modelled); the placer adds a few percent either way.</summary>
        public float Scale { get; set; } = 1f;

        /// <summary>Stacked on something: height above the ground in meters (0: on the ground).</summary>
        public float Lift { get; set; }
    }

    public sealed class WearData
    {
        /// <summary>path, mud, straw, soot (on walls: give Lift), moss, ruts, puddle.</summary>
        public string Kind { get; set; }

        public List<float> At { get; set; }

        /// <summary>[width, length] in meters.</summary>
        public List<float> Size { get; set; }

        public float Yaw { get; set; }

        /// <summary>For soot and moss on walls: height of the patch's centre (0: on the ground).</summary>
        public float Lift { get; set; }
    }
}
