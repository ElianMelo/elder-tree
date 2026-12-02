using System.Collections.Generic;
using UnityEngine;

namespace ElderTree.World
{
    /// <summary>
    /// A climbable face (a vine wall): a flat rectangle on a wall. The transform sits at the bottom centre of the face,
    /// its forward pointing out of the wall (toward the climber). Walk into it and you climb (PlayerController.Climb);
    /// at the top you pull yourself over. The builder places these over the vine meshes on the hunt maps.
    /// </summary>
    public class Climbable : MonoBehaviour
    {
        public float width = 4f;
        public float height = 6f;

        public static readonly List<Climbable> All = new();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public Vector3 Normal { get { var n = transform.forward; n.y = 0f; return n.normalized; } }
        public Vector3 Right => Vector3.Cross(Vector3.up, Normal);
        public float Bottom => transform.position.y;
        public float Top => transform.position.y + height;

        /// <summary>Where a point stands relative to the face: out (along the normal), across (from the centre), up (from the bottom).</summary>
        public Vector3 Local(Vector3 p)
        {
            Vector3 d = p - transform.position;
            return new Vector3(Vector3.Dot(d, Right), d.y, Vector3.Dot(d, Normal));
        }

        public Vector3 World(float across, float up, float outward) =>
            transform.position + Right * across + Vector3.up * up + Normal * outward;

        /// <summary>The face a climber at <paramref name="feet"/> can take hold of, pushing along <paramref name="push"/>.</summary>
        public static Climbable Find(Vector3 feet, Vector3 push, float reach = 0.85f)
        {
            Climbable best = null;
            float bd = reach;
            push.y = 0f;
            foreach (var c in All)
            {
                if (c == null) continue;
                Vector3 l = c.Local(feet);
                if (l.z < -0.2f || l.z > bd) continue;
                if (Mathf.Abs(l.x) > c.width * 0.5f - 0.15f) continue;
                if (l.y < -0.6f || l.y > c.height - 1.0f) continue;
                if (push.sqrMagnitude > 1e-4f && Vector3.Dot(push.normalized, -c.Normal) < 0.55f) continue;
                bd = l.z;
                best = c;
            }
            return best;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.5f, 0.8f);
            Vector3 a = World(-width * 0.5f, 0f, 0f), b = World(width * 0.5f, 0f, 0f);
            Vector3 c = World(width * 0.5f, height, 0f), d = World(-width * 0.5f, height, 0f);
            Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, c); Gizmos.DrawLine(c, d); Gizmos.DrawLine(d, a);
            Gizmos.DrawLine(World(0f, height * 0.5f, 0f), World(0f, height * 0.5f, 1f));
        }
    }
}
