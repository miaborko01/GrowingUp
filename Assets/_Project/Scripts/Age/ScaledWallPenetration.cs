using Oculus.Interaction;
using Oculus.Interaction.Locomotion;
using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Replaces Meta's WallPenetrationTunneling check (same tunneling vignette when your real head pushes
    /// into a wall), with three fixes for this game:
    ///  - it only reacts when the real head has actually moved away from the body's head (Meta's version
    ///    casts a 0.22 m ray in a random direction when you stand still, so it fired next to any wall);
    ///  - the extra distance scales with the body (0.22 m is a third of the 60 cm child);
    ///  - trigger zones (grab spheres, story zones) and invisible guide walls don't count, only real
    ///    solid geometry you could put your head into.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class ScaledWallPenetration : MonoBehaviour
    {
        [Tooltip("Real (tracked) head position.")]
        public Transform trackedHead;
        [Tooltip("Where the body's head is (Meta character controller).")]
        public Transform logicalHead;
        public TunnelingEffect tunneling;
        public WallPenetrationTunneling metaVersion;
        [Tooltip("Extra look-ahead at adult size (m); scaled by the rig scale.")]
        public float extraDistance = 0.08f;
        [Tooltip("Ignore head offsets smaller than this (m, adult size; scaled).")]
        public float minOffset = 0.05f;
        public LayerMask layers = 1; // Default only
        [Tooltip("FOV (deg) of the see-through hole by how deep the head is in the wall (m, adult size).")]
        public AnimationCurve fovByDepth = AnimationCurve.Linear(0f, 120f, 0.25f, 30f);

        [Header("Real head walking past a blocked body (log, rocks)")]
        [Tooltip("Fade the view (tunneling) at all? Off = just block: the view is held back at the body, no black screen.")]
        public bool useFade = false;
        [Tooltip("Start fading when the real head is this far (m, adult size) sideways from the body (only with useFade).")]
        public float fadeStart = 0.12f;
        [Tooltip("The real head can't get further than this (m, adult size) from the body: the view is held back.")]
        public float maxHeadSeparation = 0.12f;

        readonly RaycastHit[] _hits = new RaycastHit[6];
        Vector3 _lastBody; bool _hasLastBody;

        /// Is the body's capsule blocked by something solid in this (horizontal) direction?
        static bool BodyBlockedToward(AgeController age, Vector3 dir, float dist)
        {
            var cc = age.character;
            float r = cc.Radius * 0.95f;
            Vector3 c = cc.Pose.position;
            float half = Mathf.Max(0f, cc.Height * 0.5f - r);
            Vector3 top = c + Vector3.up * half, bottom = c + Vector3.down * half + Vector3.up * cc.MaxStep;
            if (Vector3.Distance(top, bottom) < 0.001f) bottom = top - Vector3.up * 0.001f;
            return Physics.CapsuleCast(top, bottom, r, dir, dist + 0.02f, cc.LayerMask, QueryTriggerInteraction.Ignore);
        }

        void Start()
        {
            if (metaVersion != null) metaVersion.enabled = false;
            if (tunneling != null) { tunneling.enabled = false; tunneling.UserFOV = 360f; }
        }

        /// Leafy bushes: putting your head into them is fine (berry bush, tunnel, hedges).
        static bool IsSoft(Transform t)
        {
            for (int i = 0; t != null && i < 4; i++, t = t.parent)
                if (t.name.Contains("Bush") || t.name.Contains("Hedge") || t.name.Contains("Thicket")) return true;
            return false;
        }

        void LateUpdate()
        {
            if (trackedHead == null || logicalHead == null || tunneling == null) return;
            float s = AgeController.Instance != null ? Mathf.Max(0.05f, AgeController.Instance.RigScale) : 1f;

            Vector3 origin = logicalHead.position;
            Vector3 dir = trackedHead.position - origin;
            float offset = dir.magnitude;
            bool blocked = false;
            float depth = 0f;
            if (offset > minOffset * s)
            {
                float length = offset + extraDistance * s;
                int n = Physics.RaycastNonAlloc(new Ray(origin, dir / offset), _hits, length, layers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var c = _hits[i].collider;
                    if (c == null || c.CompareTag("Player") || c.GetComponent<Renderer>() == null && c.GetComponentInChildren<Renderer>() == null) continue;
                    if (c.GetComponentInParent<GrabbableItem>() != null || IsSoft(c.transform)) continue; // things in your hands, leafy bushes
                    float d = Mathf.Max(0f, length - _hits[i].distance);
                    if (!blocked || d > depth) depth = d;
                    blocked = true;
                }
            }

            // walking/leaning with the real body past something that stops the body (the head is higher
            // than the log, so no ray hits it): fade out, and never let the view get past the body
            float fov = blocked ? fovByDepth.Evaluate(depth / s) : 360f;
            Vector3 h = trackedHead.position - logicalHead.position; h.y = 0f;
            float sep = h.magnitude, maxSep = maxHeadSeparation * s;
            var age = AgeController.Instance;
            // only when the body is really stuck: it isn't moving (no thumbstick walk / jump this frame)
            // and something solid is between the body and where the real head went
            bool bodyStill = false;
            if (age != null && age.character != null)
            {
                Vector3 bp = age.character.Pose.position;
                bodyStill = _hasLastBody && (bp - _lastBody).sqrMagnitude < (0.004f * s) * (0.004f * s) && age.character.IsGrounded;
                _lastBody = bp; _hasLastBody = true;
            }
            if (sep > maxSep && bodyStill && age.cameraRig != null && !age.IsTransitioning && BodyBlockedToward(age, h / sep, sep))
            {
                Transform rig = age.cameraRig.transform, body = age.character.transform;
                Vector3 keep = body.position;
                rig.position -= h / sep * (sep - maxSep);
                body.position = keep;
                sep = maxSep;
            }
            if (!useFade) { tunneling.enabled = false; tunneling.UserFOV = 360f; return; }
            if (sep > fadeStart * s)
            {
                float k = Mathf.InverseLerp(fadeStart * s, maxSep, sep);
                fov = Mathf.Min(fov, Mathf.Lerp(150f, 20f, k));
                if (!blocked) dir = h;
            }

            if (fov >= 360f) { tunneling.enabled = false; tunneling.UserFOV = 360f; return; }
            tunneling.enabled = true;
            tunneling.UseAimingTarget = true;
            tunneling.AimingDirection = -dir.normalized;
            tunneling.UserFOV = fov;
        }
    }
}
