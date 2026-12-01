using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TrashRush.Core;
using TrashRush.Economy;
using TrashRush.Shop;

namespace TrashRush.UI
{
    /// <summary>
    /// In-game Shop UI panel for viewing, purchasing, and equipping character skins
    /// from ShopCatalog via ShopManager and CoinManager.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        private class SkinCardRefs
        {
            public string ItemId;
            public Button ActionButton;
            public Image ActionButtonImage;
            public Text ActionButtonText;
            public Text PriceText;
        }

        [Header("UI References")]
        [SerializeField] private Text coinsText;
        [SerializeField] private Text messageText;
        [SerializeField] private Button closeButton;

        private readonly List<SkinCardRefs> cards = new List<SkinCardRefs>();
        private ShopManager shopManager;
        private CoinManager coinManager;
        private bool isSubscribed;
        private bool listenersBound;
        private bool pausedByShop;

        private static readonly Color BuyButtonColor = new Color(0.20f, 0.68f, 0.32f, 1f);
        private static readonly Color EquipButtonColor = new Color(0.16f, 0.56f, 0.78f, 1f);
        private static readonly Color EquippedButtonColor = new Color(0.35f, 0.38f, 0.44f, 1f);

        private void Awake()
        {
            ResolveManagers();
            BindStaticListeners();
        }

        public void BindUI(Text coins, Text message, Button close)
        {
            coinsText = coins;
            messageText = message;
            closeButton = close;

            ResolveManagers();
            BindStaticListeners();
        }

        public void RegisterCard(string itemId, Button actionButton, Image actionButtonImage, Text actionButtonText, Text priceText)
        {
            cards.Add(new SkinCardRefs
            {
                ItemId = itemId,
                ActionButton = actionButton,
                ActionButtonImage = actionButtonImage,
                ActionButtonText = actionButtonText,
                PriceText = priceText
            });

            if (actionButton != null)
            {
                string capturedId = itemId;
                actionButton.onClick.AddListener(() => OnCardActionClicked(capturedId));
            }
        }

        private void BindStaticListeners()
        {
            if (listenersBound) return;
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
                listenersBound = true;
            }
        }

        public void Open()
        {
            if (IsGameFinished()) return;

            ResolveManagers();

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                GameManager.Instance.PauseGame();
                pausedByShop = true;
            }

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (messageText != null)
            {
                messageText.text = string.Empty;
            }

            RefreshAll();
        }

        public void Close()
        {
            if (!gameObject.activeSelf) return;

            gameObject.SetActive(false);

            if (pausedByShop && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                GameManager.Instance.ResumeGame();
            }
            pausedByShop = false;
        }

        public void Toggle()
        {
            if (gameObject.activeSelf)
                Close();
            else
                Open();
        }

        private void OnEnable()
        {
            ResolveManagers();
            SubscribeEvents();
            RefreshAll();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        private void ResolveManagers()
        {
            if (shopManager == null)
                shopManager = ShopManager.Instance != null ? ShopManager.Instance : FindObjectOfType<ShopManager>();
            if (coinManager == null)
                coinManager = CoinManager.Instance != null ? CoinManager.Instance : FindObjectOfType<CoinManager>();
        }

        private void SubscribeEvents()
        {
            if (isSubscribed) return;

            if (coinManager != null)
                coinManager.OnCoinsChanged += HandleCoinsChanged;
            if (shopManager != null)
            {
                shopManager.OnItemPurchased += HandleShopChanged;
                shopManager.OnItemEquipped += HandleShopChanged;
            }

            isSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!isSubscribed) return;

            if (coinManager != null)
                coinManager.OnCoinsChanged -= HandleCoinsChanged;
            if (shopManager != null)
            {
                shopManager.OnItemPurchased -= HandleShopChanged;
                shopManager.OnItemEquipped -= HandleShopChanged;
            }

            isSubscribed = false;
        }

        private void HandleCoinsChanged(int _)
        {
            RefreshAll();
        }

        private void HandleShopChanged(ShopItemData _)
        {
            RefreshAll();
        }

        public void RefreshAll()
        {
            ResolveManagers();

            if (coinsText != null)
            {
                int balance = coinManager != null ? coinManager.Balance : 0;
                coinsText.text = $"COINS: {balance}";
            }

            for (int i = 0; i < cards.Count; i++)
            {
                RefreshCard(cards[i]);
            }
        }

        private void RefreshCard(SkinCardRefs card)
        {
            if (card == null) return;
            ShopItemData item = ShopCatalog.GetItem(card.ItemId);
            if (item == null) return;

            bool owned = shopManager != null && shopManager.IsOwned(item.Id);
            string equippedId = shopManager != null ? shopManager.GetEquippedItem(item.Category) : ShopCatalog.DefaultSkinId;
            bool equipped = owned && equippedId == item.Id;

            if (card.PriceText != null)
            {
                if (equipped)
                    card.PriceText.text = "Owned";
                else if (owned)
                    card.PriceText.text = "Owned";
                else
                    card.PriceText.text = item.Price <= 0 ? "Free" : $"{item.Price} coins";
            }

            if (card.ActionButton == null || card.ActionButtonText == null) return;

            if (equipped)
            {
                card.ActionButton.interactable = false;
                card.ActionButtonText.text = "EQUIPPED";
                if (card.ActionButtonImage != null) card.ActionButtonImage.color = EquippedButtonColor;
            }
            else if (owned)
            {
                card.ActionButton.interactable = true;
                card.ActionButtonText.text = "EQUIP";
                if (card.ActionButtonImage != null) card.ActionButtonImage.color = EquipButtonColor;
            }
            else
            {
                card.ActionButton.interactable = true;
                card.ActionButtonText.text = "BUY";
                if (card.ActionButtonImage != null) card.ActionButtonImage.color = BuyButtonColor;
            }
        }

        private void OnCardActionClicked(string itemId)
        {
            if (IsGameFinished()) return;

            ResolveManagers();
            if (shopManager == null) return;

            ShopItemData item = ShopCatalog.GetItem(itemId);
            if (item == null) return;

            if (shopManager.IsOwned(item.Id))
            {
                if (shopManager.EquipItem(item.Id))
                {
                    SetMessage($"Equipped {item.DisplayName}!");
                    RefreshAll();
                }
            }
            else
            {
                if (shopManager.TryPurchaseItem(item.Id))
                {
                    SetMessage($"Purchased {item.DisplayName}!");
                    RefreshAll();
                }
                else
                {
                    SetMessage($"Not enough coins for {item.DisplayName} ({item.Price} needed).");
                    RefreshAll();
                }
            }
        }

        private void SetMessage(string msg)
        {
            if (messageText != null)
            {
                messageText.text = msg;
            }
        }

        private static bool IsGameFinished()
        {
            if (GameManager.Instance == null) return false;
            GameState state = GameManager.Instance.CurrentState;
            return state == GameState.Won || state == GameState.Lost;
        }
    }
}
