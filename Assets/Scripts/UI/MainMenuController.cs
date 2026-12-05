using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TrashRush.Maps;
using TrashRush.Shop;

namespace TrashRush.UI
{
    /// <summary>
    /// Controls the Main Menu scene: PLAY, CHARACTERS, MAP SELECTION, SETTINGS, and QUIT.
    /// Reuses CharacterSelectionUI, MapSelectionUI, ShopManager, and MapProgressionManager
    /// without requiring GameScene, Player, or UIManager.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        private GameObject mainMenuPanel;
        private GameObject settingsPanel;
        private CharacterSelectionUI characterSelectionUI;
        private MapSelectionUI mapSelectionUI;
        private Font defaultFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureMainMenuInScene()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainMenu") return;
            if (FindObjectOfType<MainMenuController>() != null) return;

            GameObject menuCanvasObj = GameObject.Find("MainMenuCanvas");
            Canvas canvas = menuCanvasObj != null ? menuCanvasObj.GetComponent<Canvas>() : null;
            if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null)
            {
                canvas = null;
            }

            if (canvas == null)
            {
                Canvas[] canvases = FindObjectsOfType<Canvas>();
                for (int i = 0; i < canvases.Length; i++)
                {
                    if (canvases[i] != null && canvases[i].GetComponent<GraphicRaycaster>() != null)
                    {
                        canvas = canvases[i];
                        break;
                    }
                }
            }

            if (canvas != null)
            {
                canvas.gameObject.AddComponent<MainMenuController>();
            }
        }

        private void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            EnsureManagers();
            BuildMainMenuUI();
            BuildSettingsPanel();
            BuildCharacterSelectionPanel();
            BuildMapSelectionPanel();
        }

        private void EnsureManagers()
        {
            if (ShopManager.Instance == null && FindObjectOfType<ShopManager>() == null)
            {
                GameObject mgrObj = new GameObject("ShopManager");
                mgrObj.AddComponent<ShopManager>();
            }

            if (MapProgressionManager.Instance == null && FindObjectOfType<MapProgressionManager>() == null)
            {
                GameObject mapMgrObj = new GameObject("MapProgressionManager");
                mapMgrObj.AddComponent<MapProgressionManager>();
            }
        }

        private void BuildMainMenuUI()
        {
            mainMenuPanel = new GameObject("MainMenuPanel");
            mainMenuPanel.transform.SetParent(transform, false);
            RectTransform rt = mainMenuPanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image bg = mainMenuPanel.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.16f, 0.22f, 0.92f);

            CreateText(mainMenuPanel.transform, "TitleText", "TRASH RUSH 3D", 56, new Color(0.35f, 0.90f, 0.50f), new Vector2(0f, 220f), new Vector2(700f, 80f));
            CreateText(mainMenuPanel.transform, "SubtitleText", "Sort, Recycle, Upgrade!", 22, new Color(0.82f, 0.88f, 0.94f), new Vector2(0f, 165f), new Vector2(500f, 36f));

            CreateButton(mainMenuPanel.transform, "PlayButton", "PLAY", new Vector2(0f, 70f), new Vector2(280f, 56f), new Color(0.20f, 0.68f, 0.32f), 24, OnPlayClicked);
            CreateButton(mainMenuPanel.transform, "CharactersButton", "CHARACTERS", new Vector2(0f, 0f), new Vector2(280f, 52f), new Color(0.35f, 0.48f, 0.78f), 22, OnCharactersClicked);
            CreateButton(mainMenuPanel.transform, "MapSelectionButton", "MAP SELECTION", new Vector2(0f, -66f), new Vector2(280f, 52f), new Color(0.22f, 0.62f, 0.42f), 22, OnMapSelectionClicked);
            CreateButton(mainMenuPanel.transform, "SettingsButton", "SETTINGS", new Vector2(0f, -132f), new Vector2(280f, 52f), new Color(0.45f, 0.48f, 0.54f), 22, OnSettingsClicked);
            CreateButton(mainMenuPanel.transform, "QuitButton", "QUIT", new Vector2(0f, -198f), new Vector2(280f, 52f), new Color(0.75f, 0.25f, 0.25f), 22, OnQuitClicked);
        }

        private void BuildSettingsPanel()
        {
            settingsPanel = new GameObject("SettingsPanel");
            settingsPanel.transform.SetParent(transform, false);
            RectTransform rt = settingsPanel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(520f, 320f);

            Image bg = settingsPanel.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.12f, 0.16f, 0.96f);

            CreateText(settingsPanel.transform, "SettingsTitle", "SETTINGS", 32, new Color(0.30f, 0.85f, 0.95f), new Vector2(0f, 110f), new Vector2(400f, 46f));
            CreateText(settingsPanel.transform, "SettingsMessage", "Settings will be available in a future update.", 20, Color.white, new Vector2(0f, 15f), new Vector2(460f, 60f));
            CreateButton(settingsPanel.transform, "SettingsBackButton", "BACK", new Vector2(0f, -100f), new Vector2(180f, 46f), new Color(0.45f, 0.45f, 0.50f), 20, CloseSubPanels);

            settingsPanel.SetActive(false);
        }

        private void BuildCharacterSelectionPanel()
        {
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

            CreateText(panelObj.transform, "TitleText", "CHARACTERS", 30, new Color(0.30f, 0.85f, 0.95f), new Vector2(0f, 232f), new Vector2(400f, 44f));

            GameObject previewSwatchObj = new GameObject("PreviewSwatch");
            previewSwatchObj.transform.SetParent(panelObj.transform, false);
            RectTransform psRt = previewSwatchObj.AddComponent<RectTransform>();
            psRt.anchorMin = new Vector2(0.5f, 0.5f);
            psRt.anchorMax = new Vector2(0.5f, 0.5f);
            psRt.pivot = new Vector2(0.5f, 0.5f);
            psRt.anchoredPosition = new Vector2(-210f, 178f);
            psRt.sizeDelta = new Vector2(44f, 44f);
            Image previewSwatch = previewSwatchObj.AddComponent<Image>();

            Text previewName = CreateText(panelObj.transform, "PreviewNameText", "Equipped: Classic Eco", 20, Color.white, new Vector2(30f, 190f), new Vector2(400f, 30f));
            previewName.alignment = TextAnchor.MiddleLeft;

            Text previewDesc = CreateText(panelObj.transform, "PreviewDescText", string.Empty, 16, new Color(0.78f, 0.82f, 0.88f), new Vector2(30f, 164f), new Vector2(400f, 26f));
            previewDesc.alignment = TextAnchor.MiddleLeft;

            Text msgTxt = CreateText(panelObj.transform, "CharacterMessageText", string.Empty, 18, new Color(1f, 0.85f, 0.35f), new Vector2(0f, -182f), new Vector2(560f, 36f));
            Button closeBtn = CreateButton(panelObj.transform, "CharacterCloseButton", "BACK", new Vector2(0f, -228f), new Vector2(160f, 44f), new Color(0.45f, 0.45f, 0.50f), 20, CloseSubPanels);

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

                Text nameTxt = CreateText(cardObj.transform, "NameText", item.DisplayName, 20, Color.white, new Vector2(-115f, 0f), new Vector2(200f, 38f));
                nameTxt.alignment = TextAnchor.MiddleLeft;

                Text statusTxt = CreateText(cardObj.transform, "StatusText", "Unlocked", 16, new Color(0.85f, 0.88f, 0.92f), new Vector2(55f, 0f), new Vector2(150f, 38f));

                Button actionBtn = CreateButton(cardObj.transform, "SelectButton", "SELECT", new Vector2(205f, 0f), new Vector2(130f, 38f), new Color(0.16f, 0.56f, 0.78f), 18, null);
                Image actionImg = actionBtn.GetComponent<Image>();
                Text actionTxt = actionBtn.GetComponentInChildren<Text>();

                characterSelectionUI.RegisterCard(item.Id, actionBtn, actionImg, actionTxt, statusTxt);
            }

            characterSelectionUI.RefreshAll();
            panelObj.SetActive(false);
        }

        private void BuildMapSelectionPanel()
        {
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

            CreateText(panelObj.transform, "TitleText", "MAPS", 32, new Color(0.30f, 0.85f, 0.95f), new Vector2(0f, 160f), new Vector2(400f, 44f));
            Text msgTxt = CreateText(panelObj.transform, "MapMessageText", string.Empty, 18, new Color(1f, 0.85f, 0.35f), new Vector2(0f, -100f), new Vector2(560f, 36f));

            Button playBtn = CreateButton(panelObj.transform, "MapPlayButton", "PLAY", new Vector2(-95f, -150f), new Vector2(160f, 44f), new Color(0.20f, 0.68f, 0.32f), 20, null);
            Button backBtn = CreateButton(panelObj.transform, "MapBackButton", "BACK", new Vector2(95f, -150f), new Vector2(160f, 44f), new Color(0.45f, 0.45f, 0.50f), 20, CloseSubPanels);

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

                Text nameTxt = CreateText(cardObj.transform, "NameText", map.DisplayName, 19, Color.white, new Vector2(-80f, 10f), new Vector2(280f, 28f));
                nameTxt.alignment = TextAnchor.MiddleLeft;

                Text descTxt = CreateText(cardObj.transform, "DescText", map.Description, 14, new Color(0.76f, 0.80f, 0.86f), new Vector2(-80f, -14f), new Vector2(280f, 24f));
                descTxt.alignment = TextAnchor.MiddleLeft;

                Text statusTxt = CreateText(cardObj.transform, "StatusText", "Unlocked", 16, new Color(0.85f, 0.88f, 0.92f), new Vector2(100f, 0f), new Vector2(100f, 38f));

                Button actionBtn = CreateButton(cardObj.transform, "SelectButton", "SELECT", new Vector2(215f, 0f), new Vector2(115f, 40f), new Color(0.16f, 0.56f, 0.78f), 18, null);
                Image actionImg = actionBtn.GetComponent<Image>();
                Text actionTxt = actionBtn.GetComponentInChildren<Text>();

                mapSelectionUI.RegisterCard(map.Id, actionBtn, actionImg, actionTxt, statusTxt);
            }

            mapSelectionUI.RefreshAll();
            panelObj.SetActive(false);
        }

        private void CloseSubPanels()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (characterSelectionUI != null) characterSelectionUI.Close();
            if (mapSelectionUI != null) mapSelectionUI.Close();
        }

        private void OnPlayClicked()
        {
            if (MapProgressionManager.Instance != null)
            {
                MapProgressionManager.Instance.LoadSelectedMap();
            }
        }

        private void OnCharactersClicked()
        {
            CloseSubPanels();
            if (characterSelectionUI != null) characterSelectionUI.Open();
        }

        private void OnMapSelectionClicked()
        {
            CloseSubPanels();
            if (mapSelectionUI != null) mapSelectionUI.Open();
        }

        private void OnSettingsClicked()
        {
            CloseSubPanels();
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
                settingsPanel.transform.SetAsLastSibling();
            }
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, Color color, Vector2 pos, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = defaultFont;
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
            rt.sizeDelta = size;
            return txt;
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, int fontSize, UnityEngine.Events.UnityAction onClick)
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
            if (onClick != null) btn.onClick.AddListener(onClick);

            GameObject lblObj = new GameObject("Text");
            lblObj.transform.SetParent(btnObj.transform, false);
            Text txt = lblObj.AddComponent<Text>();
            txt.font = defaultFont;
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
    }
}
