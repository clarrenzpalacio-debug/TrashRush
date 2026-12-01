using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TrashRush.Core;
using TrashRush.Maps;

namespace TrashRush.UI
{
    /// <summary>
    /// Map Selection UI panel for browsing maps, viewing lock status, selecting
    /// unlocked maps, and launching the selected playable map.
    /// </summary>
    public class MapSelectionUI : MonoBehaviour
    {
        private class MapCardRefs
        {
            public string MapId;
            public Button ActionButton;
            public Image ActionButtonImage;
            public Text ActionButtonText;
            public Text StatusText;
        }

        [Header("UI References")]
        [SerializeField] private Text messageText;
        [SerializeField] private Button playButton;
        [SerializeField] private Button backButton;

        private readonly List<MapCardRefs> cards = new List<MapCardRefs>();
        private MapProgressionManager mapManager;
        private bool listenersBound;
        private bool pausedByPanel;

        private static readonly Color SelectColor = new Color(0.16f, 0.56f, 0.78f, 1f);
        private static readonly Color SelectedColor = new Color(0.20f, 0.68f, 0.32f, 1f);
        private static readonly Color LockedColor = new Color(0.32f, 0.34f, 0.38f, 1f);

        private void Awake()
        {
            ResolveManager();
            BindStaticListeners();
        }

        public void BindUI(Text message, Button play, Button back)
        {
            messageText = message;
            playButton = play;
            backButton = back;

            ResolveManager();
            BindStaticListeners();
        }

        public void RegisterCard(string mapId, Button actionButton, Image actionButtonImage, Text actionButtonText, Text statusText)
        {
            cards.Add(new MapCardRefs
            {
                MapId = mapId,
                ActionButton = actionButton,
                ActionButtonImage = actionButtonImage,
                ActionButtonText = actionButtonText,
                StatusText = statusText
            });

            if (actionButton != null)
            {
                string capturedId = mapId;
                actionButton.onClick.AddListener(() => OnMapCardClicked(capturedId));
            }
        }

        private void BindStaticListeners()
        {
            if (listenersBound) return;
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (backButton != null) backButton.onClick.AddListener(Close);
            if (playButton != null || backButton != null) listenersBound = true;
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

            if (messageText != null) messageText.text = string.Empty;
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
            RefreshAll();
        }

        private void ResolveManager()
        {
            if (mapManager == null)
                mapManager = MapProgressionManager.Instance != null ? MapProgressionManager.Instance : FindObjectOfType<MapProgressionManager>();
        }

        public void RefreshAll()
        {
            ResolveManager();
            for (int i = 0; i < cards.Count; i++)
            {
                RefreshCard(cards[i]);
            }

            if (playButton != null && mapManager != null)
            {
                playButton.interactable = mapManager.IsMapPlayable(mapManager.GetSelectedMapId());
            }
        }

        private void RefreshCard(MapCardRefs card)
        {
            if (card == null) return;
            MapData map = MapCatalog.GetMap(card.MapId);
            if (map == null) return;

            bool unlocked = mapManager != null && mapManager.IsMapUnlocked(map.Id);
            bool selected = unlocked && mapManager.GetSelectedMapId() == map.Id;

            if (card.StatusText != null)
            {
                if (selected)
                    card.StatusText.text = "Selected";
                else if (unlocked)
                    card.StatusText.text = "Unlocked";
                else
                    card.StatusText.text = "Locked";
            }

            if (card.ActionButton == null || card.ActionButtonText == null) return;

            if (selected)
            {
                card.ActionButton.interactable = false;
                card.ActionButtonText.text = "SELECTED";
                if (card.ActionButtonImage != null) card.ActionButtonImage.color = SelectedColor;
            }
            else if (unlocked)
            {
                card.ActionButton.interactable = true;
                card.ActionButtonText.text = "SELECT";
                if (card.ActionButtonImage != null) card.ActionButtonImage.color = SelectColor;
            }
            else
            {
                card.ActionButton.interactable = true;
                card.ActionButtonText.text = "LOCKED";
                if (card.ActionButtonImage != null) card.ActionButtonImage.color = LockedColor;
            }
        }

        private void OnMapCardClicked(string mapId)
        {
            if (IsGameFinished()) return;

            ResolveManager();
            if (mapManager == null) return;

            MapData map = MapCatalog.GetMap(mapId);
            if (map == null) return;

            if (!mapManager.IsMapUnlocked(map.Id))
            {
                if (messageText != null)
                    messageText.text = $"{map.DisplayName} is currently locked.";
                return;
            }

            if (mapManager.SelectMap(map.Id))
            {
                if (messageText != null)
                    messageText.text = $"Selected {map.DisplayName}.";
                RefreshAll();
            }
        }

        private void OnPlayClicked()
        {
            if (IsGameFinished()) return;

            ResolveManager();
            if (mapManager == null) return;

            if (!mapManager.LoadSelectedMap())
            {
                if (messageText != null)
                    messageText.text = "Selected map is unavailable.";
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
