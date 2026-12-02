using ElderTree.FX;
using UnityEngine;

namespace ElderTree.World
{
    /// <summary>
    /// A hunt map has pools at several heights, but one planar mirror (PlanarReflection draws one plane and shares it
    /// as a global texture). This moves the mirror to the water nearest the camera and switches it off when no pool is
    /// near, so the pools you are looking at reflect properly and the far ones cost nothing.
    /// </summary>
    [RequireComponent(typeof(PlanarReflection))]
    public class MirrorHop : MonoBehaviour
    {
        [Tooltip("Water surfaces: x, z = centre, y = height; w = radius (set by the builder).")]
        public Vector4[] pools = new Vector4[0];
        public float range = 34f;

        PlanarReflection mirror;

        void Awake() => mirror = GetComponent<PlanarReflection>();

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || pools.Length == 0) return;
            Vector3 c = cam.transform.position;
            float best = range;
            int bi = -1;
            for (int i = 0; i < pools.Length; i++)
            {
                var p = pools[i];
                float d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2(p.x, p.z)) - p.w + Mathf.Abs(c.y - p.y) * 0.8f;
                if (d < best) { best = d; bi = i; }
            }
            if (bi < 0) { if (mirror.enabled) mirror.enabled = false; return; }
            if (!mirror.enabled) mirror.enabled = true;
            var t = transform.position;
            if (Mathf.Abs(t.y - pools[bi].y) > 0.001f) transform.position = new Vector3(t.x, pools[bi].y, t.z);
        }
    }
}
