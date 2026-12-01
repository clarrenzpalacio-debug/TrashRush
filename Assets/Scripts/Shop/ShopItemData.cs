using System.Collections.Generic;
using UnityEngine;

namespace TrashRush.Shop
{
    public enum ShopItemCategory
    {
        Skin
    }

    public enum ShopItemType
    {
        Cosmetic
    }

    /// <summary>
    /// Lightweight immutable definition for a purchasable shop item.
    /// </summary>
    public class ShopItemData
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public ShopItemCategory Category { get; }
        public ShopItemType ItemType { get; }
        public int Price { get; }
        public Color PreviewColor { get; }

        public ShopItemData(
            string id,
            string displayName,
            string description,
            ShopItemCategory category,
            ShopItemType itemType,
            int price,
            Color previewColor)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            Category = category;
            ItemType = itemType;
            Price = price;
            PreviewColor = previewColor;
        }
    }

    /// <summary>
    /// Static catalog of cosmetic skin/color items for the low-poly character.
    /// </summary>
    public static class ShopCatalog
    {
        public const string DefaultSkinId = "skin_default";

        private static readonly List<ShopItemData> Items = new List<ShopItemData>
        {
            new ShopItemData(
                DefaultSkinId,
                "Classic Eco",
                "Standard park cleanup uniform.",
                ShopItemCategory.Skin,
                ShopItemType.Cosmetic,
                0,
                new Color(0.20f, 0.55f, 0.85f)),

            new ShopItemData(
                "skin_forest",
                "Forest Ranger",
                "Deep woodland green cleanup suit.",
                ShopItemCategory.Skin,
                ShopItemType.Cosmetic,
                40,
                new Color(0.18f, 0.62f, 0.30f)),

            new ShopItemData(
                "skin_sunset",
                "Sunset Hazmat",
                "High-visibility orange cleanup suit.",
                ShopItemCategory.Skin,
                ShopItemType.Cosmetic,
                75,
                new Color(0.95f, 0.48f, 0.12f)),

            new ShopItemData(
                "skin_gold",
                "Golden Recycler",
                "Prestigious golden eco uniform.",
                ShopItemCategory.Skin,
                ShopItemType.Cosmetic,
                150,
                new Color(0.95f, 0.80f, 0.20f))
        };

        private static readonly Dictionary<string, ShopItemData> Lookup;

        static ShopCatalog()
        {
            Lookup = new Dictionary<string, ShopItemData>(Items.Count);
            foreach (ShopItemData item in Items)
            {
                Lookup[item.Id] = item;
            }
        }

        public static IReadOnlyList<ShopItemData> GetAllItems() => Items;

        public static ShopItemData GetItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            return Lookup.TryGetValue(itemId, out ShopItemData item) ? item : null;
        }
    }
}
