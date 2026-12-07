using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TrashRush.Audio;
using TrashRush.Core;
using TrashRush.Economy;
using TrashRush.Objectives;

namespace TrashRush.UI
{
    /// <summary>Creates the end screen automatically (no scene setup needed).</summary>
    public static class EndScreenBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (UnityEngine.Object.FindObjectOfType<EndScreenUI>() != null) return;

            GameObject go = new GameObject("TrashRushEndScreen");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<EndScreenUI>();
        }
    }

    /// <summary>
    /// Redesigned Victory and Game Over screens. It only READS values the game already has
    /// (score, time, trash counts, coins), so no game rules change. The old panels from
    /// UIManager are hidden while this screen is showing.
    ///
    /// Victory:   ribbon title, 1-3 stars, counting score, stats, tip, Play Again / Main Menu.
    /// Game over: ribbon title, progress bar, counting score, stats, tip, Try Again / Main Menu.
    /// </summary>
    public class EndScreenUI : MonoBehaviour
    {
        private class Row
        {
            public Text label;
            public Text value;
            public CanvasGroup group;
        }

        private static readonly Color VictoryColor = new Color(0.20f, 0.68f, 0.32f);
        private static readonly Color GameOverColor = new Color(0.82f, 0.24f, 0.24f);
        private static readonly Color StarOn = new Color(1f, 0.82f, 0.18f);
        private static readonly Color StarOff = new Color(0.22f, 0.26f, 0.32f);

        private static readonly string[] GameOverTips =
        {
            "Tip: Collect several items first, then sort them all at once.",
            "Tip: Match the item to the bin color before you deposit it.",
            "Tip: Upgrade your bag in the Shop to carry more trash.",
            "Tip: Keep an eye on your stamina bar while you sprint."
        };

        // UI
        private GameObject root;
        private Image card;
        private Image ribbon;
        private Outline cardBorder;
        private Text titleText;
        private Text subtitleText;
        private GameObject starsRow;
        private readonly Image[] stars = new Image[3];
        private GameObject progressGroup;
        private RectTransform progressFill;
        private Text progressText;
        private Text scoreValue;
        private readonly Row[] rows = new Row[4];
        private Text tipText;

        // Data for the current run
        private GameManager gm;
        private CoinManager coins;
        private int lastScore;
        private int wrongDeposits;
        private int coinsEarned;
        private int lastBalance;
        private float runTotalTime = 180f;

        // Animation
        private bool isVictory;
        private float shownAt;
        private int finalScore;
        private int starsEarned;
        private float progressTarget;
        private readonly bool[] starSoundPlayed = new bool[3];

        private const float ProgressWidth = 640f;

        // ── Star rules (display only, they do not change the game) ──────
        // Stars depend on how much of the time was LEFT when the last trash was recycled.
        private const float ThreeStarTimeLeft = 0.25f; // 25% of the time left (45 s of 3:00) = 3 stars
        private const float TwoStarTimeLeft = 0.10f;   // 10% of the time left (18 s of 3:00) = 2 stars
        private const float MinAccuracyForFullStars = 0.6f; // below 60% accuracy you lose one star

        private void Awake()
        {
            BuildUI();
            root.SetActive(false);

            // Attached while hidden, so the screen fades in and the card pops every time.
            UIPanelFX.Attach(root, true);
            UIPanelFX.Attach(card.gameObject, false);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Every new scene (Main Menu, restarted level) starts without the end screen.
            if (root != null) root.SetActive(false);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;

            if (gm != null)
            {
                gm.OnStateChanged -= HandleState;
                gm.OnScoreChanged -= HandleScore;
            }
            if (coins != null) coins.OnCoinsChanged -= HandleCoins;
        }

        // ── Follow the game (re-connects after a restart) ───────────────
        private void Update()
        {
            GameManager current = GameManager.Instance;
            if (current != gm)
            {
                if (gm != null)
                {
                    gm.OnStateChanged -= HandleState;
                    gm.OnScoreChanged -= HandleScore;
                }

                gm = current;
                wrongDeposits = 0;
                coinsEarned = 0;

                if (gm != null)
                {
                    lastScore = gm.CurrentScore;
                    runTotalTime = Mathf.Max(1f, gm.TimeRemaining);
                    gm.OnStateChanged += HandleState;
                    gm.OnScoreChanged += HandleScore;
                    HandleState(gm.CurrentState);
                }
                else if (root.activeSelf)
                {
                    root.SetActive(false);
                }
            }

            CoinManager c = CoinManager.Instance;
            if (c != coins)
            {
                if (coins != null) coins.OnCoinsChanged -= HandleCoins;
                coins = c;
                if (coins != null)
                {
                    lastBalance = coins.Balance;
                    coins.OnCoinsChanged += HandleCoins;
                }
            }

            // No game running (for example in the Main Menu): never show the end screen.
            if (gm == null)
            {
                if (root.activeSelf) root.SetActive(false);
                return;
            }

            if (!root.activeSelf) return;

            // Keep the mouse free so the buttons can be clicked.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            HideOldPanels();
            Animate();
        }

        private void HandleScore(int score)
        {
            if (score < lastScore) wrongDeposits++; // the score only goes down for a wrong bin
            lastScore = score;
        }

        private void HandleCoins(int balance)
        {
            int delta = balance - lastBalance;
            lastBalance = balance;
            if (delta > 0) coinsEarned += delta; // only count coins earned, not coins spent in the shop
        }

        private void HandleState(GameState state)
        {
            if (state == GameState.Won) Show(true);
            else if (state == GameState.Lost) Show(false);
            else root.SetActive(false);
        }

        /// <summary>The old Victory / Game Over panels are replaced by this screen.</summary>
        private static void HideOldPanels()
        {
            GameObject v = GameObject.Find("VictoryPanel");
            if (v != null) v.SetActive(false);
            GameObject g = GameObject.Find("GameOverPanel");
            if (g != null) g.SetActive(false);
        }

        // ── Show ────────────────────────────────────────────────────────
        private void Show(bool victory)
        {
            isVictory = victory;
            shownAt = Time.unscaledTime;
            finalScore = gm != null ? gm.CurrentScore : 0;

            ObjectiveManager obj = ObjectiveManager.Instance;
            int recycled = obj != null ? obj.DisplayedRecycledCount : 0;
            int recycleTarget = obj != null ? obj.RecycleTarget : 16;
            int collected = obj != null ? obj.DisplayedCollectedCount : 0;
            int collectTarget = obj != null ? obj.CollectTarget : 16;

            // Accuracy = correct deposits out of all deposits. No deposits at all = 0%.
            int correct = obj != null ? obj.RecycledCount : recycled;
            int attempts = correct + wrongDeposits;
            float accuracy = attempts > 0 ? (float)correct / attempts : 0f;
            accuracy = Mathf.Clamp01(accuracy);
            string accuracyText = Mathf.RoundToInt(accuracy * 100f) + "%";

            Color accent = victory ? VictoryColor : GameOverColor;
            ribbon.color = accent;
            cardBorder.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);

            if (victory)
            {
                float timeLeft = gm != null ? gm.TimeRemaining : 0f;
                float ratio = timeLeft / runTotalTime;

                starsEarned = ratio >= ThreeStarTimeLeft ? 3 : (ratio >= TwoStarTimeLeft ? 2 : 1);
                if (accuracy < MinAccuracyForFullStars) starsEarned = Mathf.Max(1, starsEarned - 1);

                titleText.text = "MISSION COMPLETE!";
                subtitleText.text = "The park is sparkling clean. Great recycling!";
                starsRow.SetActive(true);
                progressGroup.SetActive(false);

                SetRow(0, "Trash Recycled", recycled + " / " + recycleTarget);
                SetRow(1, "Time Left", FormatTime(timeLeft));
                SetRow(2, "Accuracy", accuracyText);
                SetRow(3, "Coins Earned", "+" + coinsEarned);

                if (starsEarned >= 3)
                {
                    tipText.text = "Perfect! You earned the maximum stars. Spend your coins in the Shop.";
                }
                else
                {
                    // Tell the player exactly what is needed for the next level of stars.
                    float needed = Mathf.CeilToInt(runTotalTime * ThreeStarTimeLeft);
                    tipText.text = "Tip: Finish with " + FormatTime(needed) + " or more left to earn 3 stars.";
                }
            }
            else
            {
                starsEarned = 0;
                titleText.text = "TIME'S UP!";
                subtitleText.text = "The park still needs cleaning. Give it another go!";
                starsRow.SetActive(false);
                progressGroup.SetActive(true);

                progressTarget = recycleTarget > 0 ? Mathf.Clamp01((float)recycled / recycleTarget) : 0f;
                progressText.text = recycled + " / " + recycleTarget + " recycled  (" + Mathf.RoundToInt(progressTarget * 100f) + "%)";

                SetRow(0, "Trash Recycled", recycled + " / " + recycleTarget);
                SetRow(1, "Trash Collected", collected + " / " + collectTarget);
                SetRow(2, "Accuracy", accuracyText);
                SetRow(3, "Coins Earned", "+" + coinsEarned);

                tipText.text = GameOverTips[Random.Range(0, GameOverTips.Length)];
            }

            for (int i = 0; i < starSoundPlayed.Length; i++) starSoundPlayed[i] = false;
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].color = StarOff;
                stars[i].rectTransform.localScale = Vector3.one;
            }

            scoreValue.text = "0";
            for (int i = 0; i < rows.Length; i++) rows[i].group.alpha = 0f;
            progressFill.sizeDelta = new Vector2(0f, progressFill.sizeDelta.y);

            root.SetActive(true);
        }

        private void SetRow(int index, string label, string value)
        {
            rows[index].label.text = label;
            rows[index].value.text = value;
        }

        // ── Animation (unscaled time, because the game is paused) ───────
        private void Animate()
        {
            float t = Time.unscaledTime - shownAt;

            // Score counts up.
            float k = Mathf.Clamp01((t - 0.35f) / 1.4f);
            k = 1f - (1f - k) * (1f - k);
            scoreValue.text = Mathf.RoundToInt(finalScore * k).ToString();

            // Stars pop in one by one (earned ones only).
            if (isVictory)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    if (i >= starsEarned)
                    {
                        stars[i].color = StarOff;
                        continue;
                    }

                    float start = 0.55f + i * 0.4f;
                    float p = Mathf.Clamp01((t - start) / 0.4f);
                    stars[i].color = p > 0f ? StarOn : StarOff;
                    stars[i].rectTransform.localScale = Vector3.one * EaseOutBack(p);

                    if (p > 0f && !starSoundPlayed[i])
                    {
                        starSoundPlayed[i] = true;
                        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.SFXType.CorrectSort);
                    }
                }
            }
            else
            {
                float pk = Mathf.Clamp01((t - 0.4f) / 1.0f);
                pk = 1f - (1f - pk) * (1f - pk);
                float width = ProgressWidth * progressTarget * pk;
                if (progressTarget > 0f) width = Mathf.Max(width, Mathf.Min(30f, ProgressWidth * progressTarget));
                progressFill.sizeDelta = new Vector2(width, progressFill.sizeDelta.y);
            }

            // Stat rows fade in one after another.
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].group.alpha = Mathf.Clamp01((t - (0.9f + i * 0.15f)) / 0.3f);
            }
        }

        private static float EaseOutBack(float p)
        {
            if (p <= 0f) return 0f;
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float q = p - 1f;
            return 1f + c3 * q * q * q + c1 * q * q;
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        // ── Buttons ─────────────────────────────────────────────────────
        private void OnPlayAgain()
        {
            if (gm != null) gm.RestartGame();
        }

        private void OnMainMenu()
        {
            if (gm != null) gm.ReturnToMainMenu();
        }

        // ── UI construction ─────────────────────────────────────────────
        private void BuildUI()
        {
            root = new GameObject("EndScreenCanvas");
            root.transform.SetParent(transform, false);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95; // above the HUD and the pause menu

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();

            // Dark overlay (blocks clicks on the game behind it)
            Image dim = UITheme.MakeImage("Dim", root.transform, new Color(0f, 0f, 0f, 0.72f), null);
            UITheme.Stretch(dim.rectTransform);

            // Card
            card = UITheme.MakeImage("Card", root.transform, UITheme.CardColor, UITheme.Rounded(30));
            UITheme.Center(card.rectTransform, Vector2.zero, new Vector2(800f, 830f));
            UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.6f), new Vector2(0f, -10f));
            cardBorder = card.gameObject.AddComponent<Outline>();
            cardBorder.effectDistance = new Vector2(3f, -3f);
            Transform c = card.transform;

            // Ribbon with the title
            ribbon = UITheme.MakeImage("Ribbon", c, VictoryColor, UITheme.Rounded(24));
            UITheme.Center(ribbon.rectTransform, new Vector2(0f, 415f), new Vector2(760f, 120f));
            UITheme.AddShadow(ribbon, new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -6f));

            titleText = UITheme.MakeText(ribbon.transform, "Title", "", 64, Color.white, FontStyle.Bold);
            UITheme.Stretch(titleText.rectTransform);

            subtitleText = UITheme.MakeText(c, "Subtitle", "", 26, new Color(0.85f, 0.88f, 0.92f), FontStyle.Normal);
            UITheme.Center(subtitleText.rectTransform, new Vector2(0f, 325f), new Vector2(740f, 44f));

            // Stars (victory)
            starsRow = new GameObject("Stars", typeof(RectTransform));
            starsRow.transform.SetParent(c, false);
            UITheme.Center(starsRow.GetComponent<RectTransform>(), new Vector2(0f, 235f), new Vector2(500f, 130f));
            for (int i = 0; i < 3; i++)
            {
                Image star = UITheme.MakeImage("Star" + (i + 1), starsRow.transform, StarOff, null);
                star.sprite = UITheme.StarSprite();
                star.type = Image.Type.Simple;
                star.raycastTarget = false;
                UITheme.Center(star.rectTransform, new Vector2((i - 1) * 150f, 0f), new Vector2(120f, 120f));
                UITheme.AddShadow(star, new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -4f));
                stars[i] = star;
            }

            // Progress bar (game over)
            progressGroup = new GameObject("Progress", typeof(RectTransform));
            progressGroup.transform.SetParent(c, false);
            UITheme.Center(progressGroup.GetComponent<RectTransform>(), new Vector2(0f, 235f), new Vector2(700f, 80f));

            Image track = UITheme.MakeImage("Track", progressGroup.transform, new Color(0.14f, 0.18f, 0.24f, 1f), UITheme.Rounded(17));
            UITheme.Center(track.rectTransform, new Vector2(0f, -8f), new Vector2(ProgressWidth, 34f));

            Image fill = UITheme.MakeImage("Fill", track.transform, GameOverColor, UITheme.Rounded(17));
            progressFill = fill.rectTransform;
            progressFill.anchorMin = new Vector2(0f, 0.5f);
            progressFill.anchorMax = new Vector2(0f, 0.5f);
            progressFill.pivot = new Vector2(0f, 0.5f);
            progressFill.anchoredPosition = Vector2.zero;
            progressFill.sizeDelta = new Vector2(0f, 34f);

            progressText = UITheme.MakeText(progressGroup.transform, "ProgressText", "", 24, Color.white, FontStyle.Bold);
            UITheme.Center(progressText.rectTransform, new Vector2(0f, 26f), new Vector2(700f, 34f));

            // Score
            Text scoreLabel = UITheme.MakeText(c, "ScoreLabel", "FINAL SCORE", 26, new Color(0.65f, 0.70f, 0.78f), FontStyle.Bold);
            UITheme.Center(scoreLabel.rectTransform, new Vector2(0f, 150f), new Vector2(500f, 36f));

            scoreValue = UITheme.MakeText(c, "ScoreValue", "0", 92, StarOn, FontStyle.Bold);
            UITheme.Center(scoreValue.rectTransform, new Vector2(0f, 90f), new Vector2(700f, 110f));

            // Stats panel
            Image panel = UITheme.MakeImage("StatsPanel", c, new Color(0.04f, 0.07f, 0.11f, 0.9f), UITheme.Rounded(22));
            UITheme.Center(panel.rectTransform, new Vector2(0f, -85f), new Vector2(720f, 230f));

            float[] rowY = { 75f, 25f, -25f, -75f };
            for (int i = 0; i < rows.Length; i++)
            {
                GameObject rowGo = new GameObject("Row" + i, typeof(RectTransform), typeof(CanvasGroup));
                rowGo.transform.SetParent(panel.transform, false);
                UITheme.Center(rowGo.GetComponent<RectTransform>(), new Vector2(0f, rowY[i]), new Vector2(660f, 46f));

                Row row = new Row();
                row.group = rowGo.GetComponent<CanvasGroup>();

                row.label = UITheme.MakeText(rowGo.transform, "Label", "", 28, new Color(0.78f, 0.83f, 0.90f), FontStyle.Normal);
                row.label.alignment = TextAnchor.MiddleLeft;
                UITheme.Center(row.label.rectTransform, new Vector2(-165f, 0f), new Vector2(330f, 46f));

                row.value = UITheme.MakeText(rowGo.transform, "Value", "", 32, Color.white, FontStyle.Bold);
                row.value.alignment = TextAnchor.MiddleRight;
                UITheme.Center(row.value.rectTransform, new Vector2(165f, 0f), new Vector2(330f, 46f));

                rows[i] = row;
            }

            // Buttons
            UITheme.MakeButton(c, "PlayAgainButton", "PLAY AGAIN", UITheme.GreenButton, new Vector2(-190f, -275f), new Vector2(340f, 84f), 34, OnPlayAgain);
            UITheme.MakeButton(c, "MainMenuButton", "MAIN MENU", UITheme.BlueButton, new Vector2(190f, -275f), new Vector2(340f, 84f), 34, OnMainMenu);

            // Tip
            tipText = UITheme.MakeText(c, "Tip", "", 22, new Color(0.65f, 0.70f, 0.78f), FontStyle.Italic);
            UITheme.Center(tipText.rectTransform, new Vector2(0f, -360f), new Vector2(740f, 44f));
        }
    }
}
