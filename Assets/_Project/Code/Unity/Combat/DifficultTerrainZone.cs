using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Movement;
using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// A-3: marks a patch of the level as difficult terrain for fights (rubble, deep mud, undergrowth). Place it on the
    /// ground and size it in world units; the fight turns it into a <see cref="TerrainArea"/> in feet. Fliers and
    /// incorporeal creatures pass over it unless <see cref="hindersFliers"/> is set.
    /// </summary>
    public sealed class DifficultTerrainZone : MonoBehaviour
    {
        [SerializeField] private bool greater;

        [SerializeField] private bool circle;

        [Tooltip("World units: width (x) and depth (z), or the diameter for a circle.")]
        [SerializeField] private Vector2 size = new Vector2(4f, 4f);

        [Tooltip("What it's made of, for abilities that ignore some kinds: plants, fungi, rubble, mud...")]
        [SerializeField] private List<string> tags = new List<string>();

        [SerializeField] private bool hindersFliers;

        public bool Greater
        {
            get => greater;
            set => greater = value;
        }

        public Vector2 Size
        {
            get => size;
            set => size = value;
        }

        public bool Circle
        {
            get => circle;
            set => circle = value;
        }

        public List<string> Tags => tags;

        /// <summary>The patch in feet, for the rules.</summary>
        public TerrainArea ToArea(FeetConversion feet)
        {
            var position = transform.position;
            var center = new GroundPoint(feet.ToFeet(position.x), feet.ToFeet(position.z));
            var difficulty = greater ? TerrainDifficulty.Greater : TerrainDifficulty.Difficult;
            return circle
                ? TerrainArea.Circle(name, difficulty, center, feet.ToFeet(size.x / 2f), tags, hindersFliers)
                : TerrainArea.Rectangle(name, difficulty, center, feet.ToFeet(size.x), feet.ToFeet(size.y), transform.eulerAngles.y, tags, hindersFliers);
        }

        /// <summary>Every active zone in the loaded scenes.</summary>
        public static IEnumerable<TerrainArea> AllIn(FeetConversion feet) =>
            FindObjectsByType<DifficultTerrainZone>(FindObjectsSortMode.None).Where(z => z.isActiveAndEnabled).Select(z => z.ToArea(feet));

        private void OnDrawGizmos()
        {
            Gizmos.color = greater ? new Color(0.8f, 0.3f, 0.1f, 0.5f) : new Color(0.8f, 0.6f, 0.1f, 0.4f);
            Gizmos.matrix = Matrix4x4.TRS(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), Vector3.one);
            Gizmos.DrawCube(Vector3.zero, new Vector3(size.x, 0.05f, circle ? size.x : size.y));
        }
    }
}
