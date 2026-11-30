using System.Collections;
using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// The front door of the house (on World/House/DoorHinge). Part of the world; it never changes per age.
    ///  - Intro: it stands open, then CloseBehindChild() slams it shut (SFX_DoorClose) after the mother's line.
    ///  - Afterwards it stays shut.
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

        [Header("Sounds")]
        [Tooltip("SFX_DoorClose - Audio/SFX_DoorSlam_Loud.wav, the slam behind the child.")]
        public AudioSource closeSound;
        [Tooltip("Seconds into the close sound's clip where the bang is. The clip starts that much before the door " +
                 "hits the frame, so the bang matches the slam (0 = play when the door is shut).")]
        public float closeSoundImpact = 0f;

        public bool IsClosed { get; private set; }

        float _baseAngle;

        void Awake()
        {
            SetAngle(startOpen ? openAngle : closedAngle);
            IsClosed = !startOpen;
        }

        /// Intro: slam the door shut behind the child.
        public void CloseBehindChild()
        {
            if (IsClosed) return;
            StartCoroutine(CloseRoutine());
        }

        /// Instant (debug skip).
        public void SetClosedImmediate() { StopAllCoroutines(); SetAngle(closedAngle); IsClosed = true; }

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

        void SetAngle(float a)
        {
            _baseAngle = a;
            transform.localRotation = Quaternion.Euler(0f, a, 0f);
        }
    }
}
