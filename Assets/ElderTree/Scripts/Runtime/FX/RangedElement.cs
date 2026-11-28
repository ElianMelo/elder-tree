using System;
using UnityEngine;

namespace ElderTree.FX
{
    /// <summary>
    /// The element a form's ranged weapon carries (Docs/HIT_FEEDBACK.md, "Elemental ranged"). It colours the whole
    /// shot: motes gather into the tip while it charges, a soft ring blooms when it is ready, the projectile flies
    /// infused, and it bursts in its element where it lands.
    /// </summary>
    public enum RangedElement { Wood, Water, Nature, Fae, Fire }

    /// <summary>One element's effects (built by "Elder Tree/4b", shipped in <see cref="ImpactKit"/>).</summary>
    [Serializable]
    public class ElementSet
    {
        public RangedElement element;
        public Color color = Color.white;
        [Tooltip("Looping aura on the tip while charging (local space; the player scales its emission by the charge).")]
        public ParticleSystem charge;
        [Tooltip("Looping emitter riding the projectile (world space, emits by distance).")]
        public ParticleSystem trail;
        [Tooltip("One-shot when the shot is ready: a soft ring blooming in the element's colour.")]
        public FXType ready;
        [Tooltip("One-shot where the shot lands.")]
        public FXType burst;
        public bool hasBurst = true;
    }

    /// <summary>
    /// Rides a projectile and emits its element behind it. When the projectile stops dead (it struck something and
    /// stuck), it bursts in its element there, stops emitting and leaves once its particles are gone.
    /// </summary>
    public class InfusionTrail : MonoBehaviour
    {
        public ParticleSystem ps;
        public FXType burst;
        public bool hasBurst;
        public float burstScale = 1f;

        Vector3 prev;
        float lastSpeed;
        bool done;

        public static InfusionTrail Attach(Transform projectile, ElementSet set, float scale = 1f)
        {
            if (projectile == null || set == null || set.trail == null) return null;
            var ps = Instantiate(set.trail, projectile);
            ps.transform.localPosition = Vector3.zero;
            ps.transform.localRotation = Quaternion.identity;
            ps.transform.localScale = Vector3.one * scale;
            var t = ps.gameObject.AddComponent<InfusionTrail>();
            t.ps = ps;
            t.burst = set.burst;
            t.hasBurst = set.hasBurst;
            t.burstScale = scale;
            t.prev = projectile.position;
            ps.Play(true);
            return t;
        }

        /// <summary>The projectile struck at <paramref name="at"/>: burst there (facing off the surface) and let the trail die out.</summary>
        public void Land(Vector3 at, Vector3 normal)
        {
            if (done) return;
            done = true;
            if (hasBurst) FXManager.Spawn(burst, at, Quaternion.LookRotation(normal.sqrMagnitude > 1e-4f ? normal : -transform.forward), burstScale);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            transform.SetParent(null, true);
            Destroy(gameObject, 2f);
        }

        void LateUpdate()
        {
            if (done) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 p = transform.position;
            float speed = (p - prev).magnitude / dt;
            prev = p;
            // fallback for projectiles that do not call Land: a sharp stop from flight speed means it struck home
            if (lastSpeed > 12f && speed < lastSpeed * 0.3f) { Land(p, -transform.forward); return; }
            lastSpeed = speed;
        }
    }
}
