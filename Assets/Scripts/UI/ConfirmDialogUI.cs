using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TrashRush.UI
{
    /// <summary>
    /// A Yes / Cancel popup, like in real games ("Are you sure you want to quit?").
    /// Use:  ConfirmDialogUI.Show("Title", "Message", "YES", "CANCEL", () => { ... });
    /// The popup creates itself the first time it is used.
    /// </summary>
    public class ConfirmDialogUI : MonoBehaviour
    {
        private static ConfirmDialogUI instance;

        private GameObject root;
        private Text titleText;
        private Text messageText;
        private Text yesLabel;
        private Text noLabel;
        private Action onYes;

        public static void Show(string title, string message, string yesText, string noText, Action yesAction)
        {
            if (instance == null) instance = FindObjectOfType<ConfirmDialogUI>();
            if (instance == null)
            {
                GameObject go = new GameObject("TrashRushConfirmDialog");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<ConfirmDialogUI>();
            }

            instance.Open(title, message, yesText, noText, yesAction);
        }

        /// <summary>Quits the game (or stops Play mode inside the Unity editor).</summary>
        public static void QuitApplication()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Awake()
        {
            BuildUI();
            root.SetActive(false);

            // Attached while hidden, so the popup fades in every time it opens.
            UIPanelFX.Attach(root, true);
            UIPanelFX.Attach(root.transform.Find("Card").gameObject, false);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Hide();
        }

        private void Update()
        {
            if (!root.activeSelf) return;

            // Keep the mouse free so the buttons can be clicked.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (Input.GetKeyDown(KeyCode.Escape)) Hide();
        }

        private void Open(string title, string message, string yesText, string noText, Action yesAction)
        {
            titleText.text = title;
            messageText.text = message;
            yesLabel.text = yesText;
            noLabel.text = noText;
            onYes = yesAction;
            root.SetActive(true);
        }

        private void Hide()
        {
            onYes = null;
            if (root != null) root.SetActive(false);
        }

        private void OnYesClicked()
        {
            Action action = onYes;
            Hide();
            if (action != null) action();
        }

        private void OnNoClicked()
        {
            Hide();
        }

        private void BuildUI()
        {
            root = new GameObject("ConfirmCanvas");
            root.transform.SetParent(transform, false);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200; // above everything, including the pause menu

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();

            // Dark overlay (blocks clicks on everything behind the popup)
            Image dim = UITheme.MakeImage("Dim", root.transform, new Color(0f, 0f, 0f, 0.7f), null);
            UITheme.Stretch(dim.rectTransform);

            // Card
            Image card = UITheme.MakeImage("Card", root.transform, UITheme.CardColor, UITheme.Rounded(28));
            UITheme.Center(card.rectTransform, Vector2.zero, new Vector2(700f, 380f));
            UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.6f), new Vector2(0f, -8f));
            Outline border = card.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(UITheme.PauseYellow.r, UITheme.PauseYellow.g, UITheme.PauseYellow.b, 0.9f);
            border.effectDistance = new Vector2(3f, -3f);

            titleText = UITheme.MakeText(card.transform, "Title", "ARE YOU SURE?", 52, UITheme.PauseYellow, FontStyle.Bold);
            UITheme.Center(titleText.rectTransform, new Vector2(0f, 120f), new Vector2(640f, 80f));

            messageText = UITheme.MakeText(card.transform, "Message", "", 28, new Color(0.88f, 0.91f, 0.95f), FontStyle.Normal);
            UITheme.Center(messageText.rectTransform, new Vector2(0f, 30f), new Vector2(600f, 110f));

            Vector2 size = new Vector2(280f, 76f);
            Button yes = UITheme.MakeButton(card.transform, "YesButton", "YES", new Color(0.78f, 0.25f, 0.25f),
                new Vector2(-160f, -105f), size, 30, OnYesClicked);
            Button no = UITheme.MakeButton(card.transform, "NoButton", "CANCEL", UITheme.GrayButton,
                new Vector2(160f, -105f), size, 30, OnNoClicked);

            yesLabel = yes.GetComponentInChildren<Text>();
            noLabel = no.GetComponentInChildren<Text>();
        }
    }
}
