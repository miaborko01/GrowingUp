using UnityEngine;
using UnityEngine.Events;

namespace GrowingUp
{
    /// <summary>
    /// The river on the ADULT's way back. By dusk the river runs faster and heavier: the water rises and
    /// covers the child's stepping stones (driven by the age blend, so the debug toggle shows it too).
    /// The adult can't wade through it (bank wall). Logs lie on the bank: grab one and drop it into the
    /// river at the crossing -> it settles across the water as part of a bridge. The logs stay on land
    /// until they are placed (nothing lies in the river beforehand). After 3 logs the bridge is done and
    /// the adult can cross.
    /// </summary>
    public class RiverBridge : MonoBehaviour
    {
        [Header("Rising, faster river (adult)")]
        public Transform water;
        public Renderer waterRenderer;
        [Tooltip("How much the water rises for the adult (m). Stepping stone tops are ~0.12 m.")]
        public float riseHeight = 0.12f;
        public float flowSpeedChild = 0.18f, flowSpeedAdult = 0.45f;
        public float rippleChild = 0.7f, rippleAdult = 1.15f;
        public float swellChild = 0.006f, swellAdult = 0.018f;
        public float foamChild = 0.12f, foamAdult = 0.2f;
        public ProceduralAudio[] riverSounds;
        public float soundBoostAdult = 1.8f;

        [Header("Bridge")]
        public GrabbableItem[] logs;
        public Transform[] slots;
        [Tooltip("Blocks the crossing until the bridge is complete (adult only).")]
        public Collider gapBlocker;
        [Tooltip("Bank walls left and right of the crossing (adult only, the river is too strong).")]
        public Collider[] bankWalls;
        public float riverZ = 13f, halfWidth = 0.92f;
        [Tooltip("Released log within this distance (m, sideways) of the crossing snaps into the bridge.")]
        public float snapRadius = 3f;
        [Tooltip("Faint outlines on the river showing where the bridge logs go (adult only, until each is placed).")]
        public Material guideMaterial;
        public AudioSource splashSound;
        public ParticleSystem splashFx;
        public UnityEvent onBridgeComplete;

        /// Layer for a log while it is carried: not in the player's collision mask, so a 2.5 m log held
        /// in front of the body doesn't stop the adult from walking.
        public const int CarriedLayer = 4;

        public int Placed { get; private set; }
        public bool Done => slots != null && Placed >= slots.Length;

        MaterialPropertyBlock _mpb;
        GameObject[] _guides;
        bool[] _wasHeld;
        float _waterY0, _lastBlend = -1f;
        float[] _soundBase;
        bool _grabOn = true;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (water != null) _waterY0 = water.localPosition.y;
            BuildGuides();
            if (riverSounds != null)
            {
                _soundBase = new float[riverSounds.Length];
                for (int i = 0; i < riverSounds.Length; i++) if (riverSounds[i] != null) _soundBase[i] = riverSounds[i].baseVolume;
            }
        }

        void Update()
        {
            var age = AgeController.Instance;
            float b = age != null ? age.Blend : 0f;
            if (Mathf.Abs(b - _lastBlend) > 0.0005f) { ApplyFlood(b); _lastBlend = b; }

            bool adult = age != null && age.CurrentAge == Age.Adult && !age.IsTransitioning;
            if (gapBlocker != null) gapBlocker.enabled = adult && !Done;
            if (bankWalls != null) foreach (var w in bankWalls) if (w != null) w.enabled = adult;
            if (adult != _grabOn)
            {
                _grabOn = adult;
                foreach (var l in logs) if (l != null && !l.Locked) l.SetGrabEnabled(adult); // too heavy for the child
            }
            foreach (var l in logs)
                if (l != null && !l.Locked && l.IsHeld != (l.gameObject.layer == CarriedLayer))
                    l.gameObject.layer = l.IsHeld ? CarriedLayer : 0; // the log's own collider lives on the root

            // logs never roll away or sink: when let go on land they rest right there (kinematic) until grabbed again
            if (_wasHeld == null || _wasHeld.Length != logs.Length) _wasHeld = new bool[logs.Length];
            for (int i = 0; i < logs.Length; i++)
            {
                var l = logs[i];
                if (l == null || l.Locked) continue;
                bool held = l.IsHeld;
                if (!held && (_wasHeld[i] || !l.Body.isKinematic))
                {
                    Vector3 p = l.transform.position;
                    bool overRiver = Mathf.Abs(p.z - riverZ) < halfWidth + 0.6f;
                    if (!(adult && !Done && overRiver)) RestOnGround(l);
                }
                _wasHeld[i] = held;
            }
            if (_guides != null)
                for (int i = 0; i < _guides.Length; i++) if (_guides[i] != null) _guides[i].SetActive(adult && i >= Placed);

            if (!adult || Done) return;
            foreach (var l in logs)
            {
                if (l == null || l.Locked || l.IsHeld) continue;
                Vector3 p = l.transform.position;
                Vector3 slot = slots[Placed].position;
                bool overRiver = Mathf.Abs(p.z - riverZ) < halfWidth + 0.6f;
                if (overRiver && Mathf.Abs(p.x - slot.x) < snapRadius && p.y < 0.9f) { Place(l); break; }
            }
        }

        /// Puts a released log down on the ground where it is (upright yaw kept), resting and still.
        void RestOnGround(GrabbableItem log)
        {
            var body = log.Body;
            body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            Vector3 p = log.transform.position;
            float yaw = log.transform.eulerAngles.y;
            var col = log.GetComponent<Collider>();
            float half = col != null ? Mathf.Min(col.bounds.extents.y, 0.3f) : 0.1f;
            // the first solid surface right below where it was let go (never something above it, never itself)
            float ground = 0f, best = float.MinValue;
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.05f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(log.transform) && h.point.y > best) best = h.point.y;
            if (best > float.MinValue) ground = best;
            log.transform.SetPositionAndRotation(new Vector3(p.x, ground + half, p.z), Quaternion.Euler(0f, yaw, 0f));
        }

        /// A faint copy of the log's shape at every bridge slot: shows where the logs go.
        void BuildGuides()
        {
            if (guideMaterial == null || slots == null || logs == null || logs.Length == 0 || logs[0] == null) return;
            var mf = logs[0].GetComponentInChildren<MeshFilter>();
            if (mf == null) return;
            Transform root = logs[0].transform;
            _guides = new GameObject[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                var g = new GameObject("BridgeGuide_" + i);
                g.transform.SetParent(slots[i], false);
                g.transform.localPosition = root.InverseTransformPoint(mf.transform.position);
                g.transform.localRotation = Quaternion.Inverse(root.rotation) * mf.transform.rotation;
                g.transform.localScale = mf.transform.lossyScale;
                g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = guideMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.SetActive(false);
                _guides[i] = g;
            }
        }

        void Place(GrabbableItem log)
        {
            var slot = slots[Placed];
            log.LockInPlace(slot.position, slot.rotation);
            Placed++;
            if (splashFx != null) { splashFx.transform.position = slot.position + Vector3.up * 0.05f; splashFx.Play(); }
            if (splashSound != null) { splashSound.transform.position = slot.position; splashSound.Play(); }
            if (Done) onBridgeComplete?.Invoke();
        }

        void ApplyFlood(float b)
        {
            if (water != null)
            {
                var lp = water.localPosition; lp.y = _waterY0 + riseHeight * b; water.localPosition = lp;
            }
            if (waterRenderer != null)
            {
                waterRenderer.GetPropertyBlock(_mpb);
                var flow = waterRenderer.sharedMaterial.GetVector("_Flow");
                flow.w = Mathf.Lerp(flowSpeedChild, flowSpeedAdult, b);
                _mpb.SetVector("_Flow", flow);
                _mpb.SetFloat("_RippleStrength", Mathf.Lerp(rippleChild, rippleAdult, b));
                _mpb.SetFloat("_SwellHeight", Mathf.Lerp(swellChild, swellAdult, b));
                _mpb.SetFloat("_FoamWidth", Mathf.Lerp(foamChild, foamAdult, b));
                waterRenderer.SetPropertyBlock(_mpb);
            }
            if (riverSounds != null)
                for (int i = 0; i < riverSounds.Length; i++)
                    if (riverSounds[i] != null) riverSounds[i].baseVolume = Mathf.Min(1f, _soundBase[i] * Mathf.Lerp(1f, soundBoostAdult, b));
        }

        /// Debug: finish the bridge instantly.
        [ContextMenu("Debug: build the bridge")]
        public void BuildNow()
        {
            foreach (var l in logs) { if (Done) break; if (l != null && !l.Locked) Place(l); }
        }
    }
}
