using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Sounds the PLAYER's body makes (part of the player, not the world):
    ///  - footsteps while walking on the ground (small, quick steps for the child; slower, heavier for the adult);
    ///  - a hop / tap when landing on a stepping stone (or any rock) after a jump;
    ///  - a crawling / leaves-rustling loop while moving through the bush (child crawling in the tunnel,
    ///    adult pushing through the opened bush).
    /// Each slot is an AudioSource: put a real recording on it to replace the synthesised placeholder.
    /// </summary>
    public class PlayerSounds : MonoBehaviour
    {
        [Header("Sources (placeholders: ProceduralAudio)")]
        public AudioSource footstep;   // SFX_Footstep
        public AudioSource hop;        // SFX_StoneHop
        public AudioSource crawl;      // SFX_CrawlLeaves (loop)

        [Header("Footsteps")]
        [Tooltip("Stride length at adult size (m); scaled by the body (child takes small steps).")]
        public float adultStride = 0.75f;
        public float childStride = 0.32f;
        public float stepVolume = 0.5f;

        [Header("Bush (crawl / rustle zone, world)")]
        public float bushZMin = 18.3f, bushZMax = 21.7f, bushX = 0f, bushHalfWidth = 0.9f;
        public float crawlVolume = 0.7f;

        float _dist;
        Vector3 _last;
        bool _hasLast, _wasGrounded = true;
        float _airTime, _crawlVol;

        void LateUpdate()
        {
            var age = AgeController.Instance;
            if (age == null || age.character == null) return;
            var cc = age.character;
            Vector3 feet = cc.Pose.position + Vector3.down * (cc.Height * 0.5f);
            if (!_hasLast) { _last = feet; _hasLast = true; return; }
            Vector3 delta = feet - _last; delta.y = 0f;
            _last = feet;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 1e-4f);
            bool grounded = cc.IsGrounded;
            bool inBush = Mathf.Abs(feet.x - bushX) < bushHalfWidth && feet.z > bushZMin && feet.z < bushZMax;

            // landing after a jump: a tap on stone, a soft step on the ground
            if (!grounded) _airTime += Time.deltaTime;
            if (grounded && !_wasGrounded && _airTime > 0.12f)
            {
                if (OnStone(feet)) Play(hop, 0.9f, Random.Range(0.92f, 1.1f) * Mathf.Lerp(1.15f, 1f, age.Blend));
                else Play(footstep, stepVolume * 1.2f, Mathf.Lerp(1.25f, 0.85f, age.Blend));
                _dist = 0f;
            }
            if (grounded) _airTime = 0f;
            _wasGrounded = grounded;

            // footsteps by distance walked (not in the bush: there it's crawling / rustling)
            if (grounded && !inBush && speed > 0.05f)
            {
                _dist += delta.magnitude;
                float stride = Mathf.Lerp(childStride, adultStride, age.Blend);
                if (_dist >= stride)
                {
                    _dist = 0f;
                    if (!OnStone(feet))
                        Play(footstep, stepVolume * Mathf.Lerp(0.7f, 1f, age.Blend), Random.Range(0.9f, 1.1f) * Mathf.Lerp(1.3f, 0.85f, age.Blend));
                }
            }

            // crawl / rustle loop while moving inside the bush
            float target = inBush && speed > 0.05f ? crawlVolume * Mathf.Clamp01(speed / 0.5f) : 0f;
            _crawlVol = Mathf.MoveTowards(_crawlVol, target, Time.deltaTime * 2f);
            if (crawl != null)
            {
                crawl.transform.position = feet + Vector3.up * 0.1f;
                crawl.volume = _crawlVol * PerceptionMix.Gain(ProceduralAudio.Category.Sfx);
                crawl.pitch = Mathf.Lerp(1.15f, 0.9f, age.Blend);
                if (_crawlVol > 0.01f && !crawl.isPlaying) crawl.Play();
                if (_crawlVol <= 0.01f && crawl.isPlaying) crawl.Pause();
            }
        }

        static bool OnStone(Vector3 feet)
        {
            if (!Physics.Raycast(feet + Vector3.up * 0.05f, Vector3.down, out var hit, 0.25f, ~0, QueryTriggerInteraction.Ignore)) return false;
            var n = hit.collider.name;
            return n.StartsWith("SteppingStone") || n.Contains("Rock") || n.Contains("Stone");
        }

        void Play(AudioSource src, float volume, float pitch)
        {
            if (src == null || src.clip == null) return;
            var age = AgeController.Instance;
            if (age != null && age.character != null)
                src.transform.position = age.character.Pose.position + Vector3.down * (age.character.Height * 0.5f);
            src.pitch = pitch;
            src.PlayOneShot(src.clip, volume * PerceptionMix.Gain(ProceduralAudio.Category.Sfx));
        }
    }
}
