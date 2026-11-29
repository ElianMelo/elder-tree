using System.Collections.Generic;
using ElderTree.Audio;
using ElderTree.Combat;
using ElderTree.Dev;
using ElderTree.Enemies;
using ElderTree.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ElderTree.UI
{
    public partial class HUD
    {
        // ================================================================== F3 debug overlay: hitboxes + clock
        // F3 shows every boss hurtbox (cyan), solid body (grey), the player's body (green) and, while a boss attacks,
        // the exact volume that attack tests (orange; red once it lands; it fades out after the blow). Lines are drawn
        // with Painter2D on a full-screen element under the menus, so they stay crisp above the PSX low-res render
        // and show through bodies. While it is on, F4 pauses / resumes, F5 / F6 slow down / speed up, F7 is normal
        // speed and F8 steps one frame while paused (TimeDirector's debug clock). Closing it resets the clock.
        VisualElement ovCanvas, ovPanel, ovLabels;
        Label ovClock, ovBosses, ovNote, ovFoot;
        readonly List<Label> ovLabelPool = new();
        int ovLabelsUsed;

        struct HurtEntry { public Collider col; public CharacterController cc; public Color color; }
        readonly List<HurtEntry> ovHurt = new();
        float ovHurtRefreshAt;

        // alpha here is relative: DistanceAlpha sets the real opacity (about 50% at fighting range)
        static readonly Color OvBoss = new(0.35f, 0.82f, 1f, 1f);
        static readonly Color OvBody = new(0.62f, 0.66f, 0.74f, 0.6f);
        static readonly Color OvPlayer = new(0.4f, 0.95f, 0.45f, 1f);
        static readonly Color OvOther = new(0.85f, 0.6f, 1f, 1f);
        static readonly Color OvAttack = new(1f, 0.62f, 0.15f, 1f);
        static readonly Color OvLanded = new(1f, 0.18f, 0.16f, 1f);

        void BuildOverlay()
        {
            ovCanvas = El("ov-canvas");
            root.Insert(0, ovCanvas);   // under every other HUD layer and menu
            ovCanvas.generateVisualContent += DrawOverlay;
            ovLabels = El("ov-labels");
            root.Insert(1, ovLabels);

            ovPanel = El("ov", root);
            var head = El("ov__head", ovPanel);
            ApplySerif(Lbl("DEBUG OVERLAY", "ov__title", head));
            Lbl("F3", "ov__tag", head);
            ovClock = Lbl("", "ov__clock", ovPanel);
            ovBosses = Lbl("", "ov__bosses", ovPanel);
            var legend = El("ov__legend", ovPanel);
            LegendItem(legend, OvBoss, "Boss hurtbox");
            LegendItem(legend, OvBody, "Boss body");
            LegendItem(legend, OvAttack, "Attack");
            LegendItem(legend, OvLanded, "Landed");
            LegendItem(legend, OvPlayer, "Player");
            ovNote = Lbl("", "ov__note", ovPanel);
            ovFoot = Lbl("", "ov__foot", ovPanel);
            HitDebug.Toggled += OnOverlayToggled;
            OnOverlayToggled(HitDebug.On);   // the overlay outlives a stage reload
        }

        void LegendItem(VisualElement parent, Color c, string text)
        {
            var item = El("ov__item", parent);
            var sw = El("ov__swatch", item);
            sw.style.backgroundColor = new Color(c.r, c.g, c.b, Mathf.Max(0.6f, c.a));
            Lbl(text, "ov__itemtext", item);
        }

        void OnOverlayToggled(bool on)
        {
            if (ovPanel == null) return;
            ovPanel.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            ovLabels.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            ovHurtRefreshAt = 0f;
            if (!on) foreach (var l in ovLabelPool) l.style.display = DisplayStyle.None;
            ovCanvas.MarkDirtyRepaint();
        }

        void TickOverlay()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f3Key.wasPressedThisFrame)
            {
                bool on = !HitDebug.On;
                if (!on) { CloseReport(false); TimeDirector.DebugReset(); }
                HitDebug.Set(on);
                AudioManager.Play2D(on ? Sfx.UISelect : Sfx.UIBack, 0.6f);
            }
            if (!HitDebug.On) return;

            if (kb.f4Key.wasPressedThisFrame || kb.pauseKey.wasPressedThisFrame) ReportKey();   // pause + report / resume
            TickReport(kb);
            if (TimeDirector.DebugClockAllowed)
            {
                if (kb.f5Key.wasPressedThisFrame) TimeDirector.DebugSlower();
                if (kb.f6Key.wasPressedThisFrame) TimeDirector.DebugFaster();
                if (kb.f7Key.wasPressedThisFrame) TimeDirector.DebugNormalSpeed();
                if (kb.f8Key.wasPressedThisFrame) TimeDirector.DebugStep();
            }

            RefreshOverlayText();
            if (Time.unscaledTime >= ovHurtRefreshAt) RefreshHurtboxes();
            PlaceOverlayLabels();
            ovCanvas.MarkDirtyRepaint();
        }

        void RefreshOverlayText()
        {
            string clock;
            if (!TimeDirector.DebugClockAllowed) clock = "Clock  online: one shared world clock, time controls off";
            else
            {
                string speed = TimeDirector.DebugSpeed.ToString(TimeDirector.DebugSpeed < 0.1f ? "0.00" : "0.##", System.Globalization.CultureInfo.InvariantCulture);
                string state = TimeDirector.DebugFrozen ? "PAUSED" : (TimeDirector.Instance != null && TimeDirector.Instance.Paused ? "MENU PAUSE" : "RUNNING");
                clock = $"{state}   {speed}×   timeScale {Time.timeScale:0.00}";
            }
            ovClock.text = clock;
            ovClock.EnableInClassList("ov__clock--held", TimeDirector.DebugClockChanged);

            var sb = new System.Text.StringBuilder();
            var enc = BossEncounter.Instance;
            if (enc != null)
            {
                foreach (var b in enc.bosses)
                {
                    if (!BossEncounter.IsSpawned(b)) continue;
                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append(b.DisplayName).Append("   ");
                    if (b.IsDead) sb.Append("Felled");
                    else sb.Append(b.CurrentMove).Append(" · ").Append(Mathf.CeilToInt(b.Health)).Append(" / ").Append(Mathf.RoundToInt(b.MaxHealth))
                           .Append(" HP · poise ").Append(Mathf.RoundToInt(b.Poise)).Append(b.PhaseTwo ? " · Phase 2" : "").Append(b.IsStaggered ? " · STAGGERED" : "");
                    if (b.Mirror != null) sb.Append("  (host runs its attacks)");
                }
            }
            int live = HitDebug.LiveCount();
            if (sb.Length == 0) sb.Append("No boss spawned (F1 → Boss)");
            sb.Append($"\nAttack volumes live: {live}");
            ovBosses.text = sb.ToString();

            string note = ReportNote;
            ovNote.text = note ?? "";
            ovNote.style.display = note != null ? DisplayStyle.Flex : DisplayStyle.None;
            ovFoot.text = TimeDirector.DebugClockAllowed
                ? "F4  Pause + report     F5  Slower     F6  Faster     F7  1×     F8  Step"
                : "F4  Report a problem     F3  Close";
        }

        // ------------------------------------------------------------------ hurtbox list (cached; FindObjects is slow)
        void RefreshHurtboxes()
        {
            ovHurtRefreshAt = Time.unscaledTime + 0.5f;
            ovHurt.Clear();
            var bossCols = new HashSet<Collider>();
            foreach (var hb in FindObjectsByType<Hurtbox>(FindObjectsSortMode.None))
            {
                var col = hb.GetComponent<Collider>();
                if (col == null) continue;
                bool isPlayer = hb.GetComponentInParent<PlayerController>() != null;
                bool isBoss = hb.GetComponentInParent<BossBase>() != null;
                if (isBoss) bossCols.Add(col);
                ovHurt.Add(new HurtEntry { col = col, color = isPlayer ? OvPlayer : isBoss ? OvBoss : OvOther });
            }
            foreach (var boss in FindObjectsByType<BossBase>(FindObjectsSortMode.None))
                foreach (var col in boss.GetComponentsInChildren<Collider>())
                    if (!col.isTrigger && !bossCols.Contains(col) && col is not CharacterController)
                        ovHurt.Add(new HurtEntry { col = col, color = OvBody });
            foreach (var pc in PlayerController.All)
                if (pc != null && pc.TryGetComponent<CharacterController>(out var cc))
                    ovHurt.Add(new HurtEntry { cc = cc, color = OvPlayer });
        }

        // ================================================================== drawing
        Matrix4x4 ovView, ovProj;
        Vector2 ovSize;
        float ovNear;
        Painter2D ovPainter;

        bool SetupProjection()
        {
            if (cam == null || !cam.isActiveAndEnabled || ovCanvas == null) return false;
            ovView = cam.worldToCameraMatrix;
            ovProj = cam.projectionMatrix;
            ovSize = ovCanvas.contentRect.size;
            ovNear = cam.nearClipPlane + 0.01f;
            ovCamPos = cam.transform.position;
            return ovSize.x > 1f && ovSize.y > 1f;
        }

        Vector3 ovCamPos;

        /// <summary>
        /// Hitbox opacity by distance from the camera: 50% at fighting range (12 m), up to 85% up close (3 m),
        /// down to 15% far away (45 m+), so the volumes near you read first and the far ones don't clutter.
        /// </summary>
        public static float DistanceAlpha(float d) => d <= 12f
            ? Mathf.Lerp(0.85f, 0.5f, Mathf.InverseLerp(3f, 12f, d))
            : Mathf.Lerp(0.5f, 0.15f, Mathf.InverseLerp(12f, 45f, d));

        Color AtDistance(Color c, Vector3 at)
        {
            c.a *= DistanceAlpha(Vector3.Distance(ovCamPos, at));
            return c;
        }

        static Vector3 ShapeCenter(in HitDebug.Shape s) => s.kind switch
        {
            HitDebug.Kind.Box => s.frame.MultiplyPoint3x4((s.a + s.b) * 0.5f),
            HitDebug.Kind.Cylinder => s.a + Vector3.up * ((s.y0 + s.y1) * 0.5f),
            HitDebug.Kind.Sphere => s.a,
            _ => (s.a + s.b) * 0.5f,
        };

        static bool Landed(in HitDebug.Shape s, float now) => now - s.struck < HitDebug.StruckTime;

        static float ShapeAlpha(in HitDebug.Shape s, float now)
        {
            float age = now - s.seen;
            return age <= HitDebug.Hold ? 1f : 1f - Mathf.Clamp01((age - HitDebug.Hold) / HitDebug.Fade);
        }

        /// <summary>Move names over the live attack volumes (Update: the tree must not change during a repaint).</summary>
        void PlaceOverlayLabels()
        {
            ovLabelsUsed = 0;
            if (SetupProjection())
            {
                float now = Time.time;
                foreach (var s in HitDebug.Shapes())
                {
                    if (!s.primary) continue;
                    float a = ShapeAlpha(s, now);
                    if (a <= 0.01f) continue;
                    bool landed = Landed(s, now);
                    float near = Mathf.Max(0.55f, DistanceAlpha(Vector3.Distance(ovCamPos, ShapeCenter(s))) + 0.15f);
                    PlaceLabel(ShapeTop(s), landed ? $"{s.label}  HIT" : s.label, landed ? OvLanded : OvAttack, a * near);
                }
            }
            for (int i = ovLabelsUsed; i < ovLabelPool.Count; i++) ovLabelPool[i].style.display = DisplayStyle.None;
        }

        void DrawOverlay(MeshGenerationContext mgc)
        {
            // fresh matrices: the camera brain moves after Update
            if (!HitDebug.On || !SetupProjection()) return;
            ovPainter = mgc.painter2D;
            ovPainter.lineJoin = LineJoin.Round;

            foreach (var h in ovHurt) DrawHurt(h);
            foreach (var pc in PlayerController.All)
                if (pc != null && !pc.IsDead) DrawFeet(pc.transform.position);

            float now = Time.time;
            foreach (var s in HitDebug.Shapes())
            {
                float a = ShapeAlpha(s, now);
                if (a <= 0.01f) continue;
                DrawShape(s, Landed(s, now) ? OvLanded : OvAttack, a, now - s.seen <= HitDebug.Hold);
            }
        }

        void DrawHurt(HurtEntry h)
        {
            if (h.cc != null)
            {
                if (!h.cc.enabled || !h.cc.gameObject.activeInHierarchy) return;
                var t = h.cc.transform;
                Vector3 c = t.TransformPoint(h.cc.center);
                Vector3 s = t.lossyScale;
                float r = h.cc.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
                float half = Mathf.Max(0f, h.cc.height * Mathf.Abs(s.y) * 0.5f - r);
                StrokeCapsule(c - t.up * half, c + t.up * half, r, AtDistance(h.color, c), 1.4f);
                return;
            }
            var col = h.col;
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) return;
            var ct = col.transform;
            Color hc = AtDistance(h.color, col.bounds.center);
            switch (col)
            {
                case BoxCollider box:
                    StrokeBox(ct.localToWorldMatrix, box.center - box.size * 0.5f, box.center + box.size * 0.5f, hc, 1.4f, 0f);
                    break;
                case SphereCollider sph:
                {
                    Vector3 s = ct.lossyScale;
                    StrokeSphere(ct.TransformPoint(sph.center), sph.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)), hc, 1.4f);
                    break;
                }
                case CapsuleCollider cap:
                {
                    Vector3 s = ct.lossyScale;
                    Vector3 axisL = cap.direction == 0 ? Vector3.right : cap.direction == 1 ? Vector3.up : Vector3.forward;
                    float axisScale = Mathf.Abs(cap.direction == 0 ? s.x : cap.direction == 1 ? s.y : s.z);
                    float rScale = cap.direction == 0 ? Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z))
                                 : cap.direction == 1 ? Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z))
                                 : Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y));
                    float r = cap.radius * rScale;
                    float half = Mathf.Max(0f, cap.height * axisScale * 0.5f - r);
                    Vector3 c = ct.TransformPoint(cap.center);
                    Vector3 ax = ct.TransformDirection(axisL).normalized;
                    StrokeCapsule(c - ax * half, c + ax * half, r, hc, 1.4f);
                    break;
                }
                default:
                {
                    var b = col.bounds;
                    StrokeBox(Matrix4x4.identity, b.min, b.max, hc, 1f, 0f);
                    break;
                }
            }
        }

        /// <summary>
        /// The points boss tests read: boxes and rings test the player's root (the feet cross), limb and tail capsules
        /// test a chest point about 0.9 m up (the small cross on the stem). A blow lands when its point is inside.
        /// </summary>
        void DrawFeet(Vector3 p)
        {
            ovPainter.strokeColor = AtDistance(OvPlayer, p + Vector3.up * 0.9f);
            ovPainter.lineWidth = 2f;
            ovPainter.BeginPath();
            Seg(p - Vector3.right * 0.35f, p + Vector3.right * 0.35f);
            Seg(p - Vector3.forward * 0.35f, p + Vector3.forward * 0.35f);
            Seg(p, p + Vector3.up * 1f);
            Vector3 chest = p + Vector3.up * 0.9f;
            Seg(chest - Vector3.right * 0.18f, chest + Vector3.right * 0.18f);
            Seg(chest - Vector3.forward * 0.18f, chest + Vector3.forward * 0.18f);
            ovPainter.Stroke();
        }

        void DrawShape(in HitDebug.Shape s, Color c, float alpha, bool live)
        {
            c = AtDistance(c, ShapeCenter(s));
            alpha *= c.a;
            c.a = alpha;
            float width = live ? 2.4f : 1.6f;
            float fill = live ? 0.16f : 0.08f;
            switch (s.kind)
            {
                case HitDebug.Kind.Box: StrokeBox(s.frame, s.a, s.b, c, width, fill * alpha); break;
                case HitDebug.Kind.Cylinder: StrokeCylinder(s.a, s.r, s.y0, s.y1, c, width, fill * alpha); break;
                case HitDebug.Kind.Sphere: StrokeSphere(s.a, s.r, c, width); break;
                case HitDebug.Kind.Capsule: StrokeCapsule(s.a, s.b, s.r, c, width); break;
            }
        }

        static Vector3 ShapeTop(in HitDebug.Shape s) => s.kind switch
        {
            HitDebug.Kind.Box => s.frame.MultiplyPoint3x4(new Vector3((s.a.x + s.b.x) * 0.5f, s.b.y, (s.a.z + s.b.z) * 0.5f)),
            HitDebug.Kind.Cylinder => s.a + Vector3.up * s.y1,
            HitDebug.Kind.Sphere => s.a + Vector3.up * s.r,
            _ => (s.a.y > s.b.y ? s.a : s.b) + Vector3.up * s.r,
        };

        void PlaceLabel(Vector3 world, string text, Color c, float alpha)
        {
            if (!Project(world, out var p)) return;
            Label l;
            if (ovLabelsUsed < ovLabelPool.Count) l = ovLabelPool[ovLabelsUsed];
            else { l = Lbl("", "ov-label", ovLabels); ovLabelPool.Add(l); }
            ovLabelsUsed++;
            l.style.display = DisplayStyle.Flex;
            l.text = text;
            l.style.color = c;
            l.style.opacity = alpha;
            l.style.left = p.x;
            l.style.top = p.y;
        }

        // ------------------------------------------------------------------ projection with near-plane clipping
        bool Project(Vector3 world, out Vector2 panel)
        {
            Vector3 v = ovView.MultiplyPoint3x4(world);
            panel = default;
            if (-v.z < ovNear) return false;
            panel = ViewToPanel(v);
            return true;
        }

        Vector2 ViewToPanel(Vector3 v)
        {
            Vector4 clip = ovProj * new Vector4(v.x, v.y, v.z, 1f);
            float w = Mathf.Abs(clip.w) < 1e-5f ? 1e-5f : clip.w;
            return new Vector2((clip.x / w * 0.5f + 0.5f) * ovSize.x, (0.5f - clip.y / w * 0.5f) * ovSize.y);
        }

        /// <summary>One segment into the current path, clipped against the near plane.</summary>
        void Seg(Vector3 a, Vector3 b)
        {
            Vector3 va = ovView.MultiplyPoint3x4(a), vb = ovView.MultiplyPoint3x4(b);
            float da = -va.z - ovNear, db = -vb.z - ovNear;
            if (da < 0f && db < 0f) return;
            if (da < 0f) va = Vector3.Lerp(va, vb, da / (da - db));
            else if (db < 0f) vb = Vector3.Lerp(vb, va, db / (db - da));
            ovPainter.MoveTo(ViewToPanel(va));
            ovPainter.LineTo(ViewToPanel(vb));
        }

        readonly Vector2[] ovPoly = new Vector2[32];

        /// <summary>Translucent fill of a convex polygon (skipped when it crosses the near plane).</summary>
        void FillPoly(Vector3[] pts, int n, Color c)
        {
            for (int i = 0; i < n; i++) if (!Project(pts[i], out ovPoly[i])) return;
            ovPainter.fillColor = c;
            ovPainter.BeginPath();
            ovPainter.MoveTo(ovPoly[0]);
            for (int i = 1; i < n; i++) ovPainter.LineTo(ovPoly[i]);
            ovPainter.ClosePath();
            ovPainter.Fill();
        }

        readonly Vector3[] ovCorners = new Vector3[8];
        readonly Vector3[] ovQuad = new Vector3[4];
        static readonly int[] BoxEdges = { 0,1, 1,3, 3,2, 2,0, 4,5, 5,7, 7,6, 6,4, 0,4, 1,5, 2,6, 3,7 };
        static readonly int[] BoxFloor = { 0, 1, 5, 4 };   // the min-y face

        void StrokeBox(Matrix4x4 m, Vector3 min, Vector3 max, Color c, float width, float fillAlpha)
        {
            for (int i = 0; i < 8; i++)
                ovCorners[i] = m.MultiplyPoint3x4(new Vector3((i & 1) != 0 ? max.x : min.x, (i & 2) != 0 ? max.y : min.y, (i & 4) != 0 ? max.z : min.z));
            if (fillAlpha > 0f)
            {
                // only the floor of the volume: filling every face drowns the screen when the camera is inside it
                for (int k = 0; k < 4; k++) ovQuad[k] = ovCorners[BoxFloor[k]];
                FillPoly(ovQuad, 4, new Color(c.r, c.g, c.b, fillAlpha * 1.5f));
            }
            ovPainter.strokeColor = c;
            ovPainter.lineWidth = width;
            ovPainter.BeginPath();
            for (int e = 0; e < BoxEdges.Length; e += 2) Seg(ovCorners[BoxEdges[e]], ovCorners[BoxEdges[e + 1]]);
            ovPainter.Stroke();
        }

        const int Ring = 24;
        readonly Vector3[] ovRing = new Vector3[Ring];

        void StrokeCylinder(Vector3 c, float r, float y0, float y1, Color col, float width, float fillAlpha)
        {
            Vector3 lo = c + Vector3.up * y0, hi = c + Vector3.up * y1;
            // the ground footprint (where the blow reaches) gets the fill
            Vector3 foot = Blast.Ground(c);
            foot.y = Mathf.Clamp(foot.y, lo.y, hi.y) + 0.03f;
            for (int i = 0; i < Ring; i++)
            {
                float a = i * Mathf.PI * 2f / Ring;
                ovRing[i] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }
            if (fillAlpha > 0f)
            {
                for (int i = 0; i < Ring; i++) ovPoly3[i] = foot + ovRing[i];
                FillPoly(ovPoly3, Ring, new Color(col.r, col.g, col.b, fillAlpha * 1.5f));
            }
            ovPainter.strokeColor = col;
            ovPainter.lineWidth = width;
            ovPainter.BeginPath();
            for (int i = 0; i < Ring; i++)
            {
                Vector3 p = ovRing[i], q = ovRing[(i + 1) % Ring];
                Seg(lo + p, lo + q);
                Seg(hi + p, hi + q);
                if (Mathf.Abs(foot.y - lo.y) > 0.05f && Mathf.Abs(foot.y - hi.y) > 0.05f) Seg(foot + p, foot + q);
                if (i % 3 == 0) Seg(lo + p, hi + p);
            }
            ovPainter.Stroke();
        }

        readonly Vector3[] ovPoly3 = new Vector3[Ring];

        void Circle(Vector3 c, Vector3 u, Vector3 v, float r, int from = 0, int to = Ring)
        {
            for (int i = from; i < to; i++)
            {
                float a0 = i * Mathf.PI * 2f / Ring, a1 = (i + 1) * Mathf.PI * 2f / Ring;
                Seg(c + (u * Mathf.Cos(a0) + v * Mathf.Sin(a0)) * r, c + (u * Mathf.Cos(a1) + v * Mathf.Sin(a1)) * r);
            }
        }

        void StrokeSphere(Vector3 c, float r, Color col, float width)
        {
            ovPainter.strokeColor = col;
            ovPainter.lineWidth = width;
            ovPainter.BeginPath();
            // the outline facing the camera, plus the horizontal ring for depth
            Vector3 toCam = (cam.transform.position - c).normalized;
            Vector3 u = Vector3.Cross(toCam, Vector3.up);
            if (u.sqrMagnitude < 1e-4f) u = Vector3.right;
            u.Normalize();
            Vector3 v = Vector3.Cross(u, toCam).normalized;
            Circle(c, u, v, r);
            Circle(c, Vector3.right, Vector3.forward, r);
            ovPainter.Stroke();
        }

        void StrokeCapsule(Vector3 a, Vector3 b, float r, Color col, float width)
        {
            Vector3 ax = b - a;
            float len = ax.magnitude;
            Vector3 d = len > 1e-4f ? ax / len : Vector3.up;
            Vector3 u = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 v = Vector3.Cross(d, u).normalized;
            ovPainter.strokeColor = col;
            ovPainter.lineWidth = width;
            ovPainter.BeginPath();
            Circle(a, u, v, r);
            Circle(b, u, v, r);
            for (int k = 0; k < 4; k++)
            {
                Vector3 o = (k == 0 ? u : k == 1 ? v : k == 2 ? -u : -v) * r;
                Seg(a + o, b + o);
            }
            // end caps: half circles in both planes through the axis
            Circle(b, u, d, r, 0, Ring / 2);
            Circle(b, v, d, r, 0, Ring / 2);
            Circle(a, u, -d, r, 0, Ring / 2);
            Circle(a, v, -d, r, 0, Ring / 2);
            ovPainter.Stroke();
        }
    }
}
