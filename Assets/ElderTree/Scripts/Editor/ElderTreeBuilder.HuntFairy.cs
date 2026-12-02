using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ElderTree.Combat;
using ElderTree.Enemies;
using ElderTree.FX;
using ElderTree.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static ElderTree.EditorTools.TextureForge;

namespace ElderTree.EditorTools
{
    /// <summary>
    /// The Fairy's hunt map, "Starlit Hollows": five numbered areas of one cave system joined by tunnels, Monster Hunter
    /// style (World/HuntMap + HuntDirector). 1 Gnome Hollow (the camp, safe), 2 Starlit Grotto (the moon-hole, a terrace,
    /// a dais, giant mushroom steps up a pillar), 3 Cap Terraces (ledges climbed by bounce caps, mushroom platforms and a
    /// tall vine wall), 4 Glowworm Chasm (a deep cut spanned by a stone bridge), 5 Mirror Pools (still water, stepping
    /// stones, an outcrop). Sporelings and gloomwings are hostile, mossbacks graze; gnomes and frogs live at the camp.
    /// The cave mesh comes from Tools/Blender/build_hunt_fairy.py, the creatures and climbing props from
    /// build_hunt_props.py; both read Tools/Blender/hunt_fairy_layout.json, as does this builder (regions, tunnels,
    /// rocks with vine faces, pools, bounce caps, platforms, creatures, camp). Menu: Elder Tree/9n-9o.
    /// </summary>
    public static partial class ElderTreeBuilder
    {
        public const string HuntFairyScenePath = Root + "/Scenes/Hunt_Fairy.unity";
        public const string HuntDir = CaveDir + "/Hunt";
        const string HuntLayoutFile = "Tools/Blender/hunt_fairy_layout.json";

        static GameObject HuntProp(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{HuntDir}/{n}.fbx");

        // ================================================================== art
        [MenuItem("Elder Tree/9n. Build Hunt Art (Starlit Hollows)")]
        public static string BuildHuntArt()
        {
            if (M("M_CaveRock") == null) BuildCaveArt();
            var moss = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_CaveMoss.png");
            var stalk = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_MushStalk.png");
            var flowers = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_CaveFlowers.png");
            var hide = SavePsx("T_MossbackHide", 64, (u, v, x, y) =>
            {
                var c = Mx(Hex("#2A2E3A"), Hex("#5C6274"), 0.35f + 0.4f * Fbm(u, v, 6, 6, 3, 1201) + 0.2f * Gr(x, y, 1202));
                Worley(u, v, 8, 1203, out float f1, out float f2, out _);
                return c * (1f - 0.35f * Sst(0.05f, 0f, f2 - f1));                                             // creased plates
            });
            var horn = SavePsx("T_MossbackHorn", 32, (u, v, x, y) =>
                Mx(Hex("#8A8070"), Hex("#D8D0BC"), 0.4f + 0.4f * Mathf.Abs(Mathf.Sin(v * 18f)) * 0.5f + 0.2f * Gr(x, y, 1204)));
            var wing = SavePsx("T_MothWing", 64, (u, v, x, y) =>
            {
                var c = Mx(Hex("#1A1420"), Hex("#4A3A52"), 0.35f + 0.45f * Fbm(u, v, 5, 5, 3, 1205) + 0.15f * Gr(x, y, 1206));
                float veins = Mathf.Abs(Mathf.Sin((u * 7f + Fbm(u, v, 3, 3, 2, 1207)) * Mathf.PI));
                return c * (1f - 0.25f * Sst(0.08f, 0f, veins));
            });
            var hareFur = SavePsx("T_HareFur", 32, (u, v, x, y) =>
                Mx(Hex("#16131E"), Hex("#3E3850"), 0.3f + 0.35f * Fbm(u, v, 10, 10, 3, 1210) + 0.35f * Gr(x, y, 1211)));
            var fur = SavePsx("T_MothBody", 32, (u, v, x, y) =>
                Mx(Hex("#140E14"), Hex("#3C2C34"), 0.3f + 0.4f * Fbm(u, v, 8, 8, 3, 1208) + 0.3f * Gr(x, y, 1209)));

            Lit("M_HuntVine", new Color(0.32f, 0.5f, 0.42f), stalk, null, 0.3f, 1f, null, false);
            var leaf = Lit("M_HuntLeaf", new Color(0.36f, 0.7f, 0.6f), flowers, null, 0f, 1f, null, false);
            Cutout(leaf);
            Glow(leaf, new Color(0.08f, 0.22f, 0.2f), null);
            Glow(Lit("M_SporeEye", new Color(1f, 0.5f, 0.3f)), new Color(3.2f, 1.1f, 0.4f), null);
            Glow(Lit("M_GloomEye", new Color(0.8f, 0.6f, 1f)), new Color(1.8f, 1.2f, 3.2f), null);
            Lit("M_MothWing", new Color(0.85f, 0.78f, 0.95f), wing, null, 0.3f, 1f, null, false);
            Lit("M_MothBody", Color.white, fur, null, 0.3f, 1f, null, false);
            Lit("M_MossbackSkin", new Color(0.9f, 0.95f, 1f), hide, null, 0.3f, 1f, null, false);
            Lit("M_MossbackHorn", Color.white, horn, null, 0.3f, 1f, null, false);
            Lit("M_HareFur", Color.white, hareFur, null, 0.3f, 1f, null, false);
            Glow(Lit("M_HareGlow", new Color(0.6f, 0.92f, 1f)), new Color(0.6f, 1.6f, 2.4f), null);
            AssetDatabase.SaveAssets();

            var slots = new Dictionary<string, string>(CaveSlotMats)
            {
                { "M_CaveFloor", "M_CaveFloor" }, { "M_CaveFloorMoss", "M_CaveFloorMoss" }, { "M_CaveMud", "M_CaveMud" }, { "M_CaveStars", "M_CaveStars" },
                { "M_HuntVine", "M_HuntVine" }, { "M_HuntLeaf", "M_HuntLeaf" }, { "M_SporeEye", "M_SporeEye" }, { "M_GloomEye", "M_GloomEye" },
                { "M_MothWing", "M_MothWing" }, { "M_MothBody", "M_MothBody" }, { "M_MossbackSkin", "M_MossbackSkin" }, { "M_MossbackHorn", "M_MossbackHorn" },
                { "M_HareFur", "M_HareFur" }, { "M_HareGlow", "M_HareGlow" },
            };
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { HuntDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.animationType = ModelImporterAnimationType.None;
                imp.importAnimation = false;
                imp.importCameras = false; imp.importLights = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.addCollider = false;
                imp.isReadable = true;
                imp.meshCompression = ModelImporterMeshCompression.Off;
                foreach (var kv in slots)
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{kv.Value}.mat");
                    if (mat) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), mat);
                }
                imp.SaveAndReimport();
                n++;
            }
            AssetDatabase.SaveAssets();
            return $"Hunt art built ({n} models)";
        }

        // ================================================================== layout (Tools/Blender/hunt_fairy_layout.json)
        static Dictionary<string, object> huntLayout;

        static List<object> JL(object o, string key) => o is Dictionary<string, object> d && d.TryGetValue(key, out var v) ? v as List<object> : null;
        static Dictionary<string, object> JD(object o, string key) => o is Dictionary<string, object> d && d.TryGetValue(key, out var v) ? v as Dictionary<string, object> : null;
        static float JF(object o, string key, float def = 0f) => o is Dictionary<string, object> d && d.TryGetValue(key, out var v) && v is double x ? (float)x : def;
        static string JS(object o, string key, string def = "") => o is Dictionary<string, object> d && d.TryGetValue(key, out var v) && v is string s ? s : def;
        static bool JB(object o, string key) => o is Dictionary<string, object> d && d.TryGetValue(key, out var v) && v is bool b && b;
        static Vector3 JV(object o, string key) { var l = JL(o, key); return l == null ? Vector3.zero : JV3(l); }
        static Vector3 JV3(List<object> l) => new((float)(double)l[0], l.Count > 1 ? (float)(double)l[1] : 0f, l.Count > 2 ? (float)(double)l[2] : 0f);
        static Vector2 JV2(object o, string key) { var l = JL(o, key); return l == null ? Vector2.zero : new Vector2((float)(double)l[0], (float)(double)l[1]); }

        /// <summary>A small JSON reader (objects, arrays, numbers, strings, booleans, null): the layout is ours, so it stays simple.</summary>
        static object ParseJson(string s)
        {
            int i = 0;
            object Value()
            {
                Ws();
                char c = s[i];
                if (c == '{')
                {
                    i++;
                    var d = new Dictionary<string, object>();
                    Ws();
                    if (s[i] == '}') { i++; return d; }
                    while (true)
                    {
                        Ws();
                        string k = (string)Value();
                        Ws(); i++;            // ':'
                        d[k] = Value();
                        Ws();
                        if (s[i++] == '}') return d;
                    }
                }
                if (c == '[')
                {
                    i++;
                    var l = new List<object>();
                    Ws();
                    if (s[i] == ']') { i++; return l; }
                    while (true)
                    {
                        l.Add(Value());
                        Ws();
                        if (s[i++] == ']') return l;
                    }
                }
                if (c == '"')
                {
                    var sb = new System.Text.StringBuilder();
                    i++;
                    while (s[i] != '"')
                    {
                        if (s[i] == '\\') { i++; sb.Append(s[i] switch { 'n' => '\n', 't' => '\t', _ => s[i] }); }
                        else sb.Append(s[i]);
                        i++;
                    }
                    i++;
                    return sb.ToString();
                }
                if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
                if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
                if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
                int st = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
            }
            void Ws() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
            return Value();
        }

        static Dictionary<string, object> LoadHuntLayout()
        {
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), HuntLayoutFile);
            return (Dictionary<string, object>)ParseJson(File.ReadAllText(path));
        }

        // ================================================================== scene
        [MenuItem("Elder Tree/9o. Build Hunt Map (Fairy: Starlit Hollows)")]
        public static string BuildHuntFairyScene()
        {
            if (cues == null) BuildAudio();
            var cavePrefab = HuntProp("HuntCave");
            if (cavePrefab == null) return "Hunt cave missing: run Tools/Blender/build_hunt_fairy.py first";
            if (HuntProp("Sporeling") == null) return "Hunt props missing: run Tools/Blender/build_hunt_props.py first";
            if (M("M_HuntVine") == null) BuildHuntArt();
            huntLayout = LoadHuntLayout();
            var L = huntLayout;
            Random.InitState(5813);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupPsxPipeline();

            var regions = JL(L, "regions");
            var tunnels = JL(L, "tunnels");
            var rocks = JL(L, "rocks");
            var pools = JL(L, "pools");
            var opening = JL(L, "openings")?[0];
            Vector3 hole = opening != null ? JV(opening, "center") : new Vector3(5, 0, 56);
            float holeR = opening != null ? JF(opening, "r", 4.5f) : 4.5f;

            // ---------------- the night beyond the moon-hole; a purple cave ambient and haze
            var moonDir = new Vector3(0.12f, 1f, 0.18f).normalized;
            var sky = M("M_CaveSky");
            sky.SetVector("_MoonDir", new Vector4(moonDir.x, moonDir.y, moonDir.z, 0));
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.44f, 0.64f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.37f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.25f, 0.4f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.17f, 0.14f, 0.25f);
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.reflectionIntensity = 0.1f;

            var sysRoot = new GameObject("--- Systems ---").transform;
            var envRoot = new GameObject("--- Environment ---").transform;
            var climbRoot = new GameObject("--- Climbing ---").transform;
            var mushRoot = new GameObject("--- Mushrooms ---").transform;
            var stoneRoot = new GameObject("--- Stone ---").transform;
            var plantRoot = new GameObject("--- Plants ---").transform;
            var lifeRoot = new GameObject("--- Wildlife ---").transform;
            var lightRoot = new GameObject("--- Lighting ---").transform;
            var actorRoot = new GameObject("--- Actors ---").transform;

            // ---------------- the cave: one mesh per area (colliders), the star ceiling over it
            var cave = (GameObject)PrefabUtility.InstantiatePrefab(cavePrefab);
            cave.transform.SetParent(envRoot, false);
            cave.name = "HuntCave";
            MeshCollider fogGround = null;
            foreach (var mf in cave.GetComponentsInChildren<MeshFilter>())
            {
                var go = mf.gameObject;
                go.isStatic = true;
                var mr = go.GetComponent<MeshRenderer>();
                if (go.name.StartsWith("CaveStars"))
                {
                    mr.sharedMaterial = M("M_CaveStars");
                    mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                    continue;
                }
                mr.shadowCastingMode = ShadowCastingMode.TwoSided;
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                go.AddComponent<GroundSurface>();
                if (go.name == "Cave_R2") fogGround = mc;
            }
            Physics.SyncTransforms();

            // ---------------- ground probes
            bool FloorAt(float x, float z, float fromY, out RaycastHit hit, float depth = 16f) =>
                Physics.Raycast(new Vector3(x, fromY, z), Vector3.down, out hit, depth, 1, QueryTriggerInteraction.Ignore);
            float RegionFloor(int id) => JF(regions.First(r => (int)JF(r, "id") == id), "floor");
            object Reg(int id) => regions.First(r => (int)JF(r, "id") == id);

            // ---------------- keep-outs for scattering (paths, fights, climbing, water)
            var keep = new List<(Vector3 p, float r)>();
            bool Clear(Vector3 p, float r) => keep.All(k => new Vector2(k.p.x - p.x, k.p.z - p.z).magnitude > k.r + r || Mathf.Abs(k.p.y - p.y) > 4f);
            void Keep(Vector3 p, float r) => keep.Add((p, r));
            foreach (var r in regions) Keep(JV(r, "rest"), 7.5f);
            foreach (var t in tunnels)
            {
                Vector3 a = JV(t, "a"), b = JV(t, "b");
                for (float k = 0f; k <= 1.001f; k += 0.2f) Keep(Vector3.Lerp(a, b, k), JF(t, "r", 3f) + 0.8f);
                Vector3 d = (b - a); d.y = 0; d.Normalize();
                Keep(a - d * 3f, 3.5f); Keep(b + d * 3f, 3.5f);       // the mouths
            }
            foreach (var p in pools)
            {
                var c = JV2(p, "center");
                var reg = Reg((int)JF(p, "region"));
                Keep(new Vector3(c.x, JF(reg, "floor"), c.y), JF(p, "r") * 1.05f);
            }

            // ---------------- vine walls on the rock faces the layout marks, and a Climbable over each
            int vines = 0, faces = 0;
            foreach (var rk in rocks)
            {
                string climb = JS(rk, "climb");
                if (string.IsNullOrEmpty(climb)) continue;
                Vector3 mn = JV(rk, "min"), mx = JV(rk, "max");
                Vector2 span = JV2(rk, "span");
                float top = mx.y;
                Vector3 n; Vector3 c;
                float mid = (span.x + span.y) * 0.5f, w = Mathf.Abs(span.y - span.x);
                switch (climb)
                {
                    case "+x": n = Vector3.right; c = new Vector3(mx.x, 0, mid); break;
                    case "-x": n = Vector3.left; c = new Vector3(mn.x, 0, mid); break;
                    case "+z": n = Vector3.forward; c = new Vector3(mid, 0, mx.z); break;
                    default: n = Vector3.back; c = new Vector3(mid, 0, mn.z); break;
                }
                // the true face (noise may have nudged it) and the floor at its foot
                var floorY = RegionFloor((int)JF(rk, "region"));
                if (Physics.Raycast(c + n * 3f + Vector3.up * (floorY + 2f), -n, out var fh, 6f, 1, QueryTriggerInteraction.Ignore))
                    c = new Vector3(fh.point.x, 0, fh.point.z);
                float bottom = FloorAt(c.x + n.x * 1.2f, c.z + n.z * 1.2f, floorY + 3f, out var gh, 8f) ? gh.point.y : floorY;
                c.y = bottom;
                var face = new GameObject($"Vines_{JS(rk, "name")}");
                face.transform.SetParent(climbRoot, false);
                face.transform.SetPositionAndRotation(c, Quaternion.LookRotation(n));
                var cl = face.AddComponent<Climbable>();
                cl.width = w; cl.height = top - bottom;
                // tiles of hanging vines, 2 m square, staggered; the top row spills over the lip
                var right = Vector3.Cross(Vector3.up, n);
                int cols = Mathf.Max(1, Mathf.RoundToInt(w / 1.8f)), rows = Mathf.CeilToInt((top - bottom) / 1.9f);
                for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    float x = -w * 0.5f + (i + 0.5f) * (w / cols) + Random.Range(-0.15f, 0.15f);
                    float y = Mathf.Min(j * 1.9f, top - bottom - 2f) + Random.Range(-0.1f, 0.1f);
                    var v = CPlace(HuntProp((i + j) % 2 == 0 ? "VineWall_A" : "VineWall_B"), c + right * x + Vector3.up * y + n * 0.04f, 0f, climbRoot,
                        Random.Range(0.95f, 1.1f), Col.None, false, null, true);
                    v.transform.rotation = Quaternion.LookRotation(n);
                    vines++;
                }
                // glowing leaves at the top lip so the way up reads from below
                var lipGlow = new GameObject($"VineGlow_{faces}");
                lipGlow.transform.SetParent(lightRoot);
                lipGlow.transform.position = c + Vector3.up * (top - bottom - 0.6f) + n * 1.2f;
                var ll = lipGlow.AddComponent<Light>();
                ll.type = LightType.Point; ll.color = new Color(0.45f, 1f, 0.8f); ll.intensity = 3.5f; ll.range = 6f; ll.shadows = LightShadows.None;
                lipGlow.AddComponent<UniversalAdditionalLightData>();
                Keep(c + n * 1.5f, w * 0.5f + 1.5f);
                faces++;
            }

            // ---------------- bounce caps and mushroom platforms
            int bounces = 0, plats = 0;
            foreach (var b in JL(L, "bounce") ?? new List<object>())
            {
                Vector3 p = JV(b, "pos");
                if (FloorAt(p.x, p.z, p.y + 3f, out var gh, 8f)) p.y = gh.point.y;
                var g = CPlace(HuntProp("Mush_Bounce"), p, Random.Range(0f, 360f), mushRoot, 1f, Col.None, false, $"BounceCap{bounces}", false);
                TintMushroom(g, violet: true);
                var capT = g.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.StartsWith("Cap"));
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                float topY = g.GetComponentsInChildren<Renderer>().Where(r => r.transform == capT || r.transform.IsChildOf(capT)).Select(r => r.bounds.max.y).DefaultIfEmpty(p.y + 1.25f).Max();
                var pad = new GameObject("BouncePad");
                pad.transform.SetParent(g.transform, false);
                pad.transform.position = new Vector3(p.x, topY - 0.08f, p.z);
                var bc = pad.AddComponent<BounceCap>();
                bc.cap = capT; bc.height = JF(b, "height", 6f); bc.radius = 1.35f;
                var la = JV2(b, "launch");
                bc.launch = new Vector3(la.x, 0f, la.y);
                CapLight(g, lightRoot, true, 6f, 7f, 0.85f);
                Keep(p, 2.6f);
                bounces++;
            }
            foreach (var pl in JL(L, "platforms") ?? new List<object>())
            {
                Vector3 p = JV(pl, "pos");
                bool big = JS(pl, "size", "A") == "B";
                float gy = FloorAt(p.x, p.z, p.y - 0.4f, out var gh, 20f) ? gh.point.y : RegionFloor((int)JF(pl, "region"));
                var cap = CPlace(HuntProp(big ? "Mush_PlatCap_B" : "Mush_PlatCap_A"), p, Random.Range(0f, 360f), mushRoot, 1f, Col.None, false, $"Platform{plats}", true);
                // put the cap's walking surface exactly at the layout height
                float capTop = cap.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y);
                cap.transform.position += Vector3.up * (p.y - capTop);
                foreach (var mf in cap.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                float stalkH = cap.transform.position.y - gy + 0.15f;
                var st = CPlace(HuntProp("Mush_PlatStalk"), new Vector3(p.x, gy - 0.1f, p.z), Random.Range(0f, 360f), mushRoot, 1f, Col.None, false, $"PlatformStalk{plats}", true);
                float girth = big ? 1.35f : 1.1f;
                st.transform.localScale = new Vector3(girth, stalkH, girth);
                var sc = st.AddComponent<CapsuleCollider>();
                sc.radius = 0.4f; sc.height = 1f; sc.center = new Vector3(0, 0.5f, 0);
                bool violet = TintMushroom(cap, big);
                CapLight(cap, lightRoot, violet, big ? 7f : 5f, big ? 8f : 6.5f, 0.2f);
                Keep(new Vector3(p.x, gy, p.z), big ? 3f : 2.5f);
                plats++;
            }
            Physics.SyncTransforms();

            // ---------------- water: discs at each pool's surface, one mirror that follows you
            var poolVecs = new List<Vector4>();
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                foreach (var p in pools)
                {
                    var c2 = JV2(p, "center");
                    float r = JF(p, "r");
                    float floor = RegionFloor((int)JF(p, "region"));
                    // the rim: the floor around the pool, measured
                    float sum = 0f; int cnt = 0;
                    for (int k = 0; k < 8; k++)
                    {
                        var o = Polar(k * 45f, r * 1.12f);
                        if (FloorAt(c2.x + o.x, c2.y + o.z, floor + 2f, out var h, 5f) && h.normal.y > 0.7f) { sum += h.point.y; cnt++; }
                    }
                    float wy = (cnt > 0 ? sum / cnt : floor) - 0.1f;
                    int c0 = verts.Count;
                    verts.Add(new Vector3(c2.x, wy, c2.y));
                    const int Seg = 28;
                    for (int k = 0; k < Seg; k++)
                    {
                        float a = k * Mathf.PI * 2f / Seg;
                        verts.Add(new Vector3(c2.x + Mathf.Cos(a) * r * 1.08f, wy, c2.y + Mathf.Sin(a) * r * 1.08f));
                    }
                    for (int k = 0; k < Seg; k++) { tris.Add(c0); tris.Add(c0 + 1 + (k + 1) % Seg); tris.Add(c0 + 1 + k); }
                    poolVecs.Add(new Vector4(c2.x, wy, c2.y, r));
                }
                var mesh = new Mesh { name = "HuntPools" };
                mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var go = new GameObject("Pools") { layer = 4 };
                go.transform.SetParent(envRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, HuntDir + "/HuntPools.asset");
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = M("M_CavePuddle");
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                var mirror = new GameObject("Mirror") { layer = 4 };
                mirror.transform.SetParent(envRoot, false);
                mirror.AddComponent<PlanarReflection>();
                mirror.AddComponent<MirrorHop>().pools = poolVecs.ToArray();
            }

            // ---------------- light: the moon down the hole, and each area's own glow
            var moonGo = new GameObject("MoonShaft");
            moonGo.transform.SetParent(lightRoot);
            moonGo.transform.position = new Vector3(hole.x, 34f, hole.z) + moonDir * 4f;
            moonGo.transform.rotation = Quaternion.LookRotation(-moonDir);
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Spot; moon.spotAngle = 38f; moon.innerSpotAngle = 20f; moon.range = 48f;
            moon.color = new Color(0.74f, 0.76f, 1f); moon.intensity = 420f;
            moon.shadows = LightShadows.Hard; moon.shadowStrength = 1f;
            moonGo.AddComponent<UniversalAdditionalLightData>();
            moonGo.AddComponent<FogLight>().scatter = 1f;
            Light Fill(string n, Vector3 p, Color c, float intensity, float range)
            {
                var go = new GameObject(n);
                go.transform.SetParent(lightRoot);
                go.transform.position = p;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
                go.AddComponent<UniversalAdditionalLightData>();
                return l;
            }
            Vector3 holeFloor = FloorAt(hole.x, hole.z, 12f, out var hf, 20f) ? hf.point : new Vector3(hole.x, 3f, hole.z);
            Fill("MoonBounce", holeFloor + Vector3.up * 1.6f, new Color(0.72f, 0.66f, 1f), 9f, 16f);
            int fills = 0;
            foreach (var r in regions)
            {
                int id = (int)JF(r, "id");
                float floor = JF(r, "floor");
                Vector3 c = JB(r, "capsule") ? Vector3.zero : JV(r, "center");
                Vector3 radii = JV(r, "radii");
                var cap = JL(r, "capsule");
                if (cap != null)
                {
                    Vector3 a = JV3((List<object>)cap[0]), b = JV3((List<object>)cap[1]);
                    c = (a + b) * 0.5f;
                    float rad = JF(r, "radius");
                    radii = new Vector3(rad, rad, (b - a).magnitude * 0.5f + rad);
                }
                string kind = JS(r, "kind");
                Color warm = new(1f, 0.7f, 0.42f);
                int n = kind == "camp" ? 4 : 6;
                for (int i = 0; i < n; i++)
                {
                    float a = i * 360f / n + 20f * id;
                    var o = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * radii.x * 0.72f, 0, Mathf.Sin(a * Mathf.Deg2Rad) * radii.z * 0.72f);
                    var p = new Vector3(c.x + o.x, floor + 3.5f + (i % 3) * 1.4f, c.z + o.z);
                    Color col = kind == "camp" && i % 2 == 0 ? warm : kind == "chasm" ? new Color(0.4f, 0.95f, 0.8f) : i % 2 == 0 ? GlowBlue : GlowViolet;
                    Fill($"A{id}_Wash{i}", p, col, kind == "camp" ? 10f : 15f, 14f);
                    fills++;
                }
                Fill($"A{id}_Roof", new Vector3(c.x, floor + Mathf.Min(radii.y * 1.1f, 13f), c.z), id % 2 == 0 ? GlowViolet : GlowBlue, 18f, 18f);
                fills++;
            }
            // each tunnel: a soft glow in the middle so the way on reads from the area
            foreach (var t in tunnels)
            {
                var m = Vector3.Lerp(JV(t, "a"), JV(t, "b"), 0.5f) + Vector3.up * JF(t, "h", 2f);
                Fill("TunnelGlow", m, new Color(0.5f, 0.6f, 1f), 5f, 9f);
                fills++;
            }

            // ---------------- dressing: mushrooms, stone, plants, threads and fungus in every area
            int giants = 0, talls = 0, meds = 0, clusters = 0, mites = 0, boulders = 0, tites = 0, threads = 0, shelves = 0, flowers = 0, ferns = 0, tufts = 0, lights = 0;
            var frondMap = new Dictionary<string, Material> { { "M_JungleFronds", M("M_CaveFronds") } };
            foreach (var r in regions)
            {
                int id = (int)JF(r, "id");
                string kind = JS(r, "kind");
                float floor = JF(r, "floor");
                Vector3 c; Vector2 ext;
                var cap = JL(r, "capsule");
                Vector3 ca = Vector3.zero, cb = Vector3.zero;
                float crad = 0f;
                if (cap != null)
                {
                    ca = JV3((List<object>)cap[0]); cb = JV3((List<object>)cap[1]); crad = JF(r, "radius");
                    c = (ca + cb) * 0.5f;
                    ext = new Vector2(crad, (cb - ca).magnitude * 0.5f + crad);
                }
                else { c = JV(r, "center"); var rr = JV(r, "radii"); ext = new Vector2(rr.x, rr.z); }
                float scale = ext.x * ext.y / 300f;      // dressing scales with the area's floor

                // a random spot on this area's floor (not on ledges unless asked), in the region's air
                bool Spot(out Vector3 p, out Vector3 nrm, float edgeMin, float edgeMax, bool ledges = false)
                {
                    p = nrm = Vector3.zero;
                    for (int tries = 0; tries < 30; tries++)
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f), k = Mathf.Sqrt(Random.Range(edgeMin * edgeMin, edgeMax * edgeMax));
                        float x, z;
                        if (cap != null)
                        {
                            float t = Random.value;
                            var axis = Vector3.Lerp(ca, cb, t);
                            var side = Vector3.Cross(Vector3.up, (cb - ca).normalized);
                            var q = axis + side * (Random.value < 0.5f ? -1f : 1f) * k * crad;
                            x = q.x; z = q.z;
                        }
                        else { x = c.x + Mathf.Cos(a) * k * ext.x; z = c.z + Mathf.Sin(a) * k * ext.y; }
                        if (!FloorAt(x, z, floor + (ledges ? 22f : 6f), out var h, ledges ? 30f : 12f)) continue;
                        if (h.normal.y < 0.75f) continue;
                        if (!ledges && Mathf.Abs(h.point.y - floor) > 0.9f) continue;
                        if (!h.collider.name.StartsWith("Cave_")) continue;
                        p = h.point; nrm = h.normal;
                        return true;
                    }
                    return false;
                }
                bool Roof(Vector3 p, out RaycastHit hit) =>
                    Physics.Raycast(p + Vector3.up * 2f, Vector3.up, out hit, 40f, 1, QueryTriggerInteraction.Ignore) && hit.normal.y < -0.4f && hit.collider.name.StartsWith("Cave_");

                if (kind == "camp")
                {
                    // the gnomes' homes face the middle of the hollow
                    var campD = JD(L, "camp");
                    var houses = new List<GameObject>();
                    foreach (var h in JL(campD, "houses") ?? new List<object>())
                    {
                        Vector3 p = JV(h, "pos");
                        if (FloorAt(p.x, p.z, p.y + 3f, out var gh, 8f)) p.y = gh.point.y;
                        string hk = JS(h, "kind");
                        var hgo = CP(hk, p, JF(h, "yaw"), mushRoot, 1f, Col.Mesh, false, hk, sink: 0f);
                        hgo.transform.position = p + Vector3.down * 0.1f;
                        houses.Add(hgo);
                        foreach (var e in new[] { "WindowL", "WindowR" })
                        {
                            var t = Find(hgo, e);
                            if (t != null) { WarmLight(lightRoot, $"{hk}_{e}", t.position, 1.3f, 4.5f); lights++; }
                        }
                        var lamp = Find(hgo, "Lamp");
                        if (lamp != null) { WarmLight(lightRoot, $"{hk}_Lamp", lamp.position, 1.8f, 5.5f); lights++; }
                        Keep(p, 4.5f);
                    }
                    SpawnHuntGnomes(lifeRoot, lightRoot, houses, c, floor, Clear, Keep);
                }

                // giant mushrooms against the walls, their caps leaning over the floor
                int gWant = Mathf.RoundToInt(2 + scale * 1.5f), tWant = Mathf.RoundToInt(3 + scale * 2f), mWant = Mathf.RoundToInt(6 + scale * 5f);
                for (int i = 0, n = 0; i < 300 && n < gWant; i++)
                {
                    if (!Spot(out var p, out _, 0.68f, 0.9f) || !Clear(p, 3.5f) || !Roof(p, out var rh) || rh.point.y - p.y < 9f) continue;
                    string k = i % 2 == 0 ? "Mush_Giant_A" : "Mush_Giant_B";
                    float s = Mathf.Min(Random.Range(0.85f, 1.1f), (rh.point.y - p.y - 1f) / 10f);
                    var g = CPlace(CaveProp(k), p + Vector3.down * 0.1f, Random.Range(0f, 360f), mushRoot, s, Col.None, false, $"{k}_{giants++}");
                    bool violet = TintMushroom(g);
                    TrunkCollider(g, 0.6f * s, 9f);
                    CapLight(g, lightRoot, violet, 14f, 15f, k == "Mush_Giant_B" ? 0.36f : 0.84f).GetComponent<FogLight>().scatter = 0.15f; lights++;
                    Keep(p, 4f * s);
                    n++;
                }
                for (int i = 0, n = 0; i < 400 && n < tWant; i++)
                {
                    if (!Spot(out var p, out _, 0.45f, 0.92f) || !Clear(p, 1.8f) || !Roof(p, out var rh) || rh.point.y - p.y < 5f) continue;
                    string k = new[] { "Mush_Tall_A", "Mush_Tall_B", "Mush_Tall_C" }[Random.Range(0, 3)];
                    float s = Random.Range(0.85f, 1.25f);
                    var g = CPlace(CaveProp(k), p + Vector3.down * 0.05f, Random.Range(0f, 360f), mushRoot, s, Col.None, false, $"{k}_{talls++}");
                    bool violet = TintMushroom(g);
                    TrunkCollider(g, 0.3f * s, 4f);
                    CapLight(g, lightRoot, violet, 7f, 9f, 0.78f); lights++;
                    Keep(p, 2.2f * s);
                    n++;
                }
                for (int i = 0, n = 0; i < 600 && n < mWant; i++)
                {
                    if (!Spot(out var p, out _, 0.3f, 0.95f, ledges: n % 4 == 3) || !Clear(p, 0.9f)) continue;
                    string k = new[] { "Mush_Med_A", "Mush_Med_B", "Mush_Med_C", "Mush_Twin" }[Random.Range(0, 4)];
                    var g = CPlace(CaveProp(k), p + Vector3.down * 0.03f, Random.Range(0f, 360f), mushRoot, Random.Range(0.8f, 1.3f), Col.None, false, $"{k}_{meds++}");
                    bool violet = TintMushroom(g);
                    if (meds % 3 == 0) { CapLight(g, lightRoot, violet, 2.5f, 4.5f, 0.75f); lights++; }
                    Keep(p, 1f);
                    n++;
                }
                for (int i = 0, n = 0; i < 900 && n < 14 + scale * 10; i++)
                {
                    if (!Spot(out var p, out _, 0.1f, 0.97f, ledges: n % 3 == 0) || !Clear(p, 0.4f)) continue;
                    string k = new[] { "Mush_Cluster_A", "Mush_Cluster_B", "Mush_Cluster_C", "Mush_Tiny" }[Random.Range(0, 4)];
                    var g = CPlace(CaveProp(k), p + Vector3.down * 0.02f, Random.Range(0f, 360f), mushRoot, Random.Range(0.8f, 1.4f), Col.None, false, null);
                    TintMushroom(g);
                    clusters++; n++;
                }
                // stone
                for (int i = 0, n = 0; i < 400 && n < 4 + scale * 3; i++)
                {
                    if (!Spot(out var p, out _, 0.55f, 0.95f) || !Clear(p, 1.1f)) continue;
                    string k = new[] { "Stalagmite_A", "Stalagmite_B", "Stalagmite_C" }[Random.Range(0, 3)];
                    CPlace(CaveProp(k), p + Vector3.down * 0.1f, Random.Range(0f, 360f), stoneRoot, Random.Range(0.8f, 1.4f), Col.Mesh, false, $"{k}_{mites++}");
                    Keep(p, 1.2f); n++;
                }
                for (int i = 0, n = 0; i < 400 && n < 3 + scale * 3; i++)
                {
                    if (!Spot(out var p, out _, 0.4f, 0.95f) || !Clear(p, 1.4f)) continue;
                    string k = new[] { "Boulder_A", "Boulder_B", "Boulder_C" }[Random.Range(0, 3)];
                    CPlace(CaveProp(k), p + Vector3.down * 0.3f, Random.Range(0f, 360f), stoneRoot, Random.Range(0.7f, 1.25f), Col.Mesh, false, $"{k}_{boulders++}");
                    Keep(p, 1.8f); n++;
                }
                for (int i = 0, n = 0; i < 600 && n < 10 + scale * 8; i++)
                {
                    if (!Spot(out var p, out _, 0f, 0.95f) || !Roof(p, out var rh)) continue;
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(hole.x, hole.z)) < holeR + 2.5f) continue;
                    float room = rh.point.y - p.y;
                    if (room < 7f) continue;
                    string k = Random.value < 0.25f ? "Stalactite_C" : Random.value < 0.5f ? "Stalactite_A" : "Stalactite_B";
                    float len = k == "Stalactite_C" ? 7f : k == "Stalactite_A" ? 4.5f : 2.6f;
                    float s = Mathf.Min(Random.Range(0.7f, 1.5f), (room - 4.5f) / len);   // keep the head room
                    if (s < 0.45f) continue;
                    CPlace(CaveProp(k), rh.point + Vector3.up * 0.3f, Random.Range(0f, 360f), stoneRoot, s, Col.None, false, $"{k}_{tites++}");
                    n++;
                }
                // glow-worm threads (thick in the chasm, that's its name)
                int thWant = kind == "chasm" ? 70 : Mathf.RoundToInt(14 + scale * 8);
                for (int i = 0, n = 0; i < 1500 && n < thWant; i++)
                {
                    if (!Spot(out var p, out _, 0f, 0.98f, ledges: true) || !Roof(p, out var rh) || rh.point.y - p.y < 5f) continue;
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(hole.x, hole.z)) < holeR + 1.5f) continue;
                    CPlace(CaveProp(Random.value < 0.5f ? "GlowThreads_A" : "GlowThreads_B"), rh.point + Vector3.up * 0.2f, Random.Range(0f, 360f), plantRoot,
                        Random.Range(0.5f, kind == "chasm" ? 1.4f : 1f), Col.None, false, null);
                    threads++; n++;
                }
                // bracket fungi on the walls
                for (int i = 0, n = 0; i < 300 && n < 6 + scale * 5; i++)
                {
                    Vector3 o = (cap != null ? Vector3.Lerp(ca, cb, Random.value) : c);
                    o.y = floor + Random.Range(1.5f, 8f);
                    var d = Polar(Random.Range(0f, 360f), 1f);
                    if (!Physics.Raycast(o, d, out var hit, 40f, 1, QueryTriggerInteraction.Ignore) || !hit.collider.name.StartsWith("Cave_") || hit.distance < 3f) continue;
                    var nrm = Vector3.ProjectOnPlane(hit.normal, Vector3.up);
                    if (nrm.sqrMagnitude < 0.2f) continue;
                    var g = CPlace(CaveProp(Random.value < 0.5f ? "Mush_Shelf_A" : "Mush_Shelf_B"), hit.point - nrm.normalized * 0.15f, 0f, mushRoot, Random.Range(0.9f, 1.8f), Col.None, false, $"Shelf{shelves++}");
                    g.transform.rotation = Quaternion.LookRotation(nrm.normalized, Vector3.up);
                    bool sv = TintMushroom(g);
                    if (shelves % 3 == 0) { Fill($"Shelf{shelves}_Glow", hit.point + nrm.normalized * 1.2f + Vector3.up * 0.4f, sv ? GlowViolet : GlowBlue, 5f, 6f).gameObject.AddComponent<GlowPulse>().rate = Random.Range(0.1f, 0.2f); lights++; }
                    n++;
                }
                // flowers, ferns, tufts (on ledges too: the way up should look lived on)
                for (int i = 0, n = 0; i < 2000 && n < 26 + scale * 22; i++)
                {
                    if (!Spot(out var p, out _, 0f, 0.97f, ledges: n % 3 == 0) || !Clear(p, 0.2f)) continue;
                    string k = new[] { "Flowers_Bell", "Flowers_Star", "Flowers_Spike", "Flowers_Bed", "Flowers_Bell" }[Random.Range(0, 5)];
                    CPlace(CaveProp(k), p, Random.Range(0f, 360f), plantRoot, Random.Range(0.8f, 1.4f), Col.None, false, null);
                    flowers++; n++;
                }
                for (int i = 0, n = 0; i < 1500 && n < 12 + scale * 10; i++)
                {
                    if (!Spot(out var p, out _, 0.5f, 0.97f, ledges: n % 3 == 0) || !Clear(p, 0.4f)) continue;
                    var f = CPlace(ForestProp(Random.value < 0.5f ? "Fern_A" : "Fern_B"), p, Random.Range(0f, 360f), plantRoot, Random.Range(0.7f, 1.2f), Col.None, false, null);
                    SwapMats(f, frondMap);
                    ferns++; n++;
                }
                for (int i = 0, n = 0; i < 1500 && n < 18 + scale * 14; i++)
                {
                    if (!Spot(out var p, out _, 0f, 0.97f, ledges: n % 3 == 0) || !Clear(p, 0.25f)) continue;
                    var f = CPlace(ForestProp(Random.value < 0.5f ? "Tuft_A" : "Tuft_B"), p, Random.Range(0f, 360f), plantRoot, Random.Range(0.8f, 1.3f), Col.None, false, null);
                    SwapMats(f, frondMap);
                    tufts++; n++;
                }
                // drifting spores over the floor
                CaveSwarm(plantRoot, new Vector3(c.x, floor + 2.2f, c.z), Mathf.Min(ext.x, ext.y) * 0.6f, 8f, M(id % 2 == 0 ? "M_FX_CaveSporeViolet" : "M_FX_CaveSporeBlue"), $"Spores_A{id}");
            }
            // frogs at the pools
            int frogs = 0;
            var frogMap = new Dictionary<string, Material> { { "M_FrogSkin", M("M_CaveFrog") } };
            foreach (var pv in poolVecs)
            {
                for (int i = 0, n = 0; i < 40 && n < 2; i++)
                {
                    var o = Polar(Random.Range(0f, 360f), pv.w * Random.Range(1.15f, 1.5f));
                    if (!FloorAt(pv.x + o.x, pv.z + o.z, pv.y + 3f, out var h, 6f) || h.normal.y < 0.75f) continue;
                    var f = CPlace(ForestProp(frogs % 3 == 2 ? "Frog_Dart" : "Frog_Green"), h.point, Random.Range(0f, 360f), lifeRoot, Random.Range(1f, 1.4f), Col.None, false, $"Frog{frogs}", false);
                    SwapMats(f, frogMap);
                    f.AddComponent<Frog>().roam = 2.2f;
                    frogs++; n++;
                }
            }
            MoonMotes(plantRoot, moonDir);

            // ---------------- creatures
            int creatures = 0;
            foreach (var cr in JL(L, "creatures") ?? new List<object>())
            {
                string k = JS(cr, "kind");
                Vector3 p = JV(cr, "pos");
                if (FloorAt(p.x, p.z, p.y + 2.5f, out var h, 8f)) p.y = h.point.y;
                if (PlaceCreature(k, p, lifeRoot, creatures) != null) creatures++;
            }

            // ---------------- low violet mist over the grotto floor; the post stack
            if (fogGround != null)
            {
                var gfGo = new GameObject("GroundFog");
                gfGo.transform.SetParent(lightRoot);
                var gf = gfGo.AddComponent<GroundFog>();
                var r2 = Reg(2);
                gf.center = JV(r2, "center"); gf.center.y = 0f;
                gf.size = 52f; gf.resolution = 78; gf.bottom = 0.05f; gf.top = 0.8f; gf.layers = 8;
                gf.ground = fogGround;
                gf.material = M("M_CaveGroundFog");
            }
            var volGo = new GameObject("PostProcess");
            volGo.transform.SetParent(lightRoot);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = BuildCavePostProfile();
            volGo.AddComponent<PSXGlobals>();
            volGo.AddComponent<ShadowRange>().distance = 60f;

            // ---------------- the hunt: regions, tunnels, the director; player at camp
            var campD2 = JD(L, "camp");
            Vector3 spawn = campD2 != null ? JV(campD2, "spawn") : new Vector3(0, 0, -4);
            if (FloorAt(spawn.x, spawn.z, spawn.y + 3f, out var sh, 8f)) spawn.y = sh.point.y;
            var rig = BuildCommon(sysRoot, envRoot, actorRoot, spawn, campD2 != null ? JF(campD2, "spawnYaw") : 0f, false, "Fairy");
            var camGo = GameObject.FindWithTag("MainCamera");
            if (camGo != null)
            {
                var fillGo = new GameObject("ViewFill");
                fillGo.transform.SetParent(camGo.transform, false);
                fillGo.transform.localPosition = new Vector3(0.4f, 0.8f, 0.6f);
                var vl = fillGo.AddComponent<Light>();
                vl.type = LightType.Point; vl.color = new Color(0.86f, 0.82f, 1f); vl.intensity = 6f; vl.range = 9f; vl.shadows = LightShadows.None;
                fillGo.AddComponent<UniversalAdditionalLightData>();
            }
            rig.hud.titleKicker = "Hunt · The Fairy";
            rig.hud.titleMain = "STARLIT";
            rig.hud.titleSub = "HOLLOWS";

            var mapGo = new GameObject("HuntMap");
            mapGo.transform.SetParent(sysRoot);
            var map = mapGo.AddComponent<HuntMap>();
            foreach (var r in regions)
            {
                var reg = new HuntMap.Region
                {
                    id = (int)JF(r, "id"), name = JS(r, "name"), floor = JF(r, "floor"), bossOk = JB(r, "bossOk"),
                    rest = JV(r, "rest"), fightRadius = 16f,
                };
                var cap = JL(r, "capsule");
                if (cap != null)
                {
                    reg.capsule = true;
                    reg.capA = JV3((List<object>)cap[0]); reg.capB = JV3((List<object>)cap[1]); reg.capRadius = JF(r, "radius");
                    reg.center = (reg.capA + reg.capB) * 0.5f;
                    reg.fightRadius = Mathf.Max(10f, reg.capRadius * 0.95f);
                }
                else
                {
                    reg.center = JV(r, "center"); reg.radii = JV(r, "radii");
                    reg.fightRadius = Mathf.Clamp(Mathf.Min(reg.radii.x, reg.radii.z) * 0.85f, 10f, 20f);
                }
                if (FloorAt(reg.rest.x, reg.rest.z, reg.rest.y + 3f, out var rh, 8f)) reg.rest.y = rh.point.y;
                map.regions.Add(reg);
            }
            foreach (var t in tunnels)
                map.tunnels.Add(new HuntMap.Tunnel
                {
                    from = (int)JF(t, "from"), to = (int)JF(t, "to"), a = JV(t, "a"), b = JV(t, "b"), height = JF(t, "h", 2.2f), upper = JB(t, "upper"),
                });
            map.campRegion = 1;

            var director = mapGo.AddComponent<HuntDirector>();
            director.map = map;
            director.encounter = rig.sys.GetComponent<BossEncounter>();
            director.player = rig.pc;
            director.hud = rig.hud;
            director.bossName = "Fairy";
            director.quarryTitle = "The Fairy";
            director.encounter.huntMode = true;
            var arena = rig.sys.GetComponent<BossArena>();
            arena.huntMode = true;
            EditorUtility.SetDirty(director.encounter); EditorUtility.SetDirty(arena);
            var am = Object.FindAnyObjectByType<Audio.AudioManager>(FindObjectsInactive.Include);
            if (am != null) { am.ambienceLoop = SoundPicks.CaveAmbience(); EditorUtility.SetDirty(am); }

            EditorSceneManager.SaveScene(scene, HuntFairyScenePath);
            RegisterBuildScenes();
            return $"Hunt map built: {regions.Count} areas, {tunnels.Count} tunnels, {faces} vine faces ({vines} tiles), {bounces} bounce caps, {plats} platforms, " +
                   $"{poolVecs.Count} pools, {creatures} creatures, {frogs} frogs; {giants} giant / {talls} tall / {meds} medium mushrooms, {clusters} clusters, " +
                   $"{mites} stalagmites, {boulders} boulders, {tites} stalactites, {threads} glow threads, {shelves} shelf fungi, {flowers} flowers, {ferns} ferns, {tufts} tufts; " +
                   $"{fills} area fills, {lights} glow lights";
        }

        static void SpawnHuntGnomes(Transform lifeRoot, Transform lightRoot, List<GameObject> houses, Vector3 center, float floor,
                                    System.Func<Vector3, float, bool> clear, System.Action<Vector3, float> keep)
        {
            var hats = new[] { "M_GnomeHat", "M_GnomeHatBlue", "M_GnomeHatTeal", "M_GnomeHatCrimson" };
            var coats = new[] { "M_GnomeCoat", "M_GnomeCoatPlum", "M_GnomeCoatSlate", "M_GnomeCoatMoss" };
            int gnomes = 0;
            void Spawn(string kind, Vector3 p, float yaw, bool walk, float roam)
            {
                if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 8f, 1, QueryTriggerInteraction.Ignore)) return;
                var g = CPlace(CaveProp(kind), h.point, yaw, lifeRoot, Random.Range(1.0f, 1.15f), Col.None, false, $"{kind}_{gnomes}", false);
                SwapMats(g, new Dictionary<string, Material> { { "M_GnomeHat", M(hats[gnomes % hats.Length]) }, { "M_GnomeCoat", M(coats[(gnomes * 3 + 1) % coats.Length]) } });
                var gc = g.AddComponent<Gnome>();
                gc.canWalk = walk; gc.roam = roam;
                var fill = new GameObject("GnomeFill");
                fill.transform.SetParent(g.transform, false);
                fill.transform.position = g.transform.position + g.transform.forward * 0.7f + Vector3.up * 0.9f;
                var fl = fill.AddComponent<Light>();
                fl.type = LightType.Point; fl.color = new Color(0.78f, 0.7f, 1f); fl.intensity = 1.1f; fl.range = 2.4f; fl.shadows = LightShadows.None;
                fill.AddComponent<UniversalAdditionalLightData>();
                var lt = Find(g, "Lantern");
                if (lt != null)
                {
                    var l = WarmLight(lt, "LanternLight", lt.position, kind == "Gnome_Sit" ? 0.4f : 1.0f, kind == "Gnome_Sit" ? 1.2f : 3.5f);
                    l.transform.SetParent(lt, true);
                }
                keep(h.point, 0.8f);
                gnomes++;
            }
            float Face(Vector3 p) => Mathf.Atan2(center.x - p.x, center.z - p.z) * Mathf.Rad2Deg;
            foreach (var hs in houses)
            {
                var hp = hs.transform.position;
                var fwd = hs.transform.forward;
                var side = Vector3.Cross(Vector3.up, fwd);
                var p = hp + fwd * 2.4f + side * 1.1f;
                Spawn("Gnome_Lantern", p, Face(p) + Random.Range(-30f, 30f), true, 1.6f);
                p = hp + fwd * 2.2f - side * 1.4f;
                Spawn("Gnome_Sit", p, Face(p) + Random.Range(-15f, 15f), false, 0f);
            }
            for (int i = 0, tries = 0; i < 4 && tries < 200; tries++)
            {
                var p = center + Polar(Random.Range(0f, 360f), Random.Range(5f, 10f));
                p.y = floor;
                if (!clear(p, 0.8f)) continue;
                Spawn(i % 2 == 0 ? "Gnome_Pick" : "Gnome_Lantern", p, Random.Range(0f, 360f), true, 2.2f);
                i++;
            }
        }

        /// <summary>A creature from build_hunt_props.py with its mind (Enemies/Creatures), a hurtbox your blows can find, and
        /// (if it fights) a lock-on point.</summary>
        static GameObject PlaceCreature(string kind, Vector3 p, Transform parent, int index)
        {
            var prefab = HuntProp(kind);
            if (prefab == null) { Debug.LogWarning($"[Hunt] no model for {kind}"); return null; }
            var root = new GameObject($"{kind}_{index}");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            float size = kind == "Mossback" ? 1.25f : kind == "Gloomwing" ? 1.6f : kind == "Glimmerhare" ? 1.0f : 1.3f;
            model.transform.localScale = Vector3.one * size;
            foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;

            Creature c = kind switch
            {
                "Sporeling" => root.AddComponent<Sporeling>(),
                "Gloomwing" => root.AddComponent<Gloomwing>(),
                "Glimmerhare" => root.AddComponent<Glimmerhare>(),
                _ => root.AddComponent<Mossback>(),
            };
            c.model = model.transform;
            // the hurtbox: a capsule round the body on the hurtbox layer
            var hb = new GameObject("Hurtbox") { layer = LayerHurtbox };
            hb.transform.SetParent(model.transform, false);
            var cap = hb.AddComponent<CapsuleCollider>();
            cap.isTrigger = true;
            switch (kind)
            {
                case "Sporeling":
                    cap.center = new Vector3(0, 0.55f, 0); cap.height = 1.15f; cap.radius = 0.42f;
                    c.displayName = "Sporeling"; c.maxHealth = 90f; c.maxPoise = 30f; c.wanderRadius = 3.5f; c.leash = 10f;
                    c.hurtSound = Audio.Sfx.ImpactLeaves; c.hurtFx = FXType.LeafBurst;
                    break;
                case "Gloomwing":
                    cap.direction = 2; cap.center = Vector3.zero; cap.height = 0.9f; cap.radius = 0.45f;
                    c.displayName = "Gloomwing"; c.maxHealth = 60f; c.maxPoise = 20f; c.wanderRadius = 5f; c.leash = 12f;
                    c.hurtSound = Audio.Sfx.ImpactFlesh; c.hurtFx = FXType.FaeGlitter;
                    break;
                case "Glimmerhare":
                    cap.direction = 2; cap.center = new Vector3(0, 0.32f, -0.05f); cap.height = 0.8f; cap.radius = 0.26f;
                    c.displayName = "Glimmerhare"; c.maxHealth = 40f; c.maxPoise = 10f; c.wanderRadius = 3f; c.leash = 16f;
                    c.hurtSound = Audio.Sfx.ImpactFlesh; c.hurtFx = FXType.FaeGlitter; c.temper = Creature.Temper.Skittish;
                    c.respawnDelay = 30f;
                    break;
                default:
                    cap.direction = 2; cap.center = new Vector3(0, 0.55f, 0); cap.height = 2.3f; cap.radius = 0.75f;
                    c.displayName = "Mossback"; c.maxHealth = 220f; c.maxPoise = 80f; c.wanderRadius = 5f; c.leash = 12f;
                    c.hurtSound = Audio.Sfx.ImpactFlesh; c.hurtFx = FXType.HitSpark; c.temper = Creature.Temper.Skittish;
                    break;
            }
            hb.AddComponent<Hurtbox>();
            if (kind == "Sporeling" || kind == "Gloomwing")      // the neutrals can be struck, but not locked on to
            {
                var lp = new GameObject("LockPoint").transform;
                lp.SetParent(model.transform, false);
                lp.localPosition = kind == "Gloomwing" ? Vector3.zero : new Vector3(0, 0.6f, 0);
                var tg = root.AddComponent<Targetable>();
                tg.lockPoint = lp; tg.lockRadius = 0.4f; tg.displayName = c.displayName;
            }
            return root;
        }
    }
}
