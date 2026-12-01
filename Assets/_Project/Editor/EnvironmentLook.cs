using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GrowingUp.EditorTools
{
    /// <summary>
    /// Realistic look for the ground, river, logs and rocks (textures from Tools/env_textures.py):
    ///  - Ground: a gently uneven mesh (mounds and dips only away from the path, house, river and the
    ///    interaction spots, which stay flat), a large-scale colour map (worn soil along the path blending into
    ///    mossy, leafy forest floor, damp soil by the river) and a tiled forest-floor detail (soil, moss, leaves,
    ///    small stones, twigs) with a normal map. Everything in World/Forest is set onto the new surface.
    ///  - River: natural, see-through water colours over a pebbly riverbed; muddy banks.
    ///  - Logs: the trees' own bark with moss patches and a normal map.
    ///  - Rocks: stone texture (cracks, lichen, moss on top); forest rocks matte, river rocks darker and wet.
    /// Updates the existing shared materials in place; run "Growing Up/Environment/Apply realistic look" again
    /// after changing the textures.
    /// </summary>
    public static class EnvironmentLook
    {
        const string Tex = "Assets/_Project/Textures/Environment/";
        const string Mat = "Assets/_Project/Materials/";
        const string GroundMeshPath = "Assets/_Project/Meshes/Ground_Uneven.asset";
        const float X0 = -25f, X1 = 25f, Z0 = -18f, Z1 = 46f; // the ground plane's extent (world)

        [MenuItem("Growing Up/Environment/Apply realistic look")]
        public static void Apply()
        {
            ImportTextures();
            Materials();
            Ground();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[EnvironmentLook] Applied.");
        }

        static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n + ".png");

        static void ImportTextures()
        {
            AssetDatabase.Refresh();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Tex.TrimEnd('/') }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                bool normal = p.EndsWith("_N.png");
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture = !normal;
                ti.mipmapEnabled = true;
                ti.wrapMode = p.Contains("Macro") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.maxTextureSize = 1024;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.anisoLevel = 8;
                ti.SaveAndReimport();
            }
        }

        static Material Load(string name, bool create = false)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Mat + name + ".mat");
            if (m == null && create) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, Mat + name + ".mat"); }
            return m;
        }

        static void Lit(Material m, string albedo, string normal, float bump, float smooth, Vector2 tiling, Color tint)
        {
            if (m == null) return;
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseMap", albedo != null ? T(albedo) : null);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetTexture("_BumpMap", normal != null ? T(normal) : null);
            m.SetFloat("_BumpScale", bump);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_SpecularHighlights", smooth > 0.3f ? 1f : 0f);
            m.SetFloat("_EnvironmentReflections", 1f);
            BaseShaderGUI.SetMaterialKeywords(m);
            EditorUtility.SetDirty(m);
        }

        static void Materials()
        {
            // rocks: forest matte and rough; river rocks darker and wet
            Lit(Load("M_RockHD"), "T_Stone", "T_Stone_N", 1.0f, 0.1f, Vector2.one, Color.white);
            Lit(Load("M_RockMossy"), "T_Stone_Mossy", "T_Stone_N", 1.0f, 0.08f, Vector2.one, Color.white);
            var wet = Load("M_RockWet", true); var wetMossy = Load("M_RockWetMossy", true);
            Lit(wet, "T_Stone", "T_Stone_N", 0.8f, 0.62f, Vector2.one, new Color(0.72f, 0.72f, 0.7f));
            Lit(wetMossy, "T_Stone_Mossy", "T_Stone_N", 0.8f, 0.5f, Vector2.one, new Color(0.75f, 0.76f, 0.72f));
            var river = GameObject.Find("World/River");
            if (river != null)
                foreach (var r in river.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var ms = r.sharedMaterials; bool changed = false;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        if (ms[i] != null && ms[i].name == "M_RockHD") { ms[i] = wet; changed = true; }
                        else if (ms[i] != null && ms[i].name == "M_RockMossy") { ms[i] = wetMossy; changed = true; }
                    }
                    if (changed) r.sharedMaterials = ms;
                }

            // logs: the trees' bark with moss patches
            var bark = Load("M_BarkHD");
            if (bark != null)
            {
                Vector2 tiling = bark.GetTextureScale("_BaseMap");
                Lit(bark, "T_Bark_Mossy", "T_Bark_N", 1.0f, 0.05f, tiling, Color.white);
            }

            // river: riverbed and banks sized to their objects, natural see-through water
            var bed = GameObject.Find("World/River/RiverBed");
            if (bed != null) Lit(Load("M_RiverBed"), "T_RiverBed", "T_RiverBed_N", 1.0f, 0.35f, new Vector2(bed.transform.lossyScale.x, bed.transform.lossyScale.z), Color.white);
            var bank = GameObject.Find("World/River/Bank_Near");
            if (bank != null) Lit(Load("M_RiverBank"), "T_BankMud", "T_BankMud_N", 1.0f, 0.3f, new Vector2(bank.transform.lossyScale.x, bank.transform.lossyScale.z), Color.white);
            var water = Load("M_RiverWater");
            if (water != null)
            {
                water.SetColor("_ShallowColor", new Color(0.30f, 0.36f, 0.31f, 0.38f));
                water.SetColor("_DeepColor", new Color(0.10f, 0.15f, 0.14f, 0.74f));
                water.SetColor("_SkyColor", new Color(0.60f, 0.66f, 0.68f, 1f));
                water.SetColor("_FoamColor", new Color(0.74f, 0.77f, 0.75f, 1f));
                water.SetFloat("_RippleStrength", 0.55f);
                water.SetFloat("_SpecStrength", 1.1f);
                water.SetFloat("_FoamWidth", 0.035f);
                EditorUtility.SetDirty(water);
            }
            var foamRing = Load("M_FoamRing"); // the soft foam around the stepping stones, not a bright white ring
            if (foamRing != null) { foamRing.SetColor("_FoamColor", new Color(0.8f, 0.82f, 0.8f, 0.4f)); EditorUtility.SetDirty(foamRing); }

            // ground: large-scale colour map + tiled forest-floor detail (URP detail map, x2 multiply)
            var g = Load("M_Ground");
            if (g != null)
            {
                var macro = MacroMap();
                Lit(g, null, null, 1f, 0.06f, Vector2.one, Color.white);
                g.SetTexture("_BaseMap", macro);
                g.SetTexture("_DetailAlbedoMap", T("T_ForestFloor_Detail"));
                g.SetTexture("_DetailNormalMap", T("T_ForestFloor_Detail_N"));
                g.SetTextureScale("_DetailAlbedoMap", new Vector2((X1 - X0) / 2f, (Z1 - Z0) / 2f)); // 2 m per repeat
                g.SetFloat("_DetailAlbedoMapScale", 1f);
                g.SetFloat("_DetailNormalMapScale", 1f);
                g.SetTexture("_DetailMask", null);
                BaseShaderGUI.SetMaterialKeywords(g);
                g.EnableKeyword("_DETAIL_MULX2");
                EditorUtility.SetDirty(g);
            }
        }

        // ================================================================ ground
        static float Smooth(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3 - 2 * t); }

        static float Noise(float x, float z, float s, float ox) => Mathf.PerlinNoise(x / s + ox, z / s + ox * 0.7f);

        /// 0 where the ground must stay flat (path, house, river, interaction spots), 1 in the open forest.
        static float Freedom(Vector3 p)
        {
            float f = Smooth(1.6f, 3.6f, WorldBuilder.DistToPath(p));
            float free = 0f;
            for (int k = 0; k <= 4; k++) // a ramp over ~2 m around the house, the river and the stations
            {
                float m = k * 0.5f;
                if (!WorldBuilder.InHouseArea(p, 0.6f + m) && !WorldBuilder.InRiver(p, 0.8f + m) && !WorldBuilder.InStation(p, 0.6f + m)) free += 0.2f;
            }
            return f * free;
        }

        public static float Height(float x, float z)
        {
            float n = 0.24f * (Noise(x, z, 7f, 11.3f) - 0.45f) + 0.08f * (Noise(x, z, 2.4f, 3.1f) - 0.5f) + 0.025f * (Noise(x, z, 0.9f, 7.7f) - 0.5f);
            return n * Freedom(new Vector3(x, 0f, z));
        }

        static void Ground()
        {
            var ground = GameObject.Find("Ground");
            if (ground == null) { Debug.LogError("[EnvironmentLook] No Ground."); return; }
            var tr = ground.transform;
            var oldMesh = ground.GetComponent<MeshFilter>().sharedMesh;
            bool alreadyUneven = oldMesh != null && oldMesh.name == "Ground_Uneven"; // re-run: don't lift the forest twice
            const float step = 1f;
            int nx = Mathf.RoundToInt((X1 - X0) / step) + 1, nz = Mathf.RoundToInt((Z1 - Z0) / step) + 1;
            var v = new Vector3[nx * nz]; var uv = new Vector2[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = X0 + i * step, z = Z0 + j * step;
                    v[j * nx + i] = tr.InverseTransformPoint(new Vector3(x, Height(x, z), z));
                    uv[j * nx + i] = new Vector2((x - X0) / (X1 - X0), (z - Z0) / (Z1 - Z0));
                }
            var tris = new int[(nx - 1) * (nz - 1) * 6]; int t = 0;
            for (int j = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b; tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(GroundMeshPath);
            if (mesh == null) { mesh = new Mesh { name = "Ground_Uneven" }; AssetDatabase.CreateAsset(mesh, GroundMeshPath); }
            mesh.Clear();
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
            EditorUtility.SetDirty(mesh);
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mc = ground.GetComponent<MeshCollider>();
            if (mc != null) { mc.sharedMesh = null; mc.sharedMesh = mesh; }

            // the forest scatter sits on the new surface (offsets kept, e.g. rocks slightly sunk in)
            int moved = 0;
            var forest = GameObject.Find("World/Forest");
            if (forest != null && !alreadyUneven)
                foreach (Transform group in forest.transform)
                    foreach (Transform o in group)
                    {
                        float h = Height(o.position.x, o.position.z);
                        if (Mathf.Abs(h) < 0.001f) continue;
                        o.position += Vector3.up * h; moved++;
                    }
            Debug.Log("[EnvironmentLook] Ground: " + (nx - 1) * (nz - 1) * 2 + " triangles; " + moved + " forest objects set onto it.");
        }

        /// The large-scale ground colour (one texture over the whole ground): worn soil along the path, mossy and
        /// leafy forest floor, damp dark soil along the river banks, soft variation everywhere.
        static Texture2D MacroMap()
        {
            const int W = 1024, H = 1024;
            string path = Tex + "T_Ground_Macro.png";
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var px = new Color[W * H];
            Color moss = new Color(0.40f, 0.45f, 0.28f), litter = new Color(0.47f, 0.39f, 0.28f), soil = new Color(0.50f, 0.40f, 0.30f), damp = new Color(0.33f, 0.29f, 0.23f);
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    float x = Mathf.Lerp(X0, X1, (i + 0.5f) / W), z = Mathf.Lerp(Z0, Z1, (j + 0.5f) / H);
                    var p = new Vector3(x, 0f, z);
                    float leafy = Smooth(0.35f, 0.7f, Noise(x, z, 4.5f, 21.7f) * 0.8f + Noise(x, z, 1.3f, 5.5f) * 0.3f);
                    Color c = Color.Lerp(moss, litter, leafy);
                    c *= 0.9f + 0.2f * Noise(x, z, 9f, 2.2f);
                    float d = WorldBuilder.DistToPath(p);
                    float worn = 1f - Smooth(0.45f, 1.6f + 0.6f * Noise(x, z, 1.1f, 9.9f), d); // trampled soil fading into the forest floor
                    c = Color.Lerp(c, soil, worn * 0.85f);
                    float riverD = Mathf.Abs(z - WorldBuilder.RiverZ) - WorldBuilder.RiverHalfWidth;
                    c = Color.Lerp(c, damp, (1f - Smooth(0.1f, 1.8f, riverD)) * 0.8f);
                    if (WorldBuilder.InHouseArea(p, 0.8f)) c = Color.Lerp(c, soil, 0.35f);
                    px[j * W + i] = c;
                }
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.sRGBTexture = true; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 1024; ti.mipmapEnabled = true;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
