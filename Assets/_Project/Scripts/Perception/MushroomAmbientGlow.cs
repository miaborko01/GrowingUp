using System.Collections.Generic;
using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Natural glow for the mushrooms that aren't touch-to-glow (fairy ring, the ones on the log):
    /// their caps glow softly (emission map = cap colours only) with a slow, small breath.
    /// Part of the child's magical perception: it fades away as the player grows up.
    /// The touchable path mushrooms are handled by GlowMushrooms (same idle glow + bright touch glow).
    /// </summary>
    public class MushroomAmbientGlow : MonoBehaviour
    {
        [Tooltip("Materials of the mushroom models (renderers using them get the glow).")]
        public Material[] mushroomMaterials;
        // mushrooms under a GlowMushrooms group (touch-to-glow) are handled there and skipped here
        public float intensity = 1.1f;
        public float breathSeconds = 4f;

        readonly List<Renderer> _rends = new List<Renderer>();
        readonly List<float> _phase = new List<float>();
        MaterialPropertyBlock _mpb;
        float _lastMagic = -1f;

        void Start()
        {
            _mpb = new MaterialPropertyBlock();
            var mats = new HashSet<Material>(mushroomMaterials ?? new Material[0]);
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                bool match = false;
                foreach (var m in r.sharedMaterials) if (m != null && mats.Contains(m)) { match = true; break; }
                if (!match) continue;
                if (r.GetComponentInParent<GlowMushrooms>() != null) continue;
                _rends.Add(r); _phase.Add(Random.value * 6.2832f);
            }
        }

        void Update()
        {
            var age = AgeController.Instance;
            float magic = age != null ? Mathf.Clamp01(1f - age.Blend) : 1f;
            if (magic <= 0f && _lastMagic <= 0f) return;
            _lastMagic = magic;
            float w = 6.2832f / Mathf.Max(0.5f, breathSeconds), t = Time.time;
            for (int i = 0; i < _rends.Count; i++)
            {
                var r = _rends[i]; if (r == null) continue;
                float k = intensity * magic * (0.8f + 0.2f * Mathf.Sin(t * w + _phase[i]));
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissionColor", Color.white * k);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
