using System;
using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// The teddy bear on the porch. It can be grabbed (Meta Grab Interaction) but never leaves its place.
    ///  - CHILD: a playful side interaction. While held it shakes happily in place and a boy giggles;
    ///    letting go fades the giggle and it settles back. It doesn't affect the story.
    ///  - ADULT (on the way home): it is the one thing that still glows softly (warm, slow pulse), the last
    ///    bit of childhood magic. Grabbing it no longer plays; it raises AdultGrabbed, and the EndingSequence
    ///    asks whether to return to childhood.
    /// </summary>
    [RequireComponent(typeof(GrabbableItem))]
    public class TeddyToy : MonoBehaviour
    {
        [Tooltip("SFX_ChildLaughter_Teddy - Audio/SFX_TeddyBoyGiggle_Loud.wav (boy giggling).")]
        public AudioSource laughter;
        [Range(0f, 1f)] public float laughVolume = 1f;
        [Tooltip("Seconds the giggle takes to fade out after letting go of the teddy.")]
        public float laughFadeOut = 0.8f;

        [Header("Shake while held (child)")]
        [Tooltip("Wiggle angle (degrees).")]
        public float shakeAngle = 9f;
        [Tooltip("Little hop height (m).")]
        public float shakeHop = 0.02f;
        public float shakeSpeed = 22f;

        [Header("Glow at the end (adult)")]
        public Color glowColor = new Color(1f, 0.72f, 0.4f);
        public float glowIntensity = 1.6f;
        public ParticleSystem sparkles;

        /// The child has played with the teddy (grabbed it) at least once.
        public bool Played { get; private set; }
        /// The adult grabbed the glowing teddy (the ending's question).
        public event Action AdultGrabbed;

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

        GrabbableItem _item;
        Renderer[] _rends;
        MaterialPropertyBlock _mpb;
        Vector3 _anchorPos;
        Quaternion _anchorRot;
        bool _wasHeld;
        float _laughFade, _shake, _glow;

        void Awake()
        {
            _item = GetComponent<GrabbableItem>();
            _rends = GetComponentsInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
            _anchorPos = transform.position;
            _anchorRot = transform.rotation;
        }

        void Update()
        {
            var age = AgeController.Instance;
            bool child = age == null || (age.CurrentAge == Age.Child && !age.IsTransitioning);
            bool adult = age != null && age.CurrentAge == Age.Adult && !age.IsTransitioning;
            bool held = _item.IsHeld;
            bool grabbed = held && !_wasHeld;

            if (grabbed && child) Played = true;
            if (grabbed && adult) AdultGrabbed?.Invoke();

            // giggle while the child plays with it
            if (laughter != null && laughter.clip != null)
            {
                laughter.transform.position = Centre;
                if (grabbed && child)
                {
                    if (!laughter.isPlaying) { laughter.pitch = UnityEngine.Random.Range(0.96f, 1.06f); laughter.Play(); }
                    _laughFade = 1f;
                }
                if (!held || !child) _laughFade = Mathf.MoveTowards(_laughFade, 0f, Time.deltaTime / Mathf.Max(0.01f, laughFadeOut));
                laughter.volume = laughVolume * _laughFade;
                if (laughter.isPlaying && _laughFade <= 0f) laughter.Stop();
            }
            _shake = Mathf.MoveTowards(_shake, held && child ? 1f : 0f, Time.deltaTime / 0.15f);
            _wasHeld = held;

            // glow: only for the adult on the way back home and at the end
            var story = StoryManager.Instance;
            bool end = adult && story != null && story.Reached(StoryStep.AdultReturn);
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
                sparkles.transform.position = _anchorPos + Vector3.up * 0.15f;
                if (_glow > 0.3f && !sparkles.isPlaying) sparkles.Play();
                if (_glow <= 0.3f && sparkles.isPlaying) sparkles.Stop();
            }
        }

        /// Anchored: whatever the grab does, the teddy stays on its spot (shaking happily while the child holds it).
        void LateUpdate()
        {
            float t = Time.time * shakeSpeed;
            Quaternion wiggle = Quaternion.Euler(Mathf.Sin(t * 0.8f) * shakeAngle * 0.6f, Mathf.Sin(t * 0.6f) * shakeAngle * 0.5f, Mathf.Sin(t) * shakeAngle);
            Vector3 hop = Vector3.up * Mathf.Abs(Mathf.Sin(t * 0.5f)) * shakeHop;
            Vector3 pos = _anchorPos + hop * _shake;
            Quaternion rot = _anchorRot * Quaternion.Slerp(Quaternion.identity, wiggle, _shake);
            transform.SetPositionAndRotation(pos, rot);
            var body = _item.Body;
            if (body != null)
            {
                body.isKinematic = true;
                body.position = pos; body.rotation = rot;
            }
        }
    }
}
