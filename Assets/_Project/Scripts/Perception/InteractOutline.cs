using System.Collections.Generic;
using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Slowly pulsing border (1 s) around something the player can use right now, so it is clear what to
    /// interact with: YELLOW for mandatory tasks (the rock at the log, stepping stones, berries, the adult's
    /// branches and bridge logs), PURPLE for optional, playful things (some mushrooms, one dandelion, the teddy).
    /// "Wait for reveal": stays dark until the task's hint has appeared (TutorialHints calls Reveal()).
    /// One-time: once the object has been used (grabbed, touched, stepped on) it never glows again. Built at runtime as an inverted-hull copy of the object's biggest meshes
    /// (child objects named "Outline"), no colliders, no shadows. Shown only for the right age, during
    /// its story step, while the thing is still usable, and when the player is near.
    /// Style "Tint" (for see-through leaves, where a border would cover them in solid colour): instead of a
    /// border the target meshes themselves glow softly in the colour, pulsing (the adult's bush).
    /// </summary>
    public class InteractOutline : MonoBehaviour
    {
        public enum Who { Child, Adult, Any }
        public enum Style { Border, Tint }

        public static readonly Color MandatoryYellow = new Color(1f, 0.84f, 0.25f, 1f);
        public static readonly Color OptionalPurple = new Color(0.74f, 0.5f, 1f, 1f);

        public Material outlineMaterial;
        [Tooltip("Border = pulsing border around the object. Tint = the target meshes glow softly in the colour.")]
        public Style style = Style.Border;
        [Tooltip("Tint only: peak glow strength.")]
        public float tintStrength = 0.6f;
        [Tooltip("Yellow = mandatory task, purple = optional / playful.")]
        public Color colour = new Color(1f, 0.84f, 0.25f, 1f);
        [Tooltip("Stay dark until Reveal() (the task's hint has appeared).")]
        public bool waitForReveal;
        [Tooltip("Never glow again once the object has been grabbed (or MarkUsed() was called).")]
        public bool oneTime = true;
        public bool Used { get; private set; }
        bool _revealed;
        public void Reveal() => _revealed = true;
        public void MarkUsed() { Used = true; }
        public Who forAge = Who.Any;
        [Tooltip("Only show while the story is at this step.")]
        public bool onlyDuringStep;
        public StoryStep step;
        [Tooltip("Hide once this item is used up (locked into place / eaten).")]
        public GrabbableItem item;
        [Tooltip("Hide once this dandelion is blown.")]
        public Dandelion dandelion;
        [Tooltip("Meshes to outline. Empty = the biggest mesh renderers on this object and its children.")]
        public Renderer[] targets;
        [Tooltip("Max meshes outlined when picked automatically (keeps draw calls low).")]
        public int maxAuto = 3;
        [Tooltip("Only show when the player's head is within this distance (m).")]
        public float showDistance = 6f;
        [Tooltip("Border width relative to the object's size, clamped to [minWidth, maxWidth] metres.")]
        public float relativeWidth = 0.021f, minWidth = 0.0024f, maxWidth = 0.012f;

        readonly List<GameObject> _hulls = new List<GameObject>();
        readonly List<Material> _tinted = new List<Material>();
        bool _on = true;
        float _tint;

        void Start()
        {
            if (item == null) item = GetComponentInParent<GrabbableItem>();
            if (style == Style.Tint) { SetUpTint(); return; }
            if (outlineMaterial == null) { enabled = false; return; }
            var list = new List<Renderer>();
            if (targets != null) foreach (var r in targets) if (r != null) list.Add(r);
            if (list.Count == 0)
            {
                foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.name == "Outline" || r.GetComponentInParent<ParticleSystem>() != null) continue;
                    if (r.transform.name.StartsWith("[BuildingBlock]") || HasAncestorNamed(r.transform, "[BuildingBlock]")) continue;
                    list.Add(r);
                }
                list.Sort((a, b) => Volume(b).CompareTo(Volume(a)));
                if (list.Count > maxAuto) list.RemoveRange(maxAuto, list.Count - maxAuto);
            }

            var mpb = new MaterialPropertyBlock();
            foreach (var r in list)
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var go = new GameObject("Outline");
                go.layer = r.gameObject.layer;
                go.transform.SetParent(r.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                // every sub-mesh gets the border (a mushroom cap is top + gills: one material would outline only one)
                var mats = new Material[Mathf.Max(1, mf.sharedMesh.subMeshCount)];
                for (int i = 0; i < mats.Length; i++) mats[i] = outlineMaterial;
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                Vector3 s = r.bounds.size;
                float size = Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * 0.5f + Mathf.Max(s.x, Mathf.Max(s.y, s.z)) * 0.5f;
                mpb.SetFloat("_Width", Mathf.Clamp(size * relativeWidth, minWidth, maxWidth));
                mpb.SetColor("_Color", colour);
                mr.SetPropertyBlock(mpb);
                _hulls.Add(go);
            }
            Apply(false);
        }

        /// Tint: the targets get their own copies of their materials with emission on (dark until shown).
        void SetUpTint()
        {
            if (targets == null) return;
            foreach (var r in targets)
            {
                if (r == null) continue;
                foreach (var m in r.materials) // instances, only for these few renderers
                {
                    if (!m.HasProperty("_EmissionColor")) continue;
                    m.EnableKeyword("_EMISSION");
                    // glow through the leaf texture, so the leaves keep their detail instead of turning flat
                    if (m.HasProperty("_BaseMap") && m.HasProperty("_EmissionMap") && m.GetTexture("_BaseMap") != null)
                    {
                        m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
                        m.SetTextureScale("_EmissionMap", m.GetTextureScale("_BaseMap"));
                        m.SetTextureOffset("_EmissionMap", m.GetTextureOffset("_BaseMap"));
                    }
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    m.SetColor("_EmissionColor", Color.black);
                    _tinted.Add(m);
                }
            }
            _on = false;
        }

        void Tint(float k)
        {
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * Mathf.PI * 2f); // 1 s, like the border
            Color c = colour * (tintStrength * k * pulse);
            foreach (var m in _tinted) if (m != null) m.SetColor("_EmissionColor", c);
        }

        static float Volume(Renderer r) { var s = r.bounds.size; return s.x * s.y * s.z; }

        static bool HasAncestorNamed(Transform t, string prefix)
        {
            for (var p = t.parent; p != null; p = p.parent) if (p.name.StartsWith(prefix)) return true;
            return false;
        }

        void Update()
        {
            bool on = true;
            var age = AgeController.Instance;
            if (age != null)
            {
                if (age.IsTransitioning) on = false;
                else if (forAge == Who.Child && age.CurrentAge != Age.Child) on = false;
                else if (forAge == Who.Adult && age.CurrentAge != Age.Adult) on = false;
                if (on && age.Head != null && showDistance > 0f &&
                    (age.Head.position - transform.position).sqrMagnitude > showDistance * showDistance) on = false;
            }
            if (on && onlyDuringStep)
            {
                var story = StoryManager.Instance;
                on = story != null && story.Is(step);
            }
            if (on && item != null && (item.Locked || !item.gameObject.activeInHierarchy)) on = false;
            if (on && dandelion != null && dandelion.Blown) on = false;
            if (oneTime && item != null && item.WasEverGrabbed) Used = true;
            if (Used || (waitForReveal && !_revealed)) on = false;
            if (on != _on) Apply(on);
            if (style == Style.Tint && (_tint > 0f || _on))
            {
                _tint = Mathf.MoveTowards(_tint, _on ? 1f : 0f, Time.deltaTime / 0.4f);
                Tint(_tint);
            }
        }

        void Apply(bool on)
        {
            _on = on;
            foreach (var h in _hulls) if (h != null) h.SetActive(on);
        }

        void OnDisable()
        {
            foreach (var h in _hulls) if (h != null) h.SetActive(false);
            _on = false; _tint = 0f;
            foreach (var m in _tinted) if (m != null) m.SetColor("_EmissionColor", Color.black);
        }

        void OnDestroy() { foreach (var m in _tinted) if (m != null) Destroy(m); }
    }
}
