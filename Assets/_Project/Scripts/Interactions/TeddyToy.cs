using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// The teddy bear by the front door. As the CHILD: pick it up (Meta Grab Interaction), shake it, or hug it
    /// (bring it close to your face) and a boy giggles while you play with it; letting go fades the giggle out. At the END, in the adult's grey world, the teddy is the one thing that
    /// still glows softly (warm, slow pulse) - the last bit of childhood magic, wherever the child left it.
    /// </summary>
    [RequireComponent(typeof(GrabbableItem))]
    public class TeddyToy : MonoBehaviour
    {
        [Tooltip("SFX_ChildLaughter_Teddy - Audio/SFX_TeddyBoyGiggle_Loud.wav (boy giggling).")]
        public AudioSource laughter;
        [Range(0f, 1f)] public float laughVolume = 1f;
        [Tooltip("Seconds the giggle takes to fade out after letting go of the teddy.")]
        public float laughFadeOut = 0.8f;
        [Tooltip("Shaking the teddy this fast (m/s) also makes the child laugh.")]
        public float shakeSpeed = 1.2f;
        [Tooltip("Teddy within this distance (m, world) of the mouth zone while held counts as a hug.")]
        public float hugRadius = 0.12f;

        /// The child has hugged the teddy (brought it to the face) at least once.
        public bool Hugged { get; private set; }
        /// Middle of the teddy's mesh (the transform's pivot is at its feet).
        public Vector3 Centre
        {
            get
            {
                if (_rends == null || _rends.Length == 0) return transform.position;
                var b = _rends[0].bounds;
                for (int i = 1; i < _rends.Length; i++) if (_rends[i] != null) b.Encapsulate(_rends[i].bounds);
                return b.center;
            }
        }

        [Header("Glow at the end (adult)")]
        public Color glowColor = new Color(1f, 0.72f, 0.4f);
        public float glowIntensity = 1.6f;
        public ParticleSystem sparkles;

        GrabbableItem _item;
        Renderer[] _rends;
        MaterialPropertyBlock _mpb;
        bool _wasHeld, _wasHug;
        float _laughFade;
        Vector3 _lastPos;
        float _glow;

        void Awake()
        {
            _item = GetComponent<GrabbableItem>();
            _rends = GetComponentsInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
            _lastPos = transform.position;
        }

        void Update()
        {
            var age = AgeController.Instance;
            bool child = age == null || (age.CurrentAge == Age.Child && !age.IsTransitioning);

            // laughter: on picking it up, when shaking it while holding, and when hugging it
            bool held = _item.IsHeld;
            float v = (transform.position - _lastPos).magnitude / Mathf.Max(Time.deltaTime, 1e-4f);
            _lastPos = transform.position;
            bool hug = child && held && MouthZone.IsAtMouth(Centre, hugRadius);
            bool hugStart = hug && !_wasHug;
            _wasHug = hug;
            if (hugStart) Hugged = true;
            if (laughter != null && laughter.clip != null)
            {
                laughter.transform.position = Centre;
                // start (or restart) the giggle when picked up, shaken or hugged; it keeps going while held
                bool start = child && ((held && !_wasHeld) || (held && v > shakeSpeed) || hugStart);
                if (start && (!laughter.isPlaying || _laughFade < 1f))
                {
                    if (!laughter.isPlaying) { laughter.pitch = Random.Range(0.96f, 1.06f); laughter.Play(); }
                    _laughFade = 1f;
                }
                // let go (or no longer the child): fade it out
                if (!held || !child) _laughFade = Mathf.MoveTowards(_laughFade, 0f, Time.deltaTime / Mathf.Max(0.01f, laughFadeOut));
                laughter.volume = laughVolume * _laughFade;
                if (laughter.isPlaying && _laughFade <= 0f) laughter.Stop();
            }
            _wasHeld = held;

            // glow: only for the adult on the way back home and at the end
            var story = StoryManager.Instance;
            bool end = age != null && age.CurrentAge == Age.Adult && !age.IsTransitioning && story != null && story.Reached(StoryStep.AdultReturn);
            _glow = Mathf.MoveTowards(_glow, end ? 1f : 0f, Time.deltaTime / 3f);
            float k = _glow * glowIntensity * (0.75f + 0.25f * Mathf.Sin(Time.time * 1.4f));
            foreach (var r in _rends)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissionColor", glowColor * k);
                r.SetPropertyBlock(_mpb);
            }
            if (sparkles != null)
            {
                sparkles.transform.position = transform.position + Vector3.up * 0.15f;
                if (_glow > 0.3f && !sparkles.isPlaying) sparkles.Play();
                if (_glow <= 0.3f && sparkles.isPlaying) sparkles.Stop();
            }
        }
    }
}
