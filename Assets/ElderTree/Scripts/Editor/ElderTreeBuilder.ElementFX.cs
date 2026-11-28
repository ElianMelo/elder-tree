using System.Collections.Generic;
using ElderTree.FX;
using UnityEngine;

namespace ElderTree.EditorTools
{
    /// <summary>
    /// Elemental ranged effects (Docs/HIT_FEEDBACK.md, "Elemental ranged"), after the user's charged-shot reference:
    /// while a shot charges, motes of its element spiral into the tip and a core of it swells; when it is ready the
    /// element blooms in a soft ring (no white pop); the projectile flies trailing its element and bursts in it.
    /// Water for the Shark's crossbow, nature for the Druid, fae pink for the Fairy's chakram, fire for the Crocodile's
    /// cannon, warm amber wood for the Elder Tree's own bow.
    /// </summary>
    public static partial class ElderTreeBuilder
    {
        struct Elem
        {
            public RangedElement el;
            public string name;
            public Color main, light;
        }

        static readonly Elem[] Elements =
        {
            new() { el = RangedElement.Wood, name = "Wood", main = new Color(1f, 0.68f, 0.3f), light = new Color(1f, 0.87f, 0.58f) },
            new() { el = RangedElement.Water, name = "Water", main = new Color(0.25f, 0.68f, 1f), light = new Color(0.68f, 0.92f, 1f) },
            new() { el = RangedElement.Nature, name = "Nature", main = new Color(0.4f, 1f, 0.28f), light = new Color(0.78f, 1f, 0.52f) },
            new() { el = RangedElement.Fae, name = "Fae", main = new Color(1f, 0.38f, 0.76f), light = new Color(1f, 0.74f, 0.92f) },
            new() { el = RangedElement.Fire, name = "Fire", main = new Color(1f, 0.46f, 0.1f), light = new Color(1f, 0.8f, 0.38f) },
        };

        static readonly Color WaterDrop = new(0.55f, 0.82f, 1f, 0.9f), WaterFoam = new(0.82f, 0.94f, 1f, 0.85f);

        static ElementSet[] BuildElementSets(List<FXManager.Entry> entries)
        {
            var sets = new List<ElementSet>();
            foreach (var d in Elements)
            {
                var ready = (FXType)System.Enum.Parse(typeof(FXType), "Ready" + d.name);
                entries.Add(new FXManager.Entry { type = ready, prefab = BuildElementReady(d), prewarm = 2 });
                bool hasBurst = d.el != RangedElement.Fire;            // the cannon's shell explodes on its own
                var burst = hasBurst ? (FXType)System.Enum.Parse(typeof(FXType), "Burst" + d.name) : FXType.BurstWood;
                if (hasBurst) entries.Add(new FXManager.Entry { type = burst, prefab = BuildElementBurst(d), prewarm = 3 });
                sets.Add(new ElementSet
                {
                    element = d.el, color = d.main, charge = BuildElementCharge(d), trail = BuildElementTrail(d),
                    ready = ready, burst = burst, hasBurst = hasBurst
                });
            }
            return sets.ToArray();
        }

        // ------------------------------------------------------------------ pieces
        /// <summary>Alpha that eases in, holds and eases out: soft, never a pop.</summary>
        static void SoftInOut(ParticleSystem ps, float peak = 1f, Color? end = null)
        {
            var g = new Gradient();
            Color b = end ?? Color.white;
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(b, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(peak, 0.3f), new GradientAlphaKey(peak * 0.8f, 0.7f), new GradientAlphaKey(0, 1) });
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(g);
        }

        static void Loop(ParticleSystem ps, float rate, bool local)
        {
            var m = ps.main; m.loop = true; m.duration = 1f;
            m.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate;
        }

        static void ByDistance(ParticleSystem ps, float perMetre)
        {
            var m = ps.main; m.loop = true; m.duration = 1f; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f; em.rateOverDistance = perMetre;
        }

        /// <summary>Motes that start on a shell round the tip and spiral in to it.</summary>
        static void Gather(ParticleSystem ps, float radius, float speed, float spin)
        {
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radius; sh.radiusThickness = 0f;
            var m = ps.main; m.startSpeed = new ParticleSystem.MinMaxCurve(-speed * 1.2f, -speed);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
            v.orbitalZ = new ParticleSystem.MinMaxCurve(spin);
        }

        // ------------------------------------------------------------------ charge aura (loops on the tip)
        static ParticleSystem BuildElementCharge(Elem d)
        {
            var ps = NewPS($"FX_Charge{d.name}", M("M_FX_Flash"), out _);
            Loop(ps, 30f, true);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.36f, 0.44f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
            m.startColor = RandomOf(d.main, d.light);
            m.maxParticles = 120;
            Gather(ps, 0.48f, 1.1f, 3.2f);
            SizeOverLife(ps, 1.1f, 0.5f);
            SoftInOut(ps);

            var core = SubPS(ps, "Core", "M_FX_Flash", out _);
            Loop(core, 22f, true);
            var cm = core.main; cm.startLifetime = 0.2f; cm.startSpeed = 0f; cm.startSize = 0.36f;
            cm.startColor = new Color(d.main.r, d.main.g, d.main.b, 0.75f);
            var cs = core.shape; cs.enabled = false;
            SizeOverLife(core, 0.7f, 1.1f);
            SoftInOut(core, 0.8f);

            switch (d.el)
            {
                case RangedElement.Water:
                {
                    var dr = SubPS(ps, "Drops", "M_FX_Blood", out _);
                    Loop(dr, 12f, true);
                    var dm = dr.main; dm.startLifetime = 0.42f; dm.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.065f);
                    dm.startColor = RandomOf(WaterDrop, WaterFoam);
                    Gather(dr, 0.4f, 0.85f, -2.4f);
                    SoftInOut(dr);
                    break;
                }
                case RangedElement.Nature:
                {
                    var lv = LeafPS("Leaves", out _);
                    lv.transform.SetParent(ps.transform, false);
                    Loop(lv, 5f, true);
                    var lm = lv.main; lm.startLifetime = 0.55f; lm.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.1f);
                    Gather(lv, 0.55f, 0.9f, 2f);
                    SoftInOut(lv);
                    break;
                }
                case RangedElement.Fae:
                {
                    var st = SubPS(ps, "Stars", "M_FX_Star", out _);
                    Loop(st, 8f, true);
                    var sm = st.main; sm.startLifetime = 0.5f; sm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
                    sm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2); sm.startColor = RandomOf(d.light, d.main);
                    Gather(st, 0.5f, 0.75f, -2.6f);
                    var rot = st.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
                    SoftInOut(st);
                    break;
                }
                case RangedElement.Fire:
                {
                    // a primed fuse: embers boil up off the muzzle with a thread of smoke
                    var em = SubPS(ps, "Embers", "M_FX_Flash", out var er);
                    Loop(em, 16f, false);
                    var emm = em.main; emm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
                    emm.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1f); emm.gravityModifier = -0.5f;
                    emm.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.055f); emm.startColor = RandomOf(d.main, d.light);
                    var es = em.shape; es.shapeType = ParticleSystemShapeType.Sphere; es.radius = 0.12f;
                    er.renderMode = ParticleSystemRenderMode.Stretch; er.velocityScale = 0.06f; er.lengthScale = 1.2f;
                    SoftInOut(em);
                    var sk = SubPS(ps, "Smoke", "M_FX_Mist", out _);
                    Loop(sk, 4f, false);
                    var skm = sk.main; skm.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
                    skm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f); skm.gravityModifier = -0.12f;
                    skm.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.32f); skm.startColor = new Color(0.22f, 0.19f, 0.18f, 0.4f);
                    skm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                    var ss = sk.shape; ss.shapeType = ParticleSystemShapeType.Sphere; ss.radius = 0.08f;
                    SizeOverLife(sk, 0.6f, 1.6f);
                    SoftInOut(sk, 0.8f);
                    break;
                }
            }
            return SavePS(ps, $"FX_Charge{d.name}");
        }

        // ------------------------------------------------------------------ ready bloom (one-shot)
        static ParticleSystem BuildElementReady(Elem d)
        {
            var ps = NewPS($"FX_Ready{d.name}", M("M_FX_Flash"), out _);
            var m = ps.main; m.startLifetime = 0.45f; m.startSpeed = 0f; m.startSize = 0.4f;
            m.startColor = new Color(d.main.r, d.main.g, d.main.b, 0.45f);
            Burst(ps, 1);
            var sh = ps.shape; sh.enabled = false;
            SizeOverLife(ps, 0.6f, 1.15f);
            SoftInOut(ps, 0.75f);

            var ring = SubPS(ps, "Ring", "M_FX_RingGlow", out _);
            var rm = ring.main; rm.startLifetime = 0.5f; rm.startSpeed = 0f; rm.startSize = 0.42f; rm.startColor = new Color(d.main.r, d.main.g, d.main.b, 0.32f);
            Burst(ring, 1);
            var rs = ring.shape; rs.enabled = false;
            var rsz = ring.sizeOverLifetime; rsz.enabled = true;
            rsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.2f, 0f, 3f), new Keyframe(1f, 1f, 0f, 0f)));
            SoftInOut(ring, 0.9f);
            var ring2 = SubPS(ps, "Ring2", "M_FX_RingGlow", out _);
            var r2 = ring2.main; r2.startLifetime = 0.45f; r2.startSpeed = 0f; r2.startSize = 0.28f; r2.startDelay = 0.08f;
            r2.startColor = new Color(d.light.r, d.light.g, d.light.b, 0.25f);
            Burst(ring2, 1);
            var r2s = ring2.shape; r2s.enabled = false;
            var r2z = ring2.sizeOverLifetime; r2z.enabled = true; r2z.size = rsz.size;
            SoftInOut(ring2, 0.8f);

            var mo = SubPS(ps, "Motes", "M_FX_Flash", out _);
            var mm = mo.main; mm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f); mm.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
            mm.startColor = RandomOf(d.main, d.light);
            Burst(mo, 16);
            var ms = mo.shape; ms.shapeType = ParticleSystemShapeType.Sphere; ms.radius = 0.12f;
            var lim = mo.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.4f; lim.dampen = 0.15f;
            SizeOverLife(mo, 1f, 0.3f);
            SoftInOut(mo);

            if (d.el != RangedElement.Wood) AddElementExtra(ps, d, 0.4f, false);
            return SavePS(ps, $"FX_Ready{d.name}");
        }

        // ------------------------------------------------------------------ infusion trail (loops on the projectile)
        static ParticleSystem BuildElementTrail(Elem d)
        {
            var ps = NewPS($"FX_Trail{d.name}", M("M_FX_Flash"), out _);
            ByDistance(ps, 20f);
            var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            m.startColor = RandomOf(d.main, d.light);
            m.maxParticles = 200;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.05f;
            SizeOverLife(ps, 1f, 0f);
            FadeOut(ps, Color.white, 0.3f);
            switch (d.el)
            {
                case RangedElement.Water:
                {
                    var dr = SubPS(ps, "Drops", "M_FX_Blood", out var dr2);
                    ByDistance(dr, 6f);
                    var dm = dr.main; dm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f); dm.gravityModifier = 0.9f;
                    dm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.9f); dm.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.06f);
                    dm.startColor = RandomOf(WaterDrop, WaterFoam);
                    var ds = dr.shape; ds.shapeType = ParticleSystemShapeType.Sphere; ds.radius = 0.06f;
                    dr2.renderMode = ParticleSystemRenderMode.Stretch; dr2.velocityScale = 0.04f; dr2.lengthScale = 1.2f;
                    var mi = SubPS(ps, "Mist", "M_FX_Mist", out _);
                    ByDistance(mi, 2.5f);
                    var mm = mi.main; mm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f); mm.startSpeed = 0.1f;
                    mm.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.3f); mm.startColor = new Color(0.7f, 0.88f, 1f, 0.35f);
                    var mshape = mi.shape; mshape.enabled = false;
                    SizeOverLife(mi, 0.6f, 1.4f);
                    FadeOut(mi, Color.white, 0.2f);
                    break;
                }
                case RangedElement.Nature:
                {
                    var lv = LeafPS("Leaves", out _);
                    lv.transform.SetParent(ps.transform, false);
                    ByDistance(lv, 1.6f);
                    var lm = lv.main; lm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f); lm.gravityModifier = 0.25f;
                    lm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f); lm.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
                    FadeOut(lv, Color.white, 0.6f);
                    break;
                }
                case RangedElement.Fae:
                {
                    var st = SubPS(ps, "Stars", "M_FX_Star", out _);
                    ByDistance(st, 3f);
                    var sm = st.main; sm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f); sm.startSpeed = 0.2f;
                    sm.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f); sm.startColor = RandomOf(d.main, d.light);
                    sm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                    var ss = st.shape; ss.shapeType = ParticleSystemShapeType.Sphere; ss.radius = 0.15f;
                    SizeOverLife(st, 1f, 0.2f);
                    FadeOut(st, Color.white, 0.4f);
                    break;
                }
                case RangedElement.Fire:
                {
                    var sk = SubPS(ps, "Smoke", "M_FX_Mist", out _);
                    ByDistance(sk, 2.5f);
                    var skm = sk.main; skm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f); skm.startSpeed = 0.2f; skm.gravityModifier = -0.08f;
                    skm.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.38f); skm.startColor = new Color(0.25f, 0.21f, 0.19f, 0.45f);
                    skm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                    var ss = sk.shape; ss.enabled = false;
                    SizeOverLife(sk, 0.6f, 1.7f);
                    FadeOut(sk, Color.white, 0.2f);
                    break;
                }
            }
            return SavePS(ps, $"FX_Trail{d.name}");
        }

        // ------------------------------------------------------------------ landing burst (one-shot)
        static ParticleSystem BuildElementBurst(Elem d)
        {
            var ps = NewPS($"FX_Burst{d.name}", M("M_FX_Flash"), out _);
            var m = ps.main; m.startLifetime = 0.12f; m.startSpeed = 0f; m.startSize = 0.9f;
            m.startColor = new Color(d.light.r, d.light.g, d.light.b, 0.6f);
            Burst(ps, 1);
            var sh = ps.shape; sh.enabled = false;
            SizeOverLife(ps, 1f, 0.4f);
            FadeOut(ps, d.main, 0.2f);
            AddImpactRing(ps, new Color(d.main.r, d.main.g, d.main.b, 0.85f), 2.3f, 0.36f);

            var sp = SubPS(ps, "Spray", "M_FX_Flash", out var sr);
            var spm = sp.main; spm.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            spm.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f); spm.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.1f);
            spm.gravityModifier = 0.6f; spm.startColor = RandomOf(d.main, d.light);
            Burst(sp, 24);
            var sps = sp.shape; sps.shapeType = ParticleSystemShapeType.Cone; sps.angle = 70f; sps.radius = 0.08f;
            sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = 0.035f; sr.lengthScale = 1.5f;
            FadeOut(sp, d.main, 0.4f);

            AddElementExtra(ps, d, 1.2f, true);
            AddFlashLight(ps, d.main, 12f, 6f, 0.2f);
            return SavePS(ps, $"FX_Burst{d.name}");
        }

        /// <summary>What the element is made of, flung out: droplets and mist, leaves, pink stars, embers, wood chips.</summary>
        static void AddElementExtra(ParticleSystem ps, Elem d, float k, bool impact)
        {
            int N(int n) => Mathf.Max(1, Mathf.RoundToInt(n * k));
            switch (d.el)
            {
                case RangedElement.Water:
                {
                    var dr = SubPS(ps, "Drops", "M_FX_Blood", out var drr);
                    var dm = dr.main; dm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
                    dm.startSpeed = new ParticleSystem.MinMaxCurve(impact ? 2.5f : 1f, impact ? 7f : 3f);
                    dm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f); dm.gravityModifier = 1.6f;
                    dm.startColor = RandomOf(WaterDrop, WaterFoam, new Color(0.35f, 0.65f, 0.95f, 0.9f));
                    Burst(dr, N(24));
                    var ds = dr.shape; ds.shapeType = impact ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere; ds.angle = 70f; ds.radius = 0.1f;
                    drr.renderMode = ParticleSystemRenderMode.Stretch; drr.velocityScale = 0.03f; drr.lengthScale = 1.2f;
                    DieOnGround(dr);
                    FadeOut(dr, Color.white, 0.7f);
                    var mi = SubPS(ps, "Mist", "M_FX_Mist", out _);
                    var mm = mi.main; mm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                    mm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.6f); mm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
                    mm.startColor = new Color(0.72f, 0.9f, 1f, 0.28f); mm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                    Burst(mi, N(5));
                    var ms = mi.shape; ms.shapeType = ParticleSystemShapeType.Sphere; ms.radius = 0.15f;
                    var lim = mi.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.3f; lim.dampen = 0.25f;
                    SizeOverLife(mi, 0.6f, 1.7f);
                    FadeOut(mi, Color.white, 0.2f);
                    break;
                }
                case RangedElement.Nature:
                {
                    var lv = LeafPS("Leaves", out _);
                    lv.transform.SetParent(ps.transform, false);
                    var lm = lv.main; lm.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
                    lm.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, impact ? 6f : 3f); lm.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
                    lm.gravityModifier = 0.3f;
                    Burst(lv, N(14));
                    var ls = lv.shape; ls.shapeType = ParticleSystemShapeType.Sphere; ls.radius = 0.15f;
                    var lim = lv.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 1.2f; lim.dampen = 0.2f;
                    var n = lv.noise; n.enabled = true; n.strength = 0.8f; n.frequency = 0.7f;
                    FadeOut(lv, Color.white, 0.7f);
                    break;
                }
                case RangedElement.Fae:
                {
                    var st = SubPS(ps, "Stars", "M_FX_Star", out _);
                    var sm = st.main; sm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
                    sm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, impact ? 4f : 2f); sm.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
                    sm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2); sm.gravityModifier = -0.1f;
                    sm.startColor = RandomOf(d.main, d.light, new Color(0.85f, 0.5f, 1f));
                    Burst(st, N(12));
                    var ss = st.shape; ss.shapeType = ParticleSystemShapeType.Sphere; ss.radius = 0.15f;
                    var lim = st.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.6f; lim.dampen = 0.15f;
                    var rot = st.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
                    SizeOverLife(st, 1f, 0.2f);
                    FadeOut(st, Color.white, 0.5f);
                    break;
                }
                case RangedElement.Fire:
                {
                    var em = SubPS(ps, "Embers", "M_FX_Flash", out var er);
                    var emm = em.main; emm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
                    emm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f); emm.gravityModifier = -0.4f;
                    emm.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f); emm.startColor = RandomOf(d.main, d.light);
                    Burst(em, N(14));
                    var es = em.shape; es.shapeType = ParticleSystemShapeType.Sphere; es.radius = 0.1f;
                    er.renderMode = ParticleSystemRenderMode.Stretch; er.velocityScale = 0.05f; er.lengthScale = 1.2f;
                    FadeOut(em, Color.white, 0.5f);
                    break;
                }
                case RangedElement.Wood:
                {
                    var ch = SubPS(ps, "Chips", "M_FX_Splinter", out var cr);
                    var cm = ch.main; cm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
                    cm.startSpeed = new ParticleSystem.MinMaxCurve(impact ? 3f : 1f, impact ? 7f : 2.5f);
                    cm.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f); cm.gravityModifier = 2f;
                    cm.startColor = RandomOf(new Color(0.78f, 0.56f, 0.3f), new Color(0.55f, 0.38f, 0.2f));
                    Burst(ch, N(10));
                    var cs = ch.shape; cs.shapeType = ParticleSystemShapeType.Cone; cs.angle = 60f; cs.radius = 0.06f;
                    cr.renderMode = ParticleSystemRenderMode.Stretch; cr.velocityScale = 0.015f; cr.lengthScale = 1.8f;
                    FadeOut(ch, Color.white, 0.7f);
                    break;
                }
            }
        }
    }
}
