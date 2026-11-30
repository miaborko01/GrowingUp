using System.Collections;
using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Intro (child): the player starts just outside the house, facing the path. The mother calls from
    /// the doorway: "Go have fun, sweetheart, don't be late!" (line shown centred while she speaks), then
    /// the front door slams shut behind the child (the cue to turn around and look at the house). While
    /// she speaks and the door slams, the music and the nature sounds dip so both are clearly heard.
    /// Then the story moves on to the first main quest (the Log) and the tutorial hints can start.
    ///
    /// Audio: Audio/VO_Mother_HaveFun_Loud.wav on the "VO_Mother_HaveFun" AudioSource and
    /// Audio/SFX_DoorSlam_Loud.wav on the door's SFX_DoorClose (louder copies of the original mp3s).
    /// Without a voice clip the line is only a subtitle.
    /// </summary>
    public class IntroSequence : MonoBehaviour, IStoryStation
    {
        public StoryStep Step => StoryStep.Intro;

        public HouseDoor door;
        [Tooltip("VO_Mother_HaveFun - the mother's voice line.")]
        public AudioSource motherVoice;
        [TextArea] public string motherLine = "Mum: \"Go have fun, sweetheart, don't be late!\"";
        [Tooltip("Seconds after the start before the mother speaks.")]
        public float delayBeforeVoice = 1.0f;
        [Tooltip("Seconds after she finishes before the door slams.")]
        public float delayBeforeDoor = 0.2f;
        [Tooltip("Seconds after the slam before the story moves on.")]
        public float delayAfterDoor = 1.0f;
        [Tooltip("How long the subtitle stays up if there is no voice clip.")]
        public float subtitleSeconds = 4f;

        [Header("Ducking (so the voice and the slam are much louder than the music)")]
        [Range(0f, 1f)] public float musicDuck = 0.2f;
        [Range(0f, 1f)] public float natureDuck = 0.6f;
        public float duckFadeIn = 0.4f, duckFadeOut = 1.5f;

        Coroutine _co;
        float _natureBefore = -1f;

        void Start()
        {
            var story = StoryManager.Instance;
            if (story != null && story.Is(StoryStep.Intro)) _co = StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(delayBeforeVoice);
            StartCoroutine(Duck(0f, 1f, duckFadeIn));

            // the line stays on screen (centred) for as long as she speaks, plus a moment to finish reading
            float speak = subtitleSeconds - 1f;
            if (motherVoice != null && motherVoice.clip != null)
            {
                motherVoice.Play();
                speak = motherVoice.clip.length;
            }
            if (Subtitles.Instance != null) Subtitles.Instance.Show(motherLine, speak + 1f);
            yield return new WaitForSeconds(speak + delayBeforeDoor);

            if (door != null)
            {
                door.CloseBehindChild();
                yield return new WaitForSeconds(door.closeTime);
            }
            yield return new WaitForSeconds(delayAfterDoor);
            StartCoroutine(Duck(1f, 0f, duckFadeOut));

            _co = null;
            if (StoryManager.Instance != null) StoryManager.Instance.Complete(StoryStep.Intro);
        }

        /// Fades the music and nature dip in (k 0 -> 1) or out (1 -> 0).
        IEnumerator Duck(float from, float to, float seconds)
        {
            var age = AgeController.Instance;
            if (_natureBefore < 0f) _natureBefore = PerceptionMix.Nature;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, seconds))
            {
                SetDuck(age, Mathf.Lerp(from, to, t));
                yield return null;
            }
            SetDuck(age, to);
            if (to <= 0f) _natureBefore = -1f;
        }

        void SetDuck(AgeController age, float k)
        {
            if (age != null) age.MusicDuck = Mathf.Lerp(1f, musicDuck, k);
            if (_natureBefore >= 0f) PerceptionMix.Nature = _natureBefore * Mathf.Lerp(1f, natureDuck, k);
        }

        public void ForceComplete()
        {
            if (_co != null) { StopCoroutine(_co); _co = null; }
            if (door != null) door.SetClosedImmediate();
            if (motherVoice != null) motherVoice.Stop();
            if (Subtitles.Instance != null) Subtitles.Instance.Hide();
            if (_natureBefore >= 0f) { PerceptionMix.Nature = _natureBefore; _natureBefore = -1f; }
            if (AgeController.Instance != null) AgeController.Instance.MusicDuck = 1f;
        }
    }
}
