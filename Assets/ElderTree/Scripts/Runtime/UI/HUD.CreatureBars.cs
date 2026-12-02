using System.Collections.Generic;
using ElderTree.Enemies;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElderTree.UI
{
    public partial class HUD
    {
        // ================================================================== small health bars over hunt-map creatures
        /// <summary>
        /// A thin bar floats over a creature's head while it matters: it's hunting you, you hit it in the last few
        /// seconds, you're locked on to it, or it's hurt and close by. Hostiles' bars are red, the harmless ones' pale.
        /// Hidden behind walls and fading with distance.
        /// </summary>
        class CreatureBar
        {
            public VisualElement box, fill, chip;
            public float shown = 1f, chipV = 1f, chipHold, lastHealth = -1f, alpha;
        }

        readonly Dictionary<Creature, CreatureBar> creatureBars = new();
        const float CreatureBarW = 62f, CreatureBarH = 5f, CreatureBarRange = 26f;
        static readonly Color HostileFill = new(0.72f, 0.14f, 0.16f), NeutralFill = new(0.62f, 0.66f, 0.6f);

        CreatureBar CreatureBarFor(Creature c)
        {
            if (creatureBars.TryGetValue(c, out var b)) return b;
            b = new CreatureBar();
            b.box = new VisualElement { pickingMode = PickingMode.Ignore };
            b.box.style.position = Position.Absolute;
            b.box.style.width = CreatureBarW + 2f;
            b.box.style.height = CreatureBarH + 2f;
            b.box.style.backgroundColor = new Color(0.04f, 0.04f, 0.05f, 0.82f);
            b.box.style.borderTopWidth = b.box.style.borderBottomWidth = b.box.style.borderLeftWidth = b.box.style.borderRightWidth = 1f;
            b.box.style.borderTopColor = b.box.style.borderBottomColor = b.box.style.borderLeftColor = b.box.style.borderRightColor = new Color(0f, 0f, 0f, 0.9f);
            b.box.style.overflow = Overflow.Hidden;
            b.chip = new VisualElement { pickingMode = PickingMode.Ignore };
            b.fill = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (var e in new[] { b.chip, b.fill })
            {
                e.style.position = Position.Absolute;
                e.style.left = 0; e.style.top = 0; e.style.bottom = 0;
                b.box.Add(e);
            }
            b.chip.style.backgroundColor = new Color(0.9f, 0.76f, 0.48f);
            b.fill.style.backgroundColor = c.temper == Creature.Temper.Hostile ? HostileFill : NeutralFill;
            b.box.style.opacity = 0f;
            enemyLayer.Add(b.box);
            creatureBars[c] = b;
            return b;
        }

        void TickCreatureBars(float dt)
        {
            if (cam == null || enemyLayer == null) return;
            if (Creature.All.Count == 0 && creatureBars.Count == 0) return;
            var size = root.layout.size;
            Vector3 camPos = cam.transform.position;
            Transform locked = lockOn != null && lockOn.Current != null ? lockOn.Current.transform : null;
            Vector3 me = player != null ? player.transform.position : camPos;

            foreach (var c in Creature.All)
            {
                if (c == null) continue;
                float d = Vector3.Distance(c.transform.position, me);
                if (d > CreatureBarRange && !creatureBars.ContainsKey(c)) continue;
                var b = CreatureBarFor(c);
                float frac = c.maxHealth > 0f ? Mathf.Clamp01(c.Health / c.maxHealth) : 0f;
                if (b.lastHealth >= 0f && c.Health < b.lastHealth - 0.01f) b.chipHold = Time.unscaledTime + 0.45f;
                b.lastHealth = c.Health;

                bool wanted = c.IsAlive && d < CreatureBarRange &&
                              (c.Engaged || Time.time - c.LastHitTime < 5f || locked == c.transform || (frac < 0.999f && d < 12f));
                Vector3 head = c.transform.position + Vector3.up * c.BarHeight;
                Vector3 vp = cam.WorldToViewportPoint(head);
                bool onScreen = vp.z > 0f && vp.x > -0.05f && vp.x < 1.05f && vp.y > -0.05f && vp.y < 1.05f;
                // behind a wall or a pillar: hidden (the creature's own trigger hurtbox isn't on the ground mask)
                if (wanted && onScreen && Physics.Linecast(camPos, head, Blast.GroundMask, QueryTriggerInteraction.Ignore)) wanted = false;
                float fade = Mathf.Clamp01((CreatureBarRange - d) / 6f);
                b.alpha = Mathf.MoveTowards(b.alpha, wanted && onScreen ? fade : 0f, dt * 5f);
                b.box.style.opacity = b.alpha;
                if (b.alpha <= 0.001f) { b.box.style.display = DisplayStyle.None; if (!c.IsAlive) b.shown = b.chipV = 1f; continue; }
                b.box.style.display = DisplayStyle.Flex;

                b.shown = Mathf.Lerp(b.shown, frac, Ease.Damp(18f, dt));
                if (frac > b.chipV) b.chipV = frac;
                else if (Time.unscaledTime > b.chipHold) b.chipV = Mathf.MoveTowards(b.chipV, frac, dt * 0.8f);
                b.fill.style.width = CreatureBarW * b.shown;
                b.chip.style.width = CreatureBarW * b.chipV;
                // a touch smaller far away
                float sc = Mathf.Lerp(1f, 0.7f, Mathf.InverseLerp(6f, CreatureBarRange, d));
                b.box.style.scale = new Scale(new Vector3(sc, sc, 1f));
                b.box.style.left = vp.x * size.x - (CreatureBarW + 2f) * 0.5f;
                b.box.style.top = (1f - vp.y) * size.y - CreatureBarH;
            }
            // creatures gone from the scene
            List<Creature> stale = null;
            foreach (var kv in creatureBars)
                if (kv.Key == null || !Creature.All.Contains(kv.Key)) (stale ??= new List<Creature>()).Add(kv.Key);
            if (stale != null)
                foreach (var c in stale) { creatureBars[c].box.RemoveFromHierarchy(); creatureBars.Remove(c); }
        }
    }
}
