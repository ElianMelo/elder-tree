using System.Collections.Generic;
using UnityEngine;

namespace ElderTree.Dev
{
    /// <summary>
    /// F3 debug overlay data: the volumes boss attacks test this frame. Boss hit tests are geometric (a box in the boss's
    /// frame, a flat radius, a segment distance), not colliders, so each attack reports the exact shape it is about to
    /// test. Recording is a no-op while the overlay is off. The HUD draws what is here (HUD.Overlay.cs).
    /// A shape stays "live" while its attack keeps testing it and fades out after, so single-frame blows (a landing,
    /// a blast) still read. <see cref="Struck"/> marks the owner's live shapes as landed (drawn red).
    /// Time.time drives every age, so a debug pause freezes the overlay with the blow on screen.
    /// </summary>
    public static class HitDebug
    {
        public static bool On { get; private set; }
        public static event System.Action<bool> Toggled;

        public static void Set(bool on)
        {
            if (On == on) return;
            On = on;
            shapes.Clear();
            Toggled?.Invoke(on);
        }

        public enum Kind { Box, Cylinder, Sphere, Capsule }

        public struct Shape
        {
            public Kind kind;
            public Matrix4x4 frame;      // box: local frame of min..max
            public Vector3 a, b;         // box: min / max; cylinder + sphere: centre (a); capsule: ends
            public float r, y0, y1;      // cylinder: height band relative to a.y
            public string label;
            public bool primary;         // part 0: carries the on-screen label
            public float seen, struck;
            public int seenFrame;
        }

        /// <summary>Seconds a shape counts as live after its last test.</summary>
        public const float Hold = 0.06f;
        /// <summary>Afterimage after that, so one-frame blows stay visible.</summary>
        public const float Fade = 0.55f;
        /// <summary>How long a landed blow stays red.</summary>
        public const float StruckTime = 0.6f;

        static readonly Dictionary<(Object, string, int), Shape> shapes = new();
        static readonly List<(Object, string, int)> stale = new();
        static readonly List<(Object, string, int)> keys = new();

        public static int Count => shapes.Count;

        /// <summary>Live and fading shapes; drops the ones whose owner is gone or whose afterimage ended.</summary>
        public static IEnumerable<Shape> Shapes()
        {
            stale.Clear();
            float now = Time.time;
            foreach (var kv in shapes)
            {
                // age only (a bomb's blast outlives the bomb); a time rewind must not leave shapes stuck on screen
                if (now - kv.Value.seen > Hold + Fade || now < kv.Value.seen - 1f) stale.Add(kv.Key);
            }
            foreach (var k in stale) shapes.Remove(k);
            foreach (var kv in shapes) yield return kv.Value;
        }

        public static int LiveCount()
        {
            int n = 0;
            float now = Time.time;
            foreach (var kv in shapes) if (kv.Value.primary && now - kv.Value.seen <= Hold) n++;
            return n;
        }

        static void Put(Object owner, string label, int part, Shape s)
        {
            var key = (owner, label, part);
            if (shapes.TryGetValue(key, out var old)) s.struck = old.struck;
            else s.struck = -100f;
            s.label = label;
            s.primary = part == 0;
            s.seen = Time.time;
            s.seenFrame = Time.frameCount;
            shapes[key] = s;
        }

        /// <summary>An axis-aligned box in <paramref name="frame"/>'s local space (what InverseTransformPoint tests read).</summary>
        public static void Box(Object owner, string label, Transform frame, Vector3 min, Vector3 max, int part = 0)
        {
            if (!On || owner == null || frame == null) return;
            Put(owner, label, part, new Shape { kind = Kind.Box, frame = frame.localToWorldMatrix, a = min, b = max });
        }

        /// <summary>A world-upright cylinder: flat distance under <paramref name="radius"/>, height from y0 to y1 above the centre.</summary>
        public static void Cylinder(Object owner, string label, Vector3 center, float radius, float y0, float y1, int part = 0)
        {
            if (!On || owner == null) return;
            Put(owner, label, part, new Shape { kind = Kind.Cylinder, a = center, r = radius, y0 = y0, y1 = y1 });
        }

        public static void Sphere(Object owner, string label, Vector3 center, float radius, int part = 0)
        {
            if (!On || owner == null) return;
            Put(owner, label, part, new Shape { kind = Kind.Sphere, a = center, r = radius });
        }

        /// <summary>Segment-distance test: everything within <paramref name="radius"/> of a..b.</summary>
        public static void Capsule(Object owner, string label, Vector3 a, Vector3 b, float radius, int part = 0)
        {
            if (!On || owner == null) return;
            Put(owner, label, part, new Shape { kind = Kind.Capsule, a = a, b = b, r = radius });
        }

        /// <summary>The owner's blow connected: its shapes tested this frame (or, failing that, its latest) turn red.</summary>
        public static void Struck(Object owner)
        {
            if (!On || owner == null) return;
            keys.Clear();
            int frame = Time.frameCount;
            float latest = float.MinValue;
            foreach (var kv in shapes)
            {
                if (kv.Key.Item1 != owner) continue;
                if (kv.Value.seenFrame == frame) keys.Add(kv.Key);
                latest = Mathf.Max(latest, kv.Value.seen);
            }
            if (keys.Count == 0)
                foreach (var kv in shapes)
                    if (kv.Key.Item1 == owner && kv.Value.seen >= latest) keys.Add(kv.Key);
            foreach (var k in keys)
            {
                var s = shapes[k];
                s.struck = Time.time;
                shapes[k] = s;
            }
        }

        /// <summary>Pass-through for <c>return Player.TakeHit(...)</c> sites.</summary>
        public static bool Landed(Object owner, bool hit)
        {
            if (hit) Struck(owner);
            return hit;
        }
    }
}
