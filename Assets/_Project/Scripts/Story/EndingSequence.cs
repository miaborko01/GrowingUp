using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GrowingUp
{
    /// <summary>
    /// Adult return (step "AdultReturn") -> Ending. The adult walks back home to the old, moldy house. On the
    /// porch the teddy bear still glows - the gateway back to childhood. A hint (corner card) says to pick it up.
    /// Grabbing it shows the question (centred, like the story lines):
    ///   "You can enter the house, but no one is there anymore. Would you like to return to your childhood?"
    /// and the choice on the corner card: A = Yes, B = No.
    ///  - Yes: the player simply shrinks back into the child (the age blend, part of the player). Then the end.
    ///  - No: the adult stays. Then the end.
    /// The end: fade to black, end text.
    /// Simulator / keyboard: Y = yes, N = no.
    /// </summary>
    public class EndingSequence : MonoBehaviour, IStoryStation
    {
        public StoryStep Step => StoryStep.AdultReturn;

        public TeddyToy teddy;

        [Header("At the house")]
        [Tooltip("The hint to pick up the teddy appears when the adult is this close to it (m, flat).")]
        public float hintDistance = 4f;
        [TextArea(2, 4)] public string hintText = "Pick up the teddy bear.\n<size=72%><color=#D8D8D8><b><color=#FFFFFF>Pick up:</color></b> reach down to it (or crouch: press the RIGHT thumbstick) and HOLD the GRIP button.</color></size>";
        [Tooltip("Seconds the hint stays on screen.")]
        public float hintSeconds = 12f;

        [Header("The question")]
        [TextArea(2, 4)] public string question = "<i>\"You can enter the house, but no one is there anymore.\nWould you like to return to your childhood?\"</i>";
        public string choiceTitle = "CHOICE";
        [TextArea(2, 3)] public string choiceText = "Press A   Yes, return to my childhood\nPress B   No, stay\n<size=72%><color=#D8D8D8>(A and B are on the RIGHT controller)</color></size>";

        [Header("Yes: back to childhood")]
        [Tooltip("Seconds to shrink back into the child.")]
        public float returnSeconds = 4f;

        [Header("End")]
        [Tooltip("Seconds before the fade when staying an adult.")]
        public float stayPause = 1.5f;
        public float fadeSeconds = 3.5f;
        [TextArea] public string endText = "The forest didn't change.\nGrowing up did.";
        public float endTextSeconds = 12f;

        public bool Asked { get; private set; }
        public bool ReturnedToChildhood { get; private set; }
        bool _ending, _hinted;

        void Start()
        {
            if (teddy == null) teddy = FindAnyObjectByType<TeddyToy>();
            if (teddy != null) teddy.AdultGrabbed += OnTeddy;
        }

        void OnDestroy() { if (teddy != null) teddy.AdultGrabbed -= OnTeddy; }

        bool Active()
        {
            var story = StoryManager.Instance;
            var age = AgeController.Instance;
            return !_ending && story != null && story.Is(StoryStep.AdultReturn) && age != null && age.Head != null &&
                   age.CurrentAge == Age.Adult && !age.IsTransitioning;
        }

        void OnTeddy()
        {
            if (!Active() || Asked) return;
            Asked = true;
            // the world freezes (time stops, no walking; the head still tracks, so it's comfortable in VR) and the
            // question and the choice appear on a card just above the teddy
            Freeze(true);
            if (TutorialHints.Instance != null && teddy != null)
                TutorialHints.Instance.ShowMessageAt(choiceTitle, question + "\n\n" + choiceText, teddy.Centre + Vector3.up * 0.32f);
        }

        void Update()
        {
            if (!Active()) return;
            var card = TutorialHints.Instance;
            if (!Asked)
            {
                // the hint to pick up the teddy, once, near the house (a few seconds, then it goes)
                if (_hinted || teddy == null || card == null) return;
                Vector3 d = AgeController.Instance.Head.position - teddy.Centre; d.y = 0f;
                if (d.magnitude < hintDistance) { card.ShowMessage("HINT", hintText, hintSeconds, card.MandatoryColour, true); _hinted = true; }
                return;
            }

            bool yes = OVRInput.GetDown(OVRInput.Button.One), no = OVRInput.GetDown(OVRInput.Button.Two);
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null) { yes |= kb.yKey.wasPressedThisFrame; no |= kb.nKey.wasPressedThisFrame; }
#endif
            if (yes) StartCoroutine(End(true));
            else if (no) StartCoroutine(End(false));
        }

        [ContextMenu("Ending: ask (as if the teddy was grabbed)")] public void DebugAsk() { Asked = false; OnTeddy(); }
        [ContextMenu("Ending: Yes, return to childhood")] public void ChooseYes() { if (!_ending) StartCoroutine(End(true)); }
        [ContextMenu("Ending: No, stay")] public void ChooseNo() { if (!_ending) StartCoroutine(End(false)); }

        /// Stops / restarts the world: time scale and the player's movement.
        void Freeze(bool on)
        {
            Time.timeScale = on ? 0f : 1f;
            var loco = AgeController.Instance != null ? AgeController.Instance.locomotor : null;
            if (loco != null) { if (on) loco.DisableMovement(); else loco.EnableMovement(); }
        }

        void OnDisable() { if (Asked && !_ending) Time.timeScale = 1f; } // never leave the game frozen

        IEnumerator End(bool returnToChildhood)
        {
            _ending = true;
            Freeze(false);
            if (TutorialHints.Instance != null) TutorialHints.Instance.ClearMessage();
            if (Subtitles.Instance != null) Subtitles.Instance.Hide();
            var age = AgeController.Instance;

            if (returnToChildhood)
            {
                ReturnedToChildhood = true;
                if (age != null) age.BecomeChildAgain(returnSeconds); // just shrink back, right where you stand
                yield return new WaitForSeconds(returnSeconds + 1f);
            }
            else yield return new WaitForSeconds(stayPause);

            var overlay = ScreenOverlay.Instance;
            for (float t = 0f; t < 1f; t += Time.deltaTime / fadeSeconds)
            {
                if (overlay != null) overlay.Set(new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, t)));
                PerceptionMix.Nature = Mathf.Lerp(PerceptionMix.Nature, 0f, Time.deltaTime * 1.5f);
                if (age != null) age.MusicDuck = 1f - t;
                yield return null;
            }
            if (overlay != null) overlay.Set(Color.black);
            if (age != null) age.enabled = false; // stop debug toggles; keeps the faded state
            if (Subtitles.Instance != null) { Subtitles.Instance.DrawOnTop(); Subtitles.Instance.Show(endText, endTextSeconds); }
            if (StoryManager.Instance != null) StoryManager.Instance.Complete(StoryStep.AdultReturn);
        }

        public void ForceComplete() { }
    }
}
