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
    ///  - Yes: the transformation plays backwards (GrowingUpSequence.ReturnToChildhood): the adult becomes the
    ///    child again, the evening turns back into the bright afternoon. The door creaks open (SFX_DoorOpen)
    ///    and the child walks into the house. Fade to black, end text.
    ///  - No: the adult stays. Fade to black, end text.
    /// Simulator / keyboard: Y = yes, N = no.
    /// </summary>
    public class EndingSequence : MonoBehaviour, IStoryStation
    {
        public StoryStep Step => StoryStep.AdultReturn;

        public HouseDoor door;
        public TeddyToy teddy;
        public GrowingUpSequence growingUp;

        [Header("At the house")]
        [Tooltip("The hint to pick up the teddy appears when the adult is this close to it (m, flat).")]
        public float hintDistance = 4f;
        public string hintText = "Pick up the glowing teddy bear.";

        [Header("The question")]
        [TextArea(2, 4)] public string question = "<i>\"You can enter the house, but no one is there anymore.\nWould you like to return to your childhood?\"</i>";
        public string choiceTitle = "CHOICE";
        [TextArea(2, 3)] public string choiceText = "A   Yes, return to my childhood\nB   No, stay";

        [Header("Yes: back to childhood and into the house")]
        public float returnSeconds = 6f;
        [Tooltip("Seconds the child takes to walk up to and through the open door.")]
        public float walkInSeconds = 4f;

        [Header("End")]
        [Tooltip("Seconds before the fade when staying an adult.")]
        public float stayPause = 1.5f;
        public float fadeSeconds = 3.5f;
        [TextArea] public string endText = "The forest didn't change.\nGrowing up did.";
        public float endTextSeconds = 12f;

        public bool Asked { get; private set; }
        public bool ReturnedToChildhood { get; private set; }
        bool _ending;

        void Start()
        {
            if (teddy == null) teddy = FindAnyObjectByType<TeddyToy>();
            if (growingUp == null) growingUp = FindAnyObjectByType<GrowingUpSequence>();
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
            if (Subtitles.Instance != null) Subtitles.Instance.Show(question, 600f); // stays until answered
            if (TutorialHints.Instance != null) TutorialHints.Instance.ShowMessage(choiceTitle, choiceText);
        }

        void Update()
        {
            if (!Active()) return;
            var card = TutorialHints.Instance;
            if (!Asked)
            {
                // the hint to pick up the teddy, near the house
                if (teddy == null || card == null) return;
                Vector3 d = AgeController.Instance.Head.position - teddy.Centre; d.y = 0f;
                if (d.magnitude < hintDistance) card.ShowMessage("HINT", hintText);
                else card.ClearMessage();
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

        IEnumerator End(bool returnToChildhood)
        {
            _ending = true;
            if (TutorialHints.Instance != null) TutorialHints.Instance.ClearMessage();
            if (Subtitles.Instance != null) Subtitles.Instance.Hide();
            var age = AgeController.Instance;

            if (returnToChildhood)
            {
                ReturnedToChildhood = true;
                if (growingUp != null) growingUp.ReturnToChildhood(returnSeconds);
                else if (age != null) age.BecomeChildAgain(returnSeconds);
                yield return new WaitForSeconds(returnSeconds + 0.5f);
                if (door != null) door.OpenSlowly();
                yield return new WaitForSeconds(door != null ? door.openTime * 0.7f : 1.5f);
                StartCoroutine(WalkIn(age));
                yield return new WaitForSeconds(walkInSeconds * 0.5f); // the fade starts while stepping inside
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

        /// The child walks up to the open door and into the house (the fade runs at the same time).
        IEnumerator WalkIn(AgeController age)
        {
            if (age == null || door == null || age.character == null) yield break;
            var cc = age.character;
            Vector3 start = cc.Pose.position + Vector3.down * (cc.Height * 0.5f);
            // the doorway: the middle of the door frame (the hinge is on its left edge), facing into the house
            Vector3 hinge = door.transform.position;
            Vector3 doorway = new Vector3(hinge.x + 0.55f, start.y, hinge.z + 0.4f);
            Vector3 inside = new Vector3(doorway.x, start.y, hinge.z - 1.6f);
            Quaternion facing = Quaternion.LookRotation(Vector3.back);
            for (float t = 0f; t < 1f; t += Time.deltaTime / walkInSeconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                Vector3 p = k < 0.6f ? Vector3.Lerp(start, doorway, k / 0.6f) : Vector3.Lerp(doorway, inside, (k - 0.6f) / 0.4f);
                age.MovePlayerTo(p, facing);
                yield return null;
            }
        }

        public void ForceComplete() { }
    }
}
