using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrashRush.Core;
using TrashRush.Player;
using TrashRush.Recycling;
using TrashRush.Trash;

namespace TrashRush.UI
{
    /// <summary>
    /// Puts every trash item in a new random spot each time the game scene loads
    /// (every new game and every restart). Only the POSITIONS change: the trash types,
    /// the number of items and all the rules stay exactly the same.
    ///
    /// A spot is accepted only if it is:
    ///  - inside the park (with a margin from the fence)
    ///  - not inside or touching a tree, bench, lamp, fountain, bin and so on
    ///  - not in the pond
    ///  - not right next to the recycling bins or the player's start position
    ///  - far enough from the other trash items
    /// If no good spot is found for an item, it simply stays where it was.
    /// </summary>
    public static class TrashSpawnRandomizer
    {
        // ── Tuning ──────────────────────────────────────────────────────
        private const float AreaHalfSize = 27f;   // trash appears within +/- this many meters (the fence is at 32)
        private const float MinSpacing = 3.2f;    // minimum distance between two trash items
        private const float BinClearance = 6f;    // keep-out distance around the recycling bins
        private const float PlayerClearance = 5f; // keep-out distance around the player's start
        private const float PondExtra = 1.2f;     // extra free space around the pond
        private const int MaxAttempts = 250;      // tries per item

        private const string DoneMarkerName = "TrashRandomized";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Run();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Run();
        }

        /// <summary>Places the trash now if that has not happened yet (safe to call more than once).</summary>
        public static void RunIfNeeded()
        {
            Run();
        }

        private static void Run()
        {
            // Only in the game scene, and only once per scene load.
            if (Object.FindObjectOfType<GameManager>() == null) return;
            if (GameObject.Find(DoneMarkerName) != null) return;

            // Make sure the plaza / pond dome colliders are already switched off,
            // so the plaza can be used as well. (Safe to call more than once.)
            ParkWorldFixes.Run();

            TrashItem[] items = Object.FindObjectsOfType<TrashItem>();
            if (items.Length == 0) return;

            new GameObject(DoneMarkerName); // marks this scene as done

            // Places that must stay free of trash.
            List<Vector3> binSpots = new List<Vector3>();
            RecyclingBin[] bins = Object.FindObjectsOfType<RecyclingBin>();
            for (int i = 0; i < bins.Length; i++) binSpots.Add(bins[i].transform.position);

            PlayerInteraction player = Object.FindObjectOfType<PlayerInteraction>();
            Vector3 playerSpot = player != null ? player.transform.position : new Vector3(0f, 0f, -8f);

            Vector3 pondCenter = Vector3.zero;
            float pondRadius = 0f;
            GameObject pond = GameObject.Find("ParkPond");
            if (pond != null)
            {
                Renderer pr = pond.GetComponent<Renderer>();
                if (pr != null)
                {
                    pondCenter = pr.bounds.center;
                    pondRadius = Mathf.Max(pr.bounds.extents.x, pr.bounds.extents.z) + PondExtra;
                }
            }

            // Switch the trash colliders off while searching, so items do not block each other
            // or the spot they are currently standing on.
            List<Collider> switchedOff = new List<Collider>();
            for (int i = 0; i < items.Length; i++)
            {
                Collider[] cols = items[i].GetComponentsInChildren<Collider>();
                for (int c = 0; c < cols.Length; c++)
                {
                    if (cols[c].enabled)
                    {
                        cols[c].enabled = false;
                        switchedOff.Add(cols[c]);
                    }
                }
            }

            List<Vector3> placed = new List<Vector3>();
            int moved = 0;

            for (int i = 0; i < items.Length; i++)
            {
                Transform t = items[i].transform;
                bool found = false;

                for (int attempt = 0; attempt < MaxAttempts; attempt++)
                {
                    float x = Random.Range(-AreaHalfSize, AreaHalfSize);
                    float z = Random.Range(-AreaHalfSize, AreaHalfSize);

                    if (!IsGoodSpot(x, z, binSpots, playerSpot, pondCenter, pondRadius, placed)) continue;

                    // Only x and z change; the height stays as the item was set up.
                    t.position = new Vector3(x, t.position.y, z);
                    placed.Add(new Vector3(x, 0f, z));
                    moved++;
                    found = true;
                    break;
                }

                if (!found) placed.Add(new Vector3(t.position.x, 0f, t.position.z)); // keep the old spot
            }

            for (int i = 0; i < switchedOff.Count; i++)
            {
                if (switchedOff[i] != null) switchedOff[i].enabled = true;
            }

            if (moved < items.Length)
            {
                Debug.LogWarning("[TrashSpawnRandomizer] Moved " + moved + " of " + items.Length + " items (the rest kept their old spot).");
            }
        }

        private static bool IsGoodSpot(float x, float z, List<Vector3> bins, Vector3 player,
            Vector3 pondCenter, float pondRadius, List<Vector3> placed)
        {
            // Away from the bins and the player's start.
            for (int i = 0; i < bins.Count; i++)
            {
                if (FlatDistance(x, z, bins[i]) < BinClearance) return false;
            }
            if (FlatDistance(x, z, player) < PlayerClearance) return false;

            // Not in the pond.
            if (pondRadius > 0f && FlatDistance(x, z, pondCenter) < pondRadius) return false;

            // Not too close to other trash.
            for (int i = 0; i < placed.Count; i++)
            {
                if (FlatDistance(x, z, placed[i]) < MinSpacing) return false;
            }

            // Not inside a tree, bench, lamp, fountain... (a small sphere just above the ground).
            if (Physics.CheckSphere(new Vector3(x, 0.6f, z), 0.55f, ~0, QueryTriggerInteraction.Ignore)) return false;

            return true;
        }

        private static float FlatDistance(float x, float z, Vector3 p)
        {
            float dx = x - p.x;
            float dz = z - p.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
