using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Head-locked colour overlay (child of CenterEyeAnchor, part of the PLAYER): flashes during the
    /// transformation and the final fade to black. Uses GrowingUp/ScreenFade on a small inside-out sphere.
    /// SetLids(): eyelids closing / opening (the blinks when the player wakes up as the adult).
    /// </summary>
    public class ScreenOverlay : MonoBehaviour
    {
        public static ScreenOverlay Instance { get; private set; }
        public Renderer sphere;
        Material _mat;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int LidsId = Shader.PropertyToID("_Lids");

        public Color Current { get; private set; }
        public float Lids { get; private set; }

        void Awake()
        {
            Instance = this;
            if (sphere == null) sphere = GetComponent<Renderer>();
            if (sphere != null) _mat = sphere.material;
            Set(Color.clear);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Set(Color c)
        {
            Current = c;
            if (_mat != null) _mat.SetColor(ColorId, c);
            UpdateVisible();
        }

        /// Eyelids: 0 = open, 1 = shut.
        public void SetLids(float closed)
        {
            Lids = Mathf.Clamp01(closed);
            if (_mat != null) _mat.SetFloat(LidsId, Lids);
            UpdateVisible();
        }

        void UpdateVisible() { if (sphere != null) sphere.enabled = Current.a > 0.002f || Lids > 0.001f; }
    }
}
