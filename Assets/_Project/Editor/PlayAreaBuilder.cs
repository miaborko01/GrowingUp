using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GrowingUp.EditorTools
{
    /// <summary>
    /// Invisible walls around the part of the forest the story uses, so the player can't wander off into
    /// areas nothing happens in. Allowed: the yard around the house, a corridor along the path, the
    /// dandelion field, the river bank trail to the stepping stones (and the bridge logs on the far bank),
    /// and the fairy ring. Built on a 25 cm grid; every edge between an allowed and a blocked cell gets a
    /// wall, merged into long boxes. Part of the world layout (static), never changes between ages.
    /// </summary>
    public static class PlayAreaBuilder
    {
        const float Cell = 0.25f, X0 = -9f, X1 = 9f, Z0 = -11f, Z1 = 30f, Height = 3f, Thick = 0.1f;
        const float Corridor = 1.8f; // metres either side of the path centre

        static bool Allowed(float x, float z)
        {
            float px = WorldBuilder.PathX(z);
            // yard around the house (the house itself is solid)
            if (x > -5.5f && x < 5.5f && z > -9.5f && z < 1.5f) return true;
            // corridor along the path, house to fairy ring
            if (z > -1f && z < WorldBuilder.PathEndZ && Mathf.Abs(x - px) < Corridor) return true;
            // dandelion field (left of the path between the log and the river)
            if (z > WorldBuilder.DandelionZ0 - 0.5f && z < WorldBuilder.DandelionZ1 + 0.5f && x > -3f && x < px + Corridor) return true;
            // river bank trail to the stepping stones, both banks (+ the adult's bridge logs on the far bank)
            float rz = WorldBuilder.RiverZ, rw = WorldBuilder.RiverHalfWidth;
            if (z > rz - rw - 1.3f && z < rz + rw + 2.0f && x > WorldBuilder.PathX(rz) - 1.2f && x < WorldBuilder.StonesX + 1.4f) return true;
            // fairy ring clearing
            var c = WorldBuilder.FairyRingCenter;
            if (new Vector2(x - c.x, z - c.z).magnitude < 3.2f) return true;
            return false;
        }

        [MenuItem("Growing Up/Build Play Area Walls")]
        public static void Build()
        {
            var world = GameObject.Find("World").transform;
            var old = world.Find("PlayArea (invisible walls)");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("PlayArea (invisible walls)").transform;
            root.SetParent(world, false);
            root.gameObject.isStatic = true;

            int nx = Mathf.RoundToInt((X1 - X0) / Cell), nz = Mathf.RoundToInt((Z1 - Z0) / Cell);
            var ok = new bool[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    ok[i, j] = Allowed(X0 + (i + 0.5f) * Cell, Z0 + (j + 0.5f) * Cell);
            bool A(int i, int j) => i >= 0 && j >= 0 && i < nx && j < nz && ok[i, j];

            int walls = 0;
            // walls running along x (between rows j-1 and j)
            for (int j = 0; j <= nz; j++)
            {
                int run = -1;
                for (int i = 0; i <= nx; i++)
                {
                    bool edge = i < nx && A(i, j) != A(i, j - 1);
                    if (edge && run < 0) run = i;
                    if (!edge && run >= 0)
                    {
                        float xa = X0 + run * Cell, xb = X0 + i * Cell, z = Z0 + j * Cell;
                        Wall(root, new Vector3((xa + xb) * 0.5f, Height * 0.5f, z), new Vector3(xb - xa + Thick, Height, Thick), walls++);
                        run = -1;
                    }
                }
            }
            // walls running along z (between columns i-1 and i)
            for (int i = 0; i <= nx; i++)
            {
                int run = -1;
                for (int j = 0; j <= nz; j++)
                {
                    bool edge = j < nz && A(i, j) != A(i - 1, j);
                    if (edge && run < 0) run = j;
                    if (!edge && run >= 0)
                    {
                        float za = Z0 + run * Cell, zb = Z0 + j * Cell, x = X0 + i * Cell;
                        Wall(root, new Vector3(x, Height * 0.5f, (za + zb) * 0.5f), new Vector3(Thick, Height, zb - za + Thick), walls++);
                        run = -1;
                    }
                }
            }
            Debug.Log("[GrowingUp] Play area: " + walls + " invisible wall pieces.");
            EditorSceneManager.MarkSceneDirty(world.gameObject.scene);
        }

        static void Wall(Transform root, Vector3 centre, Vector3 size, int k)
        {
            var w = new GameObject("Edge_" + k);
            w.transform.SetParent(root, false);
            w.transform.position = centre;
            w.isStatic = true;
            w.AddComponent<BoxCollider>().size = size;
        }
    }
}
