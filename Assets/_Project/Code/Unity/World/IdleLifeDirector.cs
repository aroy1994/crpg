using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Art;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-8: the small life laid over every standing figure near the view, after its clip has posed it: the head turns
    /// to someone nearby now and then, the weight shifts, shoulders hunch in the rain and hands go out to a fire. Only
    /// bones are turned (the clip underneath plays on), so it works on every body the character table makes, with no
    /// new clips. Numbers are in the world-life settings (animation.idle).
    /// </summary>
    public sealed class IdleLifeDirector : MonoBehaviour
    {
        private sealed class Life
        {
            public Animator Animator;
            public Renderer Skin;
            public Transform Head, Neck, Spine, Chest, Hips, LeftArm, RightArm, LeftFore, RightFore;
            public Transform LookAt;
            public Transform TalkTo, TalkToHead;
            public float NextLook;
            public float Look, Rain, Fire, Phase;
            public Vector3 LastPrint;
            public bool LeftFoot;
        }

        private readonly Dictionary<Animator, Life> _lives = new Dictionary<Animator, Life>();
        private readonly List<Transform> _fires = new List<Transform>();
        private readonly Queue<(GameObject go, float at)> _prints = new Queue<(GameObject, float)>();
        private float _nextScan;
        private Material _printMaterial;
        private MaterialPropertyBlock _block;

        public static IdleLifeDirector Instance { get; private set; }

        /// <summary>For tests: how far the small life is blended in on a figure (look, rain, fire), or null.</summary>
        public (float look, float rain, float fire)? State(Animator animator) =>
            animator != null && _lives.TryGetValue(animator, out var life) ? (life.Look, life.Rain, life.Fire) : ((float, float, float)?)null;

        /// <summary>The figures given the small life (for tests).</summary>
        public IEnumerable<Animator> Figures => _lives.Keys.Where(a => a != null);

        /// <summary>Footprints on the ground now (for tests).</summary>
        public int Prints => _prints.Count;

        private static IdleLifeData Settings =>
            ContentSource.Registry?.OfType<SettingsData>().Select(s => s.WorldLife?.Animation?.Idle).FirstOrDefault(a => a != null) ?? new IdleLifeData();

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            var settings = Settings;
            if (Time.time >= _nextScan)
            {
                Scan();
                _nextScan = Time.time + 2f;
            }

            var camera = Camera.main;
            var focus = camera != null ? camera.transform.position + (camera.transform.forward * 20f) : Vector3.zero;
            var rain = WeatherDirector.Instance != null ? Mathf.Clamp01(WeatherDirector.Instance.RainAmount) : 0f;
            var talking = Crpg.Unity.Dialogue.DialogueController.IsAnyOpen;
            var soft = WeatherDirector.Wetness >= settings.PrintWetness || TownStateDirector.Frost;
            foreach (var life in _lives.Values)
            {
                if (life.Animator == null)
                {
                    continue;
                }

                // The rain on a figure follows the weather wherever it stands, so one walking into view (or one a test
                // reads) is already hunched rather than starting dry; only the bone work below is limited to the view.
                life.Rain = Mathf.MoveTowards(life.Rain, rain, Time.deltaTime * settings.Blend * 0.5f);
                if (!life.Animator.isActiveAndEnabled)
                {
                    continue;
                }

                var body = life.Animator.transform;
                var flat = body.position - focus;
                flat.y = 0f;
                if (flat.sqrMagnitude > settings.Range * settings.Range * 4f)
                {
                    continue;
                }

                var moving = Moving(life.Animator);
                if (soft && moving)
                {
                    Footprint(life, settings);
                }

                // Only over a pose the clip has just written: a culled Animator leaves its bones alone, and turning them
                // again every frame would wind them round.
                Apply(life, settings, rain, talking, moving, life.Skin != null && life.Skin.isVisible && life.Animator.speed > 0f);
            }

            FadePrints(settings);
        }

        private void Scan()
        {
            foreach (var animator in FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (!_lives.ContainsKey(animator) && animator.isHuman && animator.avatar != null)
                {
                    _lives[animator] = Make(animator);
                }
            }

            foreach (var gone in _lives.Keys.Where(a => a == null).ToList())
            {
                _lives.Remove(gone);
            }

            _fires.Clear();
            _fires.AddRange(FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled && l.name.Contains("Fire")).Select(l => l.transform));
        }

        private static Life Make(Animator animator) => new Life
        {
            Animator = animator,
            Skin = animator.GetComponentInChildren<SkinnedMeshRenderer>(),
            Head = animator.GetBoneTransform(HumanBodyBones.Head),
            Neck = animator.GetBoneTransform(HumanBodyBones.Neck),
            Spine = animator.GetBoneTransform(HumanBodyBones.Spine),
            Chest = animator.GetBoneTransform(HumanBodyBones.Chest),
            Hips = animator.GetBoneTransform(HumanBodyBones.Hips),
            LeftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm),
            RightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm),
            LeftFore = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm),
            RightFore = animator.GetBoneTransform(HumanBodyBones.RightLowerArm),
            Phase = Random.value * 10f,
            NextLook = Time.time + Random.Range(0.5f, 4f),
            LastPrint = animator.transform.position,
        };

        private static bool Moving(Animator animator)
        {
            var agent = animator.GetComponentInParent<UnityEngine.AI.NavMeshAgent>();
            return agent != null && agent.enabled && agent.velocity.sqrMagnitude > 0.09f;
        }

        /// <summary>Playtest #3: how far the shoulders share a look at someone being talked with (degrees).</summary>
        public const float ShoulderYaw = 35f;

        /// <summary>For tests: who this figure is looking at for a conversation or a bark, or null.</summary>
        public Transform TalkLook(Animator animator) =>
            animator != null && _lives.TryGetValue(animator, out var life) ? life.TalkTo : null;

        private void Apply(Life life, IdleLifeData s, float rain, bool talking, bool moving, bool pose)
        {
            var body = life.Animator.transform;
            var dt = Time.deltaTime * s.Blend;
            var talkTo = TalkTarget(life, body);

            if (Time.time >= life.NextLook)
            {
                life.NextLook = Time.time + Random.Range(s.LookEveryMin, s.LookEveryMax);
                life.LookAt = Random.value < 0.35f ? null : Nearby(body, s.LookRange);
            }

            var fire = moving ? null : _fires.FirstOrDefault(f => f != null && Flat(f.position - body.position).sqrMagnitude < s.FireRange * s.FireRange);
            // Playtest #3: in a conversation or under a bark the head goes to who they're talking with (it used to rest
            // while anyone talked, so a seated person who can't turn never looked at the hero).
            life.Look = Mathf.MoveTowards(life.Look, talkTo != null || (life.LookAt != null && !moving && !talking) ? 1f : 0f, dt);
            life.Fire = Mathf.MoveTowards(life.Fire, fire != null ? 1f : 0f, dt);
            if (!pose)
            {
                return;
            }

            if (!moving && life.Hips != null)
            {
                // The weight shifts from foot to foot.
                var sway = Mathf.Sin((Time.time + life.Phase) * Mathf.PI * 2f / Mathf.Max(1f, s.SwaySeconds));
                life.Hips.position += body.right * (sway * s.SwayMeters);
                life.Hips.rotation = Quaternion.AngleAxis(sway * 1.5f, body.forward) * life.Hips.rotation;
            }

            var back = life.Chest != null ? life.Chest : life.Spine;
            if (back != null && life.Rain > 0.01f)
            {
                back.rotation = Quaternion.AngleAxis(s.RainHunch * life.Rain, body.right) * back.rotation;
            }

            if (life.Fire > 0.01f)
            {
                if (fire != null)
                {
                    var toward = Flat(fire.position - body.position);
                    // Playtest #3: not while a conversation is on: it would turn them back from whoever they face.
                    if (toward.sqrMagnitude > 0.01f && !moving && !talking)
                    {
                        // Turn the whole figure to the fire a little at a time (only figures standing still).
                        var agent = life.Animator.GetComponentInParent<UnityEngine.AI.NavMeshAgent>();
                        var root = agent != null ? agent.transform : life.Animator.transform;
                        root.rotation = Quaternion.RotateTowards(root.rotation, Quaternion.LookRotation(toward), 60f * Time.deltaTime);
                    }
                }

                // Hands out to the warmth: the upper arms come forward, the forearms bend up.
                foreach (var (arm, fore) in new[] { (life.LeftArm, life.LeftFore), (life.RightArm, life.RightFore) })
                {
                    if (arm != null)
                    {
                        arm.rotation = Quaternion.AngleAxis(-s.FireUpperArm * life.Fire, body.right) * arm.rotation;
                    }

                    if (fore != null)
                    {
                        fore.rotation = Quaternion.AngleAxis(-s.FireForearm * life.Fire, body.right) * fore.rotation;
                    }
                }
            }

            var head = life.Head != null ? life.Head : life.Neck;
            if (head != null)
            {
                var down = (s.RainHeadDown * life.Rain) + (8f * life.Fire);
                if (down > 0.01f)
                {
                    head.rotation = Quaternion.AngleAxis(down, body.right) * head.rotation;
                }

                if (life.Look > 0.01f && talkTo != null)
                {
                    LookRound(life, body, head, talkTo, s);
                }
                else if (life.Look > 0.01f && life.LookAt != null)
                {
                    var to = Flat(life.LookAt.position - body.position);
                    var yaw = Mathf.Clamp(Vector3.SignedAngle(Flat(body.forward), to, Vector3.up), -s.LookMaxYaw, s.LookMaxYaw);
                    head.rotation = Quaternion.AngleAxis(yaw * life.Look, Vector3.up) * head.rotation;
                }
            }
        }

        /// <summary>
        /// Playtest #3: who the figure's owner is turned to by <see cref="Crpg.Unity.Dialogue.ConversationFacing"/> (a
        /// conversation or a bark): their head if they have one, else them. Null when nobody, or when lying in bed.
        /// </summary>
        private static Transform TalkTarget(Life life, Transform body)
        {
            Transform target = null;
            if (Crpg.Unity.Dialogue.ConversationFacing.Any)
            {
                var owner = Crpg.Unity.Dialogue.ConversationFacing.BodyOf(body);
                if (!Crpg.Unity.Dialogue.ConversationFacing.Lying(owner))
                {
                    target = Crpg.Unity.Dialogue.ConversationFacing.LookTarget(owner);
                }
            }

            if (target != life.TalkTo)
            {
                life.TalkTo = target;
                var animator = target != null ? target.GetComponentInChildren<Animator>() : null;
                life.TalkToHead = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            }

            return life.TalkTo == null ? null : life.TalkToHead != null ? life.TalkToHead : life.TalkTo;
        }

        /// <summary>
        /// Playtest #3: the head and shoulders turn to someone being talked with. A standing figure has already been
        /// turned to face them, so this is small; a seated or kneeling one (who isn't spun on the spot) twists to look.
        /// </summary>
        private static void LookRound(Life life, Transform body, Transform head, Transform target, IdleLifeData s)
        {
            var to = Flat(target.position - head.position);
            if (to.sqrMagnitude < 0.01f)
            {
                return;
            }

            var total = Mathf.Clamp(Vector3.SignedAngle(Flat(body.forward), to, Vector3.up), -(s.LookMaxYaw + ShoulderYaw), s.LookMaxYaw + ShoulderYaw);
            var shoulders = Mathf.Clamp(total * 0.4f, -ShoulderYaw, ShoulderYaw);
            var back = life.Chest != null ? life.Chest : life.Spine;
            if (back != null && back != head)
            {
                back.rotation = Quaternion.AngleAxis(shoulders * life.Look, Vector3.up) * back.rotation;
            }
            else
            {
                shoulders = 0f;
            }

            var neck = Mathf.Clamp(total - shoulders, -s.LookMaxYaw, s.LookMaxYaw);
            head.rotation = Quaternion.AngleAxis(neck * life.Look, Vector3.up) * head.rotation;
        }

        /// <summary>Someone (or failing that, something to use) near this figure, other than itself.</summary>
        private Transform Nearby(Transform body, float range)
        {
            var near = _lives.Values
                .Where(l => l.Animator != null && l.Animator.transform != body)
                .Select(l => l.Head != null ? l.Head : l.Animator.transform)
                .Where(t => Flat(t.position - body.position).sqrMagnitude < range * range)
                .ToList();
            return near.Count == 0 ? null : near[Random.Range(0, near.Count)];
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private void Footprint(Life life, IdleLifeData s)
        {
            var body = life.Animator.transform;
            if (Flat(body.position - life.LastPrint).sqrMagnitude < s.PrintStep * s.PrintStep)
            {
                return;
            }

            life.LastPrint = body.position;
            life.LeftFoot = !life.LeftFoot;
            if (_printMaterial == null)
            {
                _printMaterial = Resources.Load<Material>("Prints/Footprint");
                if (_printMaterial == null)
                {
                    return;
                }
            }

            var at = body.position + (body.right * (life.LeftFoot ? -0.11f : 0.11f));
            if (Physics.Raycast(at + (Vector3.up * 1.5f), Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                at = hit.point;
            }

            var print = GameObject.CreatePrimitive(PrimitiveType.Quad);
            print.name = "Footprint";
            Destroy(print.GetComponent<Collider>());
            print.transform.SetPositionAndRotation(at + (Vector3.up * 0.02f), Quaternion.LookRotation(Vector3.down, Flat(body.forward)));
            print.transform.localScale = new Vector3(0.13f, 0.28f, 1f);
            var renderer = print.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _printMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _prints.Enqueue((print, Time.time));
            while (_prints.Count > s.MaxPrints)
            {
                Destroy(_prints.Dequeue().go);
            }
        }

        private void FadePrints(IdleLifeData s)
        {
            while (_prints.Count > 0 && (_prints.Peek().go == null || Time.time - _prints.Peek().at > s.PrintSeconds))
            {
                var old = _prints.Dequeue();
                if (old.go != null)
                {
                    Destroy(old.go);
                }
            }

            _block ??= new MaterialPropertyBlock();
            var frost = TownStateDirector.Frost && WeatherDirector.Wetness < s.PrintWetness;
            foreach (var (go, at) in _prints)
            {
                var left = 1f - ((Time.time - at) / s.PrintSeconds);
                // In mud a print is a dark press; in frost it's a darker mark where the white was trodden off.
                var colour = frost ? new Color(0.35f, 0.38f, 0.36f, 0.35f * left) : new Color(0.16f, 0.12f, 0.08f, 0.45f * left);
                _block.SetColor("_BaseColor", colour);
                go.GetComponent<MeshRenderer>().SetPropertyBlock(_block);
            }
        }
    }
}
