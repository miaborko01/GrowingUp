using UnityEngine;

namespace GrowingUp
{
    /// <summary>
    /// A simple dark figure (torso, hips, legs, feet) under the player's head, so looking down you see a
    /// body and feel present. Part of the PLAYER: it is sized from the real distance between the feet
    /// (Meta locomotion capsule) and the eyes, so it fits the 60 cm child and the 1.8 m adult and shrinks
    /// when crouching. The body turns lazily after the head (like a real torso). No colliders.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class BodyFigure : MonoBehaviour
    {
        public Material material;
        [Tooltip("How far the torso sits behind the eyes, as a fraction of eye height.")]
        public float backOffset = 0.07f;
        [Tooltip("Head may turn this many degrees before the body follows.")]
        public float freeTurn = 35f;
        public float turnSpeed = 4f;

        Transform _root;
        readonly System.Collections.Generic.List<(Renderer r, int slot)> _parts = new System.Collections.Generic.List<(Renderer, int)>();
        MaterialPropertyBlock _mpb;
        float _lastBlend = -1f;
        float _yaw;
        bool _yawInit;

        // proportions for an eye height of 1 (adult eye 1.68 m -> body 1.8 m)
        const float HipY = 0.52f, ShoulderY = 0.84f;

        void Start()
        {
            _root = new GameObject("BodyFigure (player)").transform;
            _root.SetParent(transform, false);
            // torso: chest + belly
            Part(PrimitiveType.Capsule, "Torso", new Vector3(0f, (HipY + ShoulderY) * 0.5f + 0.02f, 0f), new Vector3(0.21f, (ShoulderY - HipY) * 0.62f, 0.13f));
            Part(PrimitiveType.Sphere, "Hips", new Vector3(0f, HipY, 0f), new Vector3(0.2f, 0.1f, 0.13f));
            Part(PrimitiveType.Sphere, "Shoulders", new Vector3(0f, ShoulderY - 0.02f, 0f), new Vector3(0.27f, 0.07f, 0.12f));
            Part(PrimitiveType.Capsule, "Neck", new Vector3(0f, ShoulderY + 0.03f, 0.005f), new Vector3(0.06f, 0.04f, 0.06f));
            foreach (var s in new[] { -1f, 1f })
            {
                string side = s < 0 ? "L" : "R";
                Part(PrimitiveType.Capsule, "Thigh_" + side, new Vector3(s * 0.055f, HipY - 0.13f, 0f), new Vector3(0.08f, 0.14f, 0.085f));
                Part(PrimitiveType.Capsule, "Shin_" + side, new Vector3(s * 0.06f, HipY - 0.38f, 0f), new Vector3(0.065f, 0.13f, 0.065f));
                Part(PrimitiveType.Sphere, "Foot_" + side, new Vector3(s * 0.06f, 0.02f, 0.035f), new Vector3(0.06f, 0.035f, 0.13f));
                // upper arms hanging at the sides
                Part(PrimitiveType.Capsule, "UpperArm_" + side, new Vector3(s * 0.15f, ShoulderY - 0.14f, 0f), new Vector3(0.055f, 0.12f, 0.055f));
            }
        }

        void Part(PrimitiveType type, string n, Vector3 pos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = n;
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.layer = 2; // Ignore Raycast
            go.transform.SetParent(_root, false);
            go.transform.localPosition = pos;
            go.transform.localScale = type == PrimitiveType.Capsule ? new Vector3(scale.x, scale.y, scale.z) : scale;
            var mr = go.GetComponent<MeshRenderer>();
            int slot = n.StartsWith("Torso") || n.StartsWith("Shoulders") || n.StartsWith("UpperArm") ? 0
                     : n.StartsWith("Hips") || n.StartsWith("Thigh") ? 1
                     : n.StartsWith("Shin") ? 2 : n.StartsWith("Foot") ? 3 : 4;
            _parts.Add((mr, slot));
            if (material != null) mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = false;
        }

        void LateUpdate()
        {
            var age = AgeController.Instance;
            if (_root == null || age == null || age.Head == null) return;
            Transform head = age.Head;

            float feetY;
            if (age.character != null)
            {
                var cc = age.character;
                feetY = cc.Pose.position.y - cc.Height * 0.5f;
            }
            else feetY = age.cameraRig.transform.position.y;

            float eye = Mathf.Max(0.1f, head.position.y - feetY);

            // lazy body turn
            Vector3 f = head.forward; f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) f = head.up * -1f; // looking straight down: use the top of the head
            f.y = 0f;
            float headYaw = f.sqrMagnitude > 1e-6f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : _yaw;
            if (!_yawInit) { _yaw = headYaw; _yawInit = true; }
            float d = Mathf.DeltaAngle(_yaw, headYaw);
            if (Mathf.Abs(d) > freeTurn) _yaw += (d - Mathf.Sign(d) * freeTurn);
            _yaw = Mathf.LerpAngle(_yaw, headYaw, Time.deltaTime * turnSpeed * 0.25f);

            // clothes: colourful for the child, all black for the adult (AgeSettings), blended while growing up
            if (age.settings != null && Mathf.Abs(age.Blend - _lastBlend) > 0.002f)
            {
                _lastBlend = age.Blend;
                var c = age.settings.child; var a = age.settings.adult; float b = age.Blend;
                Color[] cols = { Color.Lerp(c.bodyTop, a.bodyTop, b), Color.Lerp(c.bodyBottom, a.bodyBottom, b),
                                 Color.Lerp(c.bodyLegs, a.bodyLegs, b), Color.Lerp(c.bodyShoes, a.bodyShoes, b), Color.Lerp(c.bodyNeck, a.bodyNeck, b) };
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                foreach (var p2 in _parts)
                {
                    if (p2.r == null) continue;
                    p2.r.GetPropertyBlock(_mpb);
                    _mpb.SetColor("_BaseColor", cols[p2.slot]);
                    p2.r.SetPropertyBlock(_mpb);
                }
            }

            Quaternion rot = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 p = new Vector3(head.position.x, feetY, head.position.z) - rot * Vector3.forward * (backOffset * eye);
            _root.SetPositionAndRotation(p, rot);
            _root.localScale = Vector3.one; // reset before measuring parent scale
            float parentScale = transform.lossyScale.y > 1e-5f ? transform.lossyScale.y : 1f;
            _root.localScale = Vector3.one * (eye / parentScale);
        }
    }
}
