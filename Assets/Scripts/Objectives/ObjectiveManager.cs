using System;
using System.Collections.Generic;
using UnityEngine;
using TrashRush.Player;
using TrashRush.Recycling;
using TrashRush.Trash;

namespace TrashRush.Objectives
{
    /// <summary>
    /// Tracks mission objectives (trash collected and trash correctly recycled).
    /// Subscribes to PlayerInteraction pickup and deposit events and prevents
    /// duplicate counting per item instance.
    /// </summary>
    public class ObjectiveManager : MonoBehaviour
    {
        public static ObjectiveManager Instance { get; private set; }

        [Header("Mission Configuration")]
        [SerializeField] private string missionName = "Clean the Park";
        [SerializeField] private int collectTarget = 16;
        [SerializeField] private int recycleTarget = 16;

        // Runtime progress
        private int collectedCount = 0;
        private int recycledCount = 0;
        private bool isMissionCompleted = false;

        // Duplicate-counting guards (keyed by TrashItem GameObject instance ID)
        private readonly HashSet<int> collectedItemIds = new HashSet<int>();
        private readonly HashSet<int> recycledItemIds = new HashSet<int>();

        private PlayerInteraction boundPlayerInteraction;

        // ── Public Properties ───────────────────────────────────────────────
        public string MissionName => missionName;
        public int CollectTarget => collectTarget;
        public int RecycleTarget => recycleTarget;

        public int CollectedCount => collectedCount;
        public int RecycledCount => recycledCount;

        /// <summary>Clamped count for HUD display (never exceeds target).</summary>
        public int DisplayedCollectedCount => Mathf.Min(collectedCount, collectTarget);

        /// <summary>Clamped count for HUD display (never exceeds target).</summary>
        public int DisplayedRecycledCount => Mathf.Min(recycledCount, recycleTarget);

        public bool IsCollectionComplete => collectedCount >= collectTarget;
        public bool IsRecyclingComplete => recycledCount >= recycleTarget;
        public bool IsMissionCompleted => isMissionCompleted;

        // ── Events ──────────────────────────────────────────────────────────
        /// <summary>Fired whenever collection or recycling progress updates.</summary>
        public event Action<int, int, int, int> OnProgressUpdated;

        /// <summary>Fired once when both collection and recycling objectives are satisfied.</summary>
        public event Action OnMissionCompleted;

        // ── Lifecycle ───────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            BindPlayerInteraction();
            OnProgressUpdated?.Invoke(DisplayedCollectedCount, collectTarget, DisplayedRecycledCount, recycleTarget);
        }

        private void Update()
        {
            // Retry binding if PlayerInteraction was spawned after ObjectiveManager.Start()
            if (boundPlayerInteraction == null)
            {
                BindPlayerInteraction();
            }
        }

        private void OnDestroy()
        {
            UnbindPlayerInteraction();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ── Event Binding ───────────────────────────────────────────────────
        private void BindPlayerInteraction()
        {
            PlayerInteraction interaction = FindObjectOfType<PlayerInteraction>();
            if (interaction == null || interaction == boundPlayerInteraction) return;

            UnbindPlayerInteraction();
            boundPlayerInteraction = interaction;
            boundPlayerInteraction.OnItemPickedUp += HandleItemPickedUp;
            boundPlayerInteraction.OnItemDeposited += HandleItemDeposited;
        }

        private void UnbindPlayerInteraction()
        {
            if (boundPlayerInteraction == null) return;

            boundPlayerInteraction.OnItemPickedUp -= HandleItemPickedUp;
            boundPlayerInteraction.OnItemDeposited -= HandleItemDeposited;
            boundPlayerInteraction = null;
        }

        // ── Objective Tracking ──────────────────────────────────────────────
        private void HandleItemPickedUp(TrashItem item)
        {
            RegisterPickup(item);
        }

        private void HandleItemDeposited(bool isCorrect, TrashItem item, RecyclingBin bin)
        {
            RegisterRecycle(isCorrect, item);
        }

        /// <summary>
        /// Records a successful trash pickup. Each item instance is counted at most once.
        /// </summary>
        public void RegisterPickup(TrashItem item)
        {
            if (item == null) return;

            int id = item.gameObject.GetInstanceID();
            if (!collectedItemIds.Add(id)) return;

            collectedCount++;
            OnProgressUpdated?.Invoke(DisplayedCollectedCount, collectTarget, DisplayedRecycledCount, recycleTarget);
            CheckMissionCompletion();
        }

        /// <summary>
        /// Records a recycling deposit. Only correct deposits count, and each item
        /// instance is counted at most once.
        /// </summary>
        public void RegisterRecycle(bool isCorrect, TrashItem item)
        {
            if (!isCorrect || item == null) return;

            int id = item.gameObject.GetInstanceID();
            if (!recycledItemIds.Add(id)) return;

            recycledCount++;
            OnProgressUpdated?.Invoke(DisplayedCollectedCount, collectTarget, DisplayedRecycledCount, recycleTarget);
            CheckMissionCompletion();
        }

        private void CheckMissionCompletion()
        {
            if (isMissionCompleted) return;

            if (collectedCount >= collectTarget && recycledCount >= recycleTarget)
            {
                isMissionCompleted = true;
                OnMissionCompleted?.Invoke();
            }
        }

        /// <summary>
        /// Configures mission targets for future missions and resets progress.
        /// </summary>
        public void ConfigureMission(string newMissionName, int newCollectTarget, int newRecycleTarget)
        {
            missionName = newMissionName;
            collectTarget = Mathf.Max(1, newCollectTarget);
            recycleTarget = Mathf.Max(1, newRecycleTarget);

            collectedCount = 0;
            recycledCount = 0;
            isMissionCompleted = false;
            collectedItemIds.Clear();
            recycledItemIds.Clear();

            OnProgressUpdated?.Invoke(DisplayedCollectedCount, collectTarget, DisplayedRecycledCount, recycleTarget);
        }
    }
}
