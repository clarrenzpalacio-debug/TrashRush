using System;
using System.Collections.Generic;
using UnityEngine;
using TrashRush.Trash;

namespace TrashRush.Economy
{
    /// <summary>
    /// Manages the player's coin balance, recycling rewards, spending validation,
    /// and PlayerPrefs persistence across scene reloads and restarts.
    /// </summary>
    public class CoinManager : MonoBehaviour
    {
        public static CoinManager Instance { get; private set; }

        private const string CoinsPrefKey = "TrashRush_Coins";

        [Header("Economy Settings")]
        [SerializeField] private int startingCoins = 0;
        [SerializeField] private int coinsPerCorrectRecycle = 5;

        private int balance;

        // Duplicate-reward guard (keyed by TrashItem GameObject instance ID)
        private readonly HashSet<int> rewardedItemIds = new HashSet<int>();

        public int Balance => balance;
        public int CoinsPerCorrectRecycle => coinsPerCorrectRecycle;

        /// <summary>Fired immediately whenever the coin balance changes.</summary>
        public event Action<int> OnCoinsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LoadCoins();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Awards coins for a correctly recycled TrashItem.
        /// Each item instance can only grant coins once.
        /// </summary>
        public bool RegisterRecycleReward(TrashItem item)
        {
            if (item == null) return false;

            int id = item.gameObject.GetInstanceID();
            if (!rewardedItemIds.Add(id))
            {
                Debug.LogWarning($"[CoinManager] Duplicate coin reward blocked for: {item.ItemName}");
                return false;
            }

            AddCoins(coinsPerCorrectRecycle);
            return true;
        }

        /// <summary>
        /// Adds a positive amount of coins and persists the new balance.
        /// </summary>
        public void AddCoins(int amount)
        {
            if (amount <= 0) return;

            balance = Mathf.Max(0, balance + amount);
            SaveCoins();
            OnCoinsChanged?.Invoke(balance);
        }

        /// <summary>
        /// Returns true if the player has at least the specified amount of coins.
        /// </summary>
        public bool CanAfford(int amount)
        {
            return amount > 0 && balance >= amount;
        }

        /// <summary>
        /// Attempts to spend coins for a purchase. Fails and returns false if
        /// the amount is invalid or the player has insufficient coins.
        /// </summary>
        public bool TrySpendCoins(int amount)
        {
            if (amount <= 0) return false;

            if (balance < amount)
            {
                return false;
            }

            balance = Mathf.Max(0, balance - amount);
            SaveCoins();
            OnCoinsChanged?.Invoke(balance);
            return true;
        }

        /// <summary>
        /// Resets saved coins back to the starting balance (for testing).
        /// </summary>
        [ContextMenu("Reset Saved Coins")]
        public void ResetCoins()
        {
            balance = Mathf.Max(0, startingCoins);
            rewardedItemIds.Clear();
            SaveCoins();
            OnCoinsChanged?.Invoke(balance);
        }

        private void LoadCoins()
        {
            balance = Mathf.Max(0, PlayerPrefs.GetInt(CoinsPrefKey, Mathf.Max(0, startingCoins)));
        }

        private void SaveCoins()
        {
            PlayerPrefs.SetInt(CoinsPrefKey, balance);
            PlayerPrefs.Save();
        }
    }
}
