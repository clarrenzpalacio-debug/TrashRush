using UnityEngine;
using UnityEngine.SceneManagement;
using TrashRush.Core;

namespace TrashRush.UI
{
    /// <summary>Runs the park fixes automatically every time the game scene loads.</summary>
    public static class ParkWorldFixBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ParkWorldFixes.Run();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ParkWorldFixes.Run();
        }
    }

    /// <summary>
    /// Two fixes for the park, applied from the outside (no scene or prefab edits):
    ///
    /// 1. "Floating" bug: CentralPlaza and ParkPond are flat discs that were scaled very wide
    ///    and very thin. Their CapsuleCollider then turns into a giant invisible dome
    ///    (about 6 m high for the plaza), and the player walks up it into the air.
    ///    The ground already has its own collider, so these domes are switched off.
    ///
    /// 2. Park edge: the fences have no solid walls, so the player could walk out of the park.
    ///    Invisible walls are built just outside the fence on all four sides.
    /// </summary>
    public static class ParkWorldFixes
    {
        private const string BoundaryName = "ParkBoundary";

        public static void Run()
        {
            // Only in the game scene.
            if (Object.FindObjectOfType<GameManager>() == null) return;
            // Already done in this scene.
            if (GameObject.Find(BoundaryName) != null) return;

            DisableDomeColliders();
            BuildBoundary();
        }

        private static void DisableDomeColliders()
        {
            int count = 0;
            CapsuleCollider[] capsules = Object.FindObjectsOfType<CapsuleCollider>();
            for (int i = 0; i < capsules.Length; i++)
            {
                CapsuleCollider c = capsules[i];
                if (c.isTrigger || c.direction != 1) continue; // only upright, solid capsules

                Vector3 s = c.transform.lossyScale;
                float radius = c.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
                float height = c.height * Mathf.Abs(s.y);

                // Height smaller than the width: Unity turns this into a big sphere (a dome).
                if (radius > 0.75f && height < radius * 2f - 0.01f)
                {
                    c.enabled = false;
                    count++;
                }
            }

            if (count > 0)
            {
                Debug.Log("[ParkWorldFixes] Disabled " + count + " dome-shaped collider(s) (plaza / pond).");
            }
        }

        private static void BuildBoundary()
        {
            // Measure the park from the fence pieces.
            float minX = float.MaxValue, maxX = float.MinValue;
            float minZ = float.MaxValue, maxZ = float.MinValue;
            int fenceCount = 0;

            Transform[] all = Object.FindObjectsOfType<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                if (!all[i].name.StartsWith("Env_Fence")) continue;
                Vector3 p = all[i].position;
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.z);
                maxZ = Mathf.Max(maxZ, p.z);
                fenceCount++;
            }

            if (fenceCount < 4) return; // no fence in this map, so no walls

            const float pad = 0.45f;     // just outside the fence line
            const float thick = 2f;
            const float height = 10f;

            float cx = (minX + maxX) * 0.5f;
            float cz = (minZ + maxZ) * 0.5f;
            float lenX = (maxX - minX) + 2f * (pad + thick);
            float lenZ = (maxZ - minZ) + 2f * (pad + thick);

            GameObject root = new GameObject(BoundaryName);
            AddWall(root.transform, new Vector3(cx, height * 0.5f, maxZ + pad + thick * 0.5f), new Vector3(lenX, height, thick)); // north
            AddWall(root.transform, new Vector3(cx, height * 0.5f, minZ - pad - thick * 0.5f), new Vector3(lenX, height, thick)); // south
            AddWall(root.transform, new Vector3(maxX + pad + thick * 0.5f, height * 0.5f, cz), new Vector3(thick, height, lenZ)); // east
            AddWall(root.transform, new Vector3(minX - pad - thick * 0.5f, height * 0.5f, cz), new Vector3(thick, height, lenZ)); // west
        }

        private static void AddWall(Transform parent, Vector3 position, Vector3 size)
        {
            GameObject wall = new GameObject("Wall");
            wall.transform.SetParent(parent, false);
            wall.transform.position = position;
            BoxCollider box = wall.AddComponent<BoxCollider>();
            box.size = size;
        }
    }
}
