using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// Limits how high the player can climb. The feet may stand at most AgeProfile.maxClimbHeight above
    /// the forest floor (the rock staircase and the log are fine; stacking onto mushrooms, bushes, big
    /// rocks or the house is not). If the player lands somewhere higher, they are put back on the last
    /// place they stood that was allowed. Mid-jump is fine; only standing counts.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public class ClimbLimit : MonoBehaviour
    {
        [Tooltip("The forest floor collider(s). Empty = any collider named 'Ground'.")]
        public Collider[] ground;

        Vector3 _lastOk;
        bool _hasOk;
        float _okTimer;

        void LateUpdate()
        {
            var age = AgeController.Instance;
            if (age == null || age.character == null || age.settings == null || age.IsTransitioning) { _hasOk = false; return; }
            var cc = age.character;
            Vector3 feet = cc.Pose.position + Vector3.down * (cc.Height * 0.5f);
            if (!cc.IsGrounded) return;

            float limit = Mathf.Lerp(age.settings.child.maxClimbHeight, age.settings.adult.maxClimbHeight, age.Blend);
            float above = feet.y - FloorY(feet);
            if (above <= limit)
            {
                // remember a safe spot (only after standing there a moment, so we never save a wobbly edge)
                _okTimer += Time.deltaTime;
                if (_okTimer > 0.2f) { _lastOk = feet; _hasOk = true; }
                return;
            }
            _okTimer = 0f;
            if (_hasOk)
            {
                Vector3 f = age.Head != null ? age.Head.forward : Vector3.forward;
                age.MovePlayerTo(_lastOk, Quaternion.LookRotation(new Vector3(f.x, 0f, f.z).sqrMagnitude > 1e-4f ? new Vector3(f.x, 0f, f.z) : Vector3.forward));
            }
        }

        float FloorY(Vector3 feet)
        {
            var hits = Physics.RaycastAll(new Vector3(feet.x, feet.y + 0.05f, feet.z), Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (var h in hits)
                if (IsGround(h.collider) && h.point.y > best) best = h.point.y;
            return float.IsNegativeInfinity(best) ? feet.y : best;
        }

        bool IsGround(Collider c)
        {
            if (ground != null && ground.Length > 0) { foreach (var g in ground) if (g == c) return true; return false; }
            return c.name == "Ground";
        }
    }
}
