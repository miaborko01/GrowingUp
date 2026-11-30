using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Magical chimes when the CHILD steps into the fairy ring (the ring of mushrooms around the berry
    /// bush). Plays each time the child enters (if it isn't still ringing), and fades away when the
    /// transformation starts or when the player is no longer the child. The adult hears nothing here.
    /// </summary>
    public class FairyRingChimes : MonoBehaviour
    {
        [Tooltip("Centre of the fairy ring (world; y ignored).")]
        public Transform ringCentre;
        [Tooltip("Radius of the ring (m) - stepping inside it starts the chimes.")]
        public float radius = 1.25f;
        [Tooltip("SFX_FairyRingChimes - Audio/SFX_FairyRingChimes_Loud.wav.")]
        public AudioSource chimes;
        [Range(0f, 1f)] public float volume = 0.9f;
        public float fadeOutSeconds = 2.5f;

        bool _inside;
        float _fade = 1f;

        void Update()
        {
            var age = AgeController.Instance;
            if (chimes == null || ringCentre == null || age == null || age.character == null) return;

            bool child = age.CurrentAge == Age.Child && !age.IsTransitioning;
            if (!child)
            {
                // growing up: the magic fades away
                if (chimes.isPlaying)
                {
                    _fade = Mathf.MoveTowards(_fade, 0f, Time.deltaTime / Mathf.Max(0.01f, fadeOutSeconds));
                    chimes.volume = volume * _fade;
                    if (_fade <= 0f) chimes.Stop();
                }
                _inside = false;
                return;
            }

            var cc = age.character;
            Vector3 feet = cc.Pose.position;
            Vector3 c = ringCentre.position;
            float d = new Vector2(feet.x - c.x, feet.z - c.z).magnitude;
            bool inside = d < radius;
            if (inside && !_inside && !chimes.isPlaying)
            {
                _fade = 1f;
                chimes.volume = volume;
                chimes.Play();
            }
            _inside = inside;
        }
    }
}
