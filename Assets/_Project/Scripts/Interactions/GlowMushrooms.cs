using System.Collections.Generic;
using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// SIDE QUEST: glowing mushrooms along the path. Touching a mushroom as the CHILD (with a hand, or by
    /// bumping into it) makes it light up for a few seconds with a little "bling" and a puff of sparkles.
    /// Every mushroom reacts to touch. If "interactive" lists some (the path), only ONE of them - the one
    /// closest to the start point - gets the purple guiding glow and outline (the optional / playful colour),
    /// to introduce the mechanic. After its first touch that glow and outline are gone for good, and no other
    /// mushroom is highlighted afterwards; the rest have no glow of their own, they only light up when touched.
    /// Empty = every mushroom glows softly all the time (the fairy ring).
    /// One manager for all mushrooms under this object (cheap: one Update, distance checks only).
    /// The mushrooms' material must have _EMISSION enabled (the builder sets this up).
    /// </summary>
    public class GlowMushrooms : MonoBehaviour
    {
        public Color glowColor = new Color(0.55f, 1f, 0.75f);
        [Tooltip("Peak emission intensity.")]
        public float intensity = 2.2f;
        public float glowSeconds = 2.5f;
        [Tooltip("Extra touch distance (m) around a mushroom's bounds for hands.")]
        public float handMargin = 0.02f;
        [Tooltip("SFX_MushroomBling (placeholder) - moved to the touched mushroom.")]
        public AudioSource bling;
        public ParticleSystem sparkle;

        [Header("Guiding glow")]
        [Tooltip("Candidates for the purple guiding glow: only the one closest to the start point is highlighted. " +
                 "All mushrooms react to touch either way. Empty = every mushroom glows softly (no outline).")]
        public Transform[] interactive;
        public Material outlineMaterial;

        [Header("Magic idle glow (child only)")]
        [Tooltip("Soft bioluminescent glow every mushroom has for the child, breathing slowly.")]
        public float idleIntensity = 1.6f;
        public float breathSeconds = 3.5f;
        [Tooltip("Each mushroom gets one of these tints (fairy colours).")]
        public Color[] idleTints = { new Color(0.45f, 1f, 0.8f), new Color(0.75f, 0.55f, 1f), new Color(1f, 0.55f, 0.85f), new Color(0.55f, 0.8f, 1f) };

        class Shroom { public bool used; public InteractOutline outline; public Renderer[] rends; public Bounds bounds; public float until; public float lit; public float phase; public Color tint; }
        readonly List<Shroom> _list = new List<Shroom>();
        MaterialPropertyBlock _mpb;
        OVRCameraRig _rig;
        public int Touches { get; private set; }
        /// The one highlighted mushroom (null = none, e.g. the fairy ring).
        public Transform Highlighted { get; private set; }
        /// True once the highlighted mushroom has been touched (its glow is gone for good).
        public bool HighlightUsed => _highlight != null && _highlight.used;
        Shroom _highlight;

        void Start()
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _rig = FindAnyObjectByType<OVRCameraRig>();
            bool guided = interactive != null && interactive.Length > 0;
            if (guided) Highlighted = ClosestToStart();
            foreach (Transform t in transform)
            {
                if (bling != null && t == bling.transform) continue;
                if (sparkle != null && t == sparkle.transform) continue;
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                bool lit = !guided || t == Highlighted;
                var s = new Shroom { used = !lit, rends = rs, bounds = b, phase = Random.value * 6.2832f,
                    tint = idleTints != null && idleTints.Length > 0 ? idleTints[_list.Count % idleTints.Length] : glowColor };
                _list.Add(s);
                if (!lit) { Apply(s, Color.black); continue; } // no glow of its own, but it still lights up when touched
                if (guided) _highlight = s;
                if (guided && outlineMaterial != null && t.GetComponent<InteractOutline>() == null)
                {
                    var o = t.gameObject.AddComponent<InteractOutline>();
                    o.outlineMaterial = outlineMaterial; o.colour = InteractOutline.OptionalPurple;
                    s.outline = o;
                    s.tint = InteractOutline.OptionalPurple; // the playful mushrooms glow purple
                    o.forAge = InteractOutline.Who.Child; o.maxAuto = 2;
                }
            }
        }

        void Update()
        {
            var age = AgeController.Instance;
            bool child = age != null && age.CurrentAge == Age.Child && !age.IsTransitioning;
            Vector3 l = Vector3.zero, r = Vector3.zero, body = Vector3.zero;
            float bodyR = 0f;
            bool hands = false, hasBody = false;
            if (child && _rig != null)
            {
                hands = true; l = _rig.leftHandAnchor.position; r = _rig.rightHandAnchor.position;
                if (age.character != null)
                {
                    hasBody = true;
                    var cc = age.character;
                    body = cc.Pose.position; bodyR = cc.Radius + 0.02f;
                }
            }

            float now = Time.time;
            float magic = age != null ? Mathf.Clamp01(1f - age.Blend) : 1f; // the idle glow fades as you grow up
            float w = 6.2832f / Mathf.Max(0.5f, breathSeconds);
            foreach (var s in _list)
            {
                if (child && now > s.until - glowSeconds + 0.6f)
                {
                    bool touched = false;
                    if (hands)
                    {
                        var b = s.bounds; b.Expand(handMargin * 2f);
                        touched = b.Contains(l) || b.Contains(r);
                    }
                    if (!touched && hasBody)
                    {
                        Vector3 c = s.bounds.center;
                        float rad = Mathf.Max(s.bounds.extents.x, s.bounds.extents.z) * 0.5f;
                        float dx = body.x - c.x, dz = body.z - c.z;
                        touched = body.y - 0.2f < s.bounds.max.y && dx * dx + dz * dz < (rad + bodyR) * (rad + bodyR);
                    }
                    if (touched) Light(s);
                }

                float target = now < s.until ? 1f : 0f;
                float k = Mathf.MoveTowards(s.lit, target, Time.deltaTime / (target > s.lit ? 0.12f : 0.8f));
                s.lit = k;
                float pulse = 1f + 0.15f * Mathf.Sin(now * 9f);
                float idle = s.used ? 0f : idleIntensity * magic * (0.8f + 0.2f * Mathf.Sin(now * w + s.phase)); // steady, natural glow with a slow, small breath
                Color col = s.tint * idle;
                if (k > 0f) col = Color.Lerp(col, glowColor * (intensity * pulse), k);
                if (magic <= 0f && k <= 0f && s.lit <= 0f && s.until < now - 2f) { if (s.phase >= 0f) { s.phase = -1f; Apply(s, Color.black); } continue; }
                if (s.phase < 0f) s.phase = Random.value * 6.2832f;
                Apply(s, col);
            }
        }

        /// The candidate closest to where the child starts (the intro spot); the first one if there is none.
        Transform ClosestToStart()
        {
            var story = StoryManager.Instance;
            Transform start = story != null ? story.SpawnFor(StoryStep.Intro) : null;
            Transform best = null; float bestD = float.MaxValue;
            foreach (var t in interactive)
            {
                if (t == null) continue;
                if (start == null) return t;
                Vector3 d = t.position - start.position; d.y = 0f;
                if (d.sqrMagnitude < bestD) { bestD = d.sqrMagnitude; best = t; }
            }
            return best;
        }

        void Apply(Shroom s, Color c)
        {
            foreach (var rend in s.rends)
            {
                rend.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissionColor", c);
                rend.SetPropertyBlock(_mpb);
            }
        }

        void Light(Shroom s)
        {
            bool wasDark = Time.time > s.until;
            s.until = Time.time + glowSeconds;
            if (!wasDark) return;
            Touches++;
            if (s == _highlight)
            {
                s.used = true; // first touch: its guiding glow goes away for good
                if (s.outline != null) s.outline.MarkUsed();
            }
            Vector3 top = new Vector3(s.bounds.center.x, s.bounds.max.y, s.bounds.center.z);
            if (bling != null) { bling.transform.position = top; bling.pitch = Random.Range(0.92f, 1.12f); bling.Play(); }
            if (sparkle != null) { sparkle.transform.position = top; sparkle.Play(); }
        }
    }
}
