using System.Collections;
using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// The front door of the house (on World/House/DoorHinge). Part of the world; it never changes per age.
    ///  - Intro: it stands open, then CloseBehindChild() slams it shut (SFX_DoorClose) after the mother's line.
    ///  - Afterwards it stays shut until the ending: if the ADULT chooses to open it (EndingSequence),
    ///    OpenSlowly() swings it open with the creak (SFX_DoorOpen).
    /// </summary>
    public class HouseDoor : MonoBehaviour
    {
        [Header("Door")]
        [Tooltip("Hinge Y angle when open (swung inwards).")]
        public float openAngle = 100f;
        public float closedAngle = 0f;
        [Tooltip("Start open (the intro closes it behind the child). Off = start closed.")]
        public bool startOpen = true;
        public float closeTime = 0.45f;
        [Tooltip("Seconds the door takes to creak open at the ending.")]
        public float openTime = 2.6f;
        [Tooltip("How far it opens at the ending (degrees): old and stiff, not all the way.")]
        public float endingOpenAngle = 75f;
        public Transform handle;
        [Tooltip("A hand this close to the handle (m, world) counts as reaching for it.")]
        public float handReach = 0.22f;

        [Header("Sounds")]
        [Tooltip("SFX_DoorClose - Audio/SFX_DoorSlam_Loud.wav, the slam behind the child.")]
        public AudioSource closeSound;
        [Tooltip("Seconds into the close sound's clip where the bang is. The clip starts that much before the door " +
                 "hits the frame, so the bang matches the slam (0 = play when the door is shut).")]
        public float closeSoundImpact = 0f;
        [Tooltip("SFX_DoorOpen - Audio/SFX_DoorOpen_Loud.wav, the old door creaking open at the ending.")]
        public AudioSource openSound;

        public bool IsClosed { get; private set; }
        public bool IsOpening { get; private set; }

        OVRCameraRig _rig;
        float _baseAngle;

        void Awake()
        {
            SetAngle(startOpen ? openAngle : closedAngle);
            IsClosed = !startOpen;
        }

        void Start() => _rig = FindAnyObjectByType<OVRCameraRig>();

        /// Intro: slam the door shut behind the child.
        public void CloseBehindChild()
        {
            if (IsClosed) return;
            StartCoroutine(CloseRoutine());
        }

        /// Instant (debug skip).
        public void SetClosedImmediate() { StopAllCoroutines(); SetAngle(closedAngle); IsClosed = true; IsOpening = false; }

        IEnumerator CloseRoutine()
        {
            float from = _baseAngle, dur = Mathf.Max(0.01f, closeTime);
            // start the slam sound early so the bang in the recording lands when the door hits the frame
            float startAt = dur - Mathf.Max(0f, closeSoundImpact);
            bool played = false;
            if (closeSound != null && closeSound.clip != null && startAt < 0f)
            {
                closeSound.time = Mathf.Min(-startAt, closeSound.clip.length - 0.01f);
                closeSound.Play();
                played = true;
            }
            for (float e = 0f; e < dur; e += Time.deltaTime)
            {
                if (!played && closeSound != null && e >= startAt) { closeSound.Play(); played = true; }
                float t = e / dur;
                SetAngle(Mathf.Lerp(from, closedAngle, t * t)); // accelerating swing, like a slam
                yield return null;
            }
            SetAngle(closedAngle);
            IsClosed = true;
            if (!played && closeSound != null) closeSound.Play();
        }

        /// Ending: the adult chose to open the door. It creaks open slowly (stiff, old hinges).
        public void OpenSlowly()
        {
            if (!IsClosed || IsOpening) return;
            StartCoroutine(OpenRoutine());
        }

        IEnumerator OpenRoutine()
        {
            IsOpening = true;
            if (openSound != null) openSound.Play();
            float from = _baseAngle, dur = Mathf.Max(0.01f, openTime);
            for (float t = 0f; t < 1f; t += Time.deltaTime / dur)
            {
                // a stiff first jolt, then a slow, smooth swing
                float k = t < 0.12f ? Mathf.SmoothStep(0f, 0.08f, t / 0.12f) : Mathf.Lerp(0.08f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.88f));
                SetAngle(Mathf.Lerp(from, endingOpenAngle, k));
                yield return null;
            }
            SetAngle(endingOpenAngle);
            IsClosed = false;
            IsOpening = false;
        }

        /// True while one of the player's hands is at the door handle.
        public bool HandAtHandle()
        {
            if (_rig == null || handle == null) return false;
            return Near(_rig.leftHandAnchor, handle.position, handReach) || Near(_rig.rightHandAnchor, handle.position, handReach);
        }

        static bool Near(Transform t, Vector3 p, float r) => t != null && t.gameObject.activeInHierarchy && (t.position - p).sqrMagnitude < r * r;

        void SetAngle(float a)
        {
            _baseAngle = a;
            transform.localRotation = Quaternion.Euler(0f, a, 0f);
        }
    }
}
