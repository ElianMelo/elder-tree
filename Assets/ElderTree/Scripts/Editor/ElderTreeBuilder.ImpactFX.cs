using System.IO;
using ElderTree.FX;
using UnityEditor;
using UnityEngine;

namespace ElderTree.EditorTools
{
    /// <summary>
    /// Hit feedback assets (Docs/HIT_FEEDBACK.md): the impact effect for each boss's material (blood for the Shark,
    /// fae sparks for the Fairy, scales for the Crocodile, splinters and leaves for the Druid), the ranged warmup and
    /// release glints, and their sounds. Everything goes into <c>Resources/ImpactKit.asset</c>, which every scene merges
    /// at load, so this step never needs a stage rebuild.
    /// PSX rules (Docs/ART_DIRECTION.md): few, chunky particles that survive the 0.4 render scale, hard-edged sprites,
    /// dark desaturated colours; light only in the flash and the fae sparks.
    /// </summary>
    public static partial class ElderTreeBuilder
    {
        const string ImpactKitPath = Root + "/Resources/ImpactKit.asset";
        /// <summary>Each boss's own impact (blood, fae sparks, scales, sap and leaves) emits this much more than its base counts.</summary>
        const float BossParticles = 1.3f;
        /// <summary>Impact rings (boss hits and element bursts): opacity and size multipliers.</summary>
        const float RingOpacity = 0.45f, RingScale = 0.5f;
        static int Boss(int n) => Mathf.Max(1, Mathf.RoundToInt(n * BossParticles));

        [MenuItem("Elder Tree/4b. Build Impact FX (hit materials, glints, sounds)")]
        public static string BuildImpactFX()
        {
            Directory.CreateDirectory($"{PrefabDir}/FX");
            Directory.CreateDirectory(Root + "/Resources");
            var dot = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureForge.TexDir + "/T_FX_SoftDot.png") ?? TextureForge.BuildSoftDot();
            var chip = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureForge.TexDir + "/T_FX_Chip.png") ?? TextureForge.BuildChip();
            var blob = BuildBlobTexture();
            var scale = BuildScaleTexture();
            var star = BuildStarTexture();

            // white bases: every particle carries its own colour
            Unlit("M_FX_Blood", Color.white, blob);
            Unlit("M_FX_Mist", Color.white, dot);
            Unlit("M_FX_ScaleChip", Color.white, scale);
            Unlit("M_FX_Splinter", Color.white, chip);
            Unlit("M_FX_Star", Color.white, star, additive: true);
            Unlit("M_FX_Flash", Color.white, dot, additive: true);
            AssetDatabase.SaveAssets();

            var e = new System.Collections.Generic.List<FXManager.Entry>();
            void Add(FXType t, ParticleSystem ps, int pre) => e.Add(new FXManager.Entry { type = t, prefab = ps, prewarm = pre });
            Add(FXType.ImpactFlash, BuildImpactFlash(), 6);
            Add(FXType.BloodSpray, BuildBloodSpray(), 4);
            Add(FXType.BloodSplash, BuildBloodSplash(), 4);
            Add(FXType.BloodMist, BuildBloodMist(), 4);
            Add(FXType.FaeBurst, BuildFaeBurst(), 4);
            Add(FXType.FaeGlitter, BuildFaeGlitter(), 4);
            Add(FXType.ScaleChips, BuildScaleChips(), 4);
            Add(FXType.Splinters, BuildSplinters(), 4);
            Add(FXType.LeafFlutter, BuildLeafFlutter(), 4);
            Add(FXType.ReleasePuff, BuildReleasePuff(), 3);
            // the white ready glints were replaced by each element's soft bloom (the reference: nothing white pops)
            AssetDatabase.DeleteAsset($"{PrefabDir}/FX/FX_Glint.prefab");
            AssetDatabase.DeleteAsset($"{PrefabDir}/FX/FX_GlintPink.prefab");

            var ring = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureForge.TexDir + "/T_FX_Ring.png") ?? TextureForge.BuildRing();
            Unlit("M_FX_RingGlow", Color.white, ring, additive: true);
            AssetDatabase.SaveAssets();
            var elements = BuildElementSets(e);

            var kit = AssetDatabase.LoadAssetAtPath<ImpactKit>(ImpactKitPath);
            if (kit == null)
            {
                kit = ScriptableObject.CreateInstance<ImpactKit>();
                AssetDatabase.CreateAsset(kit, ImpactKitPath);
            }
            kit.effects = e.ToArray();
            kit.cues = SoundPicks.ImpactCues();
            kit.elements = elements;
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            return $"Impact FX built: {kit.effects.Length} effects, {kit.elements.Length} elements, {kit.cues.Length} cues -> {ImpactKitPath}";
        }

        // ------------------------------------------------------------------ sprites
        /// <summary>A hard-edged droplet with a ragged rim (blood blobs, not soft dots).</summary>
        static Texture2D BuildBlobTexture()
        {
            const int S = 32;
            var t = TextureForge.Save("T_FX_Blob", S, S, (x, y) =>
            {
                float u = x / (float)(S - 1) * 2 - 1, v = y / (float)(S - 1) * 2 - 1;
                float ang = Mathf.Atan2(v, u);
                float rim = 0.78f + 0.12f * Mathf.Sin(ang * 5f + 1.3f) + 0.06f * Mathf.Sin(ang * 9f);
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Clamp01((rim - r) * 9f);
                // a darker core and a lighter wet edge, so a blob reads as a drop at a few pixels
                float shade = Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(r / rim));
                return new Color(shade, shade, shade, a);
            }, aniso: 0);
            SetClampPoint(t);
            return t;
        }

        /// <summary>A reptile scale: a rounded shield with a keel down the middle and a dark rim.</summary>
        static Texture2D BuildScaleTexture()
        {
            const int S = 32;
            var t = TextureForge.Save("T_FX_Scale", S, S, (x, y) =>
            {
                float u = x / (float)(S - 1) * 2 - 1, v = y / (float)(S - 1) * 2 - 1;
                // shield: round at the top, narrowing to a point at the bottom
                float w = Mathf.Lerp(0.15f, 0.85f, Mathf.Clamp01((v + 1f) / 1.3f));
                float top = 1f - Mathf.Sqrt(Mathf.Max(0f, 1f - (u / 0.85f) * (u / 0.85f))) * 0.15f;
                float edge = Mathf.Min(w - Mathf.Abs(u), top - v, v + 0.95f);
                float a = Mathf.Clamp01(edge * 12f);
                float keel = 1f - Mathf.Clamp01(Mathf.Abs(u) * 6f);
                float shade = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(edge * 5f)) * (0.85f + 0.25f * keel);
                return new Color(shade, shade, shade, a);
            }, aniso: 0);
            SetClampPoint(t);
            return t;
        }

        /// <summary>A four-point glint: thin rays and a hot core.</summary>
        static Texture2D BuildStarTexture()
        {
            const int S = 64;
            var t = TextureForge.Save("T_FX_Star", S, S, (x, y) =>
            {
                float u = x / (float)(S - 1) * 2 - 1, v = y / (float)(S - 1) * 2 - 1;
                float r = Mathf.Sqrt(u * u + v * v);
                float rays = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(u) * 14f), 2f) * Mathf.Clamp01(1f - Mathf.Abs(v)) +
                             Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v) * 14f), 2f) * Mathf.Clamp01(1f - Mathf.Abs(u));
                float core = Mathf.Pow(Mathf.Clamp01(1f - r * 2.2f), 2f);
                float a = Mathf.Clamp01(rays * 0.9f + core);
                return new Color(1, 1, 1, a);
            }, aniso: 0);
            SetClampPoint(t);
            return t;
        }

        static void SetClampPoint(Texture2D t)
        {
            var path = AssetDatabase.GetAssetPath(t);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }

        // ------------------------------------------------------------------ helpers
        static ParticleSystem SubPS(ParticleSystem parent, string name, string mat, out ParticleSystemRenderer r)
        {
            var ps = NewPS(name, M(mat), out r);
            ps.transform.SetParent(parent.transform, false);
            return ps;
        }

        static void FadeOut(ParticleSystem ps, Color end = default, float hold = 0.4f)
        {
            var g = new Gradient();
            Color b = end == default ? Color.white : end;
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(b, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, hold), new GradientAlphaKey(0, 1) });
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(g);
        }

        static ParticleSystem.MinMaxGradient RandomOf(params Color[] colors)
        {
            var g = new Gradient();
            var keys = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++) keys[i] = new GradientColorKey(colors[i], colors.Length == 1 ? 0 : i / (float)(colors.Length - 1));
            g.SetKeys(keys, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            return new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
        }

        static void DieOnGround(ParticleSystem ps, float bounce = 0f, float loss = 1f)
        {
            var c = ps.collision; c.enabled = true; c.type = ParticleSystemCollisionType.World; c.collidesWith = 1;
            c.bounce = bounce; c.dampen = 0.8f; c.lifetimeLoss = loss; c.quality = ParticleSystemCollisionQuality.Low;
        }

        static void AddFlashLight(ParticleSystem ps, Color color, float peak, float range, float duration)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(ps.transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.range = range; l.intensity = 0f; l.shadows = LightShadows.None;
            var fl = go.AddComponent<FlashLight>(); fl.peakIntensity = peak; fl.duration = duration;
        }

        // ------------------------------------------------------------------ the contact flash
        /// <summary>Two or three frames of hot light right at the contact: where the eye goes.</summary>
        static ParticleSystem BuildImpactFlash()
        {
            var ps = NewPS("FX_ImpactFlash", M("M_FX_Flash"), out _);
            var m = ps.main; m.startLifetime = 0.07f; m.startSpeed = 0f; m.startSize = 1.1f;
            m.startColor = new Color(1f, 0.92f, 0.8f, 1f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            Burst(ps, 1);
            var sh = ps.shape; sh.enabled = false;
            SizeOverLife(ps, 1f, 0.4f);
            FadeOut(ps, Color.white, 0.2f);
            // a star cross over it: reads as a sharp hit, not a glow
            var x = SubPS(ps, "Cross", "M_FX_Star", out _);
            var xm = x.main; xm.startLifetime = 0.06f; xm.startSpeed = 0f; xm.startSize = 1.5f; xm.startColor = new Color(1f, 0.97f, 0.9f, 0.9f);
            xm.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            Burst(x, 1);
            var xs = x.shape; xs.enabled = false;
            SizeOverLife(x, 0.6f, 1.3f);
            FadeOut(x, Color.white, 0.1f);
            AddFlashLight(ps, new Color(1f, 0.88f, 0.72f), 9f, 5f, 0.12f);
            return SavePS(ps, "FX_ImpactFlash");
        }

        // ------------------------------------------------------------------ Shark: blood
        static readonly Color BloodA = new(0.42f, 0.03f, 0.04f), BloodB = new(0.24f, 0.015f, 0.025f), BloodC = new(0.55f, 0.06f, 0.05f);

        /// <summary>The exit spray: a tight cone of droplets carried on along the blow, falling, dying on the ground.</summary>
        static ParticleSystem BuildBloodSpray()
        {
            var ps = NewPS("FX_BloodSpray", M("M_FX_Blood"), out var r);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 10f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            m.gravityModifier = 1.7f;
            m.startColor = RandomOf(BloodA, BloodB, BloodC);
            Burst(ps, Boss(22));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 17f; sh.radius = 0.04f;
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 1.4f;
            DieOnGround(ps);
            FadeOut(ps, Color.white, 0.75f);
            // heavier gobbets: fewer, rounder, slower, they drop quickly
            var g = SubPS(ps, "Gobbets", "M_FX_Blood", out _);
            var gm = g.main;
            gm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            gm.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            gm.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.17f);
            gm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            gm.gravityModifier = 2.4f;
            gm.startColor = RandomOf(BloodB, BloodA);
            Burst(g, Boss(8));
            var gs = g.shape; gs.shapeType = ParticleSystemShapeType.Cone; gs.angle = 32f; gs.radius = 0.06f;
            DieOnGround(g);
            FadeOut(g, Color.white, 0.8f);
            return SavePS(ps, "FX_BloodSpray");
        }

        /// <summary>The back-splash off the wound, toward the shooter: wide and short.</summary>
        static ParticleSystem BuildBloodSplash()
        {
            var ps = NewPS("FX_BloodSplash", M("M_FX_Blood"), out var r);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            m.gravityModifier = 1.8f;
            m.startColor = RandomOf(BloodC, BloodA);
            Burst(ps, Boss(12));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 48f; sh.radius = 0.05f;
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.025f; r.lengthScale = 1.2f;
            DieOnGround(ps);
            FadeOut(ps, Color.white, 0.7f);
            return SavePS(ps, "FX_BloodSplash");
        }

        /// <summary>What stays: a dark red mist that swells and thins, and a few drops that keep falling from the wound.</summary>
        static ParticleSystem BuildBloodMist()
        {
            var ps = NewPS("FX_BloodMist", M("M_FX_Mist"), out _);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.gravityModifier = 0.05f;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.34f, 0.02f, 0.03f, 0.6f), new Color(0.22f, 0.01f, 0.02f, 0.45f));
            Burst(ps, Boss(5));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.1f;
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.3f; lim.dampen = 0.2f;
            SizeOverLife(ps, 0.6f, 1.7f);
            FadeOut(ps, Color.white, 0.25f);
            var d = SubPS(ps, "Drips", "M_FX_Blood", out var dr);
            var dm = d.main; dm.duration = 0.7f;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.3f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
            dm.gravityModifier = 1.2f;
            dm.startColor = RandomOf(BloodB, BloodA);
            var em = d.emission; em.rateOverTime = 16f * BossParticles;
            var ds = d.shape; ds.shapeType = ParticleSystemShapeType.Sphere; ds.radius = 0.08f;
            dr.renderMode = ParticleSystemRenderMode.Stretch; dr.velocityScale = 0.04f; dr.lengthScale = 1.2f;
            DieOnGround(d);
            return SavePS(ps, "FX_BloodMist");
        }

        // ------------------------------------------------------------------ shared: the impact ring
        /// <summary>A soft ring that blooms out from the contact: the clearest "it hit here" at any distance.</summary>
        static void AddImpactRing(ParticleSystem parent, Color color, float size, float life, float delay = 0f)
        {
            // kept quiet: the user found the rings too strong and too big (they pulled the eye off the hit itself)
            color.a *= RingOpacity;
            size *= RingScale;
            var r = SubPS(parent, "Ring", "M_FX_RingGlow", out _);
            var m = r.main; m.startLifetime = life; m.startSpeed = 0f; m.startSize = size; m.startColor = color; m.startDelay = delay;
            Burst(r, Boss(1));
            var s = r.shape; s.enabled = false;
            var sz = r.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.15f, 0f, 4f), new Keyframe(1f, 1f, 0f, 0f)));
            FadeOut(r, Color.white, 0.15f);
        }

        // ------------------------------------------------------------------ Fairy: struck moonlight
        // Her body and dress are pale blue and white in a violet cave: blue sparks vanished into her. The burst is warm
        // gold cracking to magenta and violet, so it reads against her and against the cave.
        static readonly Color FaeGold = new(1f, 0.8f, 0.42f), FaeMagenta = new(1f, 0.42f, 0.72f), FaeViolet = new(0.72f, 0.45f, 1f);

        static ParticleSystem BuildFaeBurst()
        {
            var ps = NewPS("FX_FaeBurst", M("M_FX_Star"), out _);
            var m = ps.main; m.startLifetime = 0.14f; m.startSpeed = 0f; m.startSize = 2f;
            m.startColor = new Color(1f, 0.86f, 0.55f, 1f);
            m.startRotation = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            Burst(ps, Boss(1));
            var sh = ps.shape; sh.enabled = false;
            SizeOverLife(ps, 0.5f, 1.4f);
            FadeOut(ps, Color.white, 0.15f);

            var core = SubPS(ps, "Core", "M_FX_Flash", out _);
            var cm = core.main; cm.startLifetime = 0.16f; cm.startSpeed = 0f; cm.startSize = 1.3f; cm.startColor = new Color(1f, 0.6f, 0.75f, 1f);
            Burst(core, Boss(1));
            var cs = core.shape; cs.enabled = false;
            SizeOverLife(core, 1f, 0.3f);

            var sp = SubPS(ps, "Sparks", "M_FX_Flash", out var sr);
            var spm = sp.main;
            spm.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            spm.startSpeed = new ParticleSystem.MinMaxCurve(5f, 15f);
            spm.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
            spm.gravityModifier = 0.6f;
            spm.startColor = RandomOf(FaeGold, new Color(1f, 0.92f, 0.6f), FaeMagenta);
            Burst(sp, Boss(42));
            var sps = sp.shape; sps.shapeType = ParticleSystemShapeType.Cone; sps.angle = 50f; sps.radius = 0.06f;
            sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = 0.04f; sr.lengthScale = 1.6f;
            FadeOut(sp, FaeMagenta, 0.45f);

            var sd = SubPS(ps, "Shards", "M_FX_Star", out _);
            var sdm = sd.main;
            sdm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
            sdm.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5.5f);
            sdm.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            sdm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            sdm.gravityModifier = 0.7f;
            sdm.startColor = RandomOf(FaeViolet, FaeMagenta, FaeGold);
            Burst(sd, Boss(16));
            var sds = sd.shape; sds.shapeType = ParticleSystemShapeType.Cone; sds.angle = 65f; sds.radius = 0.1f;
            var rot = sd.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            SizeOverLife(sd, 1f, 0.2f);
            FadeOut(sd, Color.white, 0.5f);

            // ichor: glowing violet drops that fall from the wound
            var ic = SubPS(ps, "Ichor", "M_FX_Flash", out var ir);
            var icm = ic.main;
            icm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            icm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3.5f);
            icm.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.1f);
            icm.gravityModifier = 1.4f;
            icm.startColor = RandomOf(FaeViolet, FaeMagenta);
            Burst(ic, Boss(12));
            var ics = ic.shape; ics.shapeType = ParticleSystemShapeType.Cone; ics.angle = 45f; ics.radius = 0.08f;
            ir.renderMode = ParticleSystemRenderMode.Stretch; ir.velocityScale = 0.03f; ir.lengthScale = 1.3f;
            FadeOut(ic, Color.white, 0.7f);

            AddImpactRing(ps, new Color(1f, 0.7f, 0.5f, 0.9f), 2.2f, 0.32f);
            AddImpactRing(ps, new Color(0.85f, 0.5f, 1f, 0.7f), 1.5f, 0.4f, 0.06f);
            AddFlashLight(ps, new Color(1f, 0.7f, 0.55f), 14f, 7f, 0.22f);
            return SavePS(ps, "FX_FaeBurst");
        }

        /// <summary>Gold and violet glitter that lingers and drifts up from the spot, twinkling out.</summary>
        static ParticleSystem BuildFaeGlitter()
        {
            var ps = NewPS("FX_FaeGlitter", M("M_FX_Star"), out _);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.7f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.gravityModifier = -0.12f;
            m.startColor = RandomOf(FaeGold, FaeMagenta, FaeViolet);
            Burst(ps, Boss(22));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
            var n = ps.noise; n.enabled = true; n.strength = 0.5f; n.frequency = 1.2f;
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.5f; lim.dampen = 0.15f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.2f, 0.25f), new GradientAlphaKey(1, 0.45f), new GradientAlphaKey(0.15f, 0.7f), new GradientAlphaKey(0.8f, 0.82f), new GradientAlphaKey(0, 1) });
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(g);
            return SavePS(ps, "FX_FaeGlitter");
        }

        // ------------------------------------------------------------------ Crocodile: scales
        // Olive scales on an olive hide at night disappeared. The chips are now the sun-bleached tops and pale belly
        // scales (lighter than the hide), there are twice as many, and a pale mud puff and a warm ring frame them.
        static ParticleSystem BuildScaleChips()
        {
            var ps = NewPS("FX_ScaleChips", M("M_FX_ScaleChip"), out _);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.21f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.gravityModifier = 2.3f;
            m.startColor = RandomOf(new Color(0.55f, 0.6f, 0.32f), new Color(0.7f, 0.66f, 0.42f), new Color(0.88f, 0.8f, 0.56f), new Color(0.42f, 0.48f, 0.24f));
            Burst(ps, Boss(26));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 48f; sh.radius = 0.08f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-14f, 14f);
            DieOnGround(ps, 0.3f, 0.15f);
            FadeOut(ps, Color.white, 0.8f);
            var g = SubPS(ps, "Grit", "M_FX_Splinter", out var gr);
            var gm = g.main;
            gm.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            gm.startSpeed = new ParticleSystem.MinMaxCurve(5f, 11f);
            gm.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
            gm.gravityModifier = 1.6f;
            gm.startColor = RandomOf(new Color(0.5f, 0.45f, 0.32f), new Color(0.72f, 0.64f, 0.45f));
            Burst(g, Boss(16));
            var gs = g.shape; gs.shapeType = ParticleSystemShapeType.Cone; gs.angle = 30f; gs.radius = 0.04f;
            gr.renderMode = ParticleSystemRenderMode.Stretch; gr.velocityScale = 0.02f; gr.lengthScale = 1.6f;
            FadeOut(g, Color.white, 0.6f);
            // dried swamp mud knocked off the hide: a pale puff that reads against the dark body
            var mud = SubPS(ps, "Mud", "M_FX_Mist", out _);
            var mm = mud.main;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2f);
            mm.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            mm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            mm.startColor = new Color(0.74f, 0.68f, 0.52f, 0.55f);
            Burst(mud, Boss(6));
            var ms = mud.shape; ms.shapeType = ParticleSystemShapeType.Cone; ms.angle = 45f; ms.radius = 0.1f;
            var lim = mud.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.3f; lim.dampen = 0.25f;
            SizeOverLife(mud, 0.6f, 1.6f);
            FadeOut(mud, Color.white, 0.2f);
            AddImpactRing(ps, new Color(1f, 0.72f, 0.42f, 0.75f), 2f, 0.3f);
            return SavePS(ps, "FX_ScaleChips");
        }

        // ------------------------------------------------------------------ Druid: wood, sap and leaves
        // Pale splinters on pale wood and leaves on leaves disappeared. The wound now bleeds glowing amber sap and dark
        // bark chunks, which read against the light wood and the greens.
        static ParticleSystem BuildSplinters()
        {
            var ps = NewPS("FX_Splinters", M("M_FX_Splinter"), out var r);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 10f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.065f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.gravityModifier = 2f;
            m.startColor = RandomOf(new Color(0.76f, 0.64f, 0.46f), new Color(0.6f, 0.47f, 0.31f), new Color(0.45f, 0.34f, 0.22f));
            Burst(ps, Boss(22));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 28f; sh.radius = 0.06f;
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.018f; r.lengthScale = 1.8f;
            DieOnGround(ps, 0.3f, 0.2f);
            FadeOut(ps, Color.white, 0.8f);

            var bk = SubPS(ps, "BarkChunks", "M_FX_ScaleChip", out _);
            var bm = bk.main;
            bm.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            bm.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7f);
            bm.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.17f);
            bm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            bm.gravityModifier = 2.4f;
            bm.startColor = RandomOf(new Color(0.2f, 0.13f, 0.08f), new Color(0.3f, 0.2f, 0.12f), new Color(0.15f, 0.1f, 0.07f));
            Burst(bk, Boss(12));
            var bs = bk.shape; bs.shapeType = ParticleSystemShapeType.Cone; bs.angle = 42f; bs.radius = 0.08f;
            var brot = bk.rotationOverLifetime; brot.enabled = true; brot.z = new ParticleSystem.MinMaxCurve(-10f, 10f);
            DieOnGround(bk, 0.25f, 0.2f);
            FadeOut(bk, Color.white, 0.8f);

            var sap = SubPS(ps, "Sap", "M_FX_Flash", out var sr);
            var sm = sap.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.85f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6.5f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
            sm.gravityModifier = 1.6f;
            sm.startColor = RandomOf(new Color(1f, 0.68f, 0.2f), new Color(1f, 0.5f, 0.12f), new Color(0.95f, 0.82f, 0.35f));
            Burst(sap, Boss(20));
            var sps = sap.shape; sps.shapeType = ParticleSystemShapeType.Cone; sps.angle = 34f; sps.radius = 0.05f;
            sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = 0.03f; sr.lengthScale = 1.4f;
            DieOnGround(sap);
            FadeOut(sap, new Color(0.8f, 0.4f, 0.1f), 0.6f);

            var d = SubPS(ps, "BarkDust", "M_FX_Mist", out _);
            var dm = d.main;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            dm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            dm.startColor = new Color(0.4f, 0.3f, 0.2f, 0.55f);
            Burst(d, Boss(5));
            var ds = d.shape; ds.shapeType = ParticleSystemShapeType.Cone; ds.angle = 40f; ds.radius = 0.1f;
            var lim = d.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.3f; lim.dampen = 0.2f;
            SizeOverLife(d, 0.6f, 1.5f);
            FadeOut(d, Color.white, 0.2f);
            AddImpactRing(ps, new Color(1f, 0.66f, 0.25f, 0.8f), 2f, 0.32f);
            AddFlashLight(ps, new Color(1f, 0.65f, 0.25f), 10f, 6f, 0.16f);
            return SavePS(ps, "FX_Splinters");
        }

        /// <summary>Leaves shaken loose by the blow: a thick shower that flutters down slowly, rocking.</summary>
        static ParticleSystem BuildLeafFlutter()
        {
            var ps = LeafPS("FX_LeafFlutter", out _);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 3f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            m.gravityModifier = 0.16f;
            Burst(ps, Boss(26));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.6f;
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.9f; lim.dampen = 0.25f;
            var n = ps.noise; n.enabled = true; n.strength = 1.1f; n.frequency = 0.6f;
            FadeOut(ps, Color.white, 0.75f);
            return SavePS(ps, "FX_LeafFlutter");
        }

        // ------------------------------------------------------------------ release
        /// <summary>The string's snap or the bolt's kick: a puff of air along the shot and two or three white streaks.</summary>
        static ParticleSystem BuildReleasePuff()
        {
            var ps = NewPS("FX_ReleasePuff", M("M_FX_Mist"), out _);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.startColor = new Color(0.78f, 0.76f, 0.74f, 0.35f);
            Burst(ps, 5);
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 18f; sh.radius = 0.04f;
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.4f; lim.dampen = 0.3f;
            SizeOverLife(ps, 0.5f, 1.6f);
            FadeOut(ps, Color.white, 0.2f);
            var st = SubPS(ps, "Streaks", "M_FX_Flash", out var sr);
            var stm = st.main;
            stm.startLifetime = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
            stm.startSpeed = new ParticleSystem.MinMaxCurve(6f, 11f);
            stm.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.05f);
            stm.startColor = new Color(1f, 0.97f, 0.9f, 0.8f);
            Burst(st, 4);
            var sts = st.shape; sts.shapeType = ParticleSystemShapeType.Cone; sts.angle = 8f; sts.radius = 0.02f;
            sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = 0.04f; sr.lengthScale = 2f;
            return SavePS(ps, "FX_ReleasePuff");
        }
    }
}
