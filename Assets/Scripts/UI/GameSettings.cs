using System;
using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>
    /// Player settings (volume, mouse sensitivity, graphics, fullscreen).
    /// Values are saved with PlayerPrefs, so they are remembered next time.
    /// The SettingsApplier component applies them to the game's audio and camera.
    /// </summary>
    public static class GameSettings
    {
        private const string MasterKey = "TrashRush_Settings_Master";
        private const string MusicKey = "TrashRush_Settings_Music";
        private const string SfxKey = "TrashRush_Settings_Sfx";
        private const string SensitivityKey = "TrashRush_Settings_Sensitivity";
        private const string FullscreenKey = "TrashRush_Settings_Fullscreen";
        private const string QualityKey = "TrashRush_Settings_Quality";
        private const string HintsKey = "TrashRush_Settings_Hints";
        private const string MarkersKey = "TrashRush_Settings_Markers";

        public const float MinSensitivity = 0.25f;
        public const float MaxSensitivity = 2f;

        private static float master = 1f;
        private static float music = 1f;
        private static float sfx = 1f;
        private static float sensitivity = 1f;
        private static bool showHints = true;
        private static bool showTrashMarkers = true;
        private static bool loaded;

        /// <summary>Raised whenever any setting changes.</summary>
        public static event Action Changed;

        public static float Master
        {
            get { EnsureLoaded(); return master; }
            set
            {
                EnsureLoaded();
                master = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MasterKey, master);
                AudioListener.volume = master;
                Raise();
            }
        }

        public static float Music
        {
            get { EnsureLoaded(); return music; }
            set
            {
                EnsureLoaded();
                music = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, music);
                Raise();
            }
        }

        public static float Sfx
        {
            get { EnsureLoaded(); return sfx; }
            set
            {
                EnsureLoaded();
                sfx = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxKey, sfx);
                Raise();
            }
        }

        /// <summary>Multiplier for mouse look speed (1 = normal).</summary>
        public static float Sensitivity
        {
            get { EnsureLoaded(); return sensitivity; }
            set
            {
                EnsureLoaded();
                sensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
                PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
                Raise();
            }
        }

        /// <summary>Show the how-to-play hint banner at the start of each run.</summary>
        public static bool ShowHints
        {
            get { EnsureLoaded(); return showHints; }
            set
            {
                EnsureLoaded();
                showHints = value;
                PlayerPrefs.SetInt(HintsKey, value ? 1 : 0);
                Raise();
            }
        }

        /// <summary>Show the gold arrow and ring above every piece of trash.</summary>
        public static bool ShowTrashMarkers
        {
            get { EnsureLoaded(); return showTrashMarkers; }
            set
            {
                EnsureLoaded();
                showTrashMarkers = value;
                PlayerPrefs.SetInt(MarkersKey, value ? 1 : 0);
                Raise();
            }
        }

        public static bool Fullscreen
        {
            get { return Screen.fullScreen; }
            set
            {
                Screen.fullScreen = value;
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                Raise();
            }
        }

        public static int QualityLevel
        {
            get { return QualitySettings.GetQualityLevel(); }
            set
            {
                int max = Mathf.Max(0, QualitySettings.names.Length - 1);
                value = Mathf.Clamp(value, 0, max);
                QualitySettings.SetQualityLevel(value, true);
                PlayerPrefs.SetInt(QualityKey, value);
                Raise();
            }
        }

        public static void Load()
        {
            loaded = true;
            master = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));
            music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
            sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity);

            showHints = PlayerPrefs.GetInt(HintsKey, 1) == 1;
            showTrashMarkers = PlayerPrefs.GetInt(MarkersKey, 1) == 1;

            AudioListener.volume = master;

            // Only touch display settings if the player has changed them before.
            if (PlayerPrefs.HasKey(FullscreenKey))
            {
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
            }
            if (PlayerPrefs.HasKey(QualityKey))
            {
                int max = Mathf.Max(0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, 0), 0, max), true);
            }
        }

        /// <summary>Resets the sound and mouse sliders (graphics and fullscreen are left alone).</summary>
        public static void ResetSliders()
        {
            EnsureLoaded();
            master = 1f;
            music = 1f;
            sfx = 1f;
            sensitivity = 1f;
            PlayerPrefs.SetFloat(MasterKey, master);
            PlayerPrefs.SetFloat(MusicKey, music);
            PlayerPrefs.SetFloat(SfxKey, sfx);
            PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
            AudioListener.volume = master;
            Raise();
        }

        private static void EnsureLoaded()
        {
            if (!loaded) Load();
        }

        private static void Raise()
        {
            if (Changed != null) Changed();
        }
    }

    /// <summary>Starts the settings system automatically (no scene setup needed).</summary>
    public static class GameSettingsBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            GameSettings.Load();

            if (UnityEngine.Object.FindObjectOfType<SettingsApplier>() != null) return;

            GameObject go = new GameObject("TrashRushSettings");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<SettingsApplier>();
        }
    }
}
