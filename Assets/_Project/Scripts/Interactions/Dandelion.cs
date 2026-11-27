using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Dandelion (SIDE QUEST, the dandelion field between the log and the river). Each dandelion is
    /// huge to the child. Pick one and bring the seed head to the mouth (MouthZone) to blow: the fluffy
    /// head disappears and the seeds burst away as glowing particles with a magical whoosh. The bare
    /// stem stays where the child leaves it (the adult passes it later). Not a story step.
    /// Optional later: real microphone breath detection could call Blow() too.
    /// </summary>
    public class Dandelion : MonoBehaviour
    {
        public GrabbableItem item;
        [Tooltip("Centre of the fluffy seed head.")]
        public Transform head;
        [Tooltip("Visual of the fluffy head (hidden once blown).")]
        public GameObject puff;
        public float puffRadius = 0.035f;
        public ParticleSystem seedBurst;
        [Tooltip("SFX_DandelionWhoosh (placeholder sound slot).")]
        public AudioSource whoosh;

        public bool Blown { get; private set; }

        void Update()
        {
            if (Blown || head == null || item == null || !item.WasEverGrabbed) return;
            var age = AgeController.Instance;
            if (age != null && age.CurrentAge != Age.Child) return; // no magic for the adult
            bool simBlow = false;
#if UNITY_EDITOR
            // Simulator / editor testing only (not in the headset build): holding the dandelion for 2 s blows it.
            simBlow = item.HeldSeconds > 2f;
#endif
            if (item.IsHeld && (simBlow || MouthZone.HeldAtMouth(this, head.position, puffRadius))) Blow();
        }

        /// Blow the seeds away (also callable from a future microphone/breath detector).
        public void Blow()
        {
            if (Blown) return;
            Blown = true;
            if (puff != null) puff.SetActive(false);
            if (seedBurst != null)
            {
                seedBurst.transform.position = head.position;
                // drift away from the player's face, up and forward
                var age = AgeController.Instance;
                if (age != null && age.Head != null)
                {
                    Vector3 away = (head.position - age.Head.position); away.y = 0f;
                    if (away.sqrMagnitude < 1e-4f) away = age.Head.forward;
                    seedBurst.transform.rotation = Quaternion.LookRotation((away.normalized + Vector3.up * 0.6f).normalized);
                }
                seedBurst.Play();
            }
            if (whoosh != null) { whoosh.transform.position = head.position; whoosh.Play(); }
        }

    }
}
