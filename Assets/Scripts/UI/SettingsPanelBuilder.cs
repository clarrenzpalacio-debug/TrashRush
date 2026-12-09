using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TrashRush.UI
{
    /// <summary>
    /// Builds the settings controls (sliders and buttons). The same controls are used
    /// in the main menu and in the pause menu. Every control reads and writes GameSettings.
    /// </summary>
    public static class SettingsPanelBuilder
    {
        public const string ContainerName = "SettingsRows";

        // Positions are relative to the middle of the container (600 x 620).
        private const float LabelX = -185f;
        private const float ControlX = 65f;
        private const float ValueX = 250f;

        /// <summary>Creates the rows inside "parent" and returns the container.</summary>
        public static GameObject Build(Transform parent)
        {
            GameObject container = new GameObject(ContainerName, typeof(RectTransform));
            container.transform.SetParent(parent, false);
            UITheme.Center(container.GetComponent<RectTransform>(), new Vector2(0f, -10f), new Vector2(600f, 620f));

            // Called by "Reset" to refresh every slider on screen.
            List<Action> refreshers = new List<Action>();

            AddSliderRow(container.transform, "Master Volume", 265f, 0f, 1f, refreshers,
                delegate { return GameSettings.Master; },
                delegate (float v) { GameSettings.Master = v; },
                FormatPercent);

            AddSliderRow(container.transform, "Music", 200f, 0f, 1f, refreshers,
                delegate { return GameSettings.Music; },
                delegate (float v) { GameSettings.Music = v; },
                FormatPercent);

            AddSliderRow(container.transform, "Sound Effects", 135f, 0f, 1f, refreshers,
                delegate { return GameSettings.Sfx; },
                delegate (float v) { GameSettings.Sfx = v; },
                FormatPercent);

            AddSliderRow(container.transform, "Mouse Sensitivity", 70f, GameSettings.MinSensitivity, GameSettings.MaxSensitivity, refreshers,
                delegate { return GameSettings.Sensitivity; },
                delegate (float v) { GameSettings.Sensitivity = v; },
                FormatMultiplier);

            AddQualityRow(container.transform, 5f);

            // Fullscreen only works in a built game (the Unity editor ignores it), so the row is only shown there.
            float rowY = -60f;
            if (!Application.isEditor)
            {
                AddFullscreenRow(container.transform, rowY);
                rowY -= 65f;
            }
            AddHintsRow(container.transform, rowY);
            rowY -= 65f;
            AddMarkersRow(container.transform, rowY);
            rowY -= 65f;

            Button reset = UITheme.MakeButton(container.transform, "ResetButton", "RESET SLIDERS", UITheme.GrayButton,
                new Vector2(0f, rowY), new Vector2(280f, 46f), 20, delegate
                {
                    GameSettings.ResetSliders();
                    for (int i = 0; i < refreshers.Count; i++) refreshers[i]();
                });
            reset.name = "ResetButton";

            return container;
        }

        // ── Rows ────────────────────────────────────────────────────────
        private static void AddSliderRow(Transform parent, string label, float y, float min, float max,
            List<Action> refreshers, Func<float> getter, Action<float> setter, Func<float, string> format)
        {
            AddLabel(parent, label, y);

            Slider slider = MakeSlider(parent, label + " Slider", new Vector2(ControlX, y), min, max, getter());

            Text valueText = UITheme.MakeText(parent, label + " Value", format(getter()), 24, Color.white, FontStyle.Bold);
            UITheme.Center(valueText.rectTransform, new Vector2(ValueX, y), new Vector2(90f, 40f));

            slider.onValueChanged.AddListener(delegate (float v)
            {
                setter(v);
                valueText.text = format(getter());
            });

            refreshers.Add(delegate
            {
                slider.SetValueWithoutNotify(getter());
                valueText.text = format(getter());
            });
        }

        private static void AddQualityRow(Transform parent, float y)
        {
            AddLabel(parent, "Graphics Quality", y);

            Button btn = null;
            btn = UITheme.MakeButton(parent, "QualityButton", QualityName(), UITheme.BlueButton,
                new Vector2(ControlX, y), new Vector2(270f, 46f), 22, delegate
                {
                    int count = Mathf.Max(1, QualitySettings.names.Length);
                    GameSettings.QualityLevel = (GameSettings.QualityLevel + 1) % count;
                    btn.GetComponentInChildren<Text>().text = QualityName();
                });
        }

        private static void AddFullscreenRow(Transform parent, float y)
        {
            AddLabel(parent, "Fullscreen", y);

            Button btn = null;
            btn = UITheme.MakeButton(parent, "FullscreenButton", GameSettings.Fullscreen ? "ON" : "OFF",
                GameSettings.Fullscreen ? UITheme.GreenButton : UITheme.GrayButton,
                new Vector2(ControlX, y), new Vector2(270f, 46f), 22, delegate
                {
                    bool turnOn = !GameSettings.Fullscreen;
                    GameSettings.Fullscreen = turnOn;
                    btn.GetComponentInChildren<Text>().text = turnOn ? "ON" : "OFF";
                    ((Image)btn.targetGraphic).color = turnOn ? UITheme.GreenButton : UITheme.GrayButton;
                });
        }

        private static void AddHintsRow(Transform parent, float y)
        {
            AddLabel(parent, "Show Hints", y);

            Button btn = null;
            btn = UITheme.MakeButton(parent, "HintsButton", GameSettings.ShowHints ? "ON" : "OFF",
                GameSettings.ShowHints ? UITheme.GreenButton : UITheme.GrayButton,
                new Vector2(ControlX, y), new Vector2(270f, 46f), 22, delegate
                {
                    GameSettings.ShowHints = !GameSettings.ShowHints;
                    btn.GetComponentInChildren<Text>().text = GameSettings.ShowHints ? "ON" : "OFF";
                    ((Image)btn.targetGraphic).color = GameSettings.ShowHints ? UITheme.GreenButton : UITheme.GrayButton;
                });
        }

        private static void AddMarkersRow(Transform parent, float y)
        {
            AddLabel(parent, "Trash Markers", y);

            Button btn = null;
            btn = UITheme.MakeButton(parent, "MarkersButton", GameSettings.ShowTrashMarkers ? "ON" : "OFF",
                GameSettings.ShowTrashMarkers ? UITheme.GreenButton : UITheme.GrayButton,
                new Vector2(ControlX, y), new Vector2(270f, 46f), 22, delegate
                {
                    GameSettings.ShowTrashMarkers = !GameSettings.ShowTrashMarkers;
                    btn.GetComponentInChildren<Text>().text = GameSettings.ShowTrashMarkers ? "ON" : "OFF";
                    ((Image)btn.targetGraphic).color = GameSettings.ShowTrashMarkers ? UITheme.GreenButton : UITheme.GrayButton;
                });
        }

        private static void AddLabel(Transform parent, string label, float y)
        {
            Text t = UITheme.MakeText(parent, label + " Label", label, 26, Color.white, FontStyle.Bold);
            t.alignment = TextAnchor.MiddleLeft;
            UITheme.Center(t.rectTransform, new Vector2(LabelX, y), new Vector2(230f, 40f));
        }

        // ── Slider ──────────────────────────────────────────────────────
        private static Slider MakeSlider(Transform parent, string name, Vector2 pos, float min, float max, float value)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            UITheme.Center(go.GetComponent<RectTransform>(), pos, new Vector2(270f, 28f));

            // Track
            Image bg = UITheme.MakeImage("Background", go.transform, new Color(0.16f, 0.20f, 0.27f, 1f), UITheme.Rounded(7));
            RectTransform bgRt = bg.rectTransform;
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            // Filled part
            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(7f, 0f);
            faRt.offsetMax = new Vector2(-7f, 0f);

            Image fill = UITheme.MakeImage("Fill", fillArea.transform, UITheme.GreenButton, UITheme.Rounded(7));
            fill.raycastTarget = false;
            RectTransform fillRt = fill.rectTransform;
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.sizeDelta = new Vector2(10f, 0f);

            // Handle
            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            RectTransform haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(14f, 0f);
            haRt.offsetMax = new Vector2(-14f, 0f);

            Image handle = UITheme.MakeImage("Handle", handleArea.transform, Color.white, UITheme.Rounded(14));
            RectTransform handleRt = handle.rectTransform;
            handleRt.anchorMin = new Vector2(0f, 0f);
            handleRt.anchorMax = new Vector2(0f, 1f);
            handleRt.sizeDelta = new Vector2(28f, 0f);
            UITheme.AddShadow(handle, new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -2f));

            Slider slider = go.GetComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;
            slider.SetValueWithoutNotify(value);
            return slider;
        }

        // ── Formatting ──────────────────────────────────────────────────
        private static string FormatPercent(float v)
        {
            return Mathf.RoundToInt(v * 100f) + "%";
        }

        private static string FormatMultiplier(float v)
        {
            return v.ToString("0.0") + "x";
        }

        private static string QualityName()
        {
            string[] names = QualitySettings.names;
            int level = Mathf.Clamp(GameSettings.QualityLevel, 0, Mathf.Max(0, names.Length - 1));
            return names.Length > 0 ? names[level].ToUpper() : "DEFAULT";
        }
    }
}
