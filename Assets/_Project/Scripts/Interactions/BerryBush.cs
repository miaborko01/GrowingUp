using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace GrowingUp
{
    /// <summary>
    /// Main quest 4: the berries (child, step "Berries"). The bush stands in the middle of the fairy
    /// ring. When the child comes out of the bush tunnel, glowing magical berries pop onto it and it
    /// lights up. The child picks a berry and brings it to the mouth (MouthZone) to eat it -> crunch,
    /// the step completes and the story moves to GrowingUp (GrowingUpSequence starts the transformation).
    /// </summary>
    public class BerryBush : MonoBehaviour, IStoryStation
    {
        public StoryStep Step => StoryStep.Berries;

        public GrabbableItem[] berries;
        public float berryRadius = 0.015f;
        [Tooltip("A held berry has to stay at the mouth this long to be eaten (a deliberate bite, not passing the face).")]
        public float eatHoldSeconds = 0.35f;
        [Tooltip("The berry must be pulled at least this much closer to the mouth after grabbing it (rig-local m, x body " +
                 "scale: child 0.15 -> 5 cm) - so a berry grabbed with the hand already near the face isn't eaten at once.")]
        public float pullTowardsMouth = 0.15f;
        [Tooltip("Keyboard / simulator testing only: holding a berry for 2 s eats it. Off for real play.")]
        public bool editorHoldToEat = false;
        public ParticleSystem bushGlow;
        public Color berryGlow = new Color(1f, 0.35f, 0.5f);
        [Tooltip("Strength of the berries' natural glow (child only).")]
        public float naturalGlow = 1.3f;

        [Header("Placeholder sounds")]
        public AudioSource appearSound; // SFX_BerriesAppear
        public AudioSource eatSound;    // SFX_BerryCrunch

        [Header("Hook")]
        public UnityEvent onBerryEaten;

        public bool Revealed { get; private set; }
        public bool Eaten { get; private set; }
        MaterialPropertyBlock _mpb;
        readonly System.Collections.Generic.Dictionary<GrabbableItem, float> _grabDist = new System.Collections.Generic.Dictionary<GrabbableItem, float>();

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            foreach (var b in berries) if (b != null) b.gameObject.SetActive(false);
        }

        void Start()
        {
            var story = StoryManager.Instance;
            if (story != null)
            {
                story.StepChanged += OnStep;
                if (story.Reached(StoryStep.Berries)) Reveal(false);
            }
        }

        void OnDestroy() { if (StoryManager.Instance != null) StoryManager.Instance.StepChanged -= OnStep; }

        void OnStep(StoryStep s) { if (s >= StoryStep.Berries && !Revealed) Reveal(s == StoryStep.Berries); }

        Vector3 BushCenter()
        {
            Vector3 c = Vector3.zero; int n = 0;
            foreach (var b in berries) if (b != null) { c += b.transform.position; n++; }
            return n > 0 ? c / n : transform.position;
        }

        void Reveal(bool withFx)
        {
            Revealed = true;
            if (bushGlow != null && !Eaten) bushGlow.Play();
            if (withFx && appearSound != null) appearSound.Play();
            StartCoroutine(PopIn(withFx));
        }

        IEnumerator PopIn(bool animate)
        {
            for (int i = 0; i < berries.Length; i++)
            {
                var b = berries[i];
                if (b == null || b.Locked) continue;
                b.gameObject.SetActive(true);
                if (!animate) continue;
                Vector3 s = b.transform.localScale;
                b.transform.localScale = Vector3.zero;
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.25f)
                {
                    float k = 1f + Mathf.Sin(t * Mathf.PI) * 0.3f;
                    b.transform.localScale = s * (t * k);
                    yield return null;
                }
                b.transform.localScale = s;
                yield return new WaitForSeconds(0.08f);
            }
        }

        [Tooltip("Berries also appear when the child comes this close to the bush (m), even if the story is behind.")]
        public float revealDistance = 5f;

        void Update()
        {
            if (!Revealed)
            {
                var a = AgeController.Instance;
                if (a == null || a.Head == null || a.CurrentAge != Age.Child) return;
                Vector3 d = a.Head.position - BushCenter(); d.y = 0f;
                if (d.sqrMagnitude > revealDistance * revealDistance) return;
                Reveal(true);
            }
            float k = naturalGlow * (0.85f + 0.15f * Mathf.Sin(Time.time * 1.6f)); // soft, steady glow with a slow breath
            var ageC = AgeController.Instance;
            if (ageC != null) k *= 1f - ageC.Blend; // the glow is the child's magic: gone for the adult
            foreach (var b in berries)
            {
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                var r = b.GetComponent<Renderer>();
                if (r != null) { r.GetPropertyBlock(_mpb); _mpb.SetColor("_EmissionColor", berryGlow * k); r.SetPropertyBlock(_mpb); }
            }

            if (Eaten) return;
            var story = StoryManager.Instance;
            if (story == null || !story.IsOrBefore(StoryStep.Berries)) return;
            if (ageC != null && (ageC.CurrentAge != Age.Child || ageC.IsTransitioning)) return;
            foreach (var b in berries)
            {
                if (b == null || b.Locked || !b.gameObject.activeInHierarchy) continue;
                if (!b.IsHeld) { _grabDist.Remove(b); continue; } // only a berry in the hand, brought to the mouth
                var mouth = MouthZone.Instance;
                if (mouth == null) continue;
                float dist = Vector3.Distance(b.transform.position, mouth.transform.position);
                if (!_grabDist.TryGetValue(b, out float startDist)) { _grabDist[b] = dist; continue; }
                // pulled towards the face since it was grabbed?
                bool pulled = startDist - dist >= pullTowardsMouth * mouth.transform.lossyScale.x / 0.6f;
                bool simEat = false;
#if UNITY_EDITOR
                simEat = editorHoldToEat && b.HeldSeconds > 2f; // optional keyboard testing shortcut
#endif
                if (simEat || (pulled && MouthZone.HeldAtMouth(b, b.transform.position, berryRadius, eatHoldSeconds))) { Eat(b); break; }
            }
        }

        void Eat(GrabbableItem berry)
        {
            Eaten = true;
            if (eatSound != null) { eatSound.transform.position = berry.transform.position; eatSound.Play(); }
            berry.Consume();
            if (bushGlow != null) bushGlow.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Debug.Log("[Story] Berry eaten -> GrowingUp");
            if (StoryManager.Instance != null) StoryManager.Instance.Complete(StoryStep.Berries);
            onBerryEaten?.Invoke();
        }

        public void ForceComplete()
        {
            if (!Revealed) Reveal(false);
            if (Eaten) return;
            Eaten = true;
            foreach (var b in berries) if (b != null && !b.Locked) { b.gameObject.SetActive(true); b.Consume(); break; }
            if (bushGlow != null) bushGlow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
