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
    /// look new and cosy). Both are scaled x4 (door 1.0 x 2.0 m) and sunk so the porch floor is at ground
    /// level, with the door exactly where the working door (DoorHinge) is. The models' own door panel and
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
        static readonly string[] Steps = { "Box058", "Box059", "Box060", "Box061" };

        [MenuItem("Growing Up/Build Cabins")]
        public static void Build()
        {
            var house = GameObject.Find("World/House");
            var hinge = house != null ? house.transform.Find("DoorHinge") : null;
            if (house == null || hinge == null) { Debug.LogError("[Cabins] World/House/DoorHinge not found."); return; }

            // clean previous build
            foreach (var n in new[] { "Cabin (child)", "Cabin (old, adult)", "CabinCollider", "InteriorFloor" })
            { var t = house.transform.Find(n); if (t != null) Object.DestroyImmediate(t.gameObject); }
            foreach (var n in new[] { "DoorModel (child)", "DoorModel (old)" })
            { var t = hinge.Find(n); if (t != null) Object.DestroyImmediate(t.gameObject); }

            float hingeAngle = hinge.localEulerAngles.y;
            hinge.localRotation = Quaternion.identity; // closed while parts are attached

            // primitive house off (kept for reference; rebuilt by HouseBuilder if needed)
            foreach (var n in new[] { "Shell", "Roof", "Windows", "Weathering", "RainBarrel", "BrokenBoard" })
            { var t = house.transform.Find(n); if (t != null) t.gameObject.SetActive(false); }

            // ---- cosy cabin (child)
            var cosy = Place(NewPath, house.transform, "Cabin (child)", "Box056");
            var fbx = cosy.transform.GetChild(0);
            HideSteps(cosy.transform, false);
            // the hinge goes to the left edge of the model's door panel (before the panel is attached to it)
            Bounds pb = cosy.transform.Find(fbx.name + "/RootNode/Box056").GetComponentInChildren<Renderer>().bounds;
            hinge.position = new Vector3(pb.min.x, 0f, hinge.position.z);
            var doorChild = new GameObject("DoorModel (child)").transform; doorChild.SetParent(hinge, false);
            MoveTo(cosy.transform, "Box056", doorChild); MoveTo(cosy.transform, "Box057", doorChild);

            // ---- old cabin (adult)
            var old = Place(OldPath, house.transform, "Cabin (old, adult)", "Old_Box056_yellowwood_0");
            // the file also holds an unweathered copy lying on its side: remove it
            var dup = old.transform.Find(fbx.name); if (dup != null) Object.DestroyImmediate(dup.gameObject);
            HideSteps(old.transform, true);
            Weather(old, cosy); // before the door parts leave the cabin
            var doorOld = new GameObject("DoorModel (old)").transform; doorOld.SetParent(hinge, false);
            MoveTo(old.transform, "Old_Box056", doorOld); MoveTo(old.transform, "Old_Box057", doorOld);
            // fallen boards back on the ground (the cabin is sunk)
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
            {
                var hr = handleModel.GetComponentInChildren<Renderer>();
                hd.handle.position = hr.bounds.center;
            }

            // ---- one collider for the cabin body (from the wall logs), front face at the door
            var wall = cosy.transform.Find(fbx.name + "/RootNode/Log_Wall_003");
            Bounds wb = Encapsulate(wall);
            var col = new GameObject("CabinCollider"); col.transform.SetParent(house.transform, false);
            var box = col.AddComponent<BoxCollider>();
            float front = pb.min.z - 0.03f;
            Vector3 min = new Vector3(wb.min.x, 0f, wb.min.z), max = new Vector3(wb.max.x, wb.max.y, front);
            col.transform.position = (min + max) * 0.5f;
            box.size = max - min;

            // ---- a floor inside (the models have none: the opened door would show grass)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "InteriorFloor"; floor.transform.SetParent(house.transform, false);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.position = new Vector3((wb.min.x + wb.max.x) * 0.5f, 0.015f, (wb.min.z + front) * 0.5f);
            floor.transform.localScale = new Vector3(wb.size.x - 0.4f, 0.02f, front - wb.min.z - 0.2f);
            var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/M_House_Floor.mat");
            if (floorMat != null) floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // ---- forest props that would stand inside the (bigger) cabin: switched off
            var forest = GameObject.Find("World/Forest");
            int hidden = 0;
            if (forest != null)
                foreach (Transform g in forest.transform)
                    foreach (Transform t in g)
                    {
                        Vector3 p = t.position;
                        if (p.x > wb.min.x - 0.3f && p.x < wb.max.x + 0.3f && p.z > wb.min.z - 0.5f && p.z < front - 0.1f && t.gameObject.activeSelf)
                        { t.gameObject.SetActive(false); hidden++; }
                    }
            Debug.Log("[Cabins] Forest props inside the cabin switched off: " + hidden);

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
            EditorSceneManager.MarkSceneDirty(house.scene);
            Debug.Log("[Cabins] Built: cosy cabin (child) + old cabin (adult), door " + pb.size.x.ToString("F2") + " x " + pb.size.y.ToString("F2") + " m");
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
            go.transform.position += DoorWorld - at;
            return go;
        }

        static void HideSteps(Transform root, bool old)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                foreach (var s in Steps)
                    if (old ? t.name.StartsWith("Old_" + s) : t.name == s) t.gameObject.SetActive(false);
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
