using UnityEngine;
using UnityEngine.UI;
using TrashRush.Core;
using TrashRush.Player;
using System.Collections.Generic;
using TrashRush.Inventory;
using TrashRush.Objectives;
using TrashRush.Economy;
using TrashRush.Upgrade;
using TrashRush.Shop;
using TrashRush.Maps;

namespace TrashRush.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("HUD")]
        [SerializeField] private Text scoreText;
        [SerializeField] private Text timerText;
        [SerializeField] private Text trashCountText;
        [SerializeField] private Text promptText;
        [SerializeField] private Text carriedItemText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Text inventoryCountText;

        [Header("Stamina")]
        [SerializeField] private Image staminaBarFill;

        [Header("Objectives")]
        [SerializeField] private Text collectObjectiveText;
        [SerializeField] private Text recycleObjectiveText;

        [Header("Economy")]
        [SerializeField] private Text coinsText;

        [Header("Bag Upgrade")]
        [SerializeField] private Button upgradeButton;
        [SerializeField] private BagUpgradeUI bagUpgradeUI;

        [Header("Shop")]
        [SerializeField] private Button shopButton;
        [SerializeField] private ShopUI shopUI;

        [Header("Character Selection")]
        [SerializeField] private Button characterSelectButton;
        [SerializeField] private CharacterSelectionUI characterSelectionUI;

        [Header("Map Selection")]
        [SerializeField] private Button mapsButton;
        [SerializeField] private MapSelectionUI mapSelectionUI;

        private SettingsUI settingsUI;

        [Header("Screens")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Text victoryScoreText;
        [SerializeField] private Text gameOverScoreText;

        private PlayerInteraction playerInteraction;
        private TrashBagInventory trashBag;
        private PlayerStamina playerStamina;

        // Runtime references for Victory & Game Over panel details
        private Text victoryCollectedText;
        private Text victoryRecycledText;
        private Text gameOverProgressText;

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
            playerInteraction = FindObjectOfType<PlayerInteraction>();
            if (playerInteraction != null)
            {
                trashBag = playerInteraction.TrashBag;
            }

            // Find stamina via PlayerController
            PlayerController pc = FindObjectOfType<PlayerController>();
            if (pc != null)
            {
                playerStamina = pc.Stamina;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnScoreChanged += UpdateScore;
                GameManager.Instance.OnTimerTick += UpdateTimer;
                GameManager.Instance.OnStateChanged += UpdateStateScreens;
            }

            if (CoinManager.Instance != null)
            {
                CoinManager.Instance.OnCoinsChanged += UpdateCoins;
            }

            UpdateScore(0);
            UpdateTimer(180f);
            EnsureHUDLayout();
            UpdateCoins(CoinManager.Instance != null ? CoinManager.Instance.Balance : 0);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnScoreChanged -= UpdateScore;
                GameManager.Instance.OnTimerTick -= UpdateTimer;
                GameManager.Instance.OnStateChanged -= UpdateStateScreens;
            }

            if (CoinManager.Instance != null)
            {
                CoinManager.Instance.OnCoinsChanged -= UpdateCoins;
            }
        }

        private void EnsureHUDLayout()
        {
            // Preserve ScoreText, TimerText, TrashCountText positions as-is.

            // Resolve or create StaminaBarFill if missing
            if (staminaBarFill == null)
            {
                GameObject foundFill = GameObject.Find("StaminaBarFill");
                if (foundFill != null) staminaBarFill = foundFill.GetComponent<Image>();
                if (staminaBarFill == null) staminaBarFill = CreateStaminaBarUI();
            }

            // Fix StaminaBar & StaminaBarFill positioning (bottom-left, above CarriedItemText)
            if (staminaBarFill != null)
            {
                RectTransform fillRt = staminaBarFill.rectTransform;
                RectTransform barRt = fillRt.parent as RectTransform;

                // Position parent StaminaBar if it's a dedicated bar container (not GameCanvas itself)
                if (barRt != null && barRt.GetComponent<Canvas>() == null)
                {
                    barRt.anchorMin = new Vector2(0f, 0f);
                    barRt.anchorMax = new Vector2(0f, 0f);
                    barRt.pivot = new Vector2(0f, 0f);
                    barRt.anchoredPosition = new Vector2(40f, 90f);
                    barRt.sizeDelta = new Vector2(200f, 18f);

                    Image bgImg = barRt.GetComponent<Image>();
                    if (bgImg != null) bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);

                    // Stretch fill inside background with 2px padding
                    fillRt.anchorMin = Vector2.zero;
                    fillRt.anchorMax = Vector2.one;
                    fillRt.pivot = new Vector2(0.5f, 0.5f);
                    fillRt.offsetMin = new Vector2(2f, 2f);
                    fillRt.offsetMax = new Vector2(-2f, -2f);
                }
                else
                {
                    fillRt.anchorMin = new Vector2(0f, 0f);
                    fillRt.anchorMax = new Vector2(0f, 0f);
                    fillRt.pivot = new Vector2(0f, 0f);
                    fillRt.anchoredPosition = new Vector2(40f, 90f);
                    fillRt.sizeDelta = new Vector2(200f, 18f);
                }

                // Image.Type.Filled requires a sprite to render fillAmount properly
                if (staminaBarFill.sprite == null)
                {
                    Texture2D tex = Texture2D.whiteTexture;
                    staminaBarFill.sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                }

                staminaBarFill.type = Image.Type.Filled;
                staminaBarFill.fillMethod = Image.FillMethod.Horizontal;
                staminaBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
                staminaBarFill.color = new Color(0.30f, 0.85f, 0.35f); // initial green
            }

            // Resolve or create ObjectiveTexts if missing
            if (collectObjectiveText == null)
            {
                GameObject foundCollect = GameObject.Find("CollectObjectiveText");
                if (foundCollect != null) collectObjectiveText = foundCollect.GetComponent<Text>();
                if (collectObjectiveText == null) collectObjectiveText = CreateObjectiveTextUI("CollectObjectiveText", "Trash collected: 0/20");
            }

            if (recycleObjectiveText == null)
            {
                GameObject foundRecycle = GameObject.Find("RecycleObjectiveText");
                if (foundRecycle != null) recycleObjectiveText = foundRecycle.GetComponent<Text>();
                if (recycleObjectiveText == null) recycleObjectiveText = CreateObjectiveTextUI("RecycleObjectiveText", "Correctly recycled: 0/20");
            }

            // Fix CollectObjectiveText & RecycleObjectiveText (upper-right, below TrashCountText, consistent 60px right padding)
            ConfigureObjectiveText(collectObjectiveText, new Vector2(-60f, -110f));
            ConfigureObjectiveText(recycleObjectiveText, new Vector2(-60f, -148f));

            // Resolve or create CoinsText (top-left, below ScoreText)
            if (coinsText == null)
            {
                GameObject foundCoins = GameObject.Find("CoinsText");
                if (foundCoins != null) coinsText = foundCoins.GetComponent<Text>();
                if (coinsText == null) coinsText = CreateCoinsTextUI();
            }
            ConfigureCoinsText(coinsText);

            // Ensure Victory, Game-Over, and Pause panels have functional text and buttons
            EnsureEndgamePanels();
            EnsurePausePanel();
            EnsureSettingsPanel();

            // Ensure BagUpgradePanel and UpgradeButton exist and are wired
            EnsureBagUpgradePanel();
            EnsureUpgradeButton();

            // Ensure ShopPanel and ShopButton exist and are wired
            EnsureShopPanel();
            EnsureShopButton();

            // Ensure CharacterSelectionPanel and CharacterSelectButton exist and are wired
            EnsureCharacterSelectionPanel();
            EnsureCharacterSelectButton();

            // Ensure MapSelectionPanel and MapsButton exist and are wired
            EnsureMapSelectionPanel();
            EnsureMapsButton();
        }

        private Image CreateStaminaBarUI()
        {
            GameObject bgObj = GameObject.Find("StaminaBar");
            if (bgObj == null)
            {
                bgObj = new GameObject("StaminaBar");
                bgObj.transform.SetParent(transform, false);
                Image bgImg = bgObj.AddComponent<Image>();
                bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
                bgImg.raycastTarget = false;
            }

            GameObject fillObj = new GameObject("StaminaBarFill");
            fillObj.transform.SetParent(bgObj.transform, false);
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.raycastTarget = false;
            return fillImg;
        }

        private Text CreateObjectiveTextUI(string objName, string defaultText)
        {
            GameObject obj = new GameObject(objName);
            obj.transform.SetParent(transform, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.fontSize = 22;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.text = defaultText;
            txt.raycastTarget = false;
            return txt;
        }

        private Text CreateCoinsTextUI()
        {
            GameObject obj = new GameObject("CoinsText");
            obj.transform.SetParent(transform, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.fontSize = 26;
            txt.fontStyle = FontStyle.Bold;
            txt.color = new Color(1f, 0.84f, 0.20f);
            txt.text = "COINS: 0";
            txt.raycastTarget = false;
            return txt;
        }

        private static void ConfigureCoinsText(Text txt)
        {
            if (txt == null) return;
            RectTransform rt = txt.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(30f, -105f);
            rt.sizeDelta = new Vector2(300f, 40f);
            txt.alignment = TextAnchor.MiddleLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private static void ConfigureObjectiveText(Text objText, Vector2 anchoredPos)
        {
            if (objText == null) return;
            RectTransform rt = objText.rectTransform;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(420f, 36f);
            objText.alignment = TextAnchor.MiddleRight;
            objText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void Update()
        {
            if (playerInteraction == null)
            {
                playerInteraction = FindObjectOfType<PlayerInteraction>();
                if (playerInteraction != null)
                {
                    trashBag = playerInteraction.TrashBag;
                }
            }

            if (playerInteraction != null)
            {
                // Dynamic contextual prompt
                if (promptText != null)
                {
                    promptText.text = playerInteraction.GetCurrentPrompt();
                }

                // ── Inventory / Bag display ─────────────────────────────
                if (carriedItemText != null)
                {
                    if (trashBag != null && trashBag.ItemCount > 0)
                    {
                        string summary = trashBag.GetContentsSummary();
                        carriedItemText.text = $"BAG: {summary}";
                    }
                    else
                    {
                        carriedItemText.text = "BAG: Empty";
                    }
                }

                // Inventory count (e.g. "3/10")
                if (inventoryCountText != null && trashBag != null)
                {
                    inventoryCountText.text = $"{trashBag.ItemCount}/{trashBag.Capacity}";

                    // Color the text red when full
                    if (trashBag.IsFull)
                        inventoryCountText.color = new Color(1f, 0.27f, 0.27f); // red
                    else
                        inventoryCountText.color = Color.white;
                }

                // Toast Feedback notification
                if (feedbackText != null)
                {
                    string fb = playerInteraction.FeedbackMessage;
                    feedbackText.text = fb;
                    feedbackText.gameObject.SetActive(!string.IsNullOrEmpty(fb));
                }
            }

            if (GameManager.Instance != null && trashCountText != null)
            {
                trashCountText.text = $"CLEANED: {GameManager.Instance.SortedTrashCount} / {GameManager.Instance.TotalTrashCount}";
            }

            // ── Stamina bar ─────────────────────────────────────────────
            UpdateStaminaBar();

            // ── Mission Objectives ──────────────────────────────────────
            UpdateObjectivesHUD();
        }

        private void UpdateObjectivesHUD()
        {
            if (ObjectiveManager.Instance == null) return;

            if (collectObjectiveText != null)
            {
                collectObjectiveText.text = $"Trash collected: {ObjectiveManager.Instance.DisplayedCollectedCount}/{ObjectiveManager.Instance.CollectTarget}";
            }

            if (recycleObjectiveText != null)
            {
                recycleObjectiveText.text = $"Correctly recycled: {ObjectiveManager.Instance.DisplayedRecycledCount}/{ObjectiveManager.Instance.RecycleTarget}";
            }
        }

        private void UpdateStaminaBar()
        {
            if (staminaBarFill == null) return;

            // Find stamina if not cached yet
            if (playerStamina == null)
            {
                PlayerController pc = FindObjectOfType<PlayerController>();
                if (pc != null) playerStamina = pc.Stamina;
                if (playerStamina == null) return;
            }

            float ratio = playerStamina.StaminaRatio;
            staminaBarFill.fillAmount = ratio;

            // Color: green > 50%, yellow 25-50%, red < 25%
            if (ratio > 0.5f)
                staminaBarFill.color = new Color(0.30f, 0.85f, 0.35f); // green
            else if (ratio > 0.25f)
                staminaBarFill.color = new Color(0.95f, 0.80f, 0.20f); // yellow
            else
                staminaBarFill.color = new Color(0.90f, 0.25f, 0.25f); // red
        }

        private string GetCategoryHexColor(TrashCategory cat)
        {
            switch (cat)
            {
                case TrashCategory.Paper:   return "#1E88E5"; // Blue
                case TrashCategory.Plastic: return "#FDD835"; // Yellow
                case TrashCategory.Metal:   return "#E53935"; // Red
                case TrashCategory.Organic: return "#43A047"; // Green
                default: return "#FFFFFF";
            }
        }

        public void BindUI(Text score, Text timer, Text trashCount, Text prompt, GameObject pause, GameObject victory, GameObject gameOver, Text vScore, Text goScore)
        {
            BindUI(score, timer, trashCount, prompt, null, null, pause, victory, gameOver, vScore, goScore);
        }

        public void BindUI(Text score, Text timer, Text trashCount, Text prompt, Text carriedItem, Text feedback, GameObject pause, GameObject victory, GameObject gameOver, Text vScore, Text goScore)
        {
            scoreText = score;
            timerText = timer;
            trashCountText = trashCount;
            promptText = prompt;
            carriedItemText = carriedItem;
            feedbackText = feedback;
            pausePanel = pause;
            victoryPanel = victory;
            gameOverPanel = gameOver;
            victoryScoreText = vScore;
            gameOverScoreText = goScore;
        }

        private void UpdateScore(int score)
        {
            if (scoreText != null)
                scoreText.text = $"SCORE: {score:D4}";
        }

        private void UpdateCoins(int coins)
        {
            if (coinsText != null)
                coinsText.text = $"COINS: {coins}";
        }

        private void UpdateTimer(float time)
        {
            if (timerText != null)
            {
                int minutes = Mathf.FloorToInt(time / 60F);
                int seconds = Mathf.FloorToInt(time % 60F);
                timerText.text = $"TIME: {minutes:00}:{seconds:00}";
            }
        }

        private void UpdateStateScreens(GameState state)
        {
            if (pausePanel != null)
            {
                bool showPause = state == GameState.Paused && !HasActiveModalPanel();
                pausePanel.SetActive(showPause);
                if (showPause)
                {
                    pausePanel.transform.SetAsLastSibling();
                }
            }

            int score = GameManager.Instance != null ? GameManager.Instance.CurrentScore : 0;
            int collected = ObjectiveManager.Instance != null ? ObjectiveManager.Instance.DisplayedCollectedCount : 0;
            int collectTarget = ObjectiveManager.Instance != null ? ObjectiveManager.Instance.CollectTarget : 16;
            int recycled = ObjectiveManager.Instance != null ? ObjectiveManager.Instance.DisplayedRecycledCount : 0;
            int recycleTarget = ObjectiveManager.Instance != null ? ObjectiveManager.Instance.RecycleTarget : 16;

            if (victoryPanel != null)
            {
                bool won = state == GameState.Won;
                victoryPanel.SetActive(won);
                if (won)
                {
                    if (bagUpgradeUI != null) bagUpgradeUI.Close();
                    if (shopUI != null) shopUI.Close();
                    if (characterSelectionUI != null) characterSelectionUI.Close();
                    if (mapSelectionUI != null) mapSelectionUI.Close();
                    if (settingsUI != null) settingsUI.Close();
                    victoryPanel.transform.SetAsLastSibling();
                    if (victoryScoreText != null) victoryScoreText.text = $"Final Score: {score}";
                    if (victoryCollectedText != null) victoryCollectedText.text = $"Trash Collected: {collected}/{collectTarget}";
                    if (victoryRecycledText != null) victoryRecycledText.text = $"Correctly Recycled: {recycled}/{recycleTarget}";
                }
            }

            if (gameOverPanel != null)
            {
                bool lost = state == GameState.Lost;
                gameOverPanel.SetActive(lost);
                if (lost)
                {
                    if (bagUpgradeUI != null) bagUpgradeUI.Close();
                    if (shopUI != null) shopUI.Close();
                    if (characterSelectionUI != null) characterSelectionUI.Close();
                    if (mapSelectionUI != null) mapSelectionUI.Close();
                    if (settingsUI != null) settingsUI.Close();
                    gameOverPanel.transform.SetAsLastSibling();
                    if (gameOverScoreText != null) gameOverScoreText.text = $"Final Score: {score}";
                    if (gameOverProgressText != null) gameOverProgressText.text = $"Mission Progress: Collected {collected}/{collectTarget} | Recycled {recycled}/{recycleTarget}";
                }
            }
        }

        private void EnsureEndgamePanels()
        {
            if (victoryPanel == null) victoryPanel = GameObject.Find("VictoryPanel");
            if (victoryPanel == null) victoryPanel = CreateOverlayPanel("VictoryPanel");
            BuildVictoryPanelContent(victoryPanel);
            victoryPanel.SetActive(false);

            if (gameOverPanel == null) gameOverPanel = GameObject.Find("GameOverPanel");
            if (gameOverPanel == null) gameOverPanel = CreateOverlayPanel("GameOverPanel");
            BuildGameOverPanelContent(gameOverPanel);
            gameOverPanel.SetActive(false);
        }

        private GameObject CreateOverlayPanel(string panelName)
        {
            GameObject panel = new GameObject(panelName);
            panel.transform.SetParent(transform, false);
            RectTransform rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            Image bg = panel.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.78f);
            return panel;
        }

        private void BuildVictoryPanelContent(GameObject panel)
        {
            ClearChildren(panel.transform);
            CreatePanelText(panel.transform, "TitleText", "MISSION COMPLETED!", 44, new Color(0.30f, 0.90f, 0.40f), new Vector2(0f, 130f));
            victoryScoreText = CreatePanelText(panel.transform, "FinalScoreText", "Final Score: 0", 28, Color.white, new Vector2(0f, 55f));
            victoryCollectedText = CreatePanelText(panel.transform, "CollectedText", "Trash Collected: 0/16", 24, Color.white, new Vector2(0f, 10f));
            victoryRecycledText = CreatePanelText(panel.transform, "RecycledText", "Correctly Recycled: 0/16", 24, Color.white, new Vector2(0f, -30f));

            CreatePanelButton(panel.transform, "RestartButton", "Restart", new Vector2(-115f, -110f), new Color(0.20f, 0.65f, 0.30f), OnRestartClicked);
            CreatePanelButton(panel.transform, "MainMenuButton", "Main Menu", new Vector2(115f, -110f), new Color(0.30f, 0.45f, 0.65f), OnMainMenuClicked);
        }

        private void BuildGameOverPanelContent(GameObject panel)
        {
            ClearChildren(panel.transform);
            CreatePanelText(panel.transform, "TitleText", "GAME OVER", 44, new Color(0.95f, 0.30f, 0.30f), new Vector2(0f, 130f));
            CreatePanelText(panel.transform, "ReasonText", "Time Expired! Mission Failed.", 22, new Color(1f, 0.85f, 0.40f), new Vector2(0f, 80f));
            gameOverScoreText = CreatePanelText(panel.transform, "FinalScoreText", "Final Score: 0", 28, Color.white, new Vector2(0f, 25f));
            gameOverProgressText = CreatePanelText(panel.transform, "ProgressText", "Mission Progress: Collected 0/16 | Recycled 0/16", 22, Color.white, new Vector2(0f, -20f));

            CreatePanelButton(panel.transform, "RestartButton", "Restart", new Vector2(-115f, -100f), new Color(0.20f, 0.65f, 0.30f), OnRestartClicked);
            CreatePanelButton(panel.transform, "MainMenuButton", "Main Menu", new Vector2(115f, -100f), new Color(0.30f, 0.45f, 0.65f), OnMainMenuClicked);
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }
        }

        private static Text CreatePanelText(Transform parent, string name, string content, int fontSize, Color color, Vector2 pos)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;

            RectTransform rt = txt.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(700f, 50f);
            return txt;
        }

        private static void CreatePanelButton(Transform parent, string name, string label, Vector2 pos, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(200f, 52f);

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            GameObject lblObj = new GameObject("Text");
            lblObj.transform.SetParent(btnObj.transform, false);
            Text txt = lblObj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.fontSize = 24;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = label;

            RectTransform lblRt = txt.rectTransform;
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.sizeDelta = Vector2.zero;
        }

        private void EnsureBagUpgradePanel()
        {
            if (FindObjectOfType<BagUpgradeManager>() == null)
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.gameObject.AddComponent<BagUpgradeManager>();
                else
                    gameObject.AddComponent<BagUpgradeManager>();
            }

            if (bagUpgradeUI == null)
            {
                GameObject existingPanel = GameObject.Find("BagUpgradePanel");
                if (existingPanel != null)
                {
                    bagUpgradeUI = existingPanel.GetComponent<BagUpgradeUI>();
                }
            }

            if (bagUpgradeUI != null)
            {
                bagUpgradeUI.Close();
                return;
            }

            GameObject panelObj = new GameObject("BagUpgradePanel");
            panelObj.transform.SetParent(transform, false);
            RectTransform panelRt = panelObj.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(460f, 400f);

            Image panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.10f, 0.12f, 0.16f, 0.95f);

            CreatePanelText(panelObj.transform, "TitleText", "BAG UPGRADE", 30, new Color(0.30f, 0.85f, 0.95f), new Vector2(0f, 155f));
            Text levelTxt = CreatePanelText(panelObj.transform, "LevelText", "Level: 1", 22, Color.white, new Vector2(0f, 100f));
            Text capacityTxt = CreatePanelText(panelObj.transform, "CapacityText", "Capacity: 10", 22, Color.white, new Vector2(0f, 65f));
            Text coinsTxt = CreatePanelText(panelObj.transform, "CoinsText", "Coins: 0", 22, new Color(1f, 0.84f, 0.20f), new Vector2(0f, 30f));
            Text nextCapTxt = CreatePanelText(panelObj.transform, "NextCapacityText", "Next: 15", 22, new Color(0.65f, 0.95f, 0.65f), new Vector2(0f, -5f));
            Text priceTxt = CreatePanelText(panelObj.transform, "PriceText", "Price: 50", 22, Color.white, new Vector2(0f, -40f));
            Text msgTxt = CreatePanelText(panelObj.transform, "MessageText", string.Empty, 18, new Color(1f, 0.85f, 0.35f), new Vector2(0f, -80f));

            Button purchaseBtn = CreateSimpleButton(panelObj.transform, "PurchaseButton", "PURCHASE", new Vector2(-95f, -140f), new Vector2(170f, 46f), new Color(0.20f, 0.68f, 0.32f), 20);
            Button closeBtn = CreateSimpleButton(panelObj.transform, "CloseButton", "CLOSE", new Vector2(95f, -140f), new Vector2(150f, 46f), new Color(0.45f, 0.45f, 0.50f), 20);

            bagUpgradeUI = panelObj.AddComponent<BagUpgradeUI>();
            bagUpgradeUI.BindUI(levelTxt, capacityTxt, coinsTxt, nextCapTxt, priceTxt, purchaseBtn, closeBtn, msgTxt);
            bagUpgradeUI.Close();
        }

        private void EnsureUpgradeButton()
        {
            if (upgradeButton == null)
            {
                GameObject existingBtn = GameObject.Find("UpgradeButton");
                if (existingBtn != null)
                {
                    upgradeButton = existingBtn.GetComponent<Button>();
                }
            }

            if (upgradeButton == null)
            {
                GameObject btnObj = new GameObject("UpgradeButton");
                btnObj.transform.SetParent(transform, false);

                RectTransform rt = btnObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-40f, 40f);
                rt.sizeDelta = new Vector2(180f, 52f);

                Image img = btnObj.AddComponent<Image>();
                img.color = new Color(0.16f, 0.56f, 0.78f, 0.95f);

                upgradeButton = btnObj.AddComponent<Button>();
                upgradeButton.targetGraphic = img;

                GameObject lblObj = new GameObject("Text");
                lblObj.transform.SetParent(btnObj.transform, false);
                Text txt = lblObj.AddComponent<Text>();
                txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                txt.fontSize = 20;
                txt.fontStyle = FontStyle.Bold;
                txt.color = Color.white;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.text = "UPGRADE BAG";

                RectTransform lblRt = txt.rectTransform;
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.sizeDelta = Vector2.zero;
            }

            upgradeButton.gameObject.SetActive(true);
            upgradeButton.onClick.RemoveListener(OnUpgradeButtonClicked);
            upgradeButton.onClick.AddListener(OnUpgradeButtonClicked);

            // Keep UpgradeButton above PausePanel so it remains accessible when paused,
            // while BagUpgradePanel renders above UpgradeButton when opened.
            if (pausePanel != null && upgradeButton.transform.GetSiblingIndex() < pausePanel.transform.GetSiblingIndex())
            {
                upgradeButton.transform.SetSiblingIndex(pausePanel.transform.GetSiblingIndex() + 1);
            }
            if (bagUpgradeUI != null && bagUpgradeUI.transform.GetSiblingIndex() < upgradeButton.transform.GetSiblingIndex())
            {
                bagUpgradeUI.transform.SetAsLastSibling();
            }
        }

        private static Button CreateSimpleButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, int fontSize)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;

            GameObject lblObj = new GameObject("Text");
            lblObj.transform.SetParent(btnObj.transform, false);
            Text txt = lblObj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = label;

            RectTransform lblRt = txt.rectTransform;
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.sizeDelta = Vector2.zero;

            return btn;
        }

        private void OnUpgradeButtonClicked()
        {
            if (shopUI != null) shopUI.Close();
            if (characterSelectionUI != null) characterSelectionUI.Close();
            if (mapSelectionUI != null) mapSelectionUI.Close();
            if (bagUpgradeUI != null) bagUpgradeUI.Toggle();
        }

        private void EnsureShopPanel()
        {
            if (ShopManager.Instance == null && FindObjectOfType<ShopManager>() == null)
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.gameObject.AddComponent<ShopManager>();
                else
                    gameObject.AddComponent<ShopManager>();
            }

            if (shopUI == null)
            {
                GameObject existingPanel = GameObject.Find("ShopPanel");
                if (existingPanel != null)
                {
                    shopUI = existingPanel.GetComponent<ShopUI>();
                }
            }

            if (shopUI != null)
            {
                shopUI.Close();
                return;
            }

            GameObject panelObj = new GameObject("ShopPanel");
            panelObj.transform.SetParent(transform, false);
            RectTransform panelRt = panelObj.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(640f, 520f);

            Image panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.10f, 0.12f, 0.16f, 0.96f);

            CreatePanelText(panelObj.transform, "TitleText", "SHOP", 32, new Color(0.30f, 0.85f, 0.95f), new Vector2(0f, 220f));
            Text coinsTxt = CreatePanelText(panelObj.transform, "ShopCoinsText", "COINS: 0", 22, new Color(1f, 0.84f, 0.20f), new Vector2(0f, 182f));
            Text msgTxt = CreatePanelText(panelObj.transform, "ShopMessageText", string.Empty, 18, new Color(1f, 0.85f, 0.35f), new Vector2(0f, -172f));

            Button closeBtn = CreateSimpleButton(panelObj.transform, "ShopCloseButton", "CLOSE", new Vector2(0f, -218f), new Vector2(160f, 44f), new Color(0.45f, 0.45f, 0.50f), 20);

            shopUI = panelObj.AddComponent<ShopUI>();
            shopUI.BindUI(coinsTxt, msgTxt, closeBtn);

            IReadOnlyList<ShopItemData> items = ShopCatalog.GetAllItems();
            float startY = 115f;
            float rowSpacing = 74f;
            for (int i = 0; i < items.Count; i++)
            {
                ShopItemData item = items[i];
                float y = startY - i * rowSpacing;

                GameObject cardObj = new GameObject($"Card_{item.Id}");
                cardObj.transform.SetParent(panelObj.transform, false);
                RectTransform cardRt = cardObj.AddComponent<RectTransform>();
                cardRt.anchorMin = new Vector2(0.5f, 0.5f);
                cardRt.anchorMax = new Vector2(0.5f, 0.5f);
                cardRt.pivot = new Vector2(0.5f, 0.5f);
                cardRt.anchoredPosition = new Vector2(0f, y);
                cardRt.sizeDelta = new Vector2(580f, 62f);

                Image cardBg = cardObj.AddComponent<Image>();
                cardBg.color = new Color(0.16f, 0.19f, 0.25f, 0.95f);

                // Color preview swatch
                GameObject swatchObj = new GameObject("ColorSwatch");
                swatchObj.transform.SetParent(cardObj.transform, false);
                RectTransform swatchRt = swatchObj.AddComponent<RectTransform>();
                swatchRt.anchorMin = new Vector2(0f, 0.5f);
                swatchRt.anchorMax = new Vector2(0f, 0.5f);
                swatchRt.pivot = new Vector2(0f, 0.5f);
                swatchRt.anchoredPosition = new Vector2(14f, 0f);
                swatchRt.sizeDelta = new Vector2(36f, 36f);
                Image swatchImg = swatchObj.AddComponent<Image>();
                swatchImg.color = item.PreviewColor;

                // Skin name
                Text nameTxt = CreatePanelText(cardObj.transform, "NameText", item.DisplayName, 20, Color.white, new Vector2(-105f, 0f));
                nameTxt.alignment = TextAnchor.MiddleLeft;
                nameTxt.rectTransform.sizeDelta = new Vector2(220f, 40f);

                // Price / status label
                Text priceTxt = CreatePanelText(cardObj.transform, "PriceText", item.Price <= 0 ? "Free" : $"{item.Price} coins", 18, new Color(0.85f, 0.88f, 0.92f), new Vector2(65f, 0f));
                priceTxt.alignment = TextAnchor.MiddleCenter;
                priceTxt.rectTransform.sizeDelta = new Vector2(120f, 40f);

                // Action button (BUY / EQUIP / EQUIPPED)
                Button actionBtn = CreateSimpleButton(cardObj.transform, "ActionButton", "BUY", new Vector2(205f, 0f), new Vector2(130f, 40f), new Color(0.20f, 0.68f, 0.32f), 18);
                Image actionImg = actionBtn.GetComponent<Image>();
                Text actionTxt = actionBtn.GetComponentInChildren<Text>();

                shopUI.RegisterCard(item.Id, actionBtn, actionImg, actionTxt, priceTxt);
            }

            shopUI.RefreshAll();
            panelObj.SetActive(false);
        }

        private void EnsureShopButton()
        {
            if (shopButton == null)
            {
                GameObject existingBtn = GameObject.Find("ShopButton");
                if (existingBtn != null)
                {
                    shopButton = existingBtn.GetComponent<Button>();
                }
            }

            if (shopButton == null)
            {
                GameObject btnObj = new GameObject("ShopButton");
                btnObj.transform.SetParent(transform, false);

                RectTransform rt = btnObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-235f, 40f);
                rt.sizeDelta = new Vector2(140f, 52f);

                Image img = btnObj.AddComponent<Image>();
                img.color = new Color(0.85f, 0.55f, 0.16f, 0.95f);

                shopButton = btnObj.AddComponent<Button>();
                shopButton.targetGraphic = img;

                GameObject lblObj = new GameObject("Text");
                lblObj.transform.SetParent(btnObj.transform, false);
                Text txt = lblObj.AddComponent<Text>();
                txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                txt.fontSize = 20;
                txt.fontStyle = FontStyle.Bold;
                txt.color = Color.white;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.text = "SHOP";

                RectTransform lblRt = txt.rectTransform;
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.sizeDelta = Vector2.zero;
            }

            shopButton.gameObject.SetActive(true);
            shopButton.onClick.RemoveListener(OnShopButtonClicked);
            shopButton.onClick.AddListener(OnShopButtonClicked);

            if (pausePanel != null && shopButton.transform.GetSiblingIndex() < pausePanel.transform.GetSiblingIndex())
            {
                shopButton.transform.SetSiblingIndex(pausePanel.transform.GetSiblingIndex() + 1);
            }
            if (shopUI != null && shopUI.transform.GetSiblingIndex() < shopButton.transform.GetSiblingIndex())
            {
                shopUI.transform.SetAsLastSibling();
            }
        }

        private void OnShopButtonClicked()
        {
            if (bagUpgradeUI != null) bagUpgradeUI.Close();
            if (characterSelectionUI != null) characterSelectionUI.Close();
            if (mapSelectionUI != null) mapSelectionUI.Close();
            if (shopUI != null) shopUI.Toggle();
        }

        private void EnsureCharacterSelectionPanel()
        {
            if (characterSelectionUI == null)
            {
                GameObject existingPanel = GameObject.Find("CharacterSelectionPanel");
                if (existingPanel != null)
                {
                    characterSelectionUI = existingPanel.GetComponent<CharacterSelectionUI>();
                }
            }

            if (characterSelectionUI != null)
            {
                characterSelectionUI.Close();
                return;
            }

            GameObject panelObj = new GameObject("CharacterSelectionPanel");
            panelObj.transform.SetParent(transform, false);
            RectTransform panelRt = panelObj.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(640f, 540f);

            Image panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.10f, 0.12f, 0.16f, 0.96f);

            CreatePanelText(panelObj.transform, "TitleText", "CHARACTERS", 30, new Color(0.30f, 0.85f, 0.95f), new Vector2(0f, 232f));

            // Preview header
            GameObject previewSwatchObj = new GameObject("PreviewSwatch");
            previewSwatchObj.transform.SetParent(panelObj.transform, false);
            RectTransform psRt = previewSwatchObj.AddComponent<RectTransform>();
            psRt.anchorMin = new Vector2(0.5f, 0.5f);
            psRt.anchorMax = new Vector2(0.5f, 0.5f);
            psRt.pivot = new Vector2(0.5f, 0.5f);
            psRt.anchoredPosition = new Vector2(-210f, 178f);
            psRt.sizeDelta = new Vector2(44f, 44f);
            Image previewSwatch = previewSwatchObj.AddComponent<Image>();

            Text previewName = CreatePanelText(panelObj.transform, "PreviewNameText", "Equipped: Classic Eco", 20, Color.white, new Vector2(30f, 190f));
            previewName.alignment = TextAnchor.MiddleLeft;
            previewName.rectTransform.sizeDelta = new Vector2(400f, 30f);

            Text previewDesc = CreatePanelText(panelObj.transform, "PreviewDescText", string.Empty, 16, new Color(0.78f, 0.82f, 0.88f), new Vector2(30f, 164f));
            previewDesc.alignment = TextAnchor.MiddleLeft;
            previewDesc.rectTransform.sizeDelta = new Vector2(400f, 26f);

            Text msgTxt = CreatePanelText(panelObj.transform, "CharacterMessageText", string.Empty, 18, new Color(1f, 0.85f, 0.35f), new Vector2(0f, -182f));
            Button closeBtn = CreateSimpleButton(panelObj.transform, "CharacterCloseButton", "CLOSE", new Vector2(0f, -228f), new Vector2(160f, 44f), new Color(0.45f, 0.45f, 0.50f), 20);

            characterSelectionUI = panelObj.AddComponent<CharacterSelectionUI>();
            characterSelectionUI.BindUI(previewSwatch, previewName, previewDesc, msgTxt, closeBtn);

            IReadOnlyList<ShopItemData> items = ShopCatalog.GetAllItems();
            float startY = 100f;
            float rowSpacing = 70f;
            for (int i = 0; i < items.Count; i++)
            {
                ShopItemData item = items[i];
                float y = startY - i * rowSpacing;

                GameObject cardObj = new GameObject($"CharCard_{item.Id}");
                cardObj.transform.SetParent(panelObj.transform, false);
                RectTransform cardRt = cardObj.AddComponent<RectTransform>();
                cardRt.anchorMin = new Vector2(0.5f, 0.5f);
                cardRt.anchorMax = new Vector2(0.5f, 0.5f);
                cardRt.pivot = new Vector2(0.5f, 0.5f);
                cardRt.anchoredPosition = new Vector2(0f, y);
                cardRt.sizeDelta = new Vector2(580f, 58f);

                Image cardBg = cardObj.AddComponent<Image>();
                cardBg.color = new Color(0.16f, 0.19f, 0.25f, 0.95f);

                GameObject swatchObj = new GameObject("ColorSwatch");
                swatchObj.transform.SetParent(cardObj.transform, false);
                RectTransform swatchRt = swatchObj.AddComponent<RectTransform>();
                swatchRt.anchorMin = new Vector2(0f, 0.5f);
                swatchRt.anchorMax = new Vector2(0f, 0.5f);
                swatchRt.pivot = new Vector2(0f, 0.5f);
                swatchRt.anchoredPosition = new Vector2(14f, 0f);
                swatchRt.sizeDelta = new Vector2(34f, 34f);
                Image swatchImg = swatchObj.AddComponent<Image>();
                swatchImg.color = item.PreviewColor;

                Text nameTxt = CreatePanelText(cardObj.transform, "NameText", item.DisplayName, 20, Color.white, new Vector2(-115f, 0f));
                nameTxt.alignment = TextAnchor.MiddleLeft;
                nameTxt.rectTransform.sizeDelta = new Vector2(200f, 38f);

                Text statusTxt = CreatePanelText(cardObj.transform, "StatusText", "Unlocked", 16, new Color(0.85f, 0.88f, 0.92f), new Vector2(55f, 0f));
                statusTxt.alignment = TextAnchor.MiddleCenter;
                statusTxt.rectTransform.sizeDelta = new Vector2(150f, 38f);

                Button actionBtn = CreateSimpleButton(cardObj.transform, "SelectButton", "SELECT", new Vector2(205f, 0f), new Vector2(130f, 38f), new Color(0.16f, 0.56f, 0.78f), 18);
                Image actionImg = actionBtn.GetComponent<Image>();
                Text actionTxt = actionBtn.GetComponentInChildren<Text>();

                characterSelectionUI.RegisterCard(item.Id, actionBtn, actionImg, actionTxt, statusTxt);
            }

            characterSelectionUI.RefreshAll();
            panelObj.SetActive(false);
        }

        private void EnsureCharacterSelectButton()
        {
            if (characterSelectButton == null)
            {
                GameObject existingBtn = GameObject.Find("CharacterSelectButton");
                if (existingBtn != null)
                {
                    characterSelectButton = existingBtn.GetComponent<Button>();
                }
            }

            if (characterSelectButton == null)
            {
                GameObject btnObj = new GameObject("CharacterSelectButton");
                btnObj.transform.SetParent(transform, false);

                RectTransform rt = btnObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-390f, 40f);
                rt.sizeDelta = new Vector2(170f, 52f);

                Image img = btnObj.AddComponent<Image>();
                img.color = new Color(0.35f, 0.48f, 0.78f, 0.95f);

                characterSelectButton = btnObj.AddComponent<Button>();
                characterSelectButton.targetGraphic = img;

                GameObject lblObj = new GameObject("Text");
                lblObj.transform.SetParent(btnObj.transform, false);
                Text txt = lblObj.AddComponent<Text>();
                txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                txt.fontSize = 20;
                txt.fontStyle = FontStyle.Bold;
                txt.color = Color.white;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.text = "CHARACTERS";

                RectTransform lblRt = txt.rectTransform;
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.sizeDelta = Vector2.zero;
            }

            characterSelectButton.gameObject.SetActive(true);
            characterSelectButton.onClick.RemoveListener(OnCharacterSelectButtonClicked);
            characterSelectButton.onClick.AddListener(OnCharacterSelectButtonClicked);

            if (pausePanel != null && characterSelectButton.transform.GetSiblingIndex() < pausePanel.transform.GetSiblingIndex())
            {
                characterSelectButton.transform.SetSiblingIndex(pausePanel.transform.GetSiblingIndex() + 1);
            }
            if (characterSelectionUI != null && characterSelectionUI.transform.GetSiblingIndex() < characterSelectButton.transform.GetSiblingIndex())
            {
                characterSelectionUI.transform.SetAsLastSibling();
            }
        }

        private void OnCharacterSelectButtonClicked()
        {
            if (bagUpgradeUI != null) bagUpgradeUI.Close();
            if (shopUI != null) shopUI.Close();
            if (mapSelectionUI != null) mapSelectionUI.Close();
            if (characterSelectionUI != null) characterSelectionUI.Toggle();
        }

        private void EnsureMapSelectionPanel()
        {
            if (MapProgressionManager.Instance == null && FindObjectOfType<MapProgressionManager>() == null)
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.gameObject.AddComponent<MapProgressionManager>();
                else
                    gameObject.AddComponent<MapProgressionManager>();
            }

            if (mapSelectionUI == null)
            {
                GameObject existingPanel = GameObject.Find("MapSelectionPanel");
                if (existingPanel != null)
                {
                    mapSelectionUI = existingPanel.GetComponent<MapSelectionUI>();
                }
            }

            if (mapSelectionUI != null)
            {
                mapSelectionUI.Close();
                return;
            }

            GameObject panelObj = new GameObject("MapSelectionPanel");
            panelObj.transform.SetParent(transform, false);
            RectTransform panelRt = panelObj.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(640f, 400f);

            Image panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.10f, 0.12f, 0.16f, 0.96f);

            CreatePanelText(panelObj.transform, "TitleText", "MAPS", 32, new Color(0.30f, 0.85f, 0.95f), new Vector2(0f, 160f));
            Text msgTxt = CreatePanelText(panelObj.transform, "MapMessageText", string.Empty, 18, new Color(1f, 0.85f, 0.35f), new Vector2(0f, -100f));

            Button playBtn = CreateSimpleButton(panelObj.transform, "MapPlayButton", "PLAY", new Vector2(-95f, -150f), new Vector2(160f, 44f), new Color(0.20f, 0.68f, 0.32f), 20);
            Button backBtn = CreateSimpleButton(panelObj.transform, "MapBackButton", "BACK", new Vector2(95f, -150f), new Vector2(160f, 44f), new Color(0.45f, 0.45f, 0.50f), 20);

            mapSelectionUI = panelObj.AddComponent<MapSelectionUI>();
            mapSelectionUI.BindUI(msgTxt, playBtn, backBtn);

            IReadOnlyList<MapData> maps = MapCatalog.GetAllMaps();
            float startY = 75f;
            float rowSpacing = 82f;
            for (int i = 0; i < maps.Count; i++)
            {
                MapData map = maps[i];
                float y = startY - i * rowSpacing;

                GameObject cardObj = new GameObject($"MapCard_{map.Id}");
                cardObj.transform.SetParent(panelObj.transform, false);
                RectTransform cardRt = cardObj.AddComponent<RectTransform>();
                cardRt.anchorMin = new Vector2(0.5f, 0.5f);
                cardRt.anchorMax = new Vector2(0.5f, 0.5f);
                cardRt.pivot = new Vector2(0.5f, 0.5f);
                cardRt.anchoredPosition = new Vector2(0f, y);
                cardRt.sizeDelta = new Vector2(580f, 68f);

                Image cardBg = cardObj.AddComponent<Image>();
                cardBg.color = new Color(0.16f, 0.19f, 0.25f, 0.95f);

                GameObject swatchObj = new GameObject("PreviewSwatch");
                swatchObj.transform.SetParent(cardObj.transform, false);
                RectTransform swatchRt = swatchObj.AddComponent<RectTransform>();
                swatchRt.anchorMin = new Vector2(0f, 0.5f);
                swatchRt.anchorMax = new Vector2(0f, 0.5f);
                swatchRt.pivot = new Vector2(0f, 0.5f);
                swatchRt.anchoredPosition = new Vector2(14f, 0f);
                swatchRt.sizeDelta = new Vector2(40f, 40f);
                Image swatchImg = swatchObj.AddComponent<Image>();
                swatchImg.color = map.PreviewColor;

                Text nameTxt = CreatePanelText(cardObj.transform, "NameText", map.DisplayName, 19, Color.white, new Vector2(-80f, 10f));
                nameTxt.alignment = TextAnchor.MiddleLeft;
                nameTxt.rectTransform.sizeDelta = new Vector2(280f, 28f);

                Text descTxt = CreatePanelText(cardObj.transform, "DescText", map.Description, 14, new Color(0.76f, 0.80f, 0.86f), new Vector2(-80f, -14f));
                descTxt.alignment = TextAnchor.MiddleLeft;
                descTxt.rectTransform.sizeDelta = new Vector2(280f, 24f);

                Text statusTxt = CreatePanelText(cardObj.transform, "StatusText", "Unlocked", 16, new Color(0.85f, 0.88f, 0.92f), new Vector2(100f, 0f));
                statusTxt.alignment = TextAnchor.MiddleCenter;
                statusTxt.rectTransform.sizeDelta = new Vector2(100f, 38f);

                Button actionBtn = CreateSimpleButton(cardObj.transform, "SelectButton", "SELECT", new Vector2(215f, 0f), new Vector2(115f, 40f), new Color(0.16f, 0.56f, 0.78f), 18);
                Image actionImg = actionBtn.GetComponent<Image>();
                Text actionTxt = actionBtn.GetComponentInChildren<Text>();

                mapSelectionUI.RegisterCard(map.Id, actionBtn, actionImg, actionTxt, statusTxt);
            }

            mapSelectionUI.RefreshAll();
            panelObj.SetActive(false);
        }

        private void EnsureMapsButton()
        {
            if (mapsButton == null)
            {
                GameObject existingBtn = GameObject.Find("MapsButton");
                if (existingBtn != null)
                {
                    mapsButton = existingBtn.GetComponent<Button>();
                }
            }

            if (mapsButton == null)
            {
                GameObject btnObj = new GameObject("MapsButton");
                btnObj.transform.SetParent(transform, false);

                RectTransform rt = btnObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-575f, 40f);
                rt.sizeDelta = new Vector2(120f, 52f);

                Image img = btnObj.AddComponent<Image>();
                img.color = new Color(0.22f, 0.62f, 0.42f, 0.95f);

                mapsButton = btnObj.AddComponent<Button>();
                mapsButton.targetGraphic = img;

                GameObject lblObj = new GameObject("Text");
                lblObj.transform.SetParent(btnObj.transform, false);
                Text txt = lblObj.AddComponent<Text>();
                txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                txt.fontSize = 20;
                txt.fontStyle = FontStyle.Bold;
                txt.color = Color.white;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.text = "MAPS";

                RectTransform lblRt = txt.rectTransform;
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.sizeDelta = Vector2.zero;
            }

            mapsButton.gameObject.SetActive(true);
            mapsButton.onClick.RemoveListener(OnMapsButtonClicked);
            mapsButton.onClick.AddListener(OnMapsButtonClicked);

            if (pausePanel != null && mapsButton.transform.GetSiblingIndex() < pausePanel.transform.GetSiblingIndex())
            {
                mapsButton.transform.SetSiblingIndex(pausePanel.transform.GetSiblingIndex() + 1);
            }
            if (mapSelectionUI != null && mapSelectionUI.transform.GetSiblingIndex() < mapsButton.transform.GetSiblingIndex())
            {
                mapSelectionUI.transform.SetAsLastSibling();
            }
        }

        private void OnMapsButtonClicked()
        {
            if (bagUpgradeUI != null) bagUpgradeUI.Close();
            if (shopUI != null) shopUI.Close();
            if (characterSelectionUI != null) characterSelectionUI.Close();
            if (mapSelectionUI != null) mapSelectionUI.Toggle();
        }

        public bool HasActiveModalPanel()
        {
            return (shopUI != null && shopUI.gameObject.activeSelf)
                || (bagUpgradeUI != null && bagUpgradeUI.gameObject.activeSelf)
                || (characterSelectionUI != null && characterSelectionUI.gameObject.activeSelf)
                || (mapSelectionUI != null && mapSelectionUI.gameObject.activeSelf)
                || (settingsUI != null && settingsUI.gameObject.activeSelf);
        }

        private void EnsureSettingsPanel()
        {
            if (settingsUI == null)
            {
                settingsUI = SettingsUI.CreatePanel(transform, OnSettingsBackFromPause);
            }
        }

        private void OnPauseSettingsClicked()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (settingsUI != null) settingsUI.Open();
        }

        private void OnSettingsBackFromPause()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused && pausePanel != null)
            {
                pausePanel.SetActive(true);
                pausePanel.transform.SetAsLastSibling();
            }
        }

        private void EnsurePausePanel()
        {
            if (pausePanel == null) pausePanel = GameObject.Find("PausePanel");
            if (pausePanel == null) pausePanel = CreateOverlayPanel("PausePanel");
            BuildPausePanelContent(pausePanel);
            pausePanel.SetActive(false);
        }

        private void BuildPausePanelContent(GameObject panel)
        {
            ClearChildren(panel.transform);
            CreatePanelText(panel.transform, "TitleText", "TRASH RUSH 3D", 44, new Color(0.35f, 0.90f, 0.50f), new Vector2(0f, 140f));
            CreatePanelText(panel.transform, "SubtitleText", "PAUSED", 28, Color.white, new Vector2(0f, 85f));

            CreatePanelButton(panel.transform, "ResumeButton", "RESUME", new Vector2(0f, 35f), new Color(0.20f, 0.65f, 0.30f), OnResumeClicked);
            CreatePanelButton(panel.transform, "SettingsButton", "SETTINGS", new Vector2(0f, -30f), new Color(0.45f, 0.48f, 0.54f), OnPauseSettingsClicked);
            CreatePanelButton(panel.transform, "RestartButton", "RESTART", new Vector2(0f, -95f), new Color(0.25f, 0.50f, 0.75f), OnRestartClicked);
            CreatePanelButton(panel.transform, "MainMenuButton", "MAIN MENU", new Vector2(0f, -160f), new Color(0.55f, 0.35f, 0.35f), OnMainMenuClicked);
        }

        public void OnResumeClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
        }

        public void OnRestartClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartGame();
        }

        public void OnMainMenuClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.ReturnToMainMenu();
        }
    }
}
