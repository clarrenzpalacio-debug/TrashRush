using UnityEngine;
using UnityEngine.UI;
using TrashRush.Upgrade;
using TrashRush.Economy;

namespace TrashRush.UI
{
    /// <summary>
    /// Simple UI panel for the trash‑bag capacity upgrade system.
    /// Shows current level/capacity, coin balance, next upgrade info and a purchase button.
    /// </summary>
    public class BagUpgradeUI : MonoBehaviour
    {
        [Header("UI References (assign in Inspector)")]
        [SerializeField] private Text levelText;
        [SerializeField] private Text capacityText;
        [SerializeField] private Text coinsText;
        [SerializeField] private Text nextCapacityText;
        [SerializeField] private Text priceText;
        [SerializeField] private Button purchaseButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text messageText; // optional feedback label

        private BagUpgradeManager manager;
        private CoinManager coinMgr;
        private bool listenersBound;

        private void Awake()
        {
            ResolveManagers();
            BindButtonListeners();

            // Ensure the panel starts hidden if references were already assigned in Inspector
            if (purchaseButton != null && gameObject != null)
                gameObject.SetActive(false);
        }

        public void BindUI(Text level, Text capacity, Text coins, Text nextCapacity, Text price, Button purchase, Button close, Text message)
        {
            levelText = level;
            capacityText = capacity;
            coinsText = coins;
            nextCapacityText = nextCapacity;
            priceText = price;
            purchaseButton = purchase;
            closeButton = close;
            messageText = message;

            ResolveManagers();
            BindButtonListeners();
        }

        private void ResolveManagers()
        {
            if (manager == null)
                manager = FindObjectOfType<BagUpgradeManager>();
            if (coinMgr == null)
                coinMgr = CoinManager.Instance != null ? CoinManager.Instance : FindObjectOfType<CoinManager>();
        }

        private void BindButtonListeners()
        {
            if (listenersBound) return;
            if (purchaseButton == null && closeButton == null) return;

            if (purchaseButton != null)
                purchaseButton.onClick.AddListener(OnPurchaseClicked);
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);

            listenersBound = true;
        }

        public void Open()
        {
            ResolveManagers();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UpdateAll();
        }

        public void Close()
        {
            gameObject.SetActive(false);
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
            if (manager == null || coinMgr == null) return;

            UpdateAll();
            coinMgr.OnCoinsChanged += OnCoinsChanged;
        }

        private void OnDisable()
        {
            if (coinMgr != null)
                coinMgr.OnCoinsChanged -= OnCoinsChanged;
        }

        private void OnCoinsChanged(int _)
        {
            UpdateCoins();
        }

        private void UpdateCoins()
        {
            if (coinMgr == null) return;
            if (coinsText != null)
                coinsText.text = $"Coins: {coinMgr.Balance}";
            RefreshButtonState();
        }

        private void UpdateAll(bool refreshStatusMessage = true)
        {
            if (manager == null || coinMgr == null) return;

            if (levelText != null)
                levelText.text = $"Level: {manager.CurrentLevel}";
            if (capacityText != null)
                capacityText.text = $"Capacity: {manager.GetCurrentCapacity()}";
            if (nextCapacityText != null)
                nextCapacityText.text = manager.IsMaxLevel ? "Next: MAX" : $"Next: {manager.GetNextCapacity()}";
            if (priceText != null)
                priceText.text = manager.IsMaxLevel ? "Price: MAX" : $"Price: {manager.GetNextPrice()}";
            if (coinsText != null)
                coinsText.text = $"Coins: {coinMgr.Balance}";

            RefreshButtonState(refreshStatusMessage);
        }

        private void RefreshButtonState(bool updateMessage = true)
        {
            if (manager == null || coinMgr == null) return;

            bool canBuy = !manager.IsMaxLevel && coinMgr.CanAfford(manager.GetNextPrice());
            if (purchaseButton != null)
                purchaseButton.interactable = canBuy;

            if (!updateMessage || messageText == null) return;

            if (!canBuy)
            {
                messageText.text = manager.IsMaxLevel ? "Maximum level reached!" : "Not enough coins.";
            }
            else
            {
                messageText.text = string.Empty;
            }
        }

        private void OnPurchaseClicked()
        {
            ResolveManagers();
            if (manager == null) return;

            if (manager.TryPurchaseUpgrade())
            {
                UpdateAll(refreshStatusMessage: false);
                if (messageText != null)
                    messageText.text = manager.IsMaxLevel ? "Upgrade purchased! Maximum level reached!" : "Upgrade purchased!";
            }
            else
            {
                RefreshButtonState(true);
            }
        }
    }
}
