using System.Collections.Generic;
using UnityEngine;
using TrashRush.Shop;

namespace TrashRush.Player
{
    /// <summary>
    /// Applies the equipped cosmetic skin color from ShopManager to the player's
    /// clothing renderers (Torso, ArmL, ArmR) using MaterialPropertyBlock.
    /// </summary>
    public class PlayerCosmetics : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static readonly string[] ClothingRendererNames = { "Torso", "ArmL", "ArmR" };

        private readonly List<Renderer> clothingRenderers = new List<Renderer>();
        private MaterialPropertyBlock propertyBlock;
        private ShopManager shopManager;
        private bool isSubscribed;

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
            CacheClothingRenderers();
        }

        private void OnEnable()
        {
            SubscribeToShop();
            ApplyEquippedSkin();
        }

        private void Start()
        {
            SubscribeToShop();
            ApplyEquippedSkin();
        }

        private void OnDisable()
        {
            UnsubscribeFromShop();
        }

        private void OnDestroy()
        {
            UnsubscribeFromShop();
        }

        private void CacheClothingRenderers()
        {
            clothingRenderers.Clear();
            Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (r == null) continue;

                for (int j = 0; j < ClothingRendererNames.Length; j++)
                {
                    if (r.gameObject.name == ClothingRendererNames[j])
                    {
                        clothingRenderers.Add(r);
                        break;
                    }
                }
            }
        }

        private void SubscribeToShop()
        {
            if (isSubscribed) return;

            if (shopManager == null)
            {
                shopManager = ShopManager.Instance != null ? ShopManager.Instance : FindObjectOfType<ShopManager>();
            }

            if (shopManager != null)
            {
                shopManager.OnItemEquipped += HandleItemEquipped;
                isSubscribed = true;
            }
        }

        private void UnsubscribeFromShop()
        {
            if (!isSubscribed) return;

            if (shopManager != null)
            {
                shopManager.OnItemEquipped -= HandleItemEquipped;
            }
            isSubscribed = false;
        }

        private void HandleItemEquipped(ShopItemData item)
        {
            if (item == null || item.Category != ShopItemCategory.Skin) return;
            ApplySkinColor(item.PreviewColor);
        }

        public void ApplyEquippedSkin()
        {
            if (shopManager == null)
            {
                shopManager = ShopManager.Instance != null ? ShopManager.Instance : FindObjectOfType<ShopManager>();
            }

            ShopItemData equipped = shopManager != null
                ? shopManager.GetEquippedItemData(ShopItemCategory.Skin)
                : ShopCatalog.GetItem(ShopCatalog.DefaultSkinId);

            if (equipped == null)
            {
                equipped = ShopCatalog.GetItem(ShopCatalog.DefaultSkinId);
            }

            if (equipped != null)
            {
                ApplySkinColor(equipped.PreviewColor);
            }
        }

        private void ApplySkinColor(Color color)
        {
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            for (int i = 0; i < clothingRenderers.Count; i++)
            {
                Renderer r = clothingRenderers[i];
                if (r == null) continue;

                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(ColorId, color);
                propertyBlock.SetColor(BaseColorId, color);
                r.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
