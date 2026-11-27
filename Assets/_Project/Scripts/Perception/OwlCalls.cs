using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Owls at dusk (adult only), less repetitive than a looping track: single calls at random times
    /// (every 8-22 s), from a random owl source, with a slightly different pitch and loudness each time,
    /// sometimes answered by a second owl. Fades in with the age blend like the other dusk sounds.
    /// </summary>
    public class OwlCalls : MonoBehaviour
    {
        public AudioSource[] owls;
        public float minGap = 8f, maxGap = 22f;
        [Range(0f, 1f)] public float volume = 0.6f;
        [Range(0f, 1f)] public float answerChance = 0.35f;

        float _next, _answerAt = -1f;
        int _answerFrom = -1;

        void Start() => _next = Time.time + Random.Range(3f, 8f);

        void Update()
        {
            var age = AgeController.Instance;
            float k = age != null ? Mathf.Clamp01((age.Blend - 0.5f) * 2f) : 0f;
            if (owls == null || owls.Length == 0 || k <= 0.001f) return;

            if (_answerAt > 0f && Time.time >= _answerAt)
            {
                _answerAt = -1f;
                int j = (_answerFrom + 1 + Random.Range(0, owls.Length - 1)) % owls.Length;
                Call(j, k * 0.8f);
            }
            if (Time.time < _next) return;
            _next = Time.time + Random.Range(minGap, maxGap);
            int i = Random.Range(0, owls.Length);
            Call(i, k);
            if (owls.Length > 1 && Random.value < answerChance) { _answerAt = Time.time + Random.Range(2.5f, 4.5f); _answerFrom = i; }
        }

        void Call(int i, float k)
        {
            var s = owls[i];
            if (s == null || s.clip == null) return;
            s.pitch = Random.Range(0.9f, 1.08f);
            s.PlayOneShot(s.clip, volume * k * Random.Range(0.6f, 1f));
        }
    }
}
