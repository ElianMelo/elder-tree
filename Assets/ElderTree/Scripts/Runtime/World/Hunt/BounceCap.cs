using System.Collections.Generic;
using ElderTree.Audio;
using ElderTree.FX;
using UnityEngine;

namespace ElderTree.World
{
    /// <summary>
    /// A springy mushroom cap: land on it and it throws you high (PlayerController checks <see cref="TryAt"/> whenever
    /// it is standing). <see cref="launch"/> is the sideways speed it adds so a bounce carries onto the ledge it serves.
    /// The transform sits at the top centre of the cap; the cap mesh (child "Cap") squashes and wobbles back.
    /// </summary>
    public class BounceCap : MonoBehaviour
    {
        public float radius = 1.4f;
        [Tooltip("How high the bounce carries (metres above the cap).")]
        public float height = 5.5f;
        [Tooltip("Sideways velocity added (world), so the bounce lands somewhere useful.")]
        public Vector3 launch;
        public Transform cap;

        public static readonly List<BounceCap> All = new();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        Vector3 capRest = Vector3.one;
        float squish, squishVel, cooldown;

        void Awake()
        {
            if (cap == null && transform.parent != null)
                foreach (Transform t in transform.parent) if (t.name.StartsWith("Cap")) { cap = t; break; }
            if (cap != null) capRest = cap.localScale;
        }

        /// <summary>The cap under feet standing at <paramref name="feet"/>, if any (and ready).</summary>
        public static BounceCap TryAt(Vector3 feet)
        {
            foreach (var b in All)
            {
                if (b == null || b.cooldown > 0f) continue;
                Vector3 d = feet - b.transform.position;
                if (Mathf.Abs(d.y) > 0.35f) continue;
                d.y = 0f;
                if (d.magnitude > b.radius) continue;
                return b;
            }
            return null;
        }

        public void Fire()
        {
            cooldown = 0.35f;
            squishVel = -9f;
            AudioManager.Play(Sfx.Land, transform.position, 0.6f, 0.6f);
            AudioManager.Play(Sfx.WhooshHeavy, transform.position, 0.5f, 1.35f);
            FXManager.Spawn(FXType.DustSmall, transform.position, Quaternion.identity, 1.4f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            cooldown -= dt;
            // a damped spring back to rest
            squishVel += (-squish * 140f - squishVel * 9f) * dt;
            squish += squishVel * dt;
            if (cap != null)
            {
                float s = Mathf.Clamp(squish, -0.45f, 0.45f);
                cap.localScale = new Vector3(capRest.x * (1f - s * 0.6f), capRest.y * (1f + s), capRest.z * (1f - s * 0.6f));
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.6f, 0.5f, 1f);
            Gizmos.DrawWireSphere(transform.position, radius);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * height + launch * 0.8f);
        }
    }
}
