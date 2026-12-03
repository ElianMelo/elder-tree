using System.Collections.Generic;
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
    /// The Crocodile's hunt map, "The Drowned Marches": six areas of firm ground in a flooded cypress swamp under the open
    /// night sky, Monster Hunter style (World/HuntMap + HuntDirector). A swamp is flat, so its height comes from swamp
    /// landforms, not cliffs: one water table over everything, the backswamp's deep water between the areas (cypress
    /// standing in it; an invisible edge keeps you out), levee trails and a boardwalk, a shell mound, hammocks and tree
    /// islands, a peat bank, giant trees to climb (a strangler fig, banyans, a broken cypress, each with a stand on top),
    /// and the garrison's concrete (ladders, a cargo net). 1 Sentry Camp (safe: on a shell mound, a watchtower on its
    /// knoll), 2 Flooded Airstrip (the runway on its fill, the hangar, where it sleeps the first time; a levee with a
    /// strangler fig), 3 Cypress Mire (tree islands, a peat bank, stilt decks up to a broken cypress), 4 Garrison Ruins (a
    /// concrete rampart and bunker, an earth ramp, bomb craters), 5 Sunken Causeway (a lagoon with a wreck on its island,
    /// the old road out to a banyan island), 6 Heron Rookery (a hammock crowned by a great banyan with nests). Mudskippers
    /// and bloodflies are hostile; stiltwaders and reedhogs are neutral. The terrain comes from
    /// Tools/Blender/build_hunt_swamp.py, the creatures and props from build_hunt_swamp_props.py; both read
    /// Tools/Blender/hunt_swamp_layout.json, as does this builder. Menu: 9p-9q.
    /// </summary>
    public static partial class ElderTreeBuilder
    {
        public const string HuntSwampScenePath = Root + "/Scenes/Hunt_Swamp.unity";
        public const string HuntSwampDir = SwampDir + "/Hunt";
        const string HuntSwampLayoutFile = "Tools/Blender/hunt_swamp_layout.json";

        static GameObject HSProp(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{HuntSwampDir}/{n}.fbx");

        /// <summary>The climbing trees of build_hunt_swamp_props.py: the stand's height P over the tree's foot, how far in
        /// front of the trunk's centre the root curtain stands (F), and its width (W). Keep in step with the Blender script.</summary>
        static readonly Dictionary<string, (float P, float F, float W)> ClimbTrees = new()
        {
            ["StranglerFig"] = (7.0f, 1.7f, 2.6f),
            ["Banyan_Small"] = (6.0f, 1.9f, 2.6f),
            ["Banyan_Great"] = (9.0f, 2.3f, 3.0f),
            ["BrokenCypress"] = (6.5f, 2.1f, 2.4f),
        };
        const float StandDepth = 4.6f;

        static readonly string[] HuntSwampMats =
        {
            "M_MarshMud", "M_MarshMoss", "M_MarshSilt", "M_MarshBank",
            "M_SkipperSkin", "M_SkipperFin", "M_SkipperEye", "M_FlyBody", "M_FlyWing", "M_FlyEye",
            "M_HeronFeather", "M_HeronBeak", "M_HeronEye", "M_HogHide", "M_HogTusk", "M_HogEye",
            "M_BloatSkin", "M_DeckPlanks", "M_RunwayMat", "M_SnagWood",
        };

        // ================================================================== art
        [MenuItem("Elder Tree/9p. Build Hunt Art (Drowned Marches)")]
        public static string BuildHuntSwampArt()
        {
            if (M("M_SwampBark") == null) BuildSwampArt();
            var mud = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_SwampMud.png");
            var bark = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_SwampBark.png");
            var moss = SavePsx("T_MarshMoss", 128, (u, v, x, y) =>
            {
                var c = Mx(Hex("#16200F"), Hex("#3A4A22"), 0.3f + 0.45f * Fbm(u, v, 8, 8, 4, 1301) + 0.25f * Gr(x, y, 1302));
                c = Mx(c, Hex("#4E5A2A"), Sst(0.62f, 0.75f, Fbm(u, v, 14, 14, 3, 1303)) * 0.5f);          // pale moss heads
                c = Mx(c, Hex("#1A150F"), Sst(0.58f, 0.7f, Fbm(u, v, 5, 5, 3, 1304)) * 0.55f);           // bare mud through it
                if (Hash(x, y, 1305) > 0.988f) c = Hex("#5E4C2A");                                         // dead needles
                return c;
            });
            var silt = SavePsx("T_MarshSilt", 128, (u, v, x, y) =>
            {
                var c = Mx(Hex("#0C0D09"), Hex("#2A2A1E"), 0.3f + 0.4f * Fbm(u, v, 6, 6, 4, 1311) + 0.2f * Gr(x, y, 1312));
                float ripple = Mathf.Abs(Mathf.Sin((u * 11f + Fbm(u, v, 3, 3, 2, 1313) * 3f) * Mathf.PI));
                return c * (1f - 0.25f * Sst(0.2f, 0f, ripple));                                           // wet ripple marks
            });
            var bank = SavePsx("T_MarshBank", 128, (u, v, x, y) =>
            {
                float warp = Fbm(u, v, 3, 3, 3, 1321) - 0.5f;
                float strata = Mathf.Abs(Mathf.Sin((v * 7f + warp * 1.8f) * Mathf.PI));
                var c = Mx(Hex("#1C1711"), Hex("#4A3D2C"), 0.3f + 0.4f * Fbm(u, v, 8, 8, 4, 1322) + 0.2f * Gr(x, y, 1323));
                c *= 1f - 0.35f * Sst(0.25f, 0f, strata);                                                  // layered peat
                float roots = Mathf.Abs(Mathf.Sin((u * 13f + Fbm(u, v, 6, 2, 3, 1324) * 4f) * Mathf.PI));
                c = Mx(c, Hex("#2E2418"), Sst(0.08f, 0f, roots) * 0.8f);                                   // root threads
                return Mx(c, Hex("#26331A"), Sst(0.6f, 0.72f, Fbm(u, v, 4, 4, 3, 1325)) * 0.6f);          // moss streaks
            });
            var skipper = SavePsx("T_SkipperSkin", 64, (u, v, x, y) =>
            {
                var c = Mx(Hex("#1E1C10"), Hex("#4C4628"), 0.35f + 0.35f * Fbm(u, v, 6, 6, 3, 1331) + 0.2f * Gr(x, y, 1332));
                Worley(u, v, 9, 1333, out float f1, out _, out _);
                return Mx(c, Hex("#0E0D08"), Sst(0.12f, 0.04f, f1) * 0.7f);                                // dark spots
            });
            var flyWing = SavePsx("T_FlyWing", 64, (u, v, x, y) =>
            {
                float veins = Mathf.Max(Sst(0.06f, 0f, Mathf.Abs(Mathf.Sin(u * 18f * Mathf.PI))), Sst(0.05f, 0f, Mathf.Abs(Mathf.Sin((v * 6f + u * 2f) * Mathf.PI))));
                var c = Mx(Hex("#6A6458"), Hex("#2A1410"), veins);
                float tip = Sst(0.82f, 0.95f, u);
                c = Mx(c, Hex("#3A0A08"), tip * 0.8f);                                                      // blood-dark wing tips
                return new Color(c.r, c.g, c.b, Mathf.Max(0.55f, veins) > 0.5f && Hash(x, y, 1341) > 0.12f ? 1f : 0f);
            }, mips: false, alpha: true);
            var feather = SavePsx("T_HeronFeather", 64, (u, v, x, y) =>
            {
                float barbs = Mathf.Abs(Mathf.Sin((u * 24f + v * 3f) * Mathf.PI));
                var c = Mx(Hex("#4C5052"), Hex("#8A9092"), 0.35f + 0.35f * Fbm(u, v, 4, 8, 3, 1351) + 0.15f * barbs + 0.15f * Gr(x, y, 1352));
                return Mx(c, Hex("#202326"), Sst(0.7f, 0.82f, v) * 0.6f);                                   // dark flight feathers
            });
            var hog = SavePsx("T_HogHide", 64, (u, v, x, y) =>
            {
                float bristle = Hash(x, y / 3, 1361);
                var c = Mx(Hex("#140F0B"), Hex("#3E3022"), 0.3f + 0.35f * Fbm(u, v, 6, 6, 3, 1362) + 0.35f * bristle);
                return Mx(c, Hex("#241D12"), Sst(0.55f, 0.7f, Fbm(u, v, 3, 3, 3, 1363)) * 0.6f);             // caked mud
            });
            var bloat = SavePsx("T_BloatSkin", 64, (u, v, x, y) =>
            {
                Worley(u, v, 7, 1371, out float f1, out float f2, out _);
                var c = Mx(Hex("#3A4420"), Hex("#8A9448"), 0.35f + 0.4f * Fbm(u, v, 5, 5, 3, 1372) + 0.15f * Gr(x, y, 1373));
                return c * (1f - 0.45f * Sst(0.05f, 0f, f2 - f1));                                          // veins
            });
            var planks = SavePsx("T_DeckPlanks", 64, (u, v, x, y) =>
            {
                bool seam = (x % 16) < 1;
                var c = Mx(Hex("#2A2016"), Hex("#5A4630"), 0.35f + 0.35f * Fbm(u * 0.3f, v * 4f, 2, 8, 3, 1381) + 0.2f * Gr(x, y, 1382));
                c = Mx(c, Hex("#1F2914"), Sst(0.6f, 0.75f, Fbm(u, v, 4, 4, 3, 1383)) * 0.5f);                // green rot
                return seam ? c * 0.45f : c;
            });
            var mat = SavePsx("T_RunwayMat", 64, (u, v, x, y) =>
            {
                // pierced steel planking: rows of punched holes, rusted
                float hx = Mathf.Repeat(u * 4f, 1f) - 0.5f, hy = Mathf.Repeat(v * 8f, 1f) - 0.5f;
                bool hole = hx * hx + hy * hy < 0.09f;
                var c = Mx(Hex("#3A3C2C"), Hex("#62664A"), 0.4f + 0.35f * Fbm(u, v, 6, 6, 3, 1391) + 0.2f * Gr(x, y, 1392));
                c = Mx(c, Hex("#5A2C14"), Sst(0.55f, 0.75f, Fbm(u, v, 5, 5, 3, 1393)) * 0.7f);
                return hole ? Hex("#0E0C08") : c;
            });

            Lit("M_MarshMud", Color.white, mud, null, 0.25f);
            Lit("M_MarshMoss", Color.white, moss, null, 0.15f);
            Lit("M_MarshSilt", Color.white, silt, null, 0.55f);
            Lit("M_MarshBank", Color.white, bank, null, 0.2f);
            Lit("M_SkipperSkin", Color.white, skipper, null, 0.55f);
            Lit("M_SkipperFin", new Color(0.55f, 0.42f, 0.32f), skipper, null, 0.4f);
            Glow(Lit("M_SkipperEye", new Color(0.9f, 0.85f, 0.35f)), new Color(0.7f, 0.62f, 0.15f), null);
            Lit("M_FlyBody", new Color(0.42f, 0.14f, 0.12f), skipper, null, 0.6f);
            var wing = Lit("M_FlyWing", new Color(0.9f, 0.86f, 0.8f), flyWing, null, 0f, 1f, null, false);
            Cutout(wing);
            Glow(Lit("M_FlyEye", new Color(1f, 0.2f, 0.12f)), new Color(2.6f, 0.25f, 0.12f), null);
            Lit("M_HeronFeather", Color.white, feather, null, 0.2f);
            Lit("M_HeronBeak", new Color(0.72f, 0.6f, 0.32f), null, null, 0.4f);
            Glow(Lit("M_HeronEye", new Color(1f, 0.8f, 0.3f)), new Color(0.8f, 0.55f, 0.1f), null);
            Lit("M_HogHide", Color.white, hog, null, 0.15f);
            Lit("M_HogTusk", new Color(0.86f, 0.8f, 0.66f), null, null, 0.5f);
            Glow(Lit("M_HogEye", new Color(0.9f, 0.45f, 0.2f)), new Color(0.7f, 0.25f, 0.05f), null);
            Glow(Lit("M_BloatSkin", Color.white, bloat, null, 0.7f), new Color(0.12f, 0.16f, 0.04f), bloat);
            Lit("M_DeckPlanks", Color.white, planks, null, 0.15f);
            Lit("M_RunwayMat", Color.white, mat, null, 0.45f, 1f, null, true, 0.4f);
            Lit("M_SnagWood", new Color(0.78f, 0.76f, 0.72f), bark, null, 0.15f);
            // the garrison's water, without the glints of nearby lights (the camera's fill light would flare on every pool)
            var swampWater = M("M_SwampWater");
            if (swampWater != null)
            {
                var mw = M("M_MarshWater");
                if (mw == null) { mw = new Material(swampWater); AssetDatabase.CreateAsset(mw, $"{MatDir}/M_MarshWater.mat"); }
                else mw.CopyPropertiesFromMaterial(swampWater);
                mw.SetFloat("_LightGlint", 0f);
                mw.SetFloat("_WeedAmount", 0.68f);
                EditorUtility.SetDirty(mw);
            }
            AssetDatabase.SaveAssets();

            var slots = SwampSlotMats.Concat(HuntSwampMats).Distinct().ToArray();
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { HuntSwampDir }))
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
                foreach (var s in slots)
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{s}.mat");
                    if (m) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), s), m);
                }
                imp.SaveAndReimport();
                n++;
            }
            AssetDatabase.SaveAssets();
            return $"Hunt swamp art built ({n} models)";
        }

        // ================================================================== layout helpers
        class MarshRegion
        {
            public int id;
            public string name, kind;
            public float floor;
            public bool boss, capsule;
            public Vector3 center, a, b, rest;
            public Vector2 radii;
            public float radius;

            /// <summary>0 at the heart, 1 at the banks (horizontal: a region is a column of air down to its floor).</summary>
            public float Norm(float x, float z)
            {
                if (capsule)
                {
                    Vector2 ab = new(b.x - a.x, b.z - a.z), ap = new(x - a.x, z - a.z);
                    float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
                    return (ap - ab * t).magnitude / radius;
                }
                return new Vector2((x - center.x) / radii.x, (z - center.z) / radii.y).magnitude;
            }

            public float MinRadius => capsule ? radius : Mathf.Min(radii.x, radii.y);

            /// <summary>A random point on its floor plan, between <paramref name="k0"/> and <paramref name="k1"/> of the way out.</summary>
            public Vector2 RandomPoint(float k0, float k1)
            {
                float k = Mathf.Sqrt(Random.Range(k0 * k0, k1 * k1)), ang = Random.Range(0f, Mathf.PI * 2f);
                if (capsule)
                {
                    var axis = Vector3.Lerp(a, b, Random.value);
                    var o = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * k * radius;
                    return new Vector2(axis.x + o.x, axis.z + o.y);
                }
                return new Vector2(center.x + Mathf.Cos(ang) * k * radii.x, center.z + Mathf.Sin(ang) * k * radii.y);
            }
        }

        static List<MarshRegion> MarshRegions(Dictionary<string, object> L)
        {
            var list = new List<MarshRegion>();
            foreach (var r in JL(L, "regions"))
            {
                var m = new MarshRegion
                {
                    id = (int)JF(r, "id"), name = JS(r, "name"), kind = JS(r, "kind"), floor = JF(r, "floor"), boss = JB(r, "bossOk"),
                    rest = JV(r, "rest"),
                };
                var cap = JL(r, "capsule");
                if (cap != null)
                {
                    m.capsule = true;
                    m.a = JV3((List<object>)cap[0]); m.b = JV3((List<object>)cap[1]);
                    m.radius = JF(r, "radius");
                    m.center = (m.a + m.b) * 0.5f;
                }
                else
                {
                    m.center = JV(r, "center");
                    var rr = JV(r, "radii");
                    m.radii = new Vector2(rr.x, rr.z);
                }
                list.Add(m);
            }
            return list;
        }

        // ================================================================== scene
        [MenuItem("Elder Tree/9q. Build Hunt Map (Crocodile: Drowned Marches)")]
        public static string BuildHuntSwampScene()
        {
            if (cues == null) BuildAudio();
            var marshPrefab = HSProp("HuntMarsh");
            if (marshPrefab == null) return "Marsh terrain missing: run Tools/Blender/build_hunt_swamp.py first";
            if (HSProp("Mudskipper") == null) return "Marsh props missing: run Tools/Blender/build_hunt_swamp_props.py first";
            if (SwampProp("Cypress_A") == null) return "Swamp models missing: run Tools/Blender/build_swamp.py first";
            if (M("M_MarshMud") == null || M("M_MarshWater") == null) BuildHuntSwampArt();
            var L = (Dictionary<string, object>)ParseJson(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), HuntSwampLayoutFile)));
            Random.InitState(7741);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupPsxPipeline();

            var regs = MarshRegions(L);
            var tunnels = JL(L, "tunnels");
            var rocks = JL(L, "rocks");
            var pools = JL(L, "pools");
            Vector3 bMin = JV(JD(L, "bounds"), "min"), bMax = JV(JD(L, "bounds"), "max");
            MarshRegion Reg(int id) => regs.First(r => r.id == id);

            // ---------------- the swamp night: the white moon low in the south-west, green haze
            var sky = M("M_SwampSky");
            var moonRot = Quaternion.Euler(31f, 205f, 0);
            Vector3 toMoon = -(moonRot * Vector3.forward);
            sky.SetVector("_MoonDir", new Vector4(toMoon.x, toMoon.y, toMoon.z, 0));
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.25f, 0.37f, 0.27f);
            RenderSettings.ambientEquatorColor = new Color(0.17f, 0.26f, 0.18f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.055f, 0.04f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Hex("#16261B");
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.reflectionIntensity = 0.1f;

            var sysRoot = new GameObject("--- Systems ---").transform;
            var envRoot = new GameObject("--- Environment ---").transform;
            var climbRoot = new GameObject("--- Climbing ---").transform;
            var treeRoot = new GameObject("--- Forest ---").transform;
            var floraRoot = new GameObject("--- Marsh ---").transform;
            var milRoot = new GameObject("--- Garrison ---").transform;
            var lifeRoot = new GameObject("--- Wildlife ---").transform;
            var lightRoot = new GameObject("--- Lighting ---").transform;
            var actorRoot = new GameObject("--- Actors ---").transform;

            var moonGo = new GameObject("Moonlight");
            moonGo.transform.SetParent(lightRoot);
            moonGo.transform.rotation = moonRot;
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = Hex("#E9EFF0");
            moon.intensity = 1.7f;
            moon.shadows = LightShadows.Hard;
            moon.shadowStrength = 0.85f;
            moonGo.AddComponent<UniversalAdditionalLightData>();
            RenderSettings.sun = moon;

            // ---------------- the ground: one mesh per region (colliders)
            var marsh = (GameObject)PrefabUtility.InstantiatePrefab(marshPrefab);
            marsh.transform.SetParent(envRoot, false);
            marsh.name = "HuntMarsh";
            var regionGround = new Dictionary<int, MeshCollider>();
            float water = JF(L, "water", 0f);
            foreach (var mf in marsh.GetComponentsInChildren<MeshFilter>())
            {
                var go = mf.gameObject;
                go.isStatic = true;
                if (go.name.StartsWith("Marsh_Edge"))
                {
                    // the backswamp's edge: an invisible wall the player can't wade past, which rays and the camera ignore
                    Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
                    go.layer = 2;
                    go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    continue;
                }
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                go.AddComponent<GroundSurface>();
                if (go.name.StartsWith("Marsh_R") && int.TryParse(go.name.Substring(7), out int rid)) regionGround[rid] = mc;
            }
            Physics.SyncTransforms();

            bool FloorAt(float x, float z, float fromY, out RaycastHit hit, float depth = 16f) =>
                Physics.Raycast(new Vector3(x, fromY, z), Vector3.down, out hit, depth, 1, QueryTriggerInteraction.Ignore);
            bool OnMarsh(RaycastHit h) => h.collider != null && h.collider.name.StartsWith("Marsh_");
            float TunnelDist(float x, float z, out float r)
            {
                float best = float.MaxValue; r = 0f;
                foreach (var t in tunnels)
                {
                    Vector3 a = JV(t, "a"), b = JV(t, "b");
                    Vector2 ab = new(b.x - a.x, b.z - a.z), ap = new(x - a.x, z - a.z);
                    float k = Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
                    float d = (ap - ab * k).magnitude;
                    if (d - JF(t, "r", 3.6f) < best - r) { best = d; r = JF(t, "r", 3.6f); }
                }
                return best;
            }
            // the backswamp: outside every area and every trail
            bool Upland(float x, float z)
            {
                foreach (var r in regs) if (r.Norm(x, z) < 1.12f) return false;
                return TunnelDist(x, z, out float tr) > tr + 2f;
            }
            // how far a point lies from the nearest shore (out in the backswamp)
            float FromBanks(float x, float z) => regs.Min(r => (r.Norm(x, z) - 1f) * r.MinRadius);

            // ---------------- keep-outs: paths, fights, climbing, water
            var keep = new List<(Vector3 p, float r)>();
            bool Clear(Vector3 p, float r) => keep.All(k => new Vector2(k.p.x - p.x, k.p.z - p.z).magnitude > k.r + r || Mathf.Abs(k.p.y - p.y) > 4f);
            void Keep(Vector3 p, float r) => keep.Add((p, r));
            // the Crocodile's clearings: nothing tall within its orbit, nothing at all where it lands and charges
            // (its orbit and the turns off it reach ~18 m out; a cypress crown is up to 5 m across the trunk)
            bool InClearing(Vector3 p, float radius) => regs.Any(r => r.boss && new Vector2(p.x - r.rest.x, p.z - r.rest.z).magnitude < radius);
            const float TreeClear = 25f, SnagClear = 15f;
            foreach (var r in regs) Keep(r.rest, r.boss ? 13f : 4f);
            foreach (var t in tunnels)
            {
                Vector3 a = JV(t, "a"), b = JV(t, "b");
                for (float k = 0f; k <= 1.001f; k += 0.1f) Keep(Vector3.Lerp(a, b, k), JF(t, "r", 3.6f) + 0.6f);
                Vector3 d = b - a; d.y = 0; d.Normalize();
                Keep(a - d * 3f, 3.5f); Keep(b + d * 3f, 3.5f);
            }
            foreach (var p in pools)
            {
                var c = JV2(p, "center");
                Keep(new Vector3(c.x, Reg((int)JF(p, "region")).floor, c.y), JF(p, "r") * 1.05f);
            }
            var air = JD(L, "airstrip");
            Vector3 rwFrom = JV(JD(air, "runway"), "from"), rwTo = JV(JD(air, "runway"), "to");
            float rwWidth = JF(JD(air, "runway"), "width", 6f);
            for (float k = 0f; k <= 1.001f; k += 0.05f) Keep(Vector3.Lerp(rwFrom, rwTo, k), rwWidth * 0.5f + 3.5f);   // the wings' sweep
            Vector3 park = JV(air, "park"), lineUp = JV(air, "lineUp");
            for (float k = 0f; k <= 1.001f; k += 0.1f) Keep(Vector3.Lerp(park, lineUp, k), 7f);                         // the taxi path

            // ---------------- climbing routes: giant trees (a root curtain up the front, a stand on top), ladders and a net
            // on the garrison's concrete; a Climbable over each face and a lantern at the top so the way up reads from below
            int climbs = 0, spans = 0;
            var stands = new List<(Vector3 p, Vector3 n, string kind)>();
            float Yaw(Vector3 n) => Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
            foreach (var cl in JL(L, "climbs") ?? new List<object>())
            {
                string kind = JS(cl, "kind");
                var reg = Reg((int)JF(cl, "region"));
                Vector3 n, c;
                float bottom, top, width;
                if (ClimbTrees.TryGetValue(kind, out var spec))
                {
                    var p2 = JV2(cl, "pos"); var f2 = JV2(cl, "face");
                    n = new Vector3(f2.x, 0f, f2.y).normalized;
                    float gy = FloorAt(p2.x, p2.y, reg.floor + 14f, out var th, 30f) ? th.point.y : reg.floor;
                    var tree = CPlace(HSProp(kind), new Vector3(p2.x, gy - 0.15f, p2.y), Yaw(n), treeRoot, 1f, Col.None, false, kind);
                    if (tree == null) continue;
                    // the trunk and the stand stop you; the crown doesn't
                    foreach (var mf in tree.GetComponentsInChildren<MeshFilter>())
                        if (!mf.name.StartsWith("Crown")) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    foreach (var r in tree.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
                    c = new Vector3(p2.x, 0f, p2.y) + n * spec.F;
                    top = gy - 0.15f + spec.P;
                    bottom = FloorAt(c.x + n.x * 0.9f, c.z + n.z * 0.9f, gy + 3f, out var bh, 10f) ? bh.point.y : gy;
                    width = spec.W;
                    bool standOn = kind != "BrokenCypress";
                    var standAt = standOn ? new Vector3(p2.x, top, p2.y) + n * (spec.F - StandDepth * 0.5f) : new Vector3(p2.x, top, p2.y) - n * 0.4f;
                    stands.Add((standAt, n, kind));
                    Keep(new Vector3(p2.x, gy, p2.y), spec.F + 2.5f);
                    Keep(new Vector3(c.x, gy, c.z) + n * 1.5f, width * 0.5f + 1.5f);
                }
                else
                {
                    var rk = rocks.First(k => JS(k, "name") == JS(cl, "rock"));
                    Vector3 mn = JV(rk, "min"), mx = JV(rk, "max");
                    float at = JF(cl, "at");
                    switch (JS(cl, "side"))
                    {
                        case "+x": n = Vector3.right; c = new Vector3(mx.x, 0, at); break;
                        case "-x": n = Vector3.left; c = new Vector3(mn.x, 0, at); break;
                        case "+z": n = Vector3.forward; c = new Vector3(at, 0, mx.z); break;
                        default: n = Vector3.back; c = new Vector3(at, 0, mn.z); break;
                    }
                    if (Physics.Raycast(c + n * 3f + Vector3.up * (reg.floor + 2f), -n, out var fh, 6f, 1, QueryTriggerInteraction.Ignore))
                        c = new Vector3(fh.point.x, 0, fh.point.z);
                    top = mx.y;
                    bottom = FloorAt(c.x + n.x * 1.2f, c.z + n.z * 1.2f, top, out var bh, 12f) ? bh.point.y : reg.floor;
                    width = kind == "Ladder" ? 0.9f : 2.8f;
                    var gear = CPlace(HSProp(kind), new Vector3(c.x, bottom - 0.1f, c.z), Yaw(n), climbRoot, 1f, Col.None, false, $"{kind}{climbs}");
                    if (gear != null) gear.transform.localScale = new Vector3(1f, (top - bottom + 0.1f) / 5f, 1f);
                    Keep(new Vector3(c.x, bottom, c.z) + n * 1.5f, width * 0.5f + 1.5f);
                }
                var face = new GameObject($"Climb_{kind}{climbs}");
                face.transform.SetParent(climbRoot, false);
                face.transform.SetPositionAndRotation(new Vector3(c.x, bottom, c.z), Quaternion.LookRotation(n));
                var cb = face.AddComponent<Climbable>();
                cb.width = width; cb.height = top - bottom;
                var right = Vector3.Cross(Vector3.up, n);
                var lan = SP("Lantern", new Vector3(c.x, top + 0.02f, c.z) - n * 0.7f + right * (width * 0.5f + 0.2f), Random.Range(0f, 360f), climbRoot, 1f, Col.None, null, $"ClimbLantern{climbs}");
                var lf = Find(lan, "Flame");
                SwampLight(lightRoot, $"ClimbLight{climbs}", LightType.Point, (lf != null ? lf.position : lan.transform.position + Vector3.up * 0.2f) + n * 0.6f,
                    Hex("#FFB050"), 3.5f, 7f, 0.8f, false, flicker: true).GetComponent<LanternFlicker>().amount = 0.12f;
                climbs++;
            }
            Physics.SyncTransforms();

            // ---------------- the boardwalk over the backswamp (a trail the layout marks): spans on posts, flush with the
            // ground at each shore, never under the line's height in between
            foreach (var t in tunnels.Where(t => JB(t, "boardwalk")))
            {
                Vector3 a = JV(t, "a"), b = JV(t, "b");
                Vector3 d = b - a; d.y = 0f;
                float len = d.magnitude; d /= len;
                int count = Mathf.CeilToInt(len / 4f);
                float step = len / count;
                float DeckY(int i)
                {
                    var q = a + d * (i * step);
                    float line = Mathf.Lerp(a.y, b.y, (float)i / count);
                    bool land = FloorAt(q.x, q.z, line + 4f, out var gh, 10f) && gh.point.y > water - 0.1f;
                    if (i == 0 || i == count) return land ? gh.point.y + 0.06f : line;
                    return land ? Mathf.Max(line, gh.point.y + 0.1f) : line;
                }
                for (int i = 0; i < count; i++)
                {
                    Vector3 s0 = a + d * (i * step), s1 = a + d * ((i + 1) * step);
                    s0.y = DeckY(i); s1.y = DeckY(i + 1);
                    var span = CPlace(HSProp("BoardwalkSpan"), (s0 + s1) * 0.5f, 0f, floraRoot, 1f, Col.Mesh, false, $"Boardwalk{spans}");
                    if (span == null) break;
                    span.transform.rotation = Quaternion.LookRotation(s1 - s0) * Quaternion.Euler(0f, 0f, Random.Range(-0.8f, 0.8f));
                    span.transform.localScale = new Vector3(1f, 1f, (s1 - s0).magnitude / 4f * 1.02f);
                    spans++;
                }
                foreach (var e in new[] { a + d * 1.2f, b - d * 1.2f })
                    StandLantern0(new Vector3(e.x, Mathf.Lerp(a.y, b.y, 0.5f) + 3f, e.z) + Vector3.Cross(Vector3.up, d) * 1.7f);
            }
            void StandLantern0(Vector3 p)
            {
                if (FloorAt(p.x, p.z, p.y + 2f, out var h, 12f)) p.y = h.point.y;
                var l0 = SP("Lantern", p, Random.Range(0f, 360f), floraRoot, 1f, Col.None, null, $"WalkLantern{spans}");
                var f0 = Find(l0, "Flame");
                SwampLight(lightRoot, $"WalkLight{spans}", LightType.Point, (f0 != null ? f0.position : p + Vector3.up * 0.15f) + Vector3.up * 0.05f,
                    Hex("#FFB050"), 3f, 6.5f, 0.8f, false, flicker: true).GetComponent<LanternFlicker>().amount = 0.12f;
            }

            // ---------------- bog-bloats (bounce) and stilt decks
            int bounces = 0, decks = 0;
            foreach (var b in JL(L, "bounce") ?? new List<object>())
            {
                Vector3 p = JV(b, "pos");
                if (FloorAt(p.x, p.z, p.y + 3f, out var gh, 8f)) p.y = gh.point.y;
                var g = CPlace(HSProp("Bogbloat"), p + Vector3.down * 0.05f, Random.Range(0f, 360f), floraRoot, 1f, Col.None, false, $"Bogbloat{bounces}", false);
                var capT = g.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.StartsWith("Cap"));
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                float topY = g.GetComponentsInChildren<Renderer>().Where(r => capT != null && (r.transform == capT || r.transform.IsChildOf(capT)))
                              .Select(r => r.bounds.max.y).DefaultIfEmpty(p.y + 1.4f).Max();
                var pad = new GameObject("BouncePad");
                pad.transform.SetParent(g.transform, false);
                pad.transform.position = new Vector3(p.x, topY - 0.08f, p.z);
                var bc = pad.AddComponent<BounceCap>();
                bc.cap = capT; bc.height = JF(b, "height", 6f); bc.radius = 1.15f;
                var la = JV2(b, "launch");
                bc.launch = new Vector3(la.x, 0f, la.y);
                // the marsh gas glows faintly inside it
                SwampLight(lightRoot, $"BloatGlow{bounces}", LightType.Point, p + Vector3.up * 1.0f, new Color(0.62f, 0.85f, 0.3f), 2.6f, 5.5f, 0.6f)
                    .gameObject.AddComponent<GlowPulse>().rate = Random.Range(0.25f, 0.4f);
                Keep(p, 2.4f);
                bounces++;
            }
            foreach (var pl in JL(L, "platforms") ?? new List<object>())
            {
                Vector3 p = JV(pl, "pos");
                bool big = JS(pl, "size", "A") == "B";
                float gy = FloorAt(p.x, p.z, p.y - 0.3f, out var gh, 20f) ? gh.point.y : Reg((int)JF(pl, "region")).floor;
                float yaw = Random.Range(-12f, 12f) + 90f * Random.Range(0, 4);
                var deck = CPlace(HSProp(big ? "StiltDeck_B" : "StiltDeck_A"), p, yaw, floraRoot, 1f, Col.Mesh, false, $"StiltDeck{decks}", true);
                var legs = CPlace(HSProp("StiltLegs"), new Vector3(p.x, gy - 0.25f, p.z), yaw, floraRoot, 1f, Col.Mesh, false, $"StiltLegs{decks}", true);
                float k = big ? 3.0f / 2.2f : 1f;
                legs.transform.localScale = new Vector3(k, Mathf.Max(0.3f, p.y - 0.16f - (gy - 0.25f)), k);
                Keep(new Vector3(p.x, gy, p.z), big ? 2.6f : 2.1f);
                decks++;
            }
            Physics.SyncTransforms();

            // ---------------- water: one water table over the whole swamp (a 4 m grid, so the PSX warp stays small), lilies
            // in the pools and along the shallows
            var poolVecs = new List<Vector4>();
            foreach (var p in pools) { var c2 = JV2(p, "center"); poolVecs.Add(new Vector4(c2.x, water, c2.y, JF(p, "r"))); }
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                const float Cell = 4f;
                int nx = Mathf.CeilToInt((bMax.x - bMin.x + 40f) / Cell), nz = Mathf.CeilToInt((bMax.z - bMin.z + 40f) / Cell);
                for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                    verts.Add(new Vector3(bMin.x - 20f + i * Cell, water, bMin.z - 20f + j * Cell));
                for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int v = j * (nx + 1) + i;
                    tris.Add(v); tris.Add(v + nx + 1); tris.Add(v + 1);
                    tris.Add(v + 1); tris.Add(v + nx + 1); tris.Add(v + nx + 2);
                }
                var mesh = new Mesh { name = "MarshWater", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var go = new GameObject("Water") { layer = 4 };
                go.transform.SetParent(envRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, HuntSwampDir + "/MarshPools.asset");
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = M("M_MarshWater");
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            int lilies = 0, shoreReeds = 0;
            foreach (var pv in poolVecs)
            {
                int want = Mathf.RoundToInt(pv.w * 0.8f);
                for (int i = 0; i < want; i++)
                {
                    var o = Random.insideUnitCircle * pv.w * 0.85f;
                    if (!FloorAt(pv.x + o.x, pv.z + o.y, water + 3f, out var lh, 6f) || lh.point.y > water - 0.1f) continue;
                    SP("LilyPads", new Vector3(pv.x + o.x, water + 0.04f, pv.z + o.y), Random.Range(0f, 360f), floraRoot, Random.Range(0.7f, 1.3f), Col.None);
                    lilies++;
                }
            }
            // the shallows round every shore: lilies on the water, reeds at its edge
            for (int i = 0; i < 9000 && (lilies < 190 || shoreReeds < 240); i++)
            {
                float x = Random.Range(bMin.x + 4f, bMax.x - 4f), z = Random.Range(bMin.z + 4f, bMax.z - 4f);
                if (!FloorAt(x, z, 12f, out var h, 30f) || !OnMarsh(h)) continue;
                float y = h.point.y;
                if (y < water - 0.95f || y > water + 0.3f) continue;
                if (InClearing(h.point, 9f) || !Clear(h.point, 0.6f)) continue;
                if (y < water - 0.12f) { if (lilies < 190 && Random.value < 0.6f) { SP("LilyPads", new Vector3(x, water + 0.04f, z), Random.Range(0f, 360f), floraRoot, Random.Range(0.7f, 1.3f), Col.None); lilies++; } }
                else if (shoreReeds < 240) { SP("Reeds", h.point, Random.Range(0f, 360f), floraRoot, Random.Range(0.8f, 1.35f), Col.None); shoreReeds++; }
            }

            // ---------------- the backswamp: cypress standing in the deep water between the areas (it closes every sight line
            // out, and stays under the Crocodile's flights), knees round them, thickets on the shores
            int trees = 0, bushes = 0;
            var treeSpots = new List<Vector2>();
            for (int i = 0; i < 7000 && trees < 320; i++)
            {
                float x = Random.Range(bMin.x + 3f, bMax.x - 3f), z = Random.Range(bMin.z + 3f, bMax.z - 3f);
                if (!Upland(x, z)) continue;
                float out_ = FromBanks(x, z);
                // denser near the shores (the walls of trunks you see from the islands), thinner far out
                if (Random.value > Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(4f, 30f, out_))) continue;
                if (treeSpots.Any(t => (t - new Vector2(x, z)).sqrMagnitude < 5.0f * 5.0f)) continue;
                if (!FloorAt(x, z, 20f, out var h, 40f) || !OnMarsh(h)) continue;
                if (InClearing(h.point, TreeClear)) continue;
                string kind = out_ > 22f ? new[] { "Cypress_A", "Cypress_B", "Cypress_C" }[Random.Range(0, 3)] : Random.value < 0.55f ? "Cypress_B" : "Cypress_C";
                float s = kind == "Cypress_A" ? Random.Range(0.95f, 1.3f) : Random.Range(0.9f, 1.2f);
                // the flared foot breaks the water (the bed under it is too deep to see)
                var foot = new Vector3(x, Mathf.Max(h.point.y - 0.2f, water - 0.6f), z);
                SP(kind, foot, Random.Range(0f, 360f), treeRoot, s, Col.Trunk);
                treeSpots.Add(new Vector2(x, z));
                trees++;
                if (Random.value < 0.5f)
                    SP("CypressKnees", new Vector3(x, water - 0.35f, z) + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(2.5f, 4f) * s,
                        Random.Range(0f, 360f), treeRoot, Random.Range(0.8f, 1.3f), Col.None);
            }
            for (int i = 0; i < 6000 && bushes < 150; i++)
            {
                float x = Random.Range(bMin.x + 2f, bMax.x - 2f), z = Random.Range(bMin.z + 2f, bMax.z - 2f);
                if (!regs.Any(r => r.Norm(x, z) > 0.86f && r.Norm(x, z) < 1.2f) || regs.Any(r => r.Norm(x, z) < 0.86f)) continue;
                if (TunnelDist(x, z, out float tr) < tr + 1.5f) continue;
                if (!FloorAt(x, z, 12f, out var h, 30f) || !OnMarsh(h) || h.point.y < water - 0.25f) continue;
                if (InClearing(h.point, 15f) || !Clear(h.point, 1.2f)) continue;
                SP(Random.value < 0.5f ? "SwampBush_A" : "SwampBush_B", h.point, Random.Range(0f, 360f), treeRoot, Random.Range(0.9f, 1.5f), Col.None);
                bushes++;
            }

            // ---------------- each region's own dressing and light
            var fireCol = Hex("#FF9A3C");
            var lanternCol = Hex("#FFB050");
            int torches = 0, lanterns = 0, props = 0, flora = 0, inTrees = 0;
            Light Torch(Vector3 p, Transform parent)
            {
                var torch = SP("SwampTorch", p, Random.Range(0f, 360f), parent, 1f, Col.Box, null, $"Torch{torches}");
                var flame = Find(torch, "Flame");
                var fp = flame != null ? flame.position : torch.transform.position + Vector3.up * 2f;
                AddFire(flame != null ? flame : torch.transform, 1f);
                torches++;
                return SwampLight(lightRoot, $"TorchLight{torches}", LightType.Point, fp + Vector3.up * 0.25f, fireCol, 8f, 10f, 0.9f, false, flicker: true);
            }
            void StandLantern(Vector3 p, Transform parent)
            {
                var lan = SP("Lantern", p, Random.Range(0f, 360f), parent, 1f, Col.None, null, $"Lantern{lanterns}");
                var f = Find(lan, "Flame");
                SwampLight(lightRoot, $"LanternLight{lanterns}", LightType.Point, (f != null ? f.position : p + Vector3.up * 0.15f) + Vector3.up * 0.05f,
                    lanternCol, 3f, 6.5f, 0.8f, false, flicker: true).GetComponent<LanternFlicker>().amount = 0.12f;
                lanterns++;
            }
            GameObject Prop(string kind, Vector3 p, float yaw, Transform parent, float scale = 1f, Col col = Col.Mesh, string name = null)
            {
                if (FloorAt(p.x, p.z, p.y + 4f, out var h, 12f)) p.y = h.point.y;
                var go = SwampProp(kind) != null ? SP(kind, p, yaw, parent, scale, col, null, name)
                                                 : CPlace(HSProp(kind), p, yaw, parent, scale, col == Col.Trunk ? Col.Mesh : col, false, name);
                if (go != null) props++;
                return go;
            }
            float FaceTo(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

            foreach (var r in regs)
            {
                float scale = r.capsule ? r.radius * ((r.b - r.a).magnitude + r.radius * 2f) / 2f / 300f : r.radii.x * r.radii.y / 300f;
                // a spot on the region's floor (or a ledge), clear of the keep-outs
                bool Spot(out Vector3 p, float k0, float k1, float clear, bool ledges = false, float clearing = 0f)
                {
                    p = Vector3.zero;
                    for (int tries = 0; tries < 40; tries++)
                    {
                        var q = r.RandomPoint(k0, k1);
                        if (!FloorAt(q.x, q.y, r.floor + (ledges ? 16f : 5f), out var h, ledges ? 26f : 12f) || !OnMarsh(h)) continue;
                        if (h.normal.y < 0.8f) continue;
                        if (!ledges && Mathf.Abs(h.point.y - r.floor) > 0.9f) continue;
                        if (!Clear(h.point, clear)) continue;
                        if (clearing > 0f && InClearing(h.point, clearing)) continue;
                        p = h.point;
                        return true;
                    }
                    return false;
                }

                // trees on the floor of the region, round its edge (never in the Crocodile's clearings)
                int tWant = r.kind == "mire" ? 22 : r.kind == "camp" || r.kind == "airstrip" ? 4 : Mathf.RoundToInt(5 + scale * 3f);
                for (int i = 0, n = 0; i < 400 && n < tWant; i++)
                {
                    if (!Spot(out var p, r.kind == "mire" ? 0.35f : 0.62f, 0.95f, 2.6f, clearing: TreeClear)) continue;
                    string kind = r.kind == "mire" && Random.value < 0.4f ? "Cypress_A" : Random.value < 0.5f ? "Cypress_B" : "Cypress_C";
                    float s = Random.Range(0.85f, 1.15f);
                    SP(kind, p + Vector3.down * 0.25f, Random.Range(0f, 360f), treeRoot, s, Col.Trunk);
                    if (Random.value < 0.6f) SP("CypressKnees", p + Polar(Random.Range(0f, 360f), 2.6f * s), Random.Range(0f, 360f), treeRoot, Random.Range(0.8f, 1.2f), Col.None);
                    Keep(p, 2.4f * s);
                    inTrees++; n++;
                    // a lantern hung on every few trunks
                    if (n % 4 == 1)
                    {
                        Vector3 toC = new Vector3(r.center.x - p.x, 0f, r.center.z - p.z).normalized;
                        var lan = SP("TreeLantern", p + toC * 0.95f * s + Vector3.up * Random.Range(2.6f, 3.6f), FaceTo(p, r.center), floraRoot, 1f, Col.None, null, $"TreeLantern{lanterns}");
                        var f0 = Find(lan, "Flame");
                        SwampLight(lightRoot, $"TreeLanternLight{lanterns}", LightType.Point, f0 != null ? f0.position : lan.transform.position, lanternCol, 4f, 8f, 0.85f, false, flicker: true)
                            .GetComponent<LanternFlicker>().amount = 0.12f;
                        lanterns++;
                    }
                }
                // undergrowth: reeds at the water, ferns and stumps at the edge
                for (int i = 0, n = 0; i < 800 && n < 14 + scale * 10; i++)
                {
                    if (!Spot(out var p, 0.2f, 0.97f, 0.4f, ledges: n % 4 == 0)) continue;
                    bool wet = poolVecs.Any(v => new Vector2(v.x - p.x, v.z - p.z).magnitude < v.w * 1.6f);
                    SP(wet ? "Reeds" : (Random.value < 0.6f ? "Ferns" : "Reeds"), p, Random.Range(0f, 360f), floraRoot, Random.Range(0.8f, 1.3f), Col.None);
                    flora++; n++;
                }
                for (int i = 0, n = 0; i < 200 && n < 2 + scale; i++)
                {
                    if (!Spot(out var p, 0.55f, 0.92f, 1.8f)) continue;
                    SP(Random.value < 0.5f ? "SwampStump" : "FallenLog", p, Random.Range(0f, 360f), floraRoot, Random.Range(0.8f, 1.15f), Col.Mesh);
                    Keep(p, 2f);
                    n++;
                }

                switch (r.kind)
                {
                    case "camp":
                    {
                        // the hunters' camp: tents round a burn barrel, sandbags at the trench mouths, a watchtower on the shelf
                        Vector3 c = new Vector3(r.center.x, r.floor, r.center.z);
                        var barrel = Prop("BurnBarrel", c + new Vector3(1.5f, 0, 3.5f), 0f, milRoot, 1f, Col.Mesh, "CampBarrel");
                        var bf = Find(barrel, "Flame");
                        AddFire(bf != null ? bf : barrel.transform, 1.5f);
                        SwampLight(lightRoot, "CampFireLight", LightType.Point, (bf != null ? bf.position : barrel.transform.position) + Vector3.up * 0.5f, fireCol, 9f, 12f, 0.9f, true, flicker: true);
                        Keep(barrel.transform.position, 2f);
                        foreach (var (a, d) in new[] { (60f, 0.72f), (130f, 0.7f), (205f, 0.74f) })
                        {
                            var p = c + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * r.radii.x * d, 0, Mathf.Sin(a * Mathf.Deg2Rad) * r.radii.y * d);
                            if (!Clear(p, 2.5f)) continue;
                            Prop("MilitaryTent", p, FaceTo(p, c) + 180f, milRoot, 1f, Col.Mesh);
                            Keep(p, 3.2f);
                            StandLantern(p + (c - p).normalized * 3f + Vector3.Cross(Vector3.up, (c - p).normalized) * 1.2f, milRoot);
                        }
                        foreach (var (a, d) in new[] { (330f, 0.82f), (20f, 0.85f), (290f, 0.8f) })
                        {
                            var p = c + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * r.radii.x * d, 0, Mathf.Sin(a * Mathf.Deg2Rad) * r.radii.y * d);
                            if (Clear(p, 1.2f)) { Prop("SupplyPile", p, Random.Range(0f, 360f), milRoot); Keep(p, 1.6f); }
                        }
                        // sandbags flanking each trench mouth out of camp
                        foreach (var t in tunnels.Where(t => (int)JF(t, "from") == r.id))
                        {
                            Vector3 a = JV(t, "a"), b = JV(t, "b");
                            Vector3 d = (b - a); d.y = 0; d.Normalize();
                            Vector3 side = Vector3.Cross(Vector3.up, d);
                            foreach (float s in new[] { -1f, 1f })
                                Prop("SandbagWall", a - d * 1.5f + side * s * (JF(t, "r", 3.6f) + 1.2f), FaceTo(a, b) + 90f, milRoot);
                            Torch(a - d * 1f + side * (JF(t, "r", 3.6f) + 0.4f), milRoot);
                        }
                        var knoll = (JL(L, "mounds") ?? new List<object>()).FirstOrDefault(k => JS(k, "name") == "R1_Knoll");
                        if (knoll != null)
                        {
                            var kc = JV2(knoll, "center");
                            var tp = new Vector3(kc.x, JF(knoll, "top"), kc.y);
                            var tower = Prop("WatchTower", tp, 40f, milRoot, 1f, Col.Mesh, "WatchTower");
                            var ts = HuntSearch(tower, "WatchTower_Head", "WatchTower_Lens", c + new Vector3(0f, 0f, 6f));
                            if (ts != null) { ts.sweepDegrees = 80f; ts.period = 13f; ts.trackPlayerInFights = false; }
                            Keep(tp, 3f);
                        }
                        Prop("RadioMast", c + new Vector3(-r.radii.x * 0.62f, 0, -r.radii.y * 0.55f), 20f, milRoot, 1f, Col.Box, "RadioMast");
                        var mast = GameObject.Find("RadioMast");
                        var beacon = mast != null ? Find(mast, "Beacon") : null;
                        if (beacon != null) SwampLight(lightRoot, "MastBeacon", LightType.Point, beacon.position, Hex("#FF3020"), 3f, 6f, 1.5f, false, flicker: true);
                        break;
                    }
                    case "airstrip":
                    {
                        // the runway: pierced-steel mats, some sunk or missing, lamps along both edges
                        Vector3 d = rwTo - rwFrom; float len = d.magnitude; d /= len;
                        Vector3 side = Vector3.Cross(Vector3.up, d);
                        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                        int mats = 0;
                        for (float u = 2f; u < len; u += 4f)
                        for (float v = -rwWidth * 0.5f + 1f; v < rwWidth * 0.5f; v += 2f)
                        {
                            if (Random.value < 0.14f) continue;
                            var p = rwFrom + d * u + side * v;
                            if (!FloorAt(p.x, p.z, p.y + 3f, out var h, 6f) || !OnMarsh(h)) continue;
                            CPlace(HSProp("RunwayMat"), h.point + Vector3.up * 0.02f, yaw + Random.Range(-2f, 2f), floraRoot, 1f, Col.None, false, null);
                            mats++;
                        }
                        for (float u = 4f; u < len; u += 9f)
                            foreach (float s in new[] { -1f, 1f })
                                StandLantern(rwFrom + d * u + side * s * (rwWidth * 0.5f + 1.2f), milRoot);
                        var hp = JV(air, "hangar");
                        Prop("HangarRuin", hp, JF(air, "hangarYaw"), milRoot, 1f, Col.Mesh, "Hangar");
                        Keep(hp, 8f);
                        Prop("FuelDrums", hp + new Vector3(6.5f, 0, 2f), Random.Range(0f, 360f), milRoot);
                        Prop("FuelDrums", hp + new Vector3(-1f, 0, -5.5f), Random.Range(0f, 360f), milRoot, 0.9f);
                        Torch(hp + new Vector3(5f, 0, -1.5f), milRoot);
                        Torch(park + new Vector3(-4f, 0f, 3f), milRoot);
                        // floodlights on the berm and the cliff, aimed at the runway
                        foreach (var (fp, aim) in new[] { (new Vector3(-6f, 0f, 61f), new Vector3(0f, 0f, 50f)), (new Vector3(30f, 0f, 36f), new Vector3(18f, 0f, 50f)) })
                        {
                            var go = Prop("Floodlight", fp, FaceTo(fp, aim), milRoot, 1f, Col.Box);
                            if (go == null) continue;
                            var l0 = Find(go, "Lamp0");
                            Vector3 mid = l0 != null ? l0.position : go.transform.position + Vector3.up * 5f;
                            var l = SwampLight(lightRoot, "FloodLight", LightType.Spot, mid, Hex("#FFEBC8"), 30f, 34f, 0.5f, true, 62f, 40f);
                            l.transform.rotation = Quaternion.LookRotation((aim - mid).normalized, Vector3.up);
                            Keep(fp, 2f);
                        }
                        break;
                    }
                    case "mire":
                    {
                        for (int i = 0, n = 0; i < 200 && n < 3; i++)
                        {
                            if (!Spot(out var p, 0.5f, 0.9f, 2f, clearing: SnagClear)) continue;
                            Prop("DeadTree_A", p, Random.Range(0f, 360f), treeRoot, Random.Range(0.85f, 1.1f), Col.Trunk);
                            Keep(p, 1.5f);
                            n++;
                        }
                        for (int i = 0, n = 0; i < 200 && n < 4; i++)
                        {
                            if (!Spot(out var p, 0.3f, 0.9f, 1f)) continue;
                            StandLantern(p, floraRoot);
                            n++;
                        }
                        break;
                    }
                    case "garrison":
                    {
                        // broken walls and the garrison's kit, a searchlight on the rampart sweeping the ruins
                        for (int i = 0, n = 0; i < 300 && n < 7; i++)
                        {
                            if (!Spot(out var p, 0.45f, 0.92f, 2.5f)) continue;
                            Prop(n % 2 == 0 ? "RuinWall_A" : "RuinWall_B", p, Random.Range(0f, 360f), milRoot);
                            Keep(p, 2.8f); n++;
                        }
                        for (int i = 0, n = 0; i < 300 && n < 5; i++)
                        {
                            if (!Spot(out var p, 0.5f, 0.95f, 1.5f)) continue;
                            Prop(n % 3 == 0 ? "SandbagWall" : "Hedgehog", p, Random.Range(0f, 360f), milRoot);
                            Keep(p, 1.8f); n++;
                        }
                        for (int i = 0, n = 0; i < 200 && n < 2; i++)
                        {
                            if (!Spot(out var p, 0.55f, 0.9f, 2f)) continue;
                            var br = Prop("BurnBarrel", p, Random.Range(0f, 360f), milRoot);
                            var f = Find(br, "Flame");
                            AddFire(f != null ? f : br.transform, 1.5f);
                            SwampLight(lightRoot, "BarrelLight", LightType.Point, (f != null ? f.position : p) + Vector3.up * 0.5f, fireCol, 6f, 8f, 0.8f, false, flicker: true);
                            Keep(p, 1.8f); n++;
                        }
                        for (int i = 0, n = 0; i < 200 && n < 3; i++)
                        {
                            if (!Spot(out var p, 0.3f, 0.85f, 1.2f)) continue;
                            Torch(p, milRoot); Keep(p, 1.2f); n++;
                        }
                        var ramp = rocks.FirstOrDefault(k => JS(k, "name") == "R4_Rampart");
                        if (ramp != null)
                        {
                            Vector3 mn = JV(ramp, "min"), mx = JV(ramp, "max");
                            var sp = new Vector3(mn.x + 3f, mx.y + 2f, (mn.z + mx.z) * 0.5f);
                            var search = Prop("Searchlight", sp, 0f, milRoot, 1.2f, Col.Mesh, "Searchlight");
                            var sl = HuntSearch(search, "Searchlight_Head", "Searchlight_Lens", r.rest);
                            if (sl != null) { sl.sweepDegrees = 70f; sl.period = 12f; }
                        }
                        break;
                    }
                    case "causeway":
                    {
                        // the wreck on the island, snags standing in the lake, a duckboard walk out to the stones
                        var wr = JD(L, "wreck");
                        if (wr != null)
                        {
                            var wp = JV(wr, "pos");
                            Prop("PlaneWreck", wp, JF(wr, "yaw"), milRoot, 1f, Col.Mesh, "PlaneWreck");
                            StandLantern(wp + new Vector3(2.4f, 0f, -1.6f), milRoot);
                        }
                        foreach (var pv in poolVecs.Where(v => r.Norm(v.x, v.z) < 1f && v.w > 6f))
                            for (int i = 0; i < 4; i++)
                            {
                                var o = Polar(i * 90f + Random.Range(-20f, 20f), pv.w * Random.Range(0.55f, 0.85f));
                                var p = new Vector3(pv.x + o.x, pv.y, pv.z + o.z);
                                if (Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out var hh, 12f, 1, QueryTriggerInteraction.Ignore)) p.y = hh.point.y;
                                if (InClearing(p, SnagClear)) continue;
                                CPlace(HSProp(i % 2 == 0 ? "DeadTree_A" : "DeadTree_B"), p, Random.Range(0f, 360f), treeRoot, Random.Range(0.8f, 1.05f), Col.Mesh, false, null);
                                props++;
                            }
                        for (int i = 0, n = 0; i < 200 && n < 4; i++)
                        {
                            if (!Spot(out var p, 0.3f, 0.9f, 1.2f)) continue;
                            StandLantern(p, floraRoot); n++;
                        }
                        // a torch at the clearing's edge, out of the Crocodile's roll
                        Torch(new Vector3(r.rest.x - 11f, r.floor, r.rest.z + 9f), milRoot);
                        break;
                    }
                    case "rookery":
                    {
                        // the herons' rookery: nests on the great banyan's stand and on snags round the hammock
                        foreach (var st in stands.Where(st => st.kind == "Banyan_Great"))
                        {
                            var right = Vector3.Cross(Vector3.up, st.n);
                            foreach (var o in new[] { right * 1.3f - st.n * 1.2f, -right * 1.4f - st.n * 0.4f })
                                CPlace(HSProp("HeronNest"), st.p + o, Random.Range(0f, 360f), floraRoot, 1.1f, Col.None, false, "StandNest");
                        }
                        for (int i = 0, n = 0; i < 200 && n < 3; i++)
                        {
                            if (!Spot(out var p, 0.4f, 0.9f, 2f, ledges: true, clearing: SnagClear)) continue;
                            var snag = Prop(n % 2 == 0 ? "DeadTree_A" : "DeadTree_B", p, Random.Range(0f, 360f), treeRoot, Random.Range(0.85f, 1.05f), Col.Mesh);
                            var tip = snag.GetComponentsInChildren<Renderer>().Select(rr => rr.bounds.max.y).Max();
                            CPlace(HSProp("HeronNest"), new Vector3(p.x, tip - 1.6f, p.z), Random.Range(0f, 360f), floraRoot, 0.9f, Col.None, false, null);
                            Keep(p, 1.5f); n++;
                        }
                        StandLantern(new Vector3(r.rest.x - 3f, r.floor, r.rest.z - 4f), floraRoot);
                        break;
                    }
                }
            }

            // ---------------- creatures
            int creatures = 0;
            foreach (var cr in JL(L, "creatures") ?? new List<object>())
            {
                string k = JS(cr, "kind");
                Vector3 p = JV(cr, "pos");
                if (FloorAt(p.x, p.z, p.y + 6f, out var h, 14f)) p.y = Mathf.Max(h.point.y, water - 0.3f);
                if (PlaceSwampCreature(k, p, lifeRoot, creatures) != null) creatures++;
            }

            // ---------------- ground mist in every region, the post stack
            foreach (var r in regs)
            {
                if (!regionGround.TryGetValue(r.id, out var col)) continue;
                var gfGo = new GameObject($"GroundFog_A{r.id}");
                gfGo.transform.SetParent(lightRoot);
                var gf = gfGo.AddComponent<GroundFog>();
                gf.center = new Vector3(r.center.x, 0f, r.center.z);
                float ext = r.capsule ? (r.b - r.a).magnitude * 0.5f + r.radius : Mathf.Max(r.radii.x, r.radii.y);
                gf.size = ext * 2f + 4f;
                gf.resolution = Mathf.Clamp(Mathf.RoundToInt(gf.size * 1.1f), 40, 80);
                gf.bottom = 0.06f; gf.top = r.kind == "mire" ? 1.6f : 1.2f; gf.layers = r.kind == "mire" ? 12 : 9;
                gf.ground = col;
                gf.material = M("M_GroundFog");
            }
            var volGo = new GameObject("PostProcess");
            volGo.transform.SetParent(lightRoot);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = BuildHuntSwampPostProfile();
            volGo.AddComponent<PSXGlobals>();
            volGo.AddComponent<ShadowRange>().distance = 70f;

            // ---------------- the hunt: regions, trenches, the director; the airstrip for the first meeting; player at camp
            var campD = JD(L, "camp");
            Vector3 spawn = campD != null ? JV(campD, "spawn") : new Vector3(0, 4, -5);
            if (FloorAt(spawn.x, spawn.z, spawn.y + 3f, out var sh, 8f)) spawn.y = sh.point.y;
            var rig = BuildCommon(sysRoot, envRoot, actorRoot, spawn, campD != null ? JF(campD, "spawnYaw") : 0f, false, "Crocodile");
            // a faint fill riding with the camera: the marches are lit by lanterns, and between them you'd lose yourself
            var camGo = GameObject.FindWithTag("MainCamera");
            if (camGo != null)
            {
                var fillGo = new GameObject("ViewFill");
                fillGo.transform.SetParent(camGo.transform, false);
                fillGo.transform.localPosition = new Vector3(0.4f, 0.9f, 1.4f);
                var vl = fillGo.AddComponent<Light>();
                vl.type = LightType.Point; vl.color = new Color(0.8f, 0.92f, 0.82f); vl.intensity = 8f; vl.range = 10f; vl.shadows = LightShadows.None;
                fillGo.AddComponent<UniversalAdditionalLightData>();
            }
            rig.hud.titleKicker = "Hunt · The Crocodile";
            rig.hud.titleMain = "DROWNED";
            rig.hud.titleSub = "MARCHES";

            var mapGo = new GameObject("HuntMap");
            mapGo.transform.SetParent(sysRoot);
            var map = mapGo.AddComponent<HuntMap>();
            foreach (var r in regs)
            {
                // open air: the regions are columns, so height barely counts in the map's region test
                var reg = new HuntMap.Region { id = r.id, name = r.name, floor = r.floor, bossOk = r.boss, rest = r.rest };
                if (r.capsule)
                {
                    reg.capsule = true;
                    reg.capA = new Vector3(r.a.x, r.floor + 1.5f, r.a.z); reg.capB = new Vector3(r.b.x, r.floor + 1.5f, r.b.z); reg.capRadius = r.radius;
                    reg.center = (reg.capA + reg.capB) * 0.5f;
                    reg.radii = new Vector3(r.radius, 40f, r.radius);
                }
                else
                {
                    reg.center = new Vector3(r.center.x, r.floor + 1.5f, r.center.z);
                    reg.radii = new Vector3(r.radii.x, 40f, r.radii.y);
                }
                reg.fightRadius = Mathf.Clamp(r.MinRadius * 0.75f, 10f, 16f);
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
            director.bossName = "Crocodile";
            director.quarryTitle = "The Crocodile";
            director.quarryPronoun = "It";
            director.whereNote = "in the marches";
            director.firstRegion = (int)JF(air, "region", 2);
            director.engageRange = 28f;
            director.closeRange = 13f;
            director.encounter.huntMode = true;
            var arena = rig.sys.GetComponent<BossArena>();
            arena.huntMode = true;
            EditorUtility.SetDirty(director.encounter); EditorUtility.SetDirty(arena);

            // the airstrip markers for the departure cinematic, from the layout
            foreach (var old in Object.FindObjectsByType<CrocodileAirstrip>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(old.gameObject);
            var stripGo = new GameObject("CrocodileAirstrip");
            stripGo.transform.SetParent(actorRoot, false);
            var strip = stripGo.AddComponent<CrocodileAirstrip>();
            Vector3 Grounded(Vector3 p) => FloorAt(p.x, p.z, p.y + 4f, out var h, 10f) ? h.point : p;
            strip.park = Marker(stripGo.transform, "Park", Grounded(park), JF(air, "parkYaw"));
            strip.lineUp = Marker(stripGo.transform, "LineUp", Grounded(lineUp), JF(air, "runwayYaw"));
            strip.rollDistance = JF(air, "roll", 9f);
            strip.liftOffSpeed = 14f;
            strip.firstTurnRadius = 8.5f;
            strip.climbAltitude = 26f;
            strip.passAltitude = 9f;
            EditorUtility.SetDirty(strip);
            var startRest = map.Get(director.firstRegion).rest;
            foreach (var b in Object.FindObjectsByType<CrocodileBoss>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                b.arenaCenter = startRest;
                EditorUtility.SetDirty(b);
            }

            EditorSceneManager.SaveScene(scene, HuntSwampScenePath);
            RegisterBuildScenes();
            return $"Hunt map built: {regs.Count} areas, {tunnels.Count} trails ({spans} boardwalk spans), {climbs} climbs, {bounces} bog-bloats, {decks} stilt decks, " +
                   $"{poolVecs.Count} pools ({lilies} lilies, {shoreReeds} shore reeds), {creatures} creatures; {trees} backswamp trees, {inTrees} region trees, {bushes} thickets, {flora} reeds/ferns, " +
                   $"{props} props, {torches} torches, {lanterns} lanterns";
        }

        /// <summary>Turns a searchlight prop's head into a sweeping beam (as the garrison does).</summary>
        static Searchlight HuntSearch(GameObject go, string headName, string lensName, Vector3 aim)
        {
            if (go == null) return null;
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var head = Find(go, headName);
            var lens = Find(go, lensName);
            if (head == null) return null;
            var pivot = new GameObject("HeadAim").transform;
            pivot.SetParent(head.parent, false);
            pivot.position = head.position;
            pivot.rotation = Quaternion.LookRotation(lens != null ? (lens.position - head.position).normalized : go.transform.forward, Vector3.up);
            head.SetParent(pivot, true);
            pivot.rotation = Quaternion.LookRotation((aim - pivot.position).normalized, Vector3.up);
            var l = SwampLight(pivot, "SearchBeam", LightType.Spot, pivot.position + pivot.forward * 0.55f, Hex("#EEF4FF"), 70f, 50f, 1.15f, false, 13f, 6f);
            l.transform.rotation = pivot.rotation;
            l.transform.SetParent(pivot, true);
            var sl = go.AddComponent<Searchlight>();
            sl.head = pivot; sl.target = aim;
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            return sl;
        }

        /// <summary>A creature from build_hunt_swamp_props.py with its mind (Enemies/Creatures), a hurtbox, and (if it fights) a lock-on point.</summary>
        static GameObject PlaceSwampCreature(string kind, Vector3 p, Transform parent, int index)
        {
            var prefab = HSProp(kind);
            if (prefab == null) { Debug.LogWarning($"[Hunt] no model for {kind}"); return null; }
            var root = new GameObject($"{kind}_{index}");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one * (kind == "Reedhog" ? 1.1f : 1f);
            foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;

            Creature c = kind switch
            {
                "Mudskipper" => root.AddComponent<Mudskipper>(),
                "Bloodfly" => root.AddComponent<Bloodfly>(),
                "Stiltwader" => root.AddComponent<Stiltwader>(),
                _ => root.AddComponent<Reedhog>(),
            };
            c.model = model.transform;
            var hb = new GameObject("Hurtbox") { layer = LayerHurtbox };
            hb.transform.SetParent(model.transform, false);
            var cap = hb.AddComponent<CapsuleCollider>();
            cap.isTrigger = true;
            switch (kind)
            {
                case "Mudskipper":
                    cap.direction = 2; cap.center = new Vector3(0, 0.28f, 0.05f); cap.height = 1.4f; cap.radius = 0.3f;
                    c.displayName = "Mudskipper"; c.maxHealth = 110f; c.maxPoise = 35f; c.wanderRadius = 3.5f; c.leash = 11f;
                    c.hurtSound = Audio.Sfx.ImpactFlesh; c.hurtFx = FXType.BloodSpray;
                    break;
                case "Bloodfly":
                    cap.direction = 2; cap.center = new Vector3(0, 0f, -0.25f); cap.height = 1.1f; cap.radius = 0.24f;
                    c.displayName = "Bloodfly"; c.maxHealth = 55f; c.maxPoise = 18f; c.wanderRadius = 4f; c.leash = 13f;
                    c.hurtSound = Audio.Sfx.ImpactFlesh; c.hurtFx = FXType.BloodSpray;
                    break;
                case "Stiltwader":
                    cap.center = new Vector3(0, 1.05f, 0); cap.height = 1.3f; cap.radius = 0.3f;
                    c.displayName = "Stiltwader"; c.maxHealth = 60f; c.maxPoise = 15f; c.wanderRadius = 4f; c.leash = 16f;
                    c.hurtSound = Audio.Sfx.ImpactFlesh; c.hurtFx = FXType.LeafFlutter; c.temper = Creature.Temper.Skittish;
                    c.respawnDelay = 40f;
                    break;
                default:
                    cap.direction = 2; cap.center = new Vector3(0, 0.5f, -0.05f); cap.height = 1.35f; cap.radius = 0.36f;
                    c.displayName = "Reedhog"; c.maxHealth = 120f; c.maxPoise = 40f; c.wanderRadius = 4f; c.leash = 14f;
                    c.hurtSound = Audio.Sfx.ImpactFlesh; c.hurtFx = FXType.BloodSpray; c.temper = Creature.Temper.Skittish;
                    break;
            }
            hb.AddComponent<Hurtbox>();
            if (kind == "Mudskipper" || kind == "Bloodfly")      // the neutrals can be struck, but not locked on to
            {
                var lp = new GameObject("LockPoint").transform;
                lp.SetParent(model.transform, false);
                lp.localPosition = kind == "Bloodfly" ? Vector3.zero : new Vector3(0, 0.35f, 0);
                var tg = root.AddComponent<Targetable>();
                tg.lockPoint = lp; tg.lockRadius = 0.4f; tg.displayName = c.displayName;
            }
            return root;
        }

        /// <summary>The garrison's grade with a longer haze (the marches are bigger than the garrison's field).</summary>
        static VolumeProfile BuildHuntSwampPostProfile()
        {
            string path = Root + "/Settings/HuntSwampPostProfile.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            T Add<T>() where T : VolumeComponent
            {
                var c = profile.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            var tone = Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>(); bloom.threshold.Override(0.8f); bloom.intensity.Override(0.95f); bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(0.92f, 1f, 0.88f));
            var ca = Add<ColorAdjustments>(); ca.postExposure.Override(0.95f); ca.contrast.Override(14f); ca.saturation.Override(-8f);
            ca.colorFilter.Override(new Color(0.93f, 1f, 0.93f));
            var smh = Add<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.9f, 1.08f, 0.96f, 0f));
            smh.midtones.Override(new Vector4(0.96f, 1.02f, 0.98f, 0f));
            smh.highlights.Override(new Vector4(1.05f, 1.0f, 0.95f, 0f));
            var wb = Add<WhiteBalance>(); wb.temperature.Override(-6f); wb.tint.Override(-14f);
            var vig = Add<Vignette>(); vig.intensity.Override(0.44f); vig.smoothness.Override(0.45f); vig.color.Override(new Color(0.01f, 0.03f, 0.015f));
            var grain = Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Medium2); grain.intensity.Override(0.3f); grain.response.Override(0.7f);
            var vf = Add<VolumetricFog>();
            vf.enabled.Override(true);
            vf.density.Override(0.016f);
            vf.baseHeight.Override(-3f);
            vf.heightFalloff.Override(0.12f);
            vf.maxDistance.Override(110f);
            vf.steps.Override(28);
            vf.anisotropy.Override(0.45f);
            vf.noiseScale.Override(0.07f);
            vf.noiseStrength.Override(0.6f);
            vf.wind.Override(new Vector3(0.3f, 0.03f, 0.12f));
            vf.albedo.Override(new Color(0.72f, 0.92f, 0.74f));
            vf.ambient.Override(new Color(0.02f, 0.034f, 0.024f));
            vf.mainLightScatter.Override(0.22f);
            vf.localLightScatter.Override(0.7f);
            vf.groundClear.Override(0.6f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
