using UnityEngine;

namespace Crpg.Unity.World
{
    public enum InteractableKind
    {
        Stash,
        Merchant,

        /// <summary>Someone to talk to: starts a Yarn conversation at <see cref="Interactable.YarnNode"/>.</summary>
        Talk,

        /// <summary>A camp (M5): companions can be swapped in and out of the party here.</summary>
        Camp,

        /// <summary>A way to another scene (M8a): travels to <see cref="Interactable.TargetScene"/> at its spawn point.</summary>
        Exit,

        /// <summary>
        /// P-1: a place to walk to, such as the opening's ladder up. Clicking it sends the party to <see cref="Interactable.WalkTarget"/>;
        /// a story trigger standing there does the rest. Appended last so saved scenes keep their kinds.
        /// </summary>
        Walk,

        /// <summary>
        /// Z-1 (R5-4): a signpost or notice. Pointing at it shows what it says; clicking it keeps the words on screen a
        /// little longer. Appended last so saved scenes keep their kinds.
        /// </summary>
        Sign,

        /// <summary>
        /// DD-3: something to search out of combat (a body; containers and pickups from DD-4): clicking it walks the party
        /// over and opens its own search window. A <see cref="Crpg.Unity.Exploration.Searchable"/> beside it holds what's in
        /// it. Appended last so saved scenes keep their kinds.
        /// </summary>
        Search,

        /// <summary>
        /// DD-10: the door of a home the party can enter (a <see cref="HomeDoor"/> beside it does the walking and the fade).
        /// Appended last so saved scenes keep their kinds.
        /// </summary>
        Door,

        /// <summary>
        /// FF-6: something small to touch (a seat, a lamp, a gate, the stray dog): an <see cref="ITouchable"/> beside it
        /// does it. Appended last so saved scenes keep their kinds.
        /// </summary>
        Touch,
    }

    /// <summary>FF-6: what clicking a Touch interactable does; returns a line to show, or null.</summary>
    public interface ITouchable
    {
        string Use(Crpg.Game.Party.PartyState party);
    }

    /// <summary>
    /// Something in the world the party can use out of combat by clicking it: the stash chest, a merchant or a person to talk to.
    /// The UI (Crpg.UI) opens the matching window.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Interactable : MonoBehaviour
    {
        [SerializeField] private InteractableKind kind;

        [SerializeField] private string displayName = "Chest";

        [SerializeField, Tooltip("Merchants only: item IDs for sale (endless stock).")]
        private string[] stockItemIds = new string[0];

        [SerializeField, Tooltip("Merchants only: a merchant data ID (merchant.*); its name and stock win over the fields here.")]
        private string merchantId = "";

        [SerializeField, Tooltip("Talk only: the Yarn node the conversation starts at.")]
        private string yarnNode = "";

        [SerializeField, Tooltip("Exit only: the scene to travel to.")]
        private string targetScene = "";

        [SerializeField, Tooltip("Exit only: the SpawnPoint id the party arrives at in that scene.")]
        private string targetSpawn = "";
        [SerializeField, Tooltip("Walk only: where the party walks to, relative to this object (zero: the object itself).")]
        private Vector3 walkOffset;

        [SerializeField, Tooltip("Sign only: what it says.")]
        private string signText = "";

        public InteractableKind Kind => kind;

        /// <summary>Sign: the words on it.</summary>
        public string SignText => signText;

        /// <summary>Set up a Sign interactable from builder code.</summary>
        public void MakeSign(string name, string text)
        {
            kind = InteractableKind.Sign;
            displayName = name;
            signText = text;
        }

        /// <summary>
        /// Z-1 (D17): what shows beside the pointer over this: its name, and for a sign the words on it too. In release
        /// builds as well; the floating world labels are the developer-only ones.
        /// </summary>
        public string HoverText => Owned ? displayName + "\nTake (steal)"
            : Crpg.Game.Sneaking.SneakMode.On && kind == InteractableKind.Talk && GetComponentInParent<NamedLife>() != null ? displayName + "\nPick pocket" // GG-3
            : Crpg.Game.Sneaking.SneakMode.On && kind == InteractableKind.Door && GetComponent<HomeDoor>() != null ? displayName + "\nPick the lock (if barred)" // GG-3
            : kind == InteractableKind.Sign && !string.IsNullOrEmpty(signText) ? displayName + "\n" + signText
            : kind == InteractableKind.Door ? Crpg.Game.Travel.WayLabels.Door(displayName, GetComponent<HomeDoor>() is HomeDoor home && home.LeadsOut) // PT-3
            : kind == InteractableKind.Exit ? Crpg.Game.Travel.WayLabels.Exit(displayName, name, PlaceBeyond) : displayName; // PT-3

        /// <summary>PT-3: a door to walk through (a home or hall, or a doorway to another scene): door cursor and "Enter" label.</summary>
        public bool IsDoorway => kind == InteractableKind.Door || (kind == InteractableKind.Exit && Crpg.Game.Travel.WayLabels.IsDoorway(displayName, name));

        /// <summary>PT-3: the place name of the scene a way out leads to (empty when unknown).</summary>
        private string PlaceBeyond => string.IsNullOrEmpty(targetScene) || Crpg.Unity.Content.ContentSource.Registry == null ? string.Empty
            : Crpg.Game.Story.LoadingTips.PlaceName(Crpg.Unity.Content.ContentSource.Registry, targetScene);

        /// <summary>EE-1: the second line under a way out.</summary>
        public const string ExitTravelHint = "Shift-click: Travel";

        public string TargetScene => targetScene;

        public string TargetSpawn => targetSpawn;

        public string DisplayName => displayName;

        public string[] StockItemIds => stockItemIds;

        public string MerchantId => merchantId;

        public string YarnNode => yarnNode;
        /// <summary>Walk: the world point the party walks to.</summary>
        public Vector3 WalkTarget => transform.position + walkOffset;
        /// <summary>DD-3: set up a Search interactable (a body, a container, a pickup).</summary>
        public void MakeSearch(string name)
        {
            kind = InteractableKind.Search;
            displayName = name;
        }

        /// <summary>DD-3: how strongly it brightens under the pointer (1 full, less for something already searched).</summary>
        public float HoverStrength { get; set; } = 1f;

        /// <summary>DD-5: it belongs to someone: it shows red under the pointer, and taking it is stealing.</summary>
        public bool Owned { get; set; }

        /// <summary>FF-6: set up a Touch interactable at runtime (seats, lamps, gates, the dog).</summary>
        public void MakeTouch(string name)
        {
            kind = InteractableKind.Touch;
            displayName = name;
        }

        /// <summary>FF-11: set up a Talk interactable at runtime (a companion met in the valley).</summary>
        public void MakeTalk(string name, string node)
        {
            kind = InteractableKind.Talk;
            displayName = name;
            yarnNode = node;
        }

        /// <summary>Set up a Walk interactable from builder code.</summary>
        public void MakeWalk(string name, Vector3 offset)
        {
            kind = InteractableKind.Walk;
            displayName = name;
            walkOffset = offset;
        }

        /// <summary>U-3: how much brighter it looks while the pointer is over it.</summary>
        public const float HoverBoost = 1.45f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Color = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock _block;

        public bool Hovered { get; private set; }

        /// <summary>
        /// U-3: brightens the object (and its children) while the pointer is over it, so the player can tell it can be
        /// used. A property block on each renderer, so shared materials are never changed.
        /// </summary>
        /// <summary>GG-4: sets one up at run time (a stealth route's listening spot), as the scene builders do in the editor.</summary>
        public void Configure(InteractableKind newKind, string newName, string node)
        {
            kind = newKind;
            displayName = newName;
            yarnNode = node;
        }

        public void SetHovered(bool on)
        {
            if (on == Hovered)
            {
                return;
            }

            Hovered = on;
            _block ??= new MaterialPropertyBlock();
            foreach (var renderer in GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer || renderer.sharedMaterial == null)
                {
                    continue;
                }

                if (!on)
                {
                    renderer.SetPropertyBlock(null);
                    continue;
                }

                var material = renderer.sharedMaterial;
                var id = material.HasProperty(BaseColor) ? BaseColor : material.HasProperty(Color) ? Color : -1;
                if (id < 0)
                {
                    continue;
                }

                var color = material.GetColor(id);
                renderer.GetPropertyBlock(_block);
                // Z-4 (R5-25): not capped at 1. A textured model's base color is white already, so the cap left it
                // exactly as it was (the ladder out of the mine never lit up); above 1 it brightens the texture.
                var lit = HoverColor(color, HoverStrength);
                _block.SetColor(id, Owned ? new UnityEngine.Color((lit.r * 1.15f) + 0.12f, lit.g * 0.55f, lit.b * 0.5f, lit.a) : lit);
                renderer.SetPropertyBlock(_block);
            }
        }

        /// <summary>The base color while hovered: brighter by <see cref="HoverBoost"/>, and never capped (see SetHovered).</summary>
        public static UnityEngine.Color HoverColor(UnityEngine.Color color) => HoverColor(color, 1f);

        /// <summary>DD-3: the hover colour at a strength (a searched body brightens less).</summary>
        public static UnityEngine.Color HoverColor(UnityEngine.Color color, float strength)
        {
            var boost = 1f + ((HoverBoost - 1f) * strength);
            var lift = 0.08f * strength;
            return new UnityEngine.Color((color.r * boost) + lift, (color.g * boost) + lift, (color.b * boost) + lift, color.a);
        }

        private void OnDisable() => SetHovered(false);
    }
}
