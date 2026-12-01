using UnityEngine;
using TrashRush.Inventory;
using TrashRush.Economy;

namespace TrashRush.Upgrade
{
    /// <summary>
    /// Handles trash‑bag capacity upgrades, persistence and interaction with CoinManager & TrashBagInventory.
    /// </summary>
    public class BagUpgradeManager : MonoBehaviour
    {
        // ----- Configuration -----
        private static readonly int[] Capacities = { 10, 15, 20, 25 };
        private static readonly int[] Prices      = { 0, 50, 100, 200 };
        private const string UpgradePrefKey = "TrashRush_BagUpgradeLevel";

        // ----- References -----
        [Header("References (assign in Inspector)")]
        [SerializeField] private TrashBagInventory inventory;
        [SerializeField] private CoinManager coinManager;

        // ----- State -----
        /// <summary>Current upgrade level (1‑4). Level 1 = starter.</summary>
        public int CurrentLevel { get; private set; } = 1;

        private void Awake()
        {
            // Load persisted level (default to 1)
            CurrentLevel = PlayerPrefs.GetInt(UpgradePrefKey, 1);
            // Guard against out‑of‑range values
            CurrentLevel = Mathf.Clamp(CurrentLevel, 1, Capacities.Length);

            // Resolve CoinManager if not assigned in Inspector
            if (coinManager == null)
            {
                coinManager = CoinManager.Instance != null ? CoinManager.Instance : FindObjectOfType<CoinManager>();
            }

            // Apply the stored capacity to the inventory (if reference assigned)
            if (inventory == null)
            {
                inventory = FindObjectOfType<TrashBagInventory>();
            }
            if (inventory != null)
            {
                inventory.SetCapacity(Capacities[CurrentLevel - 1]);
            }
        }

        /// <summary>
        /// Attempts to purchase the next upgrade.
        /// Returns true on success, false otherwise.
        /// </summary>
        public bool TryPurchaseUpgrade()
        {
            if (IsMaxLevel) return false; // already maxed

            int nextLevel = CurrentLevel + 1;
            int price = Prices[nextLevel - 1];

            // Validate coin balance via CoinManager
            if (coinManager == null)
            {
                coinManager = CoinManager.Instance != null ? CoinManager.Instance : FindObjectOfType<CoinManager>();
                if (coinManager == null) return false;
            }
            if (!coinManager.TrySpendCoins(price))
            {
                // Not enough coins – the UI can show a warning.
                return false;
            }

            // Spend succeeded – apply upgrade
            CurrentLevel = nextLevel;
            if (inventory == null)
            {
                inventory = FindObjectOfType<TrashBagInventory>();
            }
            if (inventory != null)
            {
                inventory.SetCapacity(Capacities[CurrentLevel - 1]);
            }

            // Persist new level
            PlayerPrefs.SetInt(UpgradePrefKey, CurrentLevel);
            PlayerPrefs.Save();
            return true;
        }

        // ----- Helper getters -----
        public int GetCurrentCapacity() => Capacities[CurrentLevel - 1];
        public int GetNextCapacity() => IsMaxLevel ? GetCurrentCapacity() : Capacities[CurrentLevel];
        public int GetNextPrice() => IsMaxLevel ? 0 : Prices[CurrentLevel];
        public bool IsMaxLevel => CurrentLevel >= Capacities.Length;
    }
}
