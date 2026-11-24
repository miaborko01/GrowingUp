using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Headset performance settings applied at start: fixed foveated rendering (less detail at the edge of
    /// the lenses, where you don't notice it) and physics running at the display rate so the body, hands
    /// and carried objects move smoothly.
    /// </summary>
    public class QuestPerformance : MonoBehaviour
    {
        public OVRManager.FoveatedRenderingLevel foveation = OVRManager.FoveatedRenderingLevel.High;
        public bool dynamicFoveation = true;
        [Tooltip("Headset refresh rate (Hz). 72 is the safest for a detailed forest on Quest.")]
        public float displayFrequency = 72f;

        void Start()
        {
            if (Application.isEditor) return;
            OVRManager.foveatedRenderingLevel = foveation;
            OVRManager.useDynamicFoveatedRendering = dynamicFoveation;
            if (displayFrequency > 0f) OVRPlugin.systemDisplayFrequency = displayFrequency;
            Time.fixedDeltaTime = 1f / displayFrequency;
        }
    }
}
