using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TrashRush.Core;

namespace TrashRush.UI
{
    /// <summary>
    /// Creates the UI theme automatically when the game starts.
    /// Nothing has to be added to the scene by hand.
    /// </summary>
    public static class UIThemeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;

            if (UnityEngine.Object.FindObjectOfType<UIStyler>() != null) return;

            GameObject go = new GameObject("TrashRushUITheme");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<UIStyler>();
            go.AddComponent<PauseMenuUI>();
        }

        /// <summary>
        /// FIX: MainMenuController only builds the menu when the game STARTS in the
        /// MainMenu scene. When you come back from the game (Main Menu button), nobody
        /// builds it and you only see the blue background. This builds it every time.
        /// </summary>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MainMenu") return;
            if (UnityEngine.Object.FindObjectOfType<MainMenuController>() != null) return;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Canvas c = roots[i].GetComponentInChildren<Canvas>(true);
                if (c != null)
                {
                    c.gameObject.AddComponent<MainMenuController>();
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Restyles the existing GameCanvas (HUD, shop, maps, characters, bag upgrade,
    /// victory and game over) from the outside. It does not edit UIManager or any
    /// scene file, so it cannot conflict with your classmate's work.
    /// </summary>
    public class UIStyler : MonoBehaviour
    {
        private static readonly Color VictoryAccent = new Color(0.30f, 0.90f, 0.40f, 1f);
        private static readonly Color GameOverAccent = new Color(0.95f, 0.30f, 0.30f, 1f);

        private readonly HashSet<int> styled = new HashSet<int>();
        private readonly HashSet<int> quitHooked = new HashSet<int>();

        private Canvas canvas;
        private bool hudBuilt;
        private int hudAttempts;
        private float nextFind;
        private float nextBuild;
        private float nextScan;
        private float nextMenuScan;
        private GameObject pauseButton;

        private Transform victoryPanel;
        private Transform gameOverPanel;

        private void Update()
        {
            // Main menu: give its buttons and panels the same look.
            if (Time.unscaledTime >= nextMenuScan)
            {
                nextMenuScan = Time.unscaledTime + 0.5f;
                MainMenuController menu = FindObjectOfType<MainMenuController>();
                if (menu != null)
                {
                    Canvas menuCanvas = menu.GetComponent<Canvas>();
                    if (menuCanvas != null)
                    {
                        EnsureMenuSettings(menuCanvas);
                        EnsureMenuLook(menuCanvas);
                        EnsureCharacterGender(menuCanvas);
                        StyleCanvasContents(menuCanvas);
                    }
                }
            }

            // Find the GameCanvas (a new one appears every time the scene reloads).
            if (canvas == null)
            {
                if (Time.unscaledTime < nextFind) return;
                nextFind = Time.unscaledTime + 0.3f;

                GameObject go = GameObject.Find("GameCanvas");
                if (go == null) return;

                canvas = go.GetComponent<Canvas>();
                if (canvas == null) return;

                styled.Clear();
                hudBuilt = false;
                hudAttempts = 0;
                victoryPanel = null;
                gameOverPanel = null;
                pauseButton = null;
            }

            // The pause button is only visible while the game is running.
            if (pauseButton != null)
            {
                GameManager gm = GameManager.Instance;
                bool show = gm != null && gm.CurrentState == GameState.Playing;
                if (pauseButton.activeSelf != show) pauseButton.SetActive(show);
            }

            if (!hudBuilt && Time.unscaledTime >= nextBuild)
            {
                nextBuild = Time.unscaledTime + 0.25f;
                TryBuildHud();
            }

            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 0.5f;
                EnsureCharacterGender(canvas);
                StyleCanvasContents(canvas);

                if (victoryPanel == null) victoryPanel = FindDeep(canvas.transform, "VictoryPanel");
                if (gameOverPanel == null) gameOverPanel = FindDeep(canvas.transform, "GameOverPanel");
            }

            EnsureEndCards();
        }

        // ── HUD ─────────────────────────────────────────────────────────
        private void TryBuildHud()
        {
            Text score = FindHudText("ScoreText");
            Text timer = FindHudText("TimerText");
            Text cleaned = FindHudText("TrashCountText");
            Text coins = FindHudText("CoinsText");
            Text collect = FindHudText("CollectObjectiveText");
            Text recycle = FindHudText("RecycleObjectiveText");
            Text carried = FindHudText("CarriedItemText");
            Text prompt = FindHudText("PromptText");
            Text toast = FindHudText("FeedbackToastText");
            Transform staminaT = FindDeep(canvas.transform, "StaminaBar");

            hudAttempts++;
            bool essential = score != null && timer != null && coins != null && collect != null && recycle != null;
            if (!essential && hudAttempts < 20) return; // UIManager is still building its HUD

            hudBuilt = true;
            Transform root = canvas.transform;
            float iconShift = UITheme.IconSize + UITheme.IconGap;

            if (score != null)
            {
                HUDBackdrop.Create(root, "Backdrop_Score", new[] { score }, null, null, false, false, null);
            }

            if (coins != null)
            {
                Shift(coins, iconShift); // make room for the coin icon
                HUDBackdrop.Create(root, "Backdrop_Coins", new[] { coins }, null,
                    UITheme.CoinIcon(), false, false, new[] { "COINS: ", "Coins: " });
            }

            if (timer != null)
            {
                Shift(timer, iconShift * 0.5f); // keep the pill centered on screen
                HUDBackdrop.Create(root, "Backdrop_Timer", new[] { timer }, null,
                    UITheme.ClockIcon(), false, false, new[] { "TIME: ", "Time: " });
            }

            List<Text> mission = new List<Text>();
            if (cleaned != null) mission.Add(cleaned);
            if (collect != null) mission.Add(collect);
            if (recycle != null) mission.Add(recycle);
            if (mission.Count > 0)
            {
                HUDBackdrop.Create(root, "Backdrop_Mission", mission.ToArray(), null,
                    UITheme.TrashIcon(), true, false, null);
            }

            if (carried != null)
            {
                // The plain "BAG: ..." text becomes a proper panel (icon, capacity bar, counts, stamina).
                BagHud.Create(root, carried, staminaT as RectTransform);
            }

            if (prompt != null)
            {
                HUDBackdrop.Create(root, "Backdrop_Prompt", new[] { prompt }, null, null, false, true, null);
            }

            if (toast != null)
            {
                HUDBackdrop.Create(root, "Backdrop_Toast", new[] { toast }, null, null, false, true, null);
            }

            CreatePauseButton(root);
        }

        // ── Pause button (top of the screen, right of the timer) ────────
        private void CreatePauseButton(Transform root)
        {
            Image img = UITheme.MakeImage("PauseButton", root, UITheme.HudPill, UITheme.Rounded(16));
            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(135f, -30f);
            rt.sizeDelta = new Vector2(62f, 62f);
            UITheme.AddShadow(img, new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, -3f));

            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(OnPauseClicked);

            for (int i = 0; i < 2; i++)
            {
                Image bar = UITheme.MakeImage("Bar" + i, img.transform, Color.white, UITheme.Rounded(4));
                bar.raycastTarget = false;
                RectTransform b = bar.rectTransform;
                b.anchorMin = new Vector2(0.5f, 0.5f);
                b.anchorMax = new Vector2(0.5f, 0.5f);
                b.pivot = new Vector2(0.5f, 0.5f);
                b.anchoredPosition = new Vector2(i == 0 ? -9f : 9f, 0f);
                b.sizeDelta = new Vector2(10f, 28f);
            }

            img.gameObject.AddComponent<UIButtonFX>();

            styled.Add(img.GetInstanceID());
            styled.Add(btn.GetInstanceID());
            pauseButton = img.gameObject;
        }

        private void OnPauseClicked()
        {
            UITheme.PlayClick();
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.CurrentState == GameState.Playing)
            {
                gm.PauseGame();
            }
        }

        private Text FindHudText(string textName)
        {
            Transform t = canvas.transform.Find(textName);
            if (t == null) t = canvas.transform.Find("HUD/" + textName);
            return t != null ? t.GetComponent<Text>() : null;
        }

        private static void Shift(Text t, float dx)
        {
            t.rectTransform.anchoredPosition += new Vector2(dx, 0f);
        }

        // ── Characters panel: add the male / female choice ──────────────
        private void EnsureCharacterGender(Canvas target)
        {
            Transform panel = target.transform.Find("CharacterSelectionPanel");
            if (panel == null || panel.Find("GenderRow") != null) return;

            // Make room: a taller panel, with the header moved up and the buttons moved down.
            RectTransform panelRt = panel as RectTransform;
            if (panelRt != null) panelRt.sizeDelta = new Vector2(panelRt.sizeDelta.x, 640f);

            MoveChild(panel, "TitleText", 0f, 282f);
            MoveChild(panel, "PreviewSwatch", -210f, 228f);
            MoveChild(panel, "PreviewNameText", 30f, 240f);
            MoveChild(panel, "PreviewDescText", 30f, 214f);
            MoveChild(panel, "CharacterMessageText", 0f, -222f);
            MoveChild(panel, "CharacterCloseButton", 0f, -268f);

            GenderSelectorUI.Attach(panel);
        }

        private static void MoveChild(Transform panel, string childName, float x, float y)
        {
            RectTransform rt = panel.Find(childName) as RectTransform;
            if (rt != null) rt.anchoredPosition = new Vector2(x, y);
        }

        // ── Main menu: animated background + "Are you sure?" on Quit ────
        private void EnsureMenuLook(Canvas menuCanvas)
        {
            MenuBackdrop.Ensure();

            Transform mainPanel = menuCanvas.transform.Find("MainMenuPanel");
            if (mainPanel == null) return;

            // The menu panel was almost solid dark blue and hid everything behind it.
            Image bg = mainPanel.GetComponent<Image>();
            if (bg != null && bg.color.a > 0.3f) bg.color = new Color(0.04f, 0.08f, 0.12f, 0.12f);

            // Put a confirmation in front of the Quit button.
            Transform quit = mainPanel.Find("QuitButton");
            if (quit == null) return;

            Button quitButton = quit.GetComponent<Button>();
            if (quitButton != null && quitHooked.Add(quitButton.GetInstanceID()))
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(delegate
                {
                    UITheme.PlayClick();
                    ConfirmDialogUI.Show("QUIT GAME?", "Are you sure you want to quit Trash Rush 3D?",
                        "YES, QUIT", "CANCEL", ConfirmDialogUI.QuitApplication);
                });
            }
        }

        // ── Main menu: replace the "Settings coming soon" placeholder ───
        private void EnsureMenuSettings(Canvas menuCanvas)
        {
            Transform panel = menuCanvas.transform.Find("SettingsPanel");
            if (panel == null || panel.Find(SettingsPanelBuilder.ContainerName) != null) return;

            RectTransform panelRt = panel as RectTransform;
            if (panelRt != null) panelRt.sizeDelta = new Vector2(700f, 820f);

            Transform message = panel.Find("SettingsMessage");
            if (message != null) message.gameObject.SetActive(false);

            RectTransform title = panel.Find("SettingsTitle") as RectTransform;
            if (title != null) title.anchoredPosition = new Vector2(0f, 360f);

            RectTransform back = panel.Find("SettingsBackButton") as RectTransform;
            if (back != null) back.anchoredPosition = new Vector2(0f, -355f);

            SettingsPanelBuilder.Build(panel);
            UIPanelFX.Attach(panel.gameObject, false);
        }

        // ── Generic restyle: texts, buttons, panels ─────────────────────
        private void StyleCanvasContents(Canvas target)
        {
            Button[] buttons = target.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++) StyleButton(buttons[i]);

            Text[] texts = target.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++) StyleText(texts[i]);

            Image[] images = target.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++) StyleImage(images[i]);

            // Pop-in animation for the popup panels
            foreach (ShopUI p in target.GetComponentsInChildren<ShopUI>(true)) UIPanelFX.Attach(p.gameObject, false);
            foreach (MapSelectionUI p in target.GetComponentsInChildren<MapSelectionUI>(true)) UIPanelFX.Attach(p.gameObject, false);
            foreach (CharacterSelectionUI p in target.GetComponentsInChildren<CharacterSelectionUI>(true)) UIPanelFX.Attach(p.gameObject, false);
            foreach (BagUpgradeUI p in target.GetComponentsInChildren<BagUpgradeUI>(true)) UIPanelFX.Attach(p.gameObject, false);
        }

        private void StyleText(Text t)
        {
            if (t == null || !styled.Add(t.GetInstanceID())) return;
            UITheme.AddTextEffects(t);
        }

        private void StyleButton(Button b)
        {
            if (b == null || !styled.Add(b.GetInstanceID())) return;

            Image img = b.targetGraphic as Image;
            if (img == null) img = b.GetComponent<Image>();

            if (img != null)
            {
                styled.Add(img.GetInstanceID());
                if (img.sprite == null && img.type == Image.Type.Simple)
                {
                    float h = img.rectTransform.rect.height;
                    img.sprite = UITheme.Rounded(h > 0f && h < 40f ? 8 : 14);
                    img.type = Image.Type.Sliced;
                }
                UITheme.AddShadow(img, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -4f));
            }

            if (b.GetComponent<UIButtonFX>() == null) b.gameObject.AddComponent<UIButtonFX>();
        }

        private void StyleImage(Image img)
        {
            if (img == null || !styled.Add(img.GetInstanceID())) return;
            if (img.sprite != null || img.type != Image.Type.Simple) return; // bars/fills/icons stay as they are
            if (img.name.StartsWith("StaminaBar")) return;
            if (img.GetComponent<Button>() != null) return;

            RectTransform rt = img.rectTransform;
            if (IsFullScreen(rt)) return; // dim overlays stay square

            float minDim = Mathf.Min(rt.rect.width, rt.rect.height);
            int radius = minDim <= 0f ? 12 : (minDim < 40f ? 6 : (minDim < 80f ? 10 : (minDim < 220f ? 14 : 24)));

            img.sprite = UITheme.Rounded(radius);
            img.type = Image.Type.Sliced;

            if (minDim >= 220f)
            {
                UITheme.AddShadow(img, new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -6f));
            }
        }

        private static bool IsFullScreen(RectTransform rt)
        {
            return rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one;
        }

        // ── Victory / Game Over card ────────────────────────────────────
        private void EnsureEndCards()
        {
            if (victoryPanel != null) EnsureCard(victoryPanel, VictoryAccent);
            if (gameOverPanel != null) EnsureCard(gameOverPanel, GameOverAccent);
        }

        private void EnsureCard(Transform panel, Color accent)
        {
            if (panel.Find("StyleCard") != null) return;

            Image card = UITheme.MakeImage("StyleCard", panel, UITheme.CardColor, UITheme.Rounded(28));
            card.raycastTarget = false;
            UITheme.Center(card.rectTransform, new Vector2(0f, 8f), new Vector2(780f, 410f));
            card.transform.SetAsFirstSibling(); // behind the texts and buttons

            UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.6f), new Vector2(0f, -8f));
            Outline border = card.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
            border.effectDistance = new Vector2(3f, -3f);

            styled.Add(card.GetInstanceID());
            UIPanelFX.Attach(panel.gameObject, true);
        }

        private static Transform FindDeep(Transform root, string objectName)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c.name == objectName) return c;
                Transform found = FindDeep(c, objectName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
