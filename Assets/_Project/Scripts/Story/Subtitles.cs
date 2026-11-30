using System.Collections;
using TMPro;
using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Head-locked story text in the middle of the view (child of CenterEyeAnchor, so it scales with the
    /// player and moves with the head): the mother's line, the inner monologue, the final question, the end
    /// text. It is always drawn on top of everything (no depth test), so walls, the house or the teddy can
    /// never cover it, wherever the player stands or looks.
    /// </summary>
    public class Subtitles : MonoBehaviour
    {
        public static Subtitles Instance { get; private set; }
        public TextMeshPro text;
        public float fadeTime = 0.4f;
        Coroutine _co;

        void Awake()
        {
            Instance = this;
            if (text == null) text = GetComponent<TextMeshPro>();
            if (text != null) { text.text = ""; text.alpha = 0f; }
            DrawOnTop();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Show(string line, float seconds)
        {
            if (text == null) return;
            if (_co != null) StopCoroutine(_co);
            _co = StartCoroutine(ShowRoutine(line, seconds));
        }

        /// Render above everything, including the ScreenOverlay (flashes, the end fade), ignoring depth.
        public void DrawOnTop()
        {
            if (text == null) return;
            var m = text.fontMaterial;
            m.renderQueue = 4100;
            m.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
            m.SetFloat("_ZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
        }

        public void Hide()
        {
            if (_co != null) StopCoroutine(_co);
            if (text != null) { text.alpha = 0f; text.text = ""; }
        }

        IEnumerator ShowRoutine(string line, float seconds)
        {
            text.text = line;
            for (float t = 0; t < 1f; t += Time.deltaTime / fadeTime) { text.alpha = t; yield return null; }
            text.alpha = 1f;
            yield return new WaitForSeconds(Mathf.Max(0f, seconds - 2f * fadeTime));
            for (float t = 1; t > 0f; t -= Time.deltaTime / fadeTime) { text.alpha = t; yield return null; }
            Hide();
        }
    }
}
