using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GrowingUp
{
    /// <summary>
    /// Adult return (step "AdultReturn") -> Ending. The adult walks back home to the old, moldy house.
    /// At the door they get a CHOICE (on the corner card): reach for the handle to open the door, or
    /// press B to walk away.
    ///  - Open: the stiff old door creaks open (SFX_DoorOpen), the dark, empty hallway shows, then the fade.
    ///  - Walk away: the door stays shut; the fade.
    /// Both end on black with the end text. Simulator / keyboard: O = open, L = leave.
    /// </summary>
    public class EndingSequence : MonoBehaviour, IStoryStation
    {
        public StoryStep Step => StoryStep.AdultReturn;

        public HouseDoor door;
        [Tooltip("The choice appears when the adult is this close to the door (m, flat).")]
        public float choiceDistance = 2.2f;
        [Tooltip("Seconds the player stays near the door before the choice appears.")]
        public float choiceDelay = 1.0f;
        public string choiceTitle = "CHOICE";
        [TextArea(2, 3)] public string choiceText = "Reach for the handle to open the door.\nPress B to walk away.";

        [Header("After the choice")]
        [Tooltip("Seconds of looking into the open door before the fade.")]
        public float lookInsideSeconds = 3.0f;
        [Tooltip("Seconds before the fade when walking away.")]
        public float walkAwaySeconds = 1.2f;
        public float fadeSeconds = 3.5f;
        [TextArea] public string endText = "The forest didn't change.\nGrowing up did.";
        public float endTextSeconds = 12f;

        public bool Opened { get; private set; }
        bool _ending;
        float _nearFor;

        void Update()
        {
            var story = StoryManager.Instance;
            var age = AgeController.Instance;
            if (_ending || door == null || story == null || age == null || age.Head == null || !story.Is(StoryStep.AdultReturn)) return;
            if (age.CurrentAge != Age.Adult || age.IsTransitioning) return;

            Vector3 d = age.Head.position - door.transform.position; d.y = 0f;
            bool near = d.magnitude < choiceDistance;
            _nearFor = near ? _nearFor + Time.deltaTime : 0f;
            var card = TutorialHints.Instance;
            if (!near) { if (card != null) card.ClearMessage(); return; }
            if (_nearFor < choiceDelay) return;
            if (card != null) card.ShowMessage(choiceTitle, choiceText);

            bool open = door.HandAtHandle(), leave = OVRInput.GetDown(OVRInput.Button.Two);
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null) { open |= kb.oKey.wasPressedThisFrame; leave |= kb.lKey.wasPressedThisFrame; }
#endif
            if (open) StartCoroutine(End(true));
            else if (leave) StartCoroutine(End(false));
        }

        [ContextMenu("Ending: open the door")] public void ChooseOpen() { if (!_ending) StartCoroutine(End(true)); }
        [ContextMenu("Ending: walk away")] public void ChooseLeave() { if (!_ending) StartCoroutine(End(false)); }

        IEnumerator End(bool openDoor)
        {
            _ending = true;
            if (TutorialHints.Instance != null) TutorialHints.Instance.ClearMessage();
            if (openDoor)
            {
                Opened = true;
                door.OpenSlowly();
                OVRInput.SetControllerVibration(0.2f, 0.25f, OVRInput.Controller.Touch);
                yield return new WaitForSeconds(0.3f);
                OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.Touch);
                yield return new WaitForSeconds(Mathf.Max(0f, lookInsideSeconds - 0.3f));
            }
            else yield return new WaitForSeconds(walkAwaySeconds);

            var overlay = ScreenOverlay.Instance;
            for (float t = 0f; t < 1f; t += Time.deltaTime / fadeSeconds)
            {
                if (overlay != null) overlay.Set(new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, t)));
                PerceptionMix.Nature = Mathf.Lerp(PerceptionMix.Nature, 0f, Time.deltaTime * 1.5f);
                yield return null;
            }
            if (overlay != null) overlay.Set(Color.black);
            var age = AgeController.Instance;
            if (age != null) age.enabled = false; // stop debug toggles; keeps the faded state
            if (Subtitles.Instance != null) { Subtitles.Instance.DrawOnTop(); Subtitles.Instance.Show(endText, endTextSeconds); }
            if (StoryManager.Instance != null) StoryManager.Instance.Complete(StoryStep.AdultReturn);
        }

        public void ForceComplete() { }
    }
}
