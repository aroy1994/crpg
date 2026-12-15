using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// AA-1: the one place that says which prop model stands for a weapon or shield, which socket it goes in and how
    /// it's turned there. Rules read the item's own data (group, hands, bulk, range, hardness), never a list of item
    /// IDs, so a new sword in the data gets a sword with no change here. The models are the Blender sets from Y-1
    /// (weapons-by-tier, shields, staves-and-wands, clutter). They lie along +Z with the handle at the low end; a
    /// socket has the character's own axes in its rest pose (MeshyCharacterBuilder.AddSockets), where a fist's grip
    /// also runs along Z, so a hand weapon needs no turn at all and only shields and things worn on the back do.
    /// A missing model file (a fresh clone has none) just leaves the hand empty.
    /// </summary>
    public static class MeshyHandProps
    {
        public const string BlenderRoot = "Assets/_Project/Art/Generated/Blender";

        private const string Weapons = "weapons-by-tier";
        private const string Shields = "shields";
        private const string Staves = "staves-and-wands";
        private const string Clutter = "clutter";

        /// <summary>The figure the props were modelled for; smaller people carry smaller copies.</summary>
        private const float PropFigureHeight = 1.75f;

        /// <summary>Upright against the back, leaning a little, for a bow or crossbow that isn't in the hand.</summary>
        private static readonly Quaternion OnTheBack = Quaternion.Euler(0f, 0f, 20f) * Quaternion.Euler(-90f, 0f, 0f);

        /// <summary>A shield on the left forearm: its face (model +Z) outward, which is up in the rest pose; its top (model +Y) toward the shoulder.</summary>
        private static readonly Quaternion OnTheForearm = Quaternion.LookRotation(Vector3.up, Vector3.right);

        private sealed class WeaponRule
        {
            public string What;
            public Func<WeaponData, bool> When;
            public string Set = Weapons;

            /// <summary>The piece's name; "{tier}" becomes crude or common.</summary>
            public string Piece;

            /// <summary>A faction's own version when it exists; "{faction}" becomes hollow_banner or blackwood.</summary>
            public string FactionPiece;

            public bool LeftHand;

            /// <summary>Where the hand closes, as a share of the model's length from its low (handle) end.</summary>
            public float Grip = 0.12f;
        }

        private static bool Is(WeaponData weapon, string group) => string.Equals(weapon.Group, group, StringComparison.OrdinalIgnoreCase);

        private static bool Light(ItemData item) => string.Equals(item.Bulk, "L", StringComparison.OrdinalIgnoreCase);

        /// <summary>First match wins. Groups with no rule (flail, sling, dart, brawling) have no model: the hand stays empty.</summary>
        private static readonly WeaponRule[] WeaponRules =
        {
            new WeaponRule { What = "a staff", When = w => Is(w, "club") && w.Id.EndsWith("staff", StringComparison.Ordinal), Set = Staves, Piece = "staff_walking", Grip = 0.45f },
            new WeaponRule { What = "a longbow", When = w => Is(w, "bow") && (w.RangeFeet ?? 0) >= 100, Piece = "bow_long", LeftHand = true, Grip = 0.5f },
            new WeaponRule { What = "a short bow", When = w => Is(w, "bow"), Piece = "bow_short", LeftHand = true, Grip = 0.5f },
            new WeaponRule { What = "a crossbow", When = w => Is(w, "crossbow"), Piece = "crossbow_light", FactionPiece = "crossbow_{faction}", Grip = 0.35f },
            new WeaponRule { What = "a great sword", When = w => Is(w, "sword") && w.Hands >= 2, Piece = "sword_great_{tier}" },
            new WeaponRule { What = "a short sword", When = w => Is(w, "sword") && Light(w), Piece = "sword_short_{tier}" },
            new WeaponRule { What = "a sword", When = w => Is(w, "sword"), Piece = "sword_arming_{tier}" },
            new WeaponRule { What = "a knife", When = w => Is(w, "knife"), Piece = "dagger_{tier}", Grip = 0.2f },
            new WeaponRule { What = "a maul", When = w => Is(w, "hammer") && w.Hands >= 2, Piece = "maul", Grip = 0.2f },
            new WeaponRule { What = "a hammer", When = w => Is(w, "hammer"), Piece = "warhammer" },
            new WeaponRule { What = "a great axe", When = w => Is(w, "axe") && w.Hands >= 2, Piece = "axe_great", Grip = 0.25f },
            new WeaponRule { What = "a hand axe", When = w => Is(w, "axe") && Light(w), Piece = "axe_hand" },
            new WeaponRule { What = "an axe", When = w => Is(w, "axe"), Piece = "axe_battle_{tier}" },
            new WeaponRule { What = "a polearm", When = w => Is(w, "polearm"), Piece = "halberd_common", Grip = 0.35f },
            new WeaponRule { What = "a spear", When = w => Is(w, "spear"), Piece = "spear_{tier}", Grip = 0.4f },
            // No plain club model: a crude mace is the nearest thing (the Hollow Banners have a mace of their own).
            new WeaponRule { What = "a club or mace", When = w => Is(w, "club"), Piece = "mace_war_{tier}", FactionPiece = "mace_{faction}" },
            new WeaponRule { What = "a pick", When = w => Is(w, "pick"), Set = Clutter, Piece = "pickaxe" },
        };

        /// <summary>Faction ID to the name the Blender sets use for that faction's pieces.</summary>
        private static readonly Dictionary<string, string> FactionPieces = new Dictionary<string, string>
        {
            ["faction.hollow-banners"] = "hollow_banner",
            ["faction.house-blackwood"] = "blackwood",
        };

        private static readonly HashSet<string> Reported = new HashSet<string>();

        // ---- Who carries what ----

        /// <summary>A creature's weapons come from its loot (the items it drops are the ones it fights with).</summary>
        public static void ArmCreature(GameObject figure, CreatureData creature, ContentRegistry registry, float height)
        {
            var items = creature.Loot.Select(id => Item(registry, id)).Where(i => i != null).ToList();
            var shield = items.OfType<ShieldData>().FirstOrDefault();
            Arm(figure, items.OfType<WeaponData>().ToList(), shield, creature.Shield != null || shield != null, creature.FactionId, creature.Level <= 0, height, creature.Id);
        }

        /// <summary>A companion's weapons come from their build.</summary>
        public static void ArmBuild(GameObject figure, BuildData build, ContentRegistry registry, float height)
        {
            var weapons = build.Weapons.Select(id => Item(registry, id)).OfType<WeaponData>().ToList();
            var shield = Item(registry, build.Shield) as ShieldData;
            Arm(figure, weapons, shield, shield != null, null, false, height, build.Id);
        }

        /// <summary>A tool that isn't a weapon in anyone's data (a miner's pick), held in the right hand.</summary>
        public static bool Tool(GameObject figure, string set, string piece, float grip, float height) =>
            Attach(figure, MeshyCharacterBuilder.RightHandSocket, set, piece, grip, false, Quaternion.identity, Vector3.zero, height);

        public static bool Pickaxe(GameObject figure, float height) => Tool(figure, Clutter, "pickaxe", 0.15f, height);

        private static ItemData Item(ContentRegistry registry, string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            // Loot may name a scroll or wand with its spell ("item.x@spell.y").
            var at = id.IndexOf('@');
            return registry.TryGet<ItemData>(at >= 0 ? id.Substring(0, at) : id, out var item) ? item : null;
        }

        private static void Arm(GameObject figure, List<WeaponData> weapons, ShieldData shield, bool hasShield, string factionId, bool crude, float height, string who)
        {
            var main = weapons.FirstOrDefault();
            var mainRule = main != null ? RuleFor(main, who) : null;
            var bothHands = main != null && main.Hands >= 2;
            if (mainRule != null)
            {
                Attach(figure, mainRule.LeftHand ? MeshyCharacterBuilder.LeftHandSocket : MeshyCharacterBuilder.RightHandSocket, mainRule.Set, PieceFor(mainRule, factionId, crude),
                    mainRule.Grip, false, Quaternion.identity, Vector3.zero, height);
            }

            // A second weapon shows only when it's a bow or crossbow carried on the back.
            var spare = weapons.Skip(1).FirstOrDefault(w => w.IsRanged && (Is(w, "bow") || Is(w, "crossbow")));
            var spareRule = spare != null && (main == null || !main.IsRanged) ? RuleFor(spare, who) : null;
            if (spareRule != null)
            {
                Attach(figure, MeshyCharacterBuilder.BackSocket, spareRule.Set, PieceFor(spareRule, factionId, crude), 0.5f, false, OnTheBack, Vector3.zero, height);
            }

            if (hasShield && !bothHands && (mainRule == null || !mainRule.LeftHand))
            {
                var (piece, factionPiece) = ShieldPiece(shield);
                Attach(figure, MeshyCharacterBuilder.LeftHandSocket, Shields, Existing(Shields, Faction(factionPiece, factionId), piece), 0.5f, true, OnTheForearm, new Vector3(0.1f, 0.05f, 0f), height);
            }
        }

        private static WeaponRule RuleFor(WeaponData weapon, string who)
        {
            var rule = WeaponRules.FirstOrDefault(r => r.When(weapon));
            if (rule == null && Reported.Add("group " + weapon.Group))
            {
                Debug.Log($"MESHY props: no model for weapon group \"{weapon.Group}\" ({weapon.Id}, carried by {who}): the hand stays empty.");
            }

            return rule;
        }

        private static string PieceFor(WeaponRule rule, string factionId, bool crude)
        {
            var tiers = crude ? new[] { "crude", "common" } : new[] { "common" };
            var candidates = new List<string> { Faction(rule.FactionPiece, factionId) };
            candidates.AddRange(tiers.Select(t => rule.Piece.Replace("{tier}", t)));
            return Existing(rule.Set, candidates.ToArray());
        }

        private static string Faction(string pattern, string factionId) =>
            pattern != null && factionId != null && FactionPieces.TryGetValue(factionId, out var name) ? pattern.Replace("{faction}", name) : null;

        /// <summary>By the shield's own numbers: a buckler gives +1 AC, a tower shield slows its bearer, steel is harder than wood.</summary>
        private static (string piece, string factionPiece) ShieldPiece(ShieldData shield)
        {
            if (shield == null)
            {
                return ("shield_heater_common", "shield_heater_{faction}");
            }

            if (shield.SpeedPenalty > 0)
            {
                return ("shield_kite_common", "shield_kite_{faction}");
            }

            if (shield.AcBonus <= 1)
            {
                return ("shield_buckler_common", null);
            }

            return shield.Hardness >= 5 ? ("shield_heater_common", "shield_heater_{faction}") : ("shield_round_common", "shield_round_{faction}");
        }

        /// <summary>The first of these pieces whose model file is in the project; the last one when none is (Attach then reports it).</summary>
        private static string Existing(string set, params string[] pieces)
        {
            var named = pieces.Where(p => p != null).ToList();
            return named.FirstOrDefault(p => File.Exists(ModelPath(set, p))) ?? named.Last();
        }

        public static string ModelPath(string set, string piece) => $"{BlenderRoot}/{set}/Models/{piece}.fbx";

        // ---- Putting a prop in a socket ----

        private static bool Attach(GameObject figure, string socketName, string set, string piece, float grip, bool gripAtCentre, Quaternion rotation, Vector3 offset, float height)
        {
            var socket = MeshyCast.Socket(figure, socketName);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(set, piece));
            if (socket == null || model == null)
            {
                if (model == null && Reported.Add(set + "/" + piece))
                {
                    Debug.Log($"MESHY props: {ModelPath(set, piece)} isn't in this project (the Blender models are laptop-only): nothing is carried in its place.");
                }

                return false;
            }

            // A plain copy, not a prefab link: its lower LODs and LOD group come off, or a thing this small would
            // stop being drawn at the game camera's distance.
            var prop = Object.Instantiate(model);
            prop.name = piece;
            prop.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var group in prop.GetComponentsInChildren<LODGroup>(true))
            {
                Object.DestroyImmediate(group);
            }

            foreach (var renderer in prop.GetComponentsInChildren<Renderer>(true))
            {
                var lod = renderer.name.LastIndexOf("_LOD", StringComparison.OrdinalIgnoreCase);
                if (lod >= 0 && !renderer.name.EndsWith("_LOD0", StringComparison.OrdinalIgnoreCase))
                {
                    Object.DestroyImmediate(renderer.gameObject);
                }
            }

            foreach (var collider in prop.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            var renderers = prop.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Object.DestroyImmediate(prop);
                return false;
            }

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            // Wherever the model's own origin is, the hand closes at "grip" along its length (Z), on its center line.
            var held = gripAtCentre ? bounds.center : new Vector3(bounds.center.x, bounds.center.y, bounds.min.z + (grip * bounds.size.z));
            var size = Mathf.Clamp(height / PropFigureHeight, 0.6f, 1.15f);
            var holder = new GameObject("Prop " + piece).transform;
            holder.SetParent(socket, false);
            holder.localPosition = offset * size;
            holder.localRotation = rotation;
            holder.localScale = Vector3.one * size;
            prop.transform.SetParent(holder, false);
            prop.transform.localPosition = -held;
            prop.transform.localRotation = Quaternion.identity;
            return true;
        }
    }
}
