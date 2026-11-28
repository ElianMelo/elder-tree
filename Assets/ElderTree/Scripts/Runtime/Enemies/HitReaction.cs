using ElderTree.Combat;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A procedural flinch layered over a boss's own animation (Docs/HIT_FEEDBACK.md, "boss reaction"). Each landed
    /// blow kicks two damped springs on one body transform:
    /// <list type="bullet">
    /// <item>a rotation about the axis the blow would twist the body (lever arm from the body's centre to the hit point,
    ///   crossed with the blow's direction), so a shot to the head snaps it back and a shot to the flank turns it;</item>
    /// <item>a push along the blow (optional: a planted giant only twists).</item>
    /// </list>
    /// plus a short high-frequency jitter on unscaled time, so the body shudders through the hit-stop freeze the way
    /// a struck fighter does. Everything is clamped and springs back in a fraction of a second.
    /// <para>It runs after the boss has posed itself. When the boss did not touch the body this frame, last frame's
    /// offset is taken off first, so the offset never accumulates whatever the boss does with the transform.</para>
    /// </summary>
    [DefaultExecutionOrder(5000)]
    public class HitReaction : MonoBehaviour
    {
        [Tooltip("The transform that flinches (the boss's body pivot, or the torso of a planted giant).")]
        public Transform body;
        [Tooltip("Where the lever arm is measured from (the body's centre of mass); empty: the body transform.")]
        public Transform centre;
        public Vector3 centreOffset = Vector3.up;
        [Tooltip("Degrees of twist per unit of blow strength.")]
        public float twist = 7f;
        [Tooltip("Metres of push per unit of blow strength (0: rotation only).")]
        public float push = 0.12f;
        public float maxAngle = 16f;
        public float maxOffset = 0.35f;
        [Tooltip("Spring stiffness (1/s²) and damping (1/s): ~0.25 s to settle at the defaults.")]
        public float stiffness = 260f, damping = 17f;
        [Tooltip("Jitter amplitude (metres) per unit of blow strength, and how long it rings (unscaled seconds).")]
        public float jitter = 0.035f, jitterTime = 0.14f;

        Vector3 ang, angVel;            // world-space rotation vector (axis * degrees)
        Vector3 off, offVel;            // world-space offset
        float jitterUntil, jitterAmp;
        bool applied;
        Vector3 baseLocalPos, lastLocalPos;
        Quaternion baseLocalRot, lastLocalRot;
        BossBase boss;

        void Awake() => boss = GetComponent<BossBase>();

        /// <summary>Strike the body. <paramref name="strength"/> ~1 for a light blow, 2+ for heavy / critical.</summary>
        public void Kick(in DamageInfo info, float strength)
        {
            if (body == null || strength <= 0f) return;
            Vector3 dir = info.Travel;
            Vector3 c = centre != null ? centre.position : body.position + centreOffset;
            Vector3 arm = info.point - c;
            Vector3 axis = Vector3.Cross(arm, dir);
            // a dead-centre shot still rocks the body back
            if (axis.sqrMagnitude < 0.04f) axis = Vector3.Cross(Vector3.up, dir) * 0.6f + axis;
            if (axis.sqrMagnitude > 1e-4f)
            {
                Vector3 impulse = axis.normalized * twist * strength;
                angVel += impulse * Mathf.Sqrt(stiffness);
                ang += impulse * 0.35f;              // part of it shows at once: the hit-stop frame holds a displaced pose
            }
            if (push > 0f)
            {
                Vector3 p = dir * push * strength;
                offVel += p * Mathf.Sqrt(stiffness);
                off += p * 0.35f;
            }
            jitterAmp = Mathf.Max(jitterAmp * Mathf.Clamp01((jitterUntil - Time.unscaledTime) / jitterTime), jitter * strength);
            jitterUntil = Time.unscaledTime + jitterTime * Mathf.Lerp(1f, 1.6f, Mathf.InverseLerp(1f, 2.2f, strength));
        }

        void LateUpdate()
        {
            if (body == null) return;
            if (boss != null && boss.Mirror != null) { Restore(); return; }   // co-op mirror: the host's pose already has it

            // take off last frame's offset where the boss left the body alone this frame (position and rotation apart:
            // a boss may set one every frame and the other only now and then)
            if (applied)
            {
                if (Same(body.localPosition, lastLocalPos)) body.localPosition = baseLocalPos;
                if (Same(body.localRotation, lastLocalRot)) body.localRotation = baseLocalRot;
            }
            baseLocalPos = body.localPosition;
            baseLocalRot = body.localRotation;

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                float h = Mathf.Min(dt, 1f / 30f);
                // semi-implicit spring: stable at any frame rate we run at
                angVel += (-stiffness * ang - damping * angVel) * h;
                ang += angVel * h;
                offVel += (-stiffness * off - damping * offVel) * h;
                off += offVel * h;
                if (ang.magnitude > maxAngle) ang = ang.normalized * maxAngle;
                if (off.magnitude > maxOffset) off = off.normalized * maxOffset;
            }

            float jt = jitterUntil - Time.unscaledTime;
            Vector3 shake = Vector3.zero;
            if (jt > 0f)
            {
                float k = jt / jitterTime;
                float t = Time.unscaledTime * 90f;
                shake = new Vector3(Mathf.Sin(t), Mathf.Sin(t * 1.37f + 1.1f), Mathf.Sin(t * 0.83f + 2.3f)) * jitterAmp * k * k;
            }
            else jitterAmp = 0f;

            bool live = ang.sqrMagnitude > 1e-4f || off.sqrMagnitude > 1e-6f || shake.sqrMagnitude > 1e-8f ||
                        angVel.sqrMagnitude > 1e-3f || offVel.sqrMagnitude > 1e-5f;
            if (!live)
            {
                ang = angVel = off = offVel = Vector3.zero;
                applied = false;
                return;
            }
            float a = ang.magnitude;
            if (a > 1e-4f) body.rotation = Quaternion.AngleAxis(a, ang / a) * body.rotation;
            body.position += off + shake;
            lastLocalPos = body.localPosition;
            lastLocalRot = body.localRotation;
            applied = true;
        }

        void Restore()
        {
            if (!applied) return;
            if (Same(body.localPosition, lastLocalPos)) body.localPosition = baseLocalPos;
            if (Same(body.localRotation, lastLocalRot)) body.localRotation = baseLocalRot;
            applied = false;
            ang = angVel = off = offVel = Vector3.zero;
        }

        static bool Same(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        static bool Same(Quaternion a, Quaternion b) => Mathf.Abs(Quaternion.Dot(a, b)) > 0.999999f;
    }
}
