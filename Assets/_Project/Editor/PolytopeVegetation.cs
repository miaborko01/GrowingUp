using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GrowingUp.EditorTools
{
    /// <summary>
    /// Swaps the scene's vegetation for the Polytope Studio models, IN PLACE (nothing else moves):
    ///  - every tree (Fantasy Forest tree_1) -> a Polytope pine or fruit tree at the same spot, same height,
    ///    with a trunk capsule collider;
    ///  - every bush (generated HD_Bush_* / HD_BerryBush meshes) keeps its GameObject, transform, colliders
    ///    and scripts (thicket, bush tunnel halves, BranchPull handles, berry bush) - only its mesh and
    ///    materials become the Polytope shrub, scaled to the old bush's size;
    ///  - the berries are moved (as one bunch) onto the new berry bush's leaves.
    /// </summary>
    public static class PolytopeVegetation
    {
        const string PT = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/";
        public const string Shrub = PT + "Shrubs/PT_Generic_Shrub_01_green.prefab";
        static readonly string[] Pines = { PT + "Trees/PT_Pine_Tree_03_green.prefab" };
        static readonly string[] FruitGreen = { PT + "Trees/PT_Fruit_Tree_01_green.prefab" };
        static readonly string[] FruitRipe = { PT + "Trees/PT_Fruit_Tree_01_apples.prefab", PT + "Trees/PT_Fruit_Tree_01_pears.prefab", PT + "Trees/PT_Fruit_Tree_01_plums.prefab" };

        [MenuItem("Growing Up/Vegetation/Swap trees and bushes to Polytope")]
        public static void SwapAll()
        {
            int t = SwapTrees(), b = SwapBushes();
            bool berries = StickBerries();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[PolytopeVegetation] {t} trees and {b} bushes swapped; berries on the bush: {berries}");
        }

        // ------------------------------------------------------------------ trees
        public static int SwapTrees()
        {
            var rng = new System.Random(4242);
            var old = new List<GameObject>();
            foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                var go = tr.gameObject;
                if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
                var p = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
                if (p.EndsWith("Fantasy Forest Environment Free Sample/Meshes/Prefabs/tree_1.prefab")) old.Add(go);
            }
            foreach (var o in old)
            {
                float h = Bounds(o).size.y;
                bool oldTree = o.name == "OldTree";
                double roll = rng.NextDouble();
                string path = oldTree ? FruitGreen[0]
                    : roll < 0.45 ? Pines[0]
                    : roll < 0.75 ? FruitGreen[0]
                    : FruitRipe[rng.Next(FruitRipe.Length)];
                var nt = PlaceTree(path, o.transform.parent, o.transform.position, o.transform.eulerAngles.y, h);
                if (nt == null) continue;
                nt.name = oldTree ? "OldTree" : nt.name;
                nt.transform.SetSiblingIndex(o.transform.GetSiblingIndex());
                Object.DestroyImmediate(o);
            }
            return old.Count;
        }

        /// A Polytope tree at "pos", scaled to "height" (m), with a trunk capsule collider, static.
        public static GameObject PlaceTree(string prefabPath, Transform parent, Vector3 pos, float yaw, float height)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) { Debug.LogWarning("Missing prefab " + prefabPath); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            float s = height / Mathf.Max(0.1f, Bounds(prefab).size.y);
            go.transform.localScale = Vector3.one * s;
            // trunk: the opaque (bark) part near the ground
            var cap = go.AddComponent<CapsuleCollider>();
            bool pine = prefabPath.Contains("Pine");
            cap.direction = 1;
            cap.radius = pine ? 0.22f : 0.28f;   // local units (scaled with the tree)
            cap.height = pine ? 4f : 3f;
            cap.center = new Vector3(0f, cap.height * 0.5f, 0f);
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        // ------------------------------------------------------------------ bushes
        public static int SwapBushes()
        {
            var shrubPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Shrub);
            if (shrubPrefab == null) { Debug.LogWarning("Missing " + Shrub); return 0; }
            MeshFilter src = null;
            foreach (var mf in shrubPrefab.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh.name.EndsWith("LOD0")) src = mf;
            if (src == null) return 0;
            Mesh shrub = src.sharedMesh;
            Material[] mats = src.GetComponent<MeshRenderer>().sharedMaterials;
            Vector3 ns = shrub.bounds.size;

            int n = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                if (mf.sharedMesh == null) continue;
                string mn = mf.sharedMesh.name;
                if (!mn.StartsWith("HD_Bush_") && mn != "HD_BerryBush") continue;
                Vector3 os = mf.sharedMesh.bounds.size;
                // same footprint as before; the height too where the shape matters (tunnel, berry bush),
                // elsewhere half-way to the shrub's own proportions so it isn't squashed
                bool exact = mn == "HD_BerryBush" || mf.GetComponentInParent<BushTunnel>() != null;
                float fx = os.x / ns.x, fz = os.z / ns.z, fy = os.y / ns.y;
                if (!exact) fy = Mathf.Lerp(fy, (fx + fz) * 0.5f, 0.5f);
                var ls = mf.transform.localScale;
                mf.transform.localScale = new Vector3(ls.x * fx, ls.y * fy, ls.z * fz);
                // colliders were sized in the old mesh's local space: keep their world size
                foreach (var bc in mf.GetComponents<BoxCollider>())
                {
                    bc.center = new Vector3(bc.center.x / fx, bc.center.y / fy, bc.center.z / fz);
                    bc.size = new Vector3(bc.size.x / fx, bc.size.y / fy, bc.size.z / fz);
                }
                foreach (var cc in mf.GetComponents<CapsuleCollider>())
                {
                    cc.center = new Vector3(cc.center.x / fx, cc.center.y / fy, cc.center.z / fz);
                    cc.radius /= Mathf.Max(fx, fz);
                    cc.height /= fy;
                }
                mf.sharedMesh = shrub;
                mf.GetComponent<MeshRenderer>().sharedMaterials = mats;
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ berries
        /// Moves the berry bunch (as a whole) so it sits just on the new bush's leaves, on the side it was.
        public static bool StickBerries()
        {
            var bb = Object.FindAnyObjectByType<BerryBush>(FindObjectsInactive.Include);
            if (bb == null || bb.berries == null || bb.berries.Length == 0) return false;
            MeshFilter bush = null;
            foreach (var mf in bb.GetComponentsInChildren<MeshFilter>(true))
                if (mf.name == "BerryBush") bush = mf;
            if (bush == null) return false;

            var tmp = bush.gameObject.AddComponent<MeshCollider>();
            tmp.sharedMesh = bush.sharedMesh;
            Physics.SyncTransforms();
            int stuck = 0;
            foreach (var b in bb.berries)
            {
                if (b == null) continue;
                // from outside, towards the bush's middle at the berry's own height and direction
                Vector3 p = b.transform.position;
                Vector3 mid = bush.transform.position + Vector3.up * (p.y - bush.transform.position.y) * 0.6f;
                Vector3 dir = (p - mid).normalized;
                if (tmp.Raycast(new Ray(mid + dir * 3f, -dir), out RaycastHit hit, 3f))
                {
                    b.transform.position = hit.point + dir * bb.berryRadius; // resting on the leaves
                    stuck++;
                }
            }
            Object.DestroyImmediate(tmp);
            return stuck > 0;
        }

        static Bounds Bounds(GameObject go)
        {
            Bounds b = default; bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            if (first) return new Bounds(go.transform.position, Vector3.one);
            // a prefab asset has no world bounds: use its meshes in local space
            if (b.size == Vector3.zero)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) b.Encapsulate(mf.sharedMesh.bounds);
            return b;
        }
    }
}
