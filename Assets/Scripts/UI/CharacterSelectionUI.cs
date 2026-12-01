using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TrashRush.Core;
using TrashRush.Shop;

namespace TrashRush.UI
{
    /// <summary>
    /// Character Selection panel for browsing, previewing, and equipping owned
    /// character appearances from ShopCatalog via ShopManager.
    /// </summary>
    public class CharacterSelectionUI : MonoBehaviour
    {
        private class CharacterCardRefs
        {
            public string ItemId;
            public Button ActionButton;
            public Image ActionButtonImage;
            public Text ActionButtonText;
            public Text StatusText;
        }

        [Header("Preview References")]
        [SerializeField] private Image previewSwatch;
        [SerializeField] private Text previewNameText;
        [SerializeField] private Text previewDescText;
        [SerializeField] private Text messageText;
        [SerializeField] private Button closeButton;

        private readonly List<CharacterCardRefs> cards = new List<CharacterCardRefs>();
        private ShopManager shopManager;
        private bool isSubscribed;
        private bool listenersBound;
        private bool pausedByPanel;

        private static readonly Color SelectButtonColor = new Color(0.16f, 0.56f, 0.78f, 1f);
        private static readonly Color SelectedButtonColor = new Color(0.20f, 0.68f, 0.32f, 1f);
        private static readonly Color LockedButtonColor = new Color(0.32f, 0.34f, 0.38f, 1f);

        private void Awake()
        {
            ResolveManager();
            BindStaticListeners();
        }

        public void BindUI(Image swatch, Text previewName, Text previewDesc, Text message, Button close)
        {
            previewSwatch = swatch;
            previewNameText = previewName;
            previewDescText = previewDesc;
            messageText = message;
            closeButton = close;

            ResolveManager();
            BindStaticListeners();
        }

        public void RegisterCard(string itemId, Button actionButton, Image actionButtonImage, Text actionButtonText, Text statusText)
        {
            cards.Add(new CharacterCardRefs
            {
                ItemId = itemId,
                ActionButton = actionButton,
                ActionButtonImage = actionButtonImage,
                ActionButtonText = actionButtonText,
                StatusText = statusText
            });

            if (actionButton != null)
            {
                string capturedId = itemId;
                actionButton.onClick.AddListener(() => OnSelectClicked(capturedId));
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

            ResolveManager();

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                GameManager.Instance.PauseGame();
                pausedByPanel = true;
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

            if (pausedByPanel && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                GameManager.Instance.ResumeGame();
            }
            pausedByPanel = false;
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
            ResolveManager();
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

        private void ResolveManager()
        {
            if (shopManager == null)
                shopManager = ShopManager.Instance != null ? ShopManager.Instance : FindObjectOfType<ShopManager>();
        }

        private void SubscribeEvents()
        {
            if (isSubscribed || shopManager == null) return;

            shopManager.OnItemPurchased += HandleShopChanged;
            shopManager.OnItemEquipped += HandleShopChanged;
            isSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!isSubscribed) return;

            if (shopManager != null)
            {
                shopManager.OnItemPurchased -= HandleShopChanged;
                shopManager.OnItemEquipped -= HandleShopChanged;
            }
            isSubscribed = false;
        }

        private void HandleShopChanged(ShopItemData _)
        {
            RefreshAll();
        }

        public void RefreshAll()
        {
            ResolveManager();

            ShopItemData equipped = shopManager != null
                ? shopManager.GetEquippedItemData(ShopItemCategory.Skin)
                : ShopCatalog.GetItem(ShopCatalog.DefaultSkinId);

            if (equipped == null)
            {
                equipped = ShopCatalog.GetItem(ShopCatalog.DefaultSkinId);
            }

            if (equipped != null)
            {
                if (previewSwatch != null) previewSwatch.color = equipped.PreviewColor;
                if (previewNameText != null) previewNameText.text = $"Equipped: {equipped.DisplayName}";
                if (previewDescText != null) previewDescText.text = equipped.Description;
            }

            for (int i = 0; i < cards.Count; i++)
            {
                RefreshCard(cards[i]);
            }
        }

        private void RefreshCard(CharacterCardRefs card)
        {
            if (card == null) return;
            ShopItemData item = ShopCatalog.GetItem(card.ItemId);
            if (item == null) return;

            bool owned = shopManager != null && shopManager.IsOwned(item.Id);
            string equippedId = shopManager != null ? shopManager.GetEquippedItem(item.Category) : ShopCatalog.DefaultSkinId;
            bool selected = owned && equippedId == item.Id;

            if (card.StatusText != null)
            {
                if (selected)
                    card.StatusText.text = "Equipped";
                else if (owned)
                    card.StatusText.text = "Unlocked";
                else
                    card.StatusText.text = $"Locked ({item.Price} coins in Shop)";
            }

            if (card.ActionButton == null || card.ActionButtonText == null) return;

            if (selected)
            {
                card.ActionButton.interactable = false;
                card.ActionButtonText.text = "SELECTED";
                if (card.ActionButtonImage != null) card.ActionButtonImage.color = SelectedButtonColor;
            }
            else if (owned)
            {
                card.ActionButton.interactable = true;
                card.ActionButtonText.text = "SELECT";
                if (card.ActionButtonImage != null) card.ActionButtonImage.color = SelectButtonColor;
            }
            else
            {
                card.ActionButton.interactable = false;
                card.ActionButtonText.text = "LOCKED";
                if (card.ActionButtonImage != null) card.ActionButtonImage.color = LockedButtonColor;
            }
        }

        private void OnSelectClicked(string itemId)
        {
            if (IsGameFinished()) return;

            ResolveManager();
            if (shopManager == null) return;

            ShopItemData item = ShopCatalog.GetItem(itemId);
            if (item == null) return;

            if (!shopManager.IsOwned(item.Id))
            {
                if (messageText != null)
                    messageText.text = $"{item.DisplayName} is locked. Unlock it in the Shop!";
                return;
            }

            if (shopManager.EquipItem(item.Id))
            {
                if (messageText != null)
                    messageText.text = $"Selected {item.DisplayName}!";
                RefreshAll();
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
