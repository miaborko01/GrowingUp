using UnityEngine;
using UnityEngine.Serialization;

namespace GrowingUp
{
    /// <summary>
    /// Single animal calls at random times instead of a looping track, so they never sound repetitive:
    /// every minGap-maxGap seconds one source (a bird in a tree) calls, with a slightly different pitch
    /// and loudness each time, sometimes answered by another one a few seconds later.
    ///  - Owls: the ADULT's dusk (fade in as the player grows up).
    ///  - Mourning doves: the CHILD's sunny forest (fade out as the player grows up) - the opposite of the owls.
    /// If the clip holds several calls (the dove recording has five), "segments" lists them and each call
    /// plays one or two of them from a random start, so the same call doesn't come back every time.
    /// </summary>
    public class RandomCalls : MonoBehaviour
    {
        [Tooltip("Who hears these: the child (gone when grown up) or the adult (fade in while growing up).")]
        public Age heardBy = Age.Adult;
        [Tooltip("The callers (3D AudioSources up in the trees), all with the same clip.")]
        [FormerlySerializedAs("owls")] public AudioSource[] callers;
        public float minGap = 8f, maxGap = 22f;
        [Range(0f, 1f)] public float volume = 0.6f;
        [Range(0f, 1f)] public float answerChance = 0.35f;
        public float pitchMin = 0.9f, pitchMax = 1.08f;
        [Tooltip("Optional: start/end seconds of each separate call inside the clip. Empty = play the whole clip.")]
        public Vector2[] segments;
        [Tooltip("Chance that a call is two segments in a row.")]
        [Range(0f, 1f)] public float doubleCallChance = 0.3f;

        float _next, _answerAt = -1f;
        int _answerFrom = -1, _lastSegment = -1;

        void Start() => _next = Time.time + Random.Range(3f, 8f);

        float Audible()
        {
            var age = AgeController.Instance;
            if (age == null) return heardBy == Age.Child ? 1f : 0f;
            return heardBy == Age.Adult ? Mathf.Clamp01((age.Blend - 0.5f) * 2f) : Mathf.Clamp01(1f - age.Blend * 2f);
        }

        void Update()
        {
            float k = Audible();
            if (callers == null || callers.Length == 0) return;
            if (k <= 0.001f)
            {
                foreach (var s in callers) if (s != null && s.isPlaying) s.Stop();
                return;
            }
            if (_answerAt > 0f && Time.time >= _answerAt)
            {
                _answerAt = -1f;
                int j = (_answerFrom + 1 + Random.Range(0, callers.Length - 1)) % callers.Length;
                Call(j, k * 0.8f);
            }
            if (Time.time < _next) return;
            _next = Time.time + Random.Range(minGap, maxGap);
            int i = Random.Range(0, callers.Length);
            Call(i, k);
            if (callers.Length > 1 && Random.value < answerChance) { _answerAt = Time.time + Random.Range(2.5f, 4.5f); _answerFrom = i; }
        }

        void Call(int i, float k)
        {
            var s = callers[i];
            if (s == null || s.clip == null) return;
            s.pitch = Random.Range(pitchMin, pitchMax);
            float vol = volume * k * Random.Range(0.6f, 1f);
            if (segments == null || segments.Length == 0) { s.PlayOneShot(s.clip, vol); return; }

            // one (sometimes two) of the separate calls in the clip, never the same one twice in a row
            int seg = Random.Range(0, segments.Length);
            if (seg == _lastSegment && segments.Length > 1) seg = (seg + 1) % segments.Length;
            _lastSegment = seg;
            float start = segments[seg].x, end = segments[seg].y;
            if (seg + 1 < segments.Length && Random.value < doubleCallChance) end = segments[seg + 1].y;
            s.volume = vol;
            s.time = Mathf.Clamp(start, 0f, s.clip.length - 0.05f);
            s.Play();
            s.SetScheduledEndTime(AudioSettings.dspTime + (end - start) / Mathf.Max(0.1f, s.pitch));
        }
    }
}
