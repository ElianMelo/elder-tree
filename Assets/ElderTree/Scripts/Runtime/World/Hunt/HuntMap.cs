using System.Collections.Generic;
using UnityEngine;

namespace ElderTree.World
{
    /// <summary>
    /// A hunt map's regions (Monster Hunter style numbered areas) and the tunnels between them, as the builder laid them
    /// out from Tools/Blender/hunt_fairy_layout.json. Answers which region a point is in, and how a flyer gets from one
    /// region to another (through the tunnels' air, region by region).
    /// </summary>
    public class HuntMap : MonoBehaviour
    {
        [System.Serializable]
        public class Region
        {
            public int id;
            public string name;
            [Tooltip("Ellipsoid centre and radii (unless capsule).")]
            public Vector3 center, radii;
            public bool capsule;
            public Vector3 capA, capB;
            public float capRadius;
            public float floor;
            [Tooltip("Where a monster rests in this region (on the floor).")]
            public Vector3 rest;
            [Tooltip("The quarry may be found here (the camp is safe).")]
            public bool bossOk;
            [Tooltip("How far from the rest point a fight here may range.")]
            public float fightRadius = 16f;

            /// <summary>0 at the heart of the region, 1 at its walls (roughly).</summary>
            public float Norm(Vector3 p)
            {
                if (capsule)
                {
                    Vector3 ab = capB - capA;
                    float t = Mathf.Clamp01(Vector3.Dot(p - capA, ab) / ab.sqrMagnitude);
                    return Vector3.Distance(p, capA + ab * t) / capRadius;
                }
                Vector3 d = p - center;
                return new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).magnitude;
            }
        }

        [System.Serializable]
        public class Tunnel
        {
            public int from, to;
            public Vector3 a, b;          // floor points at the two mouths (a in 'from', b in 'to')
            public float height = 2.2f;   // the tunnel's air centre above its floor
            public bool upper;
        }

        public List<Region> regions = new();
        public List<Tunnel> tunnels = new();
        [Tooltip("Where hunters start (the camp).")]
        public int campRegion = 1;

        public static HuntMap Instance { get; private set; }
        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        public Region Get(int id) => regions.Find(r => r.id == id);

        /// <summary>The region a point is in, or 0 in a tunnel / outside.</summary>
        public int RegionAt(Vector3 p)
        {
            int best = 0;
            float bd = 1.08f;
            foreach (var r in regions)
            {
                float n = r.Norm(p);
                if (n < bd) { bd = n; best = r.id; }
            }
            return best;
        }

        /// <summary>The region nearest to a point, even from inside a tunnel.</summary>
        public int NearestRegion(Vector3 p)
        {
            int best = campRegion;
            float bd = float.MaxValue;
            foreach (var r in regions)
            {
                float n = r.Norm(p);
                if (n < bd) { bd = n; best = r.id; }
            }
            return best;
        }

        public IEnumerable<int> Neighbours(int id)
        {
            foreach (var t in tunnels)
            {
                if (t.from == id) yield return t.to;
                else if (t.to == id) yield return t.from;
            }
        }

        /// <summary>Region hops from one region to another (breadth first), including both ends; null if unreachable.</summary>
        public List<int> Route(int from, int to)
        {
            var prev = new Dictionary<int, int> { [from] = from };
            var q = new Queue<int>();
            q.Enqueue(from);
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                if (c == to) break;
                foreach (int n in Neighbours(c))
                    if (!prev.ContainsKey(n)) { prev[n] = c; q.Enqueue(n); }
            }
            if (!prev.ContainsKey(to)) return null;
            var path = new List<int> { to };
            while (path[0] != from) path.Insert(0, prev[path[0]]);
            return path;
        }

        /// <summary>A flight line from a point in one region to the rest point of another: up into the region's air, through
        /// each tunnel along its centre, then down to rest. <paramref name="air"/>: height kept above floors in the open.</summary>
        public List<Vector3> FlightPath(Vector3 from, int fromRegion, int toRegion, float air = 4f)
        {
            var pts = new List<Vector3>();
            var route = Route(fromRegion, toRegion);
            if (route == null) return pts;
            var start = Get(fromRegion);
            pts.Add(new Vector3(from.x, Mathf.Max(from.y, (start != null ? start.floor : from.y) + air), from.z));
            for (int i = 0; i < route.Count - 1; i++)
            {
                var t = PickTunnel(route[i], route[i + 1]);
                if (t == null) continue;
                bool fwd = t.from == route[i];
                Vector3 m0 = fwd ? t.a : t.b, m1 = fwd ? t.b : t.a;
                Vector3 dir = (m1 - m0); dir.y = 0f; dir.Normalize();
                // in through the mouth, along the centre, out through the far mouth
                pts.Add(m0 - dir * 4f + Vector3.up * (t.height + 0.6f));
                pts.Add(m0 + Vector3.up * t.height);
                pts.Add(m1 + Vector3.up * t.height);
                pts.Add(m1 + dir * 4f + Vector3.up * (t.height + 0.6f));
            }
            var end = Get(toRegion);
            if (end != null)
            {
                pts.Add(end.rest + Vector3.up * air);
                pts.Add(end.rest + Vector3.up * 0.6f);
            }
            return pts;
        }

        Tunnel PickTunnel(int a, int b)
        {
            Tunnel best = null;
            foreach (var t in tunnels)
            {
                if (!((t.from == a && t.to == b) || (t.from == b && t.to == a))) continue;
                if (best == null || (best.upper && !t.upper)) best = t;      // the ground-level tunnel: it's the wide one
            }
            return best;
        }

        void OnDrawGizmosSelected()
        {
            foreach (var r in regions)
            {
                Gizmos.color = r.bossOk ? new Color(1f, 0.4f, 0.9f) : new Color(0.4f, 1f, 0.6f);
                Gizmos.DrawWireSphere(r.rest, 1f);
                Gizmos.DrawWireSphere(r.rest, r.fightRadius);
            }
            Gizmos.color = Color.cyan;
            foreach (var t in tunnels) Gizmos.DrawLine(t.a + Vector3.up * t.height, t.b + Vector3.up * t.height);
        }
    }
}
