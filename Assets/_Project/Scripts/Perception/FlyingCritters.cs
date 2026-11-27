using System.Collections.Generic;
using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// A small group of animated 3D flyers (butterflies around the child, mosquitoes around the adult's
    /// head). Each one wanders on a smooth, random path around a centre, faces where it flies and plays
    /// its own wing animation (legacy Animation from the glTF import) at a random offset and speed.
    /// "Amount" (0..1) sets how many are out: they fly in/out instead of popping. Prefabs are 1 m long; "size" sets the real size.
    /// </summary>
    public class FlyingCritters : MonoBehaviour
    {
        public enum Source { ManualAmount, ChildButterflies }

        [Tooltip("One flyer (a prefab with its own animation).")]
        public GameObject[] prefabs;
        public int count = 6;
        [Tooltip("World size of one flyer (longest side, m).")]
        public float size = 0.08f;
        [Tooltip("Where they fly around. Empty = the player's head.")]
        public Transform center;
        public Vector3 centerOffset = new Vector3(0f, -0.1f, 0.3f);
        [Tooltip("Horizontal distance band from the centre (m).")]
        public float minRadius = 0.4f, maxRadius = 1.4f;
        [Tooltip("Height band relative to the centre (m).")]
        public float minHeight = -0.3f, maxHeight = 0.4f;
        public float speed = 0.5f;
        [Tooltip("How quickly the wandering path changes (higher = more jittery, e.g. mosquitoes).")]
        public float jitter = 0.35f;
        public float animSpeedMin = 0.8f, animSpeedMax = 1.2f;
        [Tooltip("Scale the band with the player's body (child small, adult big).")]
        public bool scaleWithBody = false;

        [Header("How many are out")]
        public Source source = Source.ManualAmount;
        [Range(0f, 1f)] public float amount = 1f;

        [Tooltip("Keep each model's body bones at their resting pose (the source animation also flies the model\n" +
                 "along its own path; we only want the wing flaps, our script does the flying).")]
        public bool pinBodyBones = true;

        class Pin { public Transform bone; public Vector3 pos; public Quaternion rot; }
        class Flyer { public Transform t; public Vector3 seed; public float on; public Vector3 vel; public List<Pin> pins = new List<Pin>(); }
        readonly List<Flyer> _flyers = new List<Flyer>();
        float _scatterUntil;
        Vector3 _scatterFrom;

        void Start()
        {
            if (prefabs == null || prefabs.Length == 0) return;
            for (int i = 0; i < count; i++)
            {
                var pf = prefabs[i % prefabs.Length];
                if (pf == null) continue;
                var go = Instantiate(pf, transform);
                go.name = pf.name + "_" + i;
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
                }
                var anim = go.GetComponentInChildren<Animation>();
                if (anim != null && anim.clip != null)
                {
                    anim.wrapMode = WrapMode.Loop;
                    var st = anim[anim.clip.name];
                    st.wrapMode = WrapMode.Loop;
                    st.speed = Random.Range(animSpeedMin, animSpeedMax);
                    anim.Play(anim.clip.name);
                    st.time = Random.Range(0f, st.length);
                }
                var f = new Flyer { t = go.transform, seed = new Vector3(Random.value * 100f, Random.value * 100f, Random.value * 100f) };
                if (pinBodyBones)
                    foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        // the root joint and its direct children (the body) carry the flight path; wings are deeper
                        var root = smr.rootBone; if (root == null) continue;
                        f.pins.Add(new Pin { bone = root, pos = root.localPosition, rot = root.localRotation });
                        foreach (Transform c in root) f.pins.Add(new Pin { bone = c, pos = c.localPosition, rot = c.localRotation });
                    }
                go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
                Normalize(f, anim);
                go.transform.position = Target(f, 0f);
                _flyers.Add(f);
            }
        }

        /// Measure the flyer in its animated pose and fit its model (first child) to 1 m, centred on the root.
        void Normalize(Flyer f, Animation anim)
        {
            if (f.t.childCount == 0) return;
            var inner = f.t.GetChild(0);
            for (int pass = 0; pass < 2; pass++)
            {
                if (anim != null && anim.clip != null) anim.Sample();
                foreach (var p in f.pins) if (p.bone != null) { p.bone.localPosition = p.pos; p.bone.localRotation = p.rot; }
                bool any = false; Bounds b = default;
                foreach (var smr in f.t.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var m = new Mesh(); smr.BakeMesh(m, true);
                    var v = m.vertices;
                    for (int i = 0; i < v.Length; i += 3)
                    {
                        Vector3 lp = f.t.InverseTransformPoint(smr.transform.TransformPoint(v[i]));
                        if (!any) { b = new Bounds(lp, Vector3.zero); any = true; } else b.Encapsulate(lp);
                    }
                    Destroy(m);
                }
                if (!any) return;
                float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (longest < 1e-6f) return;
                inner.localScale *= 1f / longest;
                inner.localPosition = (inner.localPosition - b.center) / longest;
            }
        }

        Transform Centre()
        {
            if (center != null) return center;
            var age = AgeController.Instance;
            return age != null ? age.Head : null;
        }

        Vector3 Target(Flyer f, float t)
        {
            var c = Centre();
            float s = scaleWithBody && AgeController.Instance != null ? AgeController.Instance.RigScale : 1f;
            Vector3 basePos = c != null ? c.position + Quaternion.Euler(0f, c.eulerAngles.y, 0f) * (centerOffset * s) : transform.position;
            float k = t * jitter;
            float ang = (Mathf.PerlinNoise(f.seed.x, k) * 2f - 0.5f) * Mathf.PI * 2f + f.seed.z;
            float rad = Mathf.Lerp(minRadius, maxRadius, Mathf.PerlinNoise(f.seed.y, k * 0.7f)) * s;
            float h = Mathf.Lerp(minHeight, maxHeight, Mathf.PerlinNoise(f.seed.z, k * 0.9f)) * s;
            return basePos + new Vector3(Mathf.Cos(ang) * rad, h, Mathf.Sin(ang) * rad);
        }

        /// Scatter: every flyer darts away from this point for a moment (a swat).
        public void Scatter(Vector3 from, float seconds = 0.8f)
        {
            _scatterFrom = from;
            _scatterUntil = Time.time + seconds;
            foreach (var f in _flyers) f.vel = (f.t.position - from).normalized * speed * 6f;
        }

        void LateUpdate()
        {
            // after the animation: undo the flight path baked into the source animation
            foreach (var f in _flyers)
                if (f.t.gameObject.activeSelf)
                    foreach (var p in f.pins) if (p.bone != null) { p.bone.localPosition = p.pos; p.bone.localRotation = p.rot; }
        }

        void Update()
        {
            if (_flyers.Count == 0) return;
            float amt = amount;
            if (source == Source.ChildButterflies)
            {
                var age = AgeController.Instance;
                if (age != null && age.settings != null)
                    amt = Mathf.Lerp(age.settings.child.butterflies ? 1f : 0f, age.settings.adult.butterflies ? 1f : 0f, age.Blend);
            }
            float t = Time.time, dt = Time.deltaTime;
            float s = scaleWithBody && AgeController.Instance != null ? AgeController.Instance.RigScale : 1f;
            bool scattering = t < _scatterUntil;
            for (int i = 0; i < _flyers.Count; i++)
            {
                var f = _flyers[i];
                bool wanted = i < Mathf.RoundToInt(amt * _flyers.Count) && !scattering;
                f.on = Mathf.MoveTowards(f.on, wanted ? 1f : 0f, dt / (wanted ? 1.2f : 0.5f));
                bool visible = f.on > 0.01f;
                if (f.t.gameObject.activeSelf != visible) f.t.gameObject.SetActive(visible);
                if (!visible) { f.t.position = Target(f, t); continue; }

                Vector3 pos = f.t.position;
                if (scattering) pos += f.vel * dt;
                else
                {
                    Vector3 goal = Target(f, t);
                    Vector3 desired = (goal - pos);
                    f.vel = Vector3.Lerp(f.vel, desired * 2.5f, dt * 3f);
                    float max = speed * (scaleWithBody ? Mathf.Max(0.3f, s) : 1f) * 2f;
                    if (f.vel.magnitude > max) f.vel = f.vel.normalized * max;
                    pos += f.vel * dt;
                }
                f.t.position = pos;
                if (f.vel.sqrMagnitude > 1e-5f)
                {
                    Vector3 fwd = f.vel; fwd.y *= 0.3f;
                    if (fwd.sqrMagnitude > 1e-6f) f.t.rotation = Quaternion.Slerp(f.t.rotation, Quaternion.LookRotation(fwd.normalized, Vector3.up), dt * 6f);
                }
                f.t.localScale = Vector3.one * (size * Mathf.SmoothStep(0f, 1f, f.on) / Mathf.Max(1e-4f, transform.lossyScale.x));
            }
        }
    }
}
