using System;
using System.Collections.Generic;
using UnityEngine;
using TrashRush.Economy;

namespace TrashRush.Shop
{
    /// <summary>
    /// Manages shop item purchasing, ownership, equipping, and PlayerPrefs persistence
    /// using the existing CoinManager economy.
    /// </summary>
    public class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }

        private const string OwnedItemsPrefKey = "TrashRush_Shop_OwnedItems";
        private const string EquippedPrefPrefix = "TrashRush_Shop_Equipped_";

        private readonly HashSet<string> ownedItemIds = new HashSet<string>();
        private readonly Dictionary<ShopItemCategory, string> equippedByCategory = new Dictionary<ShopItemCategory, string>();

        public event Action<ShopItemData> OnItemPurchased;
        public event Action<ShopItemData> OnItemEquipped;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LoadSavedData();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool IsOwned(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && ownedItemIds.Contains(itemId);
        }

        public bool TryPurchaseItem(string itemId)
        {
            ShopItemData item = ShopCatalog.GetItem(itemId);
            if (item == null) return false;
            if (IsOwned(item.Id)) return false;

            if (item.Price > 0)
            {
                CoinManager coinMgr = CoinManager.Instance;
                if (coinMgr == null) return false;
                if (!coinMgr.CanAfford(item.Price)) return false;
                if (!coinMgr.TrySpendCoins(item.Price)) return false;
            }

            ownedItemIds.Add(item.Id);
            SaveOwnedItems();
            OnItemPurchased?.Invoke(item);
            return true;
        }

        public bool EquipItem(string itemId)
        {
            ShopItemData item = ShopCatalog.GetItem(itemId);
            if (item == null) return false;
            if (!IsOwned(item.Id)) return false;

            equippedByCategory[item.Category] = item.Id;
            PlayerPrefs.SetString(GetEquippedPrefKey(item.Category), item.Id);
            PlayerPrefs.Save();

            OnItemEquipped?.Invoke(item);
            return true;
        }

        public string GetEquippedItem(ShopItemCategory category)
        {
            return equippedByCategory.TryGetValue(category, out string itemId) ? itemId : null;
        }

        public ShopItemData GetEquippedItemData(ShopItemCategory category)
        {
            string id = GetEquippedItem(category);
            return ShopCatalog.GetItem(id);
        }

        private void LoadSavedData()
        {
            ownedItemIds.Clear();
            ownedItemIds.Add(ShopCatalog.DefaultSkinId);

            string rawOwned = PlayerPrefs.GetString(OwnedItemsPrefKey, string.Empty);
            if (!string.IsNullOrEmpty(rawOwned))
            {
                string[] parts = rawOwned.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    string id = parts[i].Trim();
                    if (ShopCatalog.GetItem(id) != null)
                    {
                        ownedItemIds.Add(id);
                    }
                }
            }

            equippedByCategory.Clear();
            foreach (ShopItemCategory category in Enum.GetValues(typeof(ShopItemCategory)))
            {
                string savedId = PlayerPrefs.GetString(GetEquippedPrefKey(category), string.Empty);
                if (!string.IsNullOrEmpty(savedId) && IsOwned(savedId))
                {
                    equippedByCategory[category] = savedId;
                }
                else if (category == ShopItemCategory.Skin)
                {
                    equippedByCategory[category] = ShopCatalog.DefaultSkinId;
                }
            }
        }

        private void SaveOwnedItems()
        {
            string serialized = string.Join(",", ownedItemIds);
            PlayerPrefs.SetString(OwnedItemsPrefKey, serialized);
            PlayerPrefs.Save();
        }

        private static string GetEquippedPrefKey(ShopItemCategory category)
        {
            return $"{EquippedPrefPrefix}{category}";
        }
    }
}
