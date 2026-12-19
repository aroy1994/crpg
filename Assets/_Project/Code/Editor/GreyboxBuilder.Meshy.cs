using System.Linq;
using Crpg.Data;
using Crpg.Unity.Art;
using Crpg.Unity.Content;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor
{
    /// <summary>
    /// AA-1: the Meshy characters in the story scenes. Each helper here is tried first by the builder that used to make
    /// a Polytope figure (a named person, a human foe, a trapped miner, a town extra) and answers false or null when
    /// that character's prefab isn't on this computer, so the old figure is made instead. Who wears which model, and
    /// in which clothes tint, is data: <see cref="MeshyCast"/>.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>A named person standing in a scene (Person, LatePerson, Shop): the capsule stays, unseen, for clicks and dialogue.</summary>
        private static bool DressPersonMeshy(GameObject capsule, string name)
        {
            var character = MeshyCast.ForPerson(name);
            var figure = character != null ? MeshyCast.Spawn(character.slug) : null;
            if (figure == null)
            {
                return false;
            }

            // The capsule's center is a meter up; the figure's feet go on the ground under it, facing as the Polytope ones did.
            var feet = capsule.transform.position - new Vector3(0f, 1f, 0f);
            figure.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, 180f, 0f));
            figure.transform.SetParent(capsule.transform, true); // keeps its true size whatever the capsule's scale
            Object.DestroyImmediate(capsule.GetComponent<MeshRenderer>());
            return true;
        }

        /// <summary>A human foe or ally in a fight: the model, its weapons from the creature's data, and the animation driver.</summary>
        private static bool DressCreatureMeshy(GameObject capsule, string creatureId)
        {
            var look = MeshyCast.ForCreature(creatureId);
            var character = look != null ? MeshyCast.Find(look.model) : null;
            var body = character != null ? MeshyCast.Spawn(character.slug, look.tint) : null;
            if (body == null)
            {
                return false;
            }

            Drive(body, character);
            if (ContentSource.Registry.TryGet<CreatureData>(creatureId, out var creature))
            {
                MeshyHandProps.ArmCreature(body, creature, ContentSource.Registry, character.height);
            }

            Attach(body, capsule, 1f);
            return true;
        }

        /// <summary>One of the trapped miners: the table's "miners" in turn, each with a pick.</summary>
        private static bool DressMinerMeshy(GameObject capsule, float yaw)
        {
            var looks = MeshyCast.Data.miners;
            if (looks.Length == 0)
            {
                return false;
            }

            var look = looks[capsule.transform.GetSiblingIndex() % looks.Length];
            var character = MeshyCast.Find(look.model);
            var figure = character != null ? MeshyCast.Spawn(character.slug, look.tint) : null;
            if (figure == null)
            {
                return false;
            }

            var feet = capsule.transform.position - new Vector3(0f, capsule.transform.localScale.y, 0f);
            figure.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            figure.transform.SetParent(capsule.transform, true);
            MeshyHandProps.Pickaxe(figure, character.height);
            capsule.GetComponent<Renderer>().enabled = false;
            return true;
        }

        /// <summary>
        /// A town extra (number 1 is the first): a walker like the Polytope ones (a NavMeshAgent and the walk driver on
        /// the root, the model under it), so the routine code moves it the same way. Null when the table gives this
        /// extra no model (the children) or the model isn't built here. <paramref name="height"/> is the model's own.
        /// </summary>
        private static GameObject MeshyExtra(int number, string name, Vector3 at, out float height)
        {
            height = 0f;
            var extra = MeshyCast.ForExtra(number);
            var character = extra != null ? MeshyCast.Find(extra.model) : null;
            var figure = character != null ? MeshyCast.Spawn(character.slug, extra.tint) : null;
            if (figure == null)
            {
                return null;
            }

            height = character.height;
            var root = new GameObject(name);
            root.transform.position = at;
            figure.transform.SetParent(root.transform, false);
            // Nothing in town is far enough off screen for long enough to matter, and a culled walker would arrive unposed.
            figure.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = height;
            agent.speed = 2.2f;
            agent.angularSpeed = 720f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 0.1f;
            root.AddComponent<LookTestWalker>().StrideScale = MeshyCast.StrideScale(character);
            if (extra.role == "Miner")
            {
                MeshyHandProps.Pickaxe(figure, height);
            }

            return root;
        }

        /// <summary>
        /// The Lucky Strike's keeper and cook (the table's "tavernStaff"), at the bar. The keeper (the first) is the
        /// tavern's merchant (owner, 2026-12-18): click him to buy meals and drink and to sell food, game and fish; without
        /// his model a shopkeeper figure stands in his spot. The cook has no stand-in.
        /// </summary>
        private const string TavernName = "The Lucky Strike";
        private const string TavernMerchantId = "merchant.lucky-strike";

        private static void TavernStaff(GameObject parent)
        {
            // The bar runs along the back wall (world z about 13.4, x 14 to 20) with no room behind it, so they stand
            // at its two ends on the taproom side, facing the street.
            var spots = new[] { (at: new Vector3(15.3f, 0f, 12.5f), yaw: 170f), (at: new Vector3(19.3f, 0f, 12.5f), yaw: 200f) };
            var staff = MeshyCast.Data.tavernStaff;
            for (var i = 0; i < staff.Length && i < spots.Length; i++)
            {
                var figure = MeshyCast.Spawn(staff[i].model, staff[i].tint);
                if (figure == null)
                {
                    if (i == 0)
                    {
                        Shop(parent, TavernName, spots[i].at, TavernMerchantId, new Color(0.45f, 0.32f, 0.2f));
                    }

                    continue;
                }

                if (i == 0)
                {
                    // Not his person name: NamedLife gives a day to any clickable in "People" named after someone
                    // with a schedule, which would send this bar figure walking as a second Barnaby.
                    figure.name = TavernName + " (keeper)";
                    var click = figure.AddComponent<CapsuleCollider>();
                    click.isTrigger = true;
                    click.center = new Vector3(0f, 0.6f, 0f);
                    click.height = 1.2f;
                    click.radius = 0.4f;
                    TestMovementSceneBuilder.Interactable(figure, Crpg.Unity.World.InteractableKind.Merchant, TavernName, new string[0], merchantId: TavernMerchantId);
                }

                if (i != 0)
                {
                    figure.name = staff[i].name;
                }

                figure.transform.SetPositionAndRotation(spots[i].at, Quaternion.Euler(0f, spots[i].yaw, 0f));
                figure.transform.SetParent(parent.transform, true);

                // Not clickable, but the party walks around them.
                var block = figure.AddComponent<NavMeshObstacle>();
                block.shape = NavMeshObstacleShape.Capsule;
                block.radius = 0.3f;
                block.height = 1.2f;
                block.center = new Vector3(0f, 0.6f, 0f);
                block.carving = true;
            }
        }

        /// <summary>
        /// The companions' models for when they're in the party (<see cref="PartyFigures"/>): one ready figure each,
        /// armed from the companion's build and switched off, which the game copies onto the party slot. Made in every
        /// story scene; with no prefabs built the library is empty and the party keeps its creation figures.
        /// </summary>
        private static void PartyFigureLibrary()
        {
            var library = new GameObject("Party Figures").AddComponent<PartyFigures>();
            foreach (var character in MeshyCast.Companions)
            {
                var figure = MeshyCast.Spawn(character.slug);
                if (figure == null)
                {
                    continue;
                }

                figure.name = "Figure " + character.slug;
                figure.transform.SetParent(library.transform, false);
                Drive(figure, character);
                var build = ContentSource.Registry.OfType<BuildData>().FirstOrDefault(b => b.CompanionId == character.companion);
                if (build != null)
                {
                    MeshyHandProps.ArmBuild(figure, build, ContentSource.Registry, character.height);
                }

                figure.SetActive(false);
                library.Set(character.companion, figure);
            }

            HeroBodyLibrary(library); // BB-5: and the bodies the player's own character can wear
            UnityEditor.EditorUtility.SetDirty(library);
        }

        /// <summary>Z-6's driver on a Meshy figure: walks, runs, strikes, flinches and falls with its creature, at this model's stride.</summary>
        private static void Drive(GameObject figure, MeshyCast.Character character)
        {
            // A fighter is watched the whole fight, and its death pose must hold while the camera is elsewhere.
            figure.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            figure.AddComponent<FigureAnimator>().StrideScale = MeshyCast.StrideScale(character);
        }
    }
}
