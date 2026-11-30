using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// The player's mouth: a point just below and in front of the eyes (child of CenterEyeAnchor,
    /// so it scales with the body). Used to blow the dandelion and eat the berry.
    /// </summary>
    public class MouthZone : MonoBehaviour
    {
        public static MouthZone Instance { get; private set; }
        [Tooltip("Radius in rig-local units (scaled by the body: child 0.333 -> 0.083 m).")]
        public float radius = 0.25f;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        public float WorldRadius => radius * transform.lossyScale.x;

        /// True if an object (centre + its own radius) is at the mouth.
        public static bool IsAtMouth(Vector3 worldPos, float objectRadius)
        {
            if (Instance == null) return false;
            return Vector3.Distance(worldPos, Instance.transform.position) <= Instance.WorldRadius + objectRadius;
        }

        /// Same, but the object has to stay at the mouth for a moment (a deliberate "blow" / "bite",
        /// not just passing the face). key = the object asking; returns true once, when the time is reached.
        static readonly System.Collections.Generic.Dictionary<int, float> _since = new System.Collections.Generic.Dictionary<int, float>();
        public static bool HeldAtMouth(Object key, Vector3 worldPos, float objectRadius, float seconds = 0.25f)
        {
            int id = key.GetHashCode();
            if (!IsAtMouth(worldPos, objectRadius)) { _since.Remove(id); return false; }
            if (!_since.TryGetValue(id, out float t0)) { _since[id] = Time.time; return false; }
            if (Time.time - t0 < seconds) return false;
            _since.Remove(id);
            return true;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.4f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, radius * transform.lossyScale.x);
        }
    }
}
