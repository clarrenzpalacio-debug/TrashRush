using UnityEngine;
using UnityEngine.UI;
using TrashRush.Core;

namespace TrashRush.UI
{
    /// <summary>
    /// Pause menu (press Esc). Shows Resume / Restart / Main Menu.
    /// It is shown only when the game was paused with Esc. When the Shop, Maps,
    /// Characters or Bag Upgrade panels pause the game, this menu stays hidden.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        private GameObject root;
        private GameManager gm;
        private bool pendingCheck;

        private void Awake()
        {
            BuildUI();
            root.SetActive(false);
            UIPanelFX.Attach(root, true); // attached while hidden, so it fades in on every show
        }

        private void Update()
        {
            // The GameManager is replaced every time the scene reloads.
            GameManager current = GameManager.Instance;
            if (current != gm)
            {
                if (gm != null) gm.OnStateChanged -= OnStateChanged;
                gm = current;
                if (gm != null)
                {
                    gm.OnStateChanged += OnStateChanged;
                    OnStateChanged(gm.CurrentState);
                }
            }

            if (gm == null)
            {
                if (root.activeSelf) root.SetActive(false);
                return;
            }

            // Decide one frame later, so the Shop/Maps/etc. have time to open first.
            if (pendingCheck)
            {
                pendingCheck = false;
                if (gm.CurrentState == GameState.Paused && !SubPanelOpen())
                {
                    root.SetActive(true);
                }
            }

            if (root.activeSelf)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void OnDestroy()
        {
            if (gm != null) gm.OnStateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Paused)
            {
                pendingCheck = true;
            }
            else
            {
                pendingCheck = false;
                if (root != null) root.SetActive(false);
            }
        }

        private bool SubPanelOpen()
        {
            return FindObjectsOfType<ShopUI>().Length > 0
                || FindObjectsOfType<MapSelectionUI>().Length > 0
                || FindObjectsOfType<CharacterSelectionUI>().Length > 0
                || FindObjectsOfType<BagUpgradeUI>().Length > 0;
        }

        // ── Buttons ─────────────────────────────────────────────────────
        private void OnResume()
        {
            if (gm != null) gm.ResumeGame();
        }

        private void OnRestart()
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
            root = new GameObject("PauseMenuCanvas");
            root.transform.SetParent(transform, false);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();

            // Dark overlay (also blocks clicks on the game behind it)
            Image dim = UITheme.MakeImage("Dim", root.transform, UITheme.DimColor, null);
            UITheme.Stretch(dim.rectTransform);

            // Card
            Image card = UITheme.MakeImage("Card", root.transform, UITheme.CardColor, UITheme.Rounded(28));
            UITheme.Center(card.rectTransform, Vector2.zero, new Vector2(620f, 640f));
            UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.6f), new Vector2(0f, -8f));
            Outline border = card.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(UITheme.PauseYellow.r, UITheme.PauseYellow.g, UITheme.PauseYellow.b, 0.9f);
            border.effectDistance = new Vector2(3f, -3f);
            UIPanelFX.Attach(card.gameObject, false);

            Text title = UITheme.MakeText(card.transform, "Title", "PAUSED", 72, UITheme.PauseYellow, FontStyle.Bold);
            UITheme.Center(title.rectTransform, new Vector2(0f, 245f), new Vector2(560f, 100f));

            Text sub = UITheme.MakeText(card.transform, "Subtitle", "Take a breather, then get back to cleaning!", 24,
                new Color(0.85f, 0.88f, 0.92f), FontStyle.Normal);
            UITheme.Center(sub.rectTransform, new Vector2(0f, 175f), new Vector2(560f, 40f));

            Vector2 size = new Vector2(420f, 84f);
            UITheme.MakeButton(card.transform, "ResumeButton", "RESUME", UITheme.GreenButton, new Vector2(0f, 70f), size, 36, OnResume);
            UITheme.MakeButton(card.transform, "RestartButton", "RESTART", UITheme.BlueButton, new Vector2(0f, -40f), size, 36, OnRestart);
            UITheme.MakeButton(card.transform, "MainMenuButton", "MAIN MENU", UITheme.GrayButton, new Vector2(0f, -150f), size, 36, OnMainMenu);

            Text hint = UITheme.MakeText(card.transform, "Hint", "Press ESC to resume", 22,
                new Color(0.65f, 0.70f, 0.78f), FontStyle.Italic);
            UITheme.Center(hint.rectTransform, new Vector2(0f, -250f), new Vector2(560f, 40f));
        }
    }
}
