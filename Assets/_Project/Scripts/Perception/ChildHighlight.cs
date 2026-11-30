using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Soft magical glow (halo + rising sparkles) around something the CHILD can interact with, so it
    /// is clear what to use: yellow = mandatory task, purple = optional / playful. Part of the child's magic:
    /// it fades for the adult. Optionally only during one story step, only after the task's hint
    /// (waitForReveal), and once the thing has been used (grabbed, touched, stepped on) it never comes back.
    /// </summary>
    public class ChildHighlight : MonoBehaviour
    {
        public ParticleSystem fx;
        [Tooltip("Only glow while the story is at this step.")]
        public bool onlyDuringStep;
        public StoryStep step;
        public GrabbableItem item;
        public Dandelion dandelion;
        [Tooltip("Keep the glow on the object while it is carried / dragged.")]
        public bool followObject = true;
        [Tooltip("Halo and sparkle colour (yellow = mandatory, purple = optional).")]
        public Color colour = new Color(1f, 0.84f, 0.25f, 1f);
        [Tooltip("Stay dark until Reveal() (the task's hint has appeared).")]
        public bool waitForReveal;
        public bool oneTime = true;
        public bool Used { get; private set; }
        bool _revealed;
        public void Reveal() => _revealed = true;
        public void MarkUsed() { Used = true; }

        bool _on;

        void Start()
        {
            if (item == null) item = GetComponentInParent<GrabbableItem>();
            if (fx != null)
            {
                fx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = fx.main; m.startColor = new Color(colour.r, colour.g, colour.b, 0.38f);
                foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
                    if (ps != fx) { var sm = ps.main; sm.startColor = Color.Lerp(colour, Color.white, 0.45f); }
            }
        }

        void Update()
        {
            var age = AgeController.Instance;
            bool on = age == null || (age.CurrentAge == Age.Child && !age.IsTransitioning);
            if (on && onlyDuringStep)
            {
                var story = StoryManager.Instance;
                on = story != null && story.Is(step);
            }
            if (on && item != null && (item.Locked || !item.gameObject.activeInHierarchy)) on = false;
            if (on && dandelion != null && dandelion.Blown) on = false;
            if (oneTime && item != null && item.WasEverGrabbed) Used = true;
            if (Used || (waitForReveal && !_revealed)) on = false;

            if (fx == null) return;
            if (followObject && item != null) fx.transform.position = item.transform.position;
            if (on != _on)
            {
                _on = on;
                if (on) fx.Play(true);
                else fx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
