using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TrashRush.Core;

namespace TrashRush.UI
{
    /// <summary>
    /// Reusable Settings panel controller for both Main Menu and Pause Menu.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        private Toggle fullscreenToggle;
        private Text resolutionValueText;
        private Text qualityValueText;
        private Slider sensitivitySlider;
        private Text sensitivityValueText;
        private Slider masterVolumeSlider;
        private Text masterVolumeValueText;
        private Slider musicVolumeSlider;
        private Text musicVolumeValueText;
        private Slider sfxVolumeSlider;
        private Text sfxVolumeValueText;
        private Action onBackCallback;
        private bool suppressCallbacks;

        public static SettingsUI CreatePanel(Transform parent, Action onBack)
        {
            SettingsManager.EnsureInitialized();
            Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject panelObj = new GameObject("SettingsPanel");
            panelObj.transform.SetParent(parent, false);
            RectTransform rt = panelObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(580f, 620f);

            Image bg = panelObj.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.12f, 0.16f, 0.96f);

            SettingsUI ui = panelObj.AddComponent<SettingsUI>();
            ui.onBackCallback = onBack;

            CreateText(panelObj.transform, font, "TitleText", "SETTINGS", 32, new Color(0.30f, 0.85f, 0.95f), new Vector2(0f, 270f), new Vector2(400f, 44f), TextAnchor.MiddleCenter);

            // DISPLAY section
            CreateText(panelObj.transform, font, "DisplayHeader", "DISPLAY", 18, new Color(0.55f, 0.88f, 0.65f), new Vector2(-180f, 222f), new Vector2(180f, 28f), TextAnchor.MiddleLeft);

            // Fullscreen Toggle
            CreateText(panelObj.transform, font, "FullscreenLabel", "Fullscreen", 18, Color.white, new Vector2(-140f, 184f), new Vector2(200f, 32f), TextAnchor.MiddleLeft);
            ui.fullscreenToggle = CreateToggle(panelObj.transform, new Vector2(120f, 184f), val =>
            {
                if (!ui.suppressCallbacks) SettingsManager.SetFullscreen(val);
            });

            // Resolution Selector
            CreateText(panelObj.transform, font, "ResolutionLabel", "Resolution", 18, Color.white, new Vector2(-140f, 140f), new Vector2(200f, 32f), TextAnchor.MiddleLeft);
            CreateButton(panelObj.transform, font, "ResPrevBtn", "<", new Vector2(20f, 140f), new Vector2(36f, 32f), new Color(0.25f, 0.30f, 0.38f), 18, () => ui.CycleResolution(-1));
            ui.resolutionValueText = CreateText(panelObj.transform, font, "ResValueText", "1920 x 1080", 16, Color.white, new Vector2(120f, 140f), new Vector2(150f, 32f), TextAnchor.MiddleCenter);
            CreateButton(panelObj.transform, font, "ResNextBtn", ">", new Vector2(220f, 140f), new Vector2(36f, 32f), new Color(0.25f, 0.30f, 0.38f), 18, () => ui.CycleResolution(1));

            // Quality Selector
            CreateText(panelObj.transform, font, "QualityLabel", "Graphics Quality", 18, Color.white, new Vector2(-140f, 96f), new Vector2(200f, 32f), TextAnchor.MiddleLeft);
            CreateButton(panelObj.transform, font, "QualPrevBtn", "<", new Vector2(20f, 96f), new Vector2(36f, 32f), new Color(0.25f, 0.30f, 0.38f), 18, () => ui.CycleQuality(-1));
            ui.qualityValueText = CreateText(panelObj.transform, font, "QualValueText", "High", 16, Color.white, new Vector2(120f, 96f), new Vector2(150f, 32f), TextAnchor.MiddleCenter);
            CreateButton(panelObj.transform, font, "QualNextBtn", ">", new Vector2(220f, 96f), new Vector2(36f, 32f), new Color(0.25f, 0.30f, 0.38f), 18, () => ui.CycleQuality(1));

            // GAMEPLAY section
            CreateText(panelObj.transform, font, "GameplayHeader", "GAMEPLAY", 18, new Color(0.55f, 0.88f, 0.65f), new Vector2(-180f, 44f), new Vector2(180f, 28f), TextAnchor.MiddleLeft);

            // Mouse Sensitivity Slider
            CreateText(panelObj.transform, font, "SensitivityLabel", "Mouse Sensitivity", 18, Color.white, new Vector2(-140f, 6f), new Vector2(200f, 32f), TextAnchor.MiddleLeft);
            ui.sensitivitySlider = CreateSlider(panelObj.transform, new Vector2(95f, 6f), new Vector2(170f, 24f), SettingsManager.MinSensitivity, SettingsManager.MaxSensitivity, val =>
            {
                if (!ui.suppressCallbacks)
                {
                    SettingsManager.SetMouseSensitivity(val);
                    if (ui.sensitivityValueText != null)
                        ui.sensitivityValueText.text = $"{val:F2}x";
                }
            });
            ui.sensitivityValueText = CreateText(panelObj.transform, font, "SensValueText", "1.00x", 16, new Color(1f, 0.84f, 0.20f), new Vector2(215f, 6f), new Vector2(64f, 32f), TextAnchor.MiddleCenter);

            // AUDIO section
            CreateText(panelObj.transform, font, "AudioHeader", "AUDIO", 18, new Color(0.55f, 0.88f, 0.65f), new Vector2(-180f, -46f), new Vector2(180f, 28f), TextAnchor.MiddleLeft);

            CreateText(panelObj.transform, font, "MasterVolLabel", "Master Volume", 18, Color.white, new Vector2(-140f, -84f), new Vector2(200f, 32f), TextAnchor.MiddleLeft);
            ui.masterVolumeSlider = CreateSlider(panelObj.transform, new Vector2(95f, -84f), new Vector2(170f, 24f), 0f, 1f, val =>
            {
                if (!ui.suppressCallbacks)
                {
                    SettingsManager.SetMasterVolume(val);
                    if (ui.masterVolumeValueText != null)
                        ui.masterVolumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                }
            });
            ui.masterVolumeValueText = CreateText(panelObj.transform, font, "MasterVolValueText", "100%", 16, new Color(1f, 0.84f, 0.20f), new Vector2(215f, -84f), new Vector2(64f, 32f), TextAnchor.MiddleCenter);

            CreateText(panelObj.transform, font, "MusicVolLabel", "Music Volume", 18, Color.white, new Vector2(-140f, -126f), new Vector2(200f, 32f), TextAnchor.MiddleLeft);
            ui.musicVolumeSlider = CreateSlider(panelObj.transform, new Vector2(95f, -126f), new Vector2(170f, 24f), 0f, 1f, val =>
            {
                if (!ui.suppressCallbacks)
                {
                    SettingsManager.SetMusicVolume(val);
                    if (ui.musicVolumeValueText != null)
                        ui.musicVolumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                }
            });
            ui.musicVolumeValueText = CreateText(panelObj.transform, font, "MusicVolValueText", "70%", 16, new Color(1f, 0.84f, 0.20f), new Vector2(215f, -126f), new Vector2(64f, 32f), TextAnchor.MiddleCenter);

            CreateText(panelObj.transform, font, "SFXVolLabel", "SFX Volume", 18, Color.white, new Vector2(-140f, -168f), new Vector2(200f, 32f), TextAnchor.MiddleLeft);
            ui.sfxVolumeSlider = CreateSlider(panelObj.transform, new Vector2(95f, -168f), new Vector2(170f, 24f), 0f, 1f, val =>
            {
                if (!ui.suppressCallbacks)
                {
                    SettingsManager.SetSFXVolume(val);
                    if (ui.sfxVolumeValueText != null)
                        ui.sfxVolumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                }
            });
            ui.sfxVolumeValueText = CreateText(panelObj.transform, font, "SFXVolValueText", "100%", 16, new Color(1f, 0.84f, 0.20f), new Vector2(215f, -168f), new Vector2(64f, 32f), TextAnchor.MiddleCenter);

            // Bottom buttons
            CreateButton(panelObj.transform, font, "ResetDefaultsBtn", "RESET TO DEFAULTS", new Vector2(-110f, -245f), new Vector2(210f, 44f), new Color(0.65f, 0.35f, 0.25f), 16, ui.OnResetClicked);
            CreateButton(panelObj.transform, font, "BackBtn", "BACK", new Vector2(130f, -245f), new Vector2(160f, 44f), new Color(0.45f, 0.45f, 0.50f), 18, ui.OnBackClicked);

            ui.RefreshUI();
            panelObj.SetActive(false);
            return ui;
        }

        public void Open()
        {
            SettingsManager.EnsureInitialized();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            RefreshUI();
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void RefreshUI()
        {
            suppressCallbacks = true;

            if (fullscreenToggle != null)
                fullscreenToggle.isOn = SettingsManager.IsFullscreen;

            IReadOnlyList<Resolution> resList = SettingsManager.AvailableResolutions;
            if (resolutionValueText != null && resList.Count > 0)
            {
                int idx = Mathf.Clamp(SettingsManager.ResolutionIndex, 0, resList.Count - 1);
                Resolution r = resList[idx];
                resolutionValueText.text = $"{r.width} x {r.height}";
            }

            string[] qNames = QualitySettings.names;
            if (qualityValueText != null && qNames != null && qNames.Length > 0)
            {
                int qIdx = Mathf.Clamp(SettingsManager.QualityIndex, 0, qNames.Length - 1);
                qualityValueText.text = qNames[qIdx];
            }

            if (sensitivitySlider != null)
                sensitivitySlider.value = SettingsManager.MouseSensitivity;

            if (sensitivityValueText != null)
                sensitivityValueText.text = $"{SettingsManager.MouseSensitivity:F2}x";

            if (masterVolumeSlider != null)
                masterVolumeSlider.value = SettingsManager.MasterVolume;
            if (masterVolumeValueText != null)
                masterVolumeValueText.text = $"{Mathf.RoundToInt(SettingsManager.MasterVolume * 100f)}%";

            if (musicVolumeSlider != null)
                musicVolumeSlider.value = SettingsManager.MusicVolume;
            if (musicVolumeValueText != null)
                musicVolumeValueText.text = $"{Mathf.RoundToInt(SettingsManager.MusicVolume * 100f)}%";

            if (sfxVolumeSlider != null)
                sfxVolumeSlider.value = SettingsManager.SFXVolume;
            if (sfxVolumeValueText != null)
                sfxVolumeValueText.text = $"{Mathf.RoundToInt(SettingsManager.SFXVolume * 100f)}%";

            suppressCallbacks = false;
        }

        private void CycleResolution(int delta)
        {
            int count = SettingsManager.AvailableResolutions.Count;
            if (count <= 0) return;
            int next = (SettingsManager.ResolutionIndex + delta + count) % count;
            SettingsManager.SetResolution(next);
            RefreshUI();
        }

        private void CycleQuality(int delta)
        {
            string[] names = QualitySettings.names;
            int count = names != null ? names.Length : 0;
            if (count <= 0) return;
            int next = (SettingsManager.QualityIndex + delta + count) % count;
            SettingsManager.SetQuality(next);
            RefreshUI();
        }

        private void OnResetClicked()
        {
            SettingsManager.ResetToDefaults();
            RefreshUI();
        }

        private void OnBackClicked()
        {
            Close();
            onBackCallback?.Invoke();
        }

        private static Text CreateText(Transform parent, Font font, string name, string content, int fontSize, Color color, Vector2 pos, Vector2 size, TextAnchor align)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = align;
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

        private static Button CreateButton(Transform parent, Font font, string name, string label, Vector2 pos, Vector2 size, Color bgColor, int fontSize, UnityEngine.Events.UnityAction onClick)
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
            txt.font = font;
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

        private static Toggle CreateToggle(Transform parent, Vector2 pos, UnityEngine.Events.UnityAction<bool> onChanged)
        {
            GameObject toggleObj = new GameObject("FullscreenToggle");
            toggleObj.transform.SetParent(parent, false);
            RectTransform rt = toggleObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(32f, 32f);

            Image bg = toggleObj.AddComponent<Image>();
            bg.color = new Color(0.25f, 0.30f, 0.38f, 1f);

            GameObject checkObj = new GameObject("Checkmark");
            checkObj.transform.SetParent(toggleObj.transform, false);
            RectTransform checkRt = checkObj.AddComponent<RectTransform>();
            checkRt.anchorMin = new Vector2(0.15f, 0.15f);
            checkRt.anchorMax = new Vector2(0.85f, 0.85f);
            checkRt.sizeDelta = Vector2.zero;
            Image checkImg = checkObj.AddComponent<Image>();
            checkImg.color = new Color(0.30f, 0.85f, 0.45f, 1f);

            Toggle toggle = toggleObj.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = checkImg;
            toggle.onValueChanged.AddListener(onChanged);
            return toggle;
        }

        private static Slider CreateSlider(Transform parent, Vector2 pos, Vector2 size, float min, float max, UnityEngine.Events.UnityAction<float> onChanged)
        {
            GameObject sliderObj = new GameObject("SensitivitySlider");
            sliderObj.transform.SetParent(parent, false);
            RectTransform rt = sliderObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image bg = sliderObj.AddComponent<Image>();
            bg.color = new Color(0.22f, 0.25f, 0.32f, 1f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.sizeDelta = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fill.AddComponent<RectTransform>();
            fillRt.sizeDelta = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.30f, 0.75f, 0.90f, 1f);

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.sizeDelta = Vector2.zero;

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform handleRt = handle.AddComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(18f, 28f);
            Image handleImg = handle.AddComponent<Image>();
            handleImg.color = Color.white;

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.minValue = min;
            slider.maxValue = max;
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }
    }
}
