using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GrowingUp.EditorTools
{
    /// <summary>
    /// Replaces the primitive house with the log cabin models (menu Growing Up/Build Cabins):
    ///  - "Cabin (child)"     = Assets/log_cabin.glb: warm, lit windows. Seen by the CHILD.
    ///  - "Cabin (old, adult)"= Assets/log_cabin_old.glb: the same cabin weathered, rotten, overgrown with ivy.
    ///    Seen by the ADULT. Its weathered materials didn't survive the glTF export (they came in white), so
    ///    they are rebuilt here from the cosy cabin's colours: greyer, darker, a little mossy, dirty windows.
    /// The two are switched by an AgeGate on World/House (perception: the child's magic made the old house
    /// look new and cosy). Both are scaled x4 (door 1.0 x 2.0 m) and stand on the ground, the door at the top of
    /// the porch stairs (step colliders so the adult can climb up); the whole house is moved back so the stairs
    /// end just behind the child's start point. The models' own door panel and
    /// handle are moved onto the DoorHinge so they swing (intro slam, ending creak). The primitive house
    /// parts are switched off; one box collider stands in for the cabin walls.
    /// </summary>
    public static class CabinBuilder
    {
        const string NewPath = "Assets/log_cabin.glb";
        const string OldPath = "Assets/log_cabin_old.glb";
        const string MatDir = "Assets/_Project/Materials/OldCabin";
        const float Scale = 4f;
        // where the bottom-centre of the models' door panel (front face) goes: the front of the working door
        static readonly Vector3 DoorWorld = new Vector3(0f, 0f, -1.61f);
        // the door sill is this high above the cabin's ground in the model (top of the porch stairs)
        const float DoorAboveGround = 0.254f;
        static readonly string[] Steps = { "Box058", "Box059", "Box060", "Box061" };

        [MenuItem("Growing Up/Build Cabins")]
        public static void Build()
        {
            var house = GameObject.Find("World/House");
            var hinge = house != null ? house.transform.Find("DoorHinge") : null;
            if (house == null || hinge == null) { Debug.LogError("[Cabins] World/House/DoorHinge not found."); return; }

            // clean previous build; work with the house at the origin (it is moved back at the end)
            foreach (var n in new[] { "Cabin (child)", "Cabin (old, adult)", "CabinCollider", "InteriorFloor", "StairColliders" })
            { var t = house.transform.Find(n); if (t != null) Object.DestroyImmediate(t.gameObject); }
            foreach (var n in new[] { "DoorModel (child)", "DoorModel (old)" })
            { var t = hinge.Find(n); if (t != null) Object.DestroyImmediate(t.gameObject); }
            house.transform.position = Vector3.zero;
            RestoreHidden();

            float hingeAngle = hinge.localEulerAngles.y;
            hinge.localRotation = Quaternion.identity; // closed while parts are attached

            // primitive house off (kept for reference; rebuilt by HouseBuilder if needed)
            foreach (var n in new[] { "Shell", "Roof", "Windows", "Weathering", "RainBarrel", "BrokenBoard" })
            { var t = house.transform.Find(n); if (t != null) t.gameObject.SetActive(false); }

            // ---- cosy cabin (child): standing on the ground, door at the top of its porch stairs
            var cosy = Place(NewPath, house.transform, "Cabin (child)", "Box056");
            var fbx = cosy.transform.GetChild(0);
            WarmWindows(cosy);
            Bounds pb = cosy.transform.Find(fbx.name + "/RootNode/Box056").GetComponentInChildren<Renderer>().bounds;
            Bounds stairs = StairBounds(cosy.transform);
            // the hinge goes to the bottom-left edge of the model's door panel (before the panel is attached to it)
            hinge.position = new Vector3(pb.min.x, pb.min.y, hinge.position.z);
            var doorChild = new GameObject("DoorModel (child)").transform; doorChild.SetParent(hinge, false);
            MoveTo(cosy.transform, "Box056", doorChild); MoveTo(cosy.transform, "Box057", doorChild);

            // ---- old cabin (adult)
            var old = Place(OldPath, house.transform, "Cabin (old, adult)", "Old_Box056_yellowwood_0");
            // the file also holds an unweathered copy lying on its side: remove it
            var dup = old.transform.Find(fbx.name); if (dup != null) Object.DestroyImmediate(dup.gameObject);
            Weather(old, cosy); // before the door parts leave the cabin
            var doorOld = new GameObject("DoorModel (old)").transform; doorOld.SetParent(hinge, false);
            MoveTo(old.transform, "Old_Box056", doorOld); MoveTo(old.transform, "Old_Box057", doorOld);
            // fallen boards on the ground (in the file they sit below the cabin's ground)
            foreach (Transform t in old.transform)
                if (t.name.StartsWith("Old_Fallen_Board"))
                {
                    var r = t.GetComponent<Renderer>();
                    if (r != null) t.position += Vector3.up * (0.02f - r.bounds.min.y);
                }

            // ---- the working door: collider and handle fitted to the model's door (1.0 x 2.0 m)
            var procDoor = hinge.Find("Door");
            if (procDoor != null)
            {
                procDoor.position = new Vector3(pb.center.x, pb.center.y, procDoor.position.z);
                procDoor.localScale = new Vector3(pb.size.x - 0.02f, pb.size.y - 0.02f, 0.06f);
            }
            foreach (Transform c in hinge)
                if (c.name.StartsWith("Door") && !c.name.StartsWith("DoorModel"))
                    foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.enabled = false; // the model's door is shown instead
            var handleModel = doorChild.Find("Box057");
            var hd = hinge.GetComponent<HouseDoor>();
            if (hd != null && hd.handle != null && handleModel != null)
                hd.handle.position = handleModel.GetComponentInChildren<Renderer>().bounds.center;

            // ---- one collider for the cabin body (from the wall logs), front face at the door
            var wall = cosy.transform.Find(fbx.name + "/RootNode/Log_Wall_003");
            Bounds wb = Encapsulate(wall);
            float front = pb.min.z - 0.03f;
            var col = new GameObject("CabinCollider"); col.transform.SetParent(house.transform, false);
            var box = col.AddComponent<BoxCollider>();
            Vector3 min = new Vector3(wb.min.x, 0f, wb.min.z), max = new Vector3(wb.max.x, wb.max.y, front);
            col.transform.position = (min + max) * 0.5f;
            box.size = max - min;

            // ---- stairs you can walk up: a doorstep and four steps (the meshes have no colliders)
            var stairRoot = new GameObject("StairColliders").transform; stairRoot.SetParent(house.transform, false);
            float top = pb.min.y, landing = pb.max.z + 0.25f, foot = stairs.max.z;
            int steps = 4; float run = (foot - landing) / steps;
            Step(stairRoot, "Doorstep", stairs.min.x, stairs.max.x, front, landing, top);
            for (int i = 0; i < steps; i++) // i = 0 is the top step
                Step(stairRoot, "Step_" + i, stairs.min.x, stairs.max.x, landing + i * run, landing + (i + 1) * run, top * (steps - i) / (steps + 1f));

            // ---- a floor inside (the models have none: the opened door would show grass)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "InteriorFloor"; floor.transform.SetParent(house.transform, false);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.position = new Vector3((wb.min.x + wb.max.x) * 0.5f, top + 0.01f, (wb.min.z + front) * 0.5f);
            floor.transform.localScale = new Vector3(wb.size.x - 0.4f, 0.02f, front - wb.min.z - 0.2f);
            var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/M_House_Floor.mat");
            if (floorMat != null) floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // ---- perception: the child sees the cosy cabin, the adult the old one
            var gate = house.GetComponent<AgeGate>();
            if (gate == null) gate = house.AddComponent<AgeGate>();
            gate.childOnly = new[] { cosy, doorChild.gameObject };
            gate.adultOnly = new[] { old, doorOld.gameObject };
            old.SetActive(false); doorOld.gameObject.SetActive(false);

            foreach (var t in new[] { cosy, old })
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            hinge.localRotation = Quaternion.Euler(0f, hingeAngle, 0f);

            // ---- move the whole house back so the stairs end just behind the child's start point
            float shift = foot - StairsEndZ;
            house.transform.position = new Vector3(0f, 0f, -shift);
            stairs.center += new Vector3(0f, 0f, -shift);
            wb.center += new Vector3(0f, 0f, -shift);

            // the teddy sits on the ground next to the bottom of the stairs
            var teddy = house.GetComponentInChildren<TeddyToy>(true);
            if (teddy != null)
            {
                teddy.transform.position = new Vector3(stairs.max.x + 0.45f, teddy.transform.position.y, StairsEndZ - 0.35f);
                var tr = teddy.GetComponentsInChildren<Renderer>(); Bounds tb = tr[0].bounds; foreach (var r in tr) tb.Encapsulate(r.bounds);
                teddy.transform.position += Vector3.up * (0.005f - tb.min.y);
                teddy.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
            }

            // ---- forest props and play-area walls inside the cabin or on the stairs: switched off
            int hidden = 0;
            var forest = GameObject.Find("World/Forest");
            if (forest != null)
                foreach (Transform g in forest.transform)
                    foreach (Transform t in g)
                        if (Inside(t.position, wb, front - shift, 0.3f) || InsideXZ(t.position, stairs, 0.15f)) hidden += Hide(t);
            var walls = GameObject.Find("World/PlayArea (invisible walls)");
            if (walls != null)
                foreach (Transform t in walls.transform)
                {
                    var c = t.GetComponent<Collider>();
                    if (c != null && c.bounds.Intersects(new Bounds(stairs.center, stairs.size + new Vector3(0.2f, 4f, 0.2f)))) hidden += Hide(t);
                }
            Debug.Log("[Cabins] Props / play-area walls inside the cabin or on its stairs switched off: " + hidden);

            EditorSceneManager.MarkSceneDirty(house.scene);
            Debug.Log("[Cabins] Built: cosy cabin (child) + old cabin (adult), door " + pb.size.x.ToString("F2") + " x " + pb.size.y.ToString("F2") +
                      " m, " + top.ToString("F2") + " m up; house moved back " + shift.ToString("F2") + " m");
        }

        // where the bottom step ends (world z): just behind the child's start point (Station_Intro, z = -0.25)
        const float StairsEndZ = -0.6f;
        const string HiddenTag = " [inside cabin]";

        static int Hide(Transform t)
        {
            if (!t.gameObject.activeSelf) return 0;
            t.gameObject.SetActive(false);
            if (!t.name.EndsWith(HiddenTag)) t.name += HiddenTag;
            return 1;
        }

        /// Switches back on everything an earlier build switched off (the house may have moved since).
        static void RestoreHidden()
        {
            foreach (var root in new[] { "World/Forest", "World/PlayArea (invisible walls)" })
            {
                var g = GameObject.Find(root); if (g == null) continue;
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    if (t.name.EndsWith(HiddenTag)) { t.name = t.name.Substring(0, t.name.Length - HiddenTag.Length); t.gameObject.SetActive(true); }
            }
        }

        static bool Inside(Vector3 p, Bounds wb, float frontZ, float m) =>
            p.x > wb.min.x - m && p.x < wb.max.x + m && p.z > wb.min.z - 0.5f && p.z < frontZ - 0.1f;
        static bool InsideXZ(Vector3 p, Bounds b, float m) =>
            p.x > b.min.x - m && p.x < b.max.x + m && p.z > b.min.z - m && p.z < b.max.z + m;

        static Bounds StairBounds(Transform cabin)
        {
            Bounds b = default; bool any = false;
            foreach (var t in cabin.GetComponentsInChildren<Transform>(true))
                foreach (var s in Steps)
                    if (t.name == s)
                        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                        { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            return b;
        }

        static void Step(Transform parent, string name, float x0, float x1, float z0, float z1, float height)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false);
            g.transform.position = new Vector3((x0 + x1) * 0.5f, height * 0.5f, (z0 + z1) * 0.5f);
            g.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, height, Mathf.Abs(z1 - z0));
        }

        /// The cosy cabin's windows glow a warm, normal yellow (the model's glow is red).
        static void WarmWindows(GameObject cosy)
        {
            const string dir = "Assets/_Project/Materials/Cabin";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Project/Materials", "Cabin");
            string file = dir + "/M_Cabin_WindowsWarm.mat";
            Material warm = AssetDatabase.LoadAssetAtPath<Material>(file);
            foreach (var r in cosy.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].name != "Windows") continue;
                    if (warm == null) { warm = new Material(mats[i]); AssetDatabase.CreateAsset(warm, file); }
                    mats[i] = warm; changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
            if (warm != null)
            {
                warm.SetColor("baseColorFactor", new Color(1f, 0.86f, 0.5f, 1f));
                warm.SetColor("emissiveFactor", new Color(1f, 0.78f, 0.36f, 1f)); // warm lamp-light yellow
                EditorUtility.SetDirty(warm);
            }
        }

        static GameObject Place(string path, Transform parent, string name, string doorPanel)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = asset.transform.localRotation; // the file's own up-axis fix
            go.transform.localScale = Vector3.one * Scale;
            // move it so the door panel's bottom-centre front sits at DoorWorld
            Transform panel = null;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == doorPanel) { panel = t; break; }
            Bounds b = panel.GetComponentInChildren<Renderer>().bounds;
            Vector3 at = new Vector3(b.center.x, b.min.y, b.max.z);
            go.transform.position += DoorWorld + Vector3.up * (DoorAboveGround * Scale) - at;
            return go;
        }

        static void MoveTo(Transform root, string prefix, Transform parent)
        {
            var list = new List<Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == prefix || (t.name.StartsWith(prefix + "_") && t.parent.name != prefix)) list.Add(t);
            foreach (var t in list) t.SetParent(parent, true);
        }

        static Bounds Encapsulate(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// The weathered materials came in white: rebuild them from the cosy cabin's colours.
        static void Weather(GameObject old, GameObject cosy)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Project/Materials", "OldCabin");
            var cosyMats = new Dictionary<string, Material>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(NewPath)) if (o is Material m) cosyMats[m.name] = m;
            Material template = null; foreach (var m in cosyMats.Values) { template = m; break; }
            var made = new Dictionary<string, Material>();

            foreach (var r in old.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null || !src.name.Contains("Old_") && !src.name.Contains("Rotten")) continue;
                    string key = src.name.Contains("Rotten") ? "RottenWood" : Base(src.name);
                    if (!made.TryGetValue(key, out var w))
                    {
                        string file = MatDir + "/M_Old_" + key + ".mat";
                        w = AssetDatabase.LoadAssetAtPath<Material>(file);
                        if (w == null)
                        {
                            cosyMats.TryGetValue(key, out var from);
                            w = new Material(from != null ? from : template);
                            AssetDatabase.CreateAsset(w, file);
                        }
                        Color c = cosyMats.TryGetValue(key, out var baseMat) ? baseMat.GetColor("baseColorFactor") : new Color(0.3f, 0.25f, 0.2f);
                        Color weathered;
                        if (key == "RottenWood") weathered = new Color(0.16f, 0.14f, 0.10f);
                        else if (key == "Windows") weathered = new Color(0.07f, 0.08f, 0.07f); // dirty, dark glass
                        else if (key == "yellowwood") weathered = new Color(0.17f, 0.15f, 0.12f); // the door: dark, old wood
                        else
                        {
                            float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                            Color grey = new Color(lum, lum, lum);
                            weathered = Color.Lerp(grey, c, 0.4f) * 0.72f + new Color(0.015f, 0.025f, 0.005f); // greyed, darker, a little mossy
                        }
                        weathered.a = 1f;
                        w.SetColor("baseColorFactor", weathered);
                        if (w.HasProperty("emissiveFactor")) w.SetColor("emissiveFactor", Color.black);
                        if (w.HasProperty("roughnessFactor")) w.SetFloat("roughnessFactor", 1f);
                        if (w.HasProperty("metallicFactor")) w.SetFloat("metallicFactor", 0f);
                        EditorUtility.SetDirty(w);
                        made[key] = w;
                    }
                    mats[i] = w;
                }
                r.sharedMaterials = mats;
            }
            AssetDatabase.SaveAssets();
        }

        /// "Weathered_Weathered_..._Old_darkwood.001" -> "darkwood"
        static string Base(string n)
        {
            int i = n.LastIndexOf("Old_");
            string s = i >= 0 ? n.Substring(i + 4) : n;
            int dot = s.LastIndexOf('.'); if (dot > 0) s = s.Substring(0, dot);
            return s;
        }
    }
}
