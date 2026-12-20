using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Animation;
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

            /// <summary>QB-10: the fight's driver on this figure, if any (a body that's down lies still).</summary>
            public FigureAnimator Figure;
            public Transform Head, Neck, Spine, Chest, Hips, LeftArm, RightArm, LeftFore, RightFore;
            public Transform LookAt;
            public Transform TalkTo, TalkToHead;
            public float NextLook;
            public float Look, Rain, Fire, Phase;
            public Vector3 LastPrint;
            public bool LeftFoot;

            // QB-7: the body that owns the figure, its own way of standing, its next small fidget, and where its eyes go.
            public Transform Owner;
            public float Posture;
            public float NextFidget, FidgetStart = -100f;
            public int FidgetKind;
            public float EyeYaw, EyePitch;
        }

        /// <summary>QB-7: the small things a standing figure does now and then (each lasts a second or two).</summary>
        private enum Fidget
        {
            LookDown = 0,
            Stretch = 1,
            ShiftWeight = 2,
            GlanceBack = 3,
        }

        private static readonly float[] FidgetSeconds = { 1.8f, 2.2f, 2.6f, 1.4f };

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

        private void Awake()
        {
            Instance = this;
            // QB-7: feet on the ground goes wherever the small life does (after it, and after conversations turn people).
            if (GetComponent<FootGrounding>() == null)
            {
                gameObject.AddComponent<FootGrounding>();
            }
        }

        /// <summary>
        /// QB-7: where a figure's eyes are turned now, beyond the head (degrees; yaw right, pitch down), for a face that
        /// has eyes to move (the UMA bodies). (0, 0) for a figure without the small life.
        /// </summary>
        public (float yaw, float pitch) EyeAim(Animator animator) =>
            animator != null && _lives.TryGetValue(animator, out var life) ? (life.EyeYaw, life.EyePitch) : (0f, 0f);

        /// <summary>QB-7: true while the figure is turned to someone in a conversation or a bark (the face listens or speaks).</summary>
        public bool InConversation(Animator animator) => animator != null && _lives.TryGetValue(animator, out var life) && life.TalkTo != null;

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
            // QB-7: measured from where the camera looks on the ground, so zooming in or out keeps the same figures alive.
            var focus = camera != null ? FootGrounding.LookPoint(camera) : Vector3.zero;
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

                if (life.Figure != null && life.Figure.ShowsDown)
                {
                    // QB-10: the dead (and the knocked-out) settle into a still final pose: no breath, no glance, no
                    // turning to a fire, no weight shift.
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
                // QB-7: the looks (head, eyes) only for figures near the middle of the view; breathing and weight for all in range.
                var detail = flat.sqrMagnitude <= settings.DetailRange * settings.DetailRange;
                Apply(life, settings, rain, talking, moving, life.Skin != null && life.Skin.isVisible && life.Animator.speed > 0f, detail);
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
            Figure = animator.GetComponentInParent<FigureAnimator>(),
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
            Owner = Crpg.Unity.Dialogue.ConversationFacing.BodyOf(animator.transform),
            Posture = Random.Range(-1f, 1f),
            NextFidget = Time.time + Random.Range(4f, 16f),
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

        private void Apply(Life life, IdleLifeData s, float rain, bool talking, bool moving, bool pose, bool detail)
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

            // QB-7: a still figure now and then does some small thing (looks at their feet, stretches, shifts their weight,
            // glances over a shoulder); never while walking, seated, talking or warming their hands.
            var seated = Crpg.Unity.Dialogue.ConversationFacing.KeepsPose(life.Owner);
            var fidget = Fidgeting(life, s, !moving && !seated && talkTo == null && life.Fire < 0.01f);

            if (!moving && life.Hips != null && !seated)
            {
                // The weight shifts from foot to foot, unevenly (a slow wander, not a metronome), more in a weight-shift fidget.
                var t = (Time.time + life.Phase) * Mathf.PI * 2f / Mathf.Max(1f, s.SwaySeconds);
                var sway = (Mathf.Sin(t) * 0.75f) + ((Mathf.PerlinNoise(life.Phase, Time.time * 0.11f) - 0.5f) * 0.9f);
                sway += fidget.kind == Fidget.ShiftWeight ? fidget.amount * 2.2f * Mathf.Sign(life.Posture + 0.01f) : 0f;
                life.Hips.position += body.right * (sway * s.SwayMeters);
                life.Hips.rotation = Quaternion.AngleAxis(sway * 1.5f, body.forward) * life.Hips.rotation;
            }

            var back = life.Chest != null ? life.Chest : life.Spine;
            if (back != null)
            {
                // QB-7: breathing: the chest rises and settles (less while walking), and a stretch arches the back.
                var breath = Mathf.Sin((Time.time + (life.Phase * 1.7f)) * Mathf.PI * 2f / Mathf.Max(1f, s.BreathSeconds));
                var arch = (breath * s.BreathDegrees * (moving ? 0.4f : 1f)) + (fidget.kind == Fidget.Stretch ? fidget.amount * 5f : 0f);
                back.rotation = Quaternion.AngleAxis(-arch, body.right) * back.rotation;
                if (life.Spine != null && life.Spine != back)
                {
                    life.Spine.rotation = Quaternion.AngleAxis(-arch * 0.35f, body.right) * life.Spine.rotation;
                }
            }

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

            life.EyeYaw = Mathf.MoveTowards(life.EyeYaw, 0f, Time.deltaTime * 60f);
            life.EyePitch = Mathf.MoveTowards(life.EyePitch, 0f, Time.deltaTime * 60f);
            var head = life.Head != null ? life.Head : life.Neck;
            if (head != null)
            {
                var down = (s.RainHeadDown * life.Rain) + (8f * life.Fire) + (fidget.kind == Fidget.LookDown ? fidget.amount * 16f : 0f)
                    - (fidget.kind == Fidget.Stretch ? fidget.amount * 7f : 0f);
                if (Mathf.Abs(down) > 0.01f)
                {
                    head.rotation = Quaternion.AngleAxis(down, body.right) * head.rotation;
                }

                // QB-7: each face holds its head a little its own way (a slight tilt), drifting slowly.
                var tilt = (life.Posture * s.PostureDegrees) + ((Mathf.PerlinNoise(Time.time * 0.07f, life.Phase) - 0.5f) * 2f);
                head.rotation = Quaternion.AngleAxis(tilt, body.forward) * head.rotation;

                if (detail && life.Look > 0.01f && talkTo != null)
                {
                    Look(life, body, head, talkTo, LimitsFor(s, talk: true));
                }
                else if (detail && life.Look > 0.01f && life.LookAt != null)
                {
                    Look(life, body, head, life.LookAt, LimitsFor(s, talk: false));
                }
                else if (fidget.kind == Fidget.GlanceBack)
                {
                    var yaw = fidget.amount * 55f * Mathf.Sign(life.Posture + 0.01f);
                    head.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * head.rotation;
                    life.EyeYaw = yaw * 0.3f;
                }
            }
        }

        /// <summary>QB-7: the look limits from the settings: a glance turns eyes and head; a talk brings the shoulders round too.</summary>
        private static LookLimits LimitsFor(IdleLifeData s, bool talk)
        {
            var limits = talk ? LookLimits.Talk : LookLimits.Glance;
            limits.MaxHeadYaw = s.LookMaxYaw;
            if (talk)
            {
                limits.MaxChestYaw = ShoulderYaw;
            }

            return limits;
        }

        /// <summary>
        /// QB-7: the small fidget playing now and how far into it (0 to 1 and back), starting a new one now and then for a
        /// figure that may (standing still, nothing else going on).
        /// </summary>
        private static (Fidget kind, float amount) Fidgeting(Life life, IdleLifeData s, bool may)
        {
            var kind = (Fidget)life.FidgetKind;
            var into = Time.time - life.FidgetStart;
            var length = FidgetSeconds[life.FidgetKind];
            if (into < length)
            {
                return (kind, Mathf.Sin(Mathf.PI * into / length) * (may ? 1f : 0f));
            }

            if (may && Time.time >= life.NextFidget)
            {
                life.FidgetKind = Random.Range(0, FidgetSeconds.Length);
                life.FidgetStart = Time.time;
                life.NextFidget = Time.time + Random.Range(s.FidgetEveryMin, s.FidgetEveryMax);
            }

            return ((Fidget)(-1), 0f);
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
        /// QB-7: shared out by <see cref="HeadLook"/> within limits: the eyes lead, the head follows, then the shoulders, and
        /// the head tips up or down to the other's face (a child, someone seated, someone on the steps).
        /// </summary>
        private static void Look(Life life, Transform body, Transform head, Transform target, LookLimits limits)
        {
            var offset = target.position - head.position;
            var to = Flat(offset);
            if (to.sqrMagnitude < 0.01f)
            {
                return;
            }

            var yaw = Vector3.SignedAngle(Flat(body.forward), to, Vector3.up);
            var pitch = Mathf.Atan2(-offset.y, to.magnitude) * Mathf.Rad2Deg;
            var look = HeadLook.Split(yaw, pitch, limits);
            var back = life.Chest != null ? life.Chest : life.Spine;
            var chest = look.ChestYaw;
            if (back != null && back != head)
            {
                back.rotation = Quaternion.AngleAxis(chest * life.Look, Vector3.up) * back.rotation;
            }
            else
            {
                chest = 0f;
            }

            // A chest that can't turn leaves its share to the head (as far as the head goes).
            var headYaw = Mathf.Clamp(look.HeadYaw + (look.ChestYaw - chest), -limits.MaxHeadYaw, limits.MaxHeadYaw);
            head.rotation = Quaternion.AngleAxis(headYaw * life.Look, Vector3.up) * head.rotation;
            head.rotation = Quaternion.AngleAxis(look.HeadPitch * life.Look, Quaternion.AngleAxis(headYaw * life.Look, Vector3.up) * body.right) * head.rotation;
            life.EyeYaw = look.EyeYaw * life.Look;
            life.EyePitch = look.EyePitch * life.Look;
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
