using System.Collections.Generic;
using UnityEngine;

namespace TrashRush.Core
{
    /// <summary>
    /// Centralized, persistent Settings manager for Display and Gameplay settings.
    /// Loads and applies saved settings automatically before gameplay begins.
    /// </summary>
    public static class SettingsManager
    {
        public const string FullscreenPrefKey = "TrashRush_Settings_Fullscreen";
        public const string ResolutionPrefKey = "TrashRush_Settings_ResolutionIndex";
        public const string QualityPrefKey = "TrashRush_Settings_Quality";
        public const string SensitivityPrefKey = "TrashRush_Settings_MouseSensitivity";
        public const string MasterVolumePrefKey = "TrashRush_Audio_MasterVolume";
        public const string MusicVolumePrefKey = "TrashRush_Audio_MusicVolume";
        public const string SFXVolumePrefKey = "TrashRush_Audio_SFXVolume";

        public const float MinSensitivity = 0.5f;
        public const float MaxSensitivity = 3.0f;
        public const float DefaultSensitivity = 1.0f;
        public const float DefaultMasterVolume = 1.0f;
        public const float DefaultMusicVolume = 0.7f;
        public const float DefaultSFXVolume = 1.0f;

        private static bool initialized;
        private static readonly List<Resolution> uniqueResolutions = new List<Resolution>();

        public static bool IsFullscreen { get; private set; }
        public static int ResolutionIndex { get; private set; }
        public static int QualityIndex { get; private set; }
        public static float MouseSensitivity { get; private set; } = DefaultSensitivity;
        public static float MasterVolume { get; private set; } = DefaultMasterVolume;
        public static float MusicVolume { get; private set; } = DefaultMusicVolume;
        public static float SFXVolume { get; private set; } = DefaultSFXVolume;

        public static IReadOnlyList<Resolution> AvailableResolutions
        {
            get
            {
                EnsureInitialized();
                return uniqueResolutions;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnLoad()
        {
            EnsureInitialized();
            ApplyDisplaySettings();
            ApplyAudioSettings();
        }

        public static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            BuildUniqueResolutions();
            LoadSettings();
        }

        private static void BuildUniqueResolutions()
        {
            uniqueResolutions.Clear();
            Resolution[] all = Screen.resolutions;
            if (all == null || all.Length == 0)
            {
                uniqueResolutions.Add(Screen.currentResolution);
                return;
            }

            for (int i = 0; i < all.Length; i++)
            {
                Resolution r = all[i];
                int existingIdx = -1;
                for (int j = 0; j < uniqueResolutions.Count; j++)
                {
                    if (uniqueResolutions[j].width == r.width && uniqueResolutions[j].height == r.height)
                    {
                        existingIdx = j;
                        break;
                    }
                }

                if (existingIdx < 0)
                {
                    uniqueResolutions.Add(r);
                }
                else if (r.refreshRate > uniqueResolutions[existingIdx].refreshRate)
                {
                    uniqueResolutions[existingIdx] = r;
                }
            }
        }

        private static void LoadSettings()
        {
            int defaultFullscreen = Screen.fullScreen ? 1 : 0;
            IsFullscreen = PlayerPrefs.GetInt(FullscreenPrefKey, defaultFullscreen) == 1;

            int defaultResIdx = FindCurrentResolutionIndex();
            int savedResIdx = PlayerPrefs.GetInt(ResolutionPrefKey, defaultResIdx);
            ResolutionIndex = uniqueResolutions.Count > 0
                ? Mathf.Clamp(savedResIdx, 0, uniqueResolutions.Count - 1)
                : 0;

            int qualityCount = QualitySettings.names != null ? QualitySettings.names.Length : 1;
            int defaultQuality = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, Mathf.Max(0, qualityCount - 1));
            int savedQuality = PlayerPrefs.GetInt(QualityPrefKey, defaultQuality);
            QualityIndex = Mathf.Clamp(savedQuality, 0, Mathf.Max(0, qualityCount - 1));

            float savedSens = PlayerPrefs.GetFloat(SensitivityPrefKey, DefaultSensitivity);
            MouseSensitivity = Mathf.Clamp(savedSens, MinSensitivity, MaxSensitivity);

            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumePrefKey, DefaultMasterVolume));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, DefaultMusicVolume));
            SFXVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SFXVolumePrefKey, DefaultSFXVolume));
        }

        private static int FindCurrentResolutionIndex()
        {
            int curW = Screen.currentResolution.width;
            int curH = Screen.currentResolution.height;
            for (int i = 0; i < uniqueResolutions.Count; i++)
            {
                if (uniqueResolutions[i].width == curW && uniqueResolutions[i].height == curH)
                    return i;
            }
            return Mathf.Max(0, uniqueResolutions.Count - 1);
        }

        public static void SetFullscreen(bool fullscreen)
        {
            EnsureInitialized();
            IsFullscreen = fullscreen;
            PlayerPrefs.SetInt(FullscreenPrefKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            ApplyDisplaySettings();
        }

        public static void SetResolution(int index)
        {
            EnsureInitialized();
            if (uniqueResolutions.Count == 0) return;

            ResolutionIndex = Mathf.Clamp(index, 0, uniqueResolutions.Count - 1);
            PlayerPrefs.SetInt(ResolutionPrefKey, ResolutionIndex);
            PlayerPrefs.Save();
            ApplyDisplaySettings();
        }

        public static void SetQuality(int index)
        {
            EnsureInitialized();
            int count = QualitySettings.names != null ? QualitySettings.names.Length : 1;
            QualityIndex = Mathf.Clamp(index, 0, Mathf.Max(0, count - 1));
            PlayerPrefs.SetInt(QualityPrefKey, QualityIndex);
            PlayerPrefs.Save();
            QualitySettings.SetQualityLevel(QualityIndex, true);
        }

        public static void SetMouseSensitivity(float sensitivity)
        {
            EnsureInitialized();
            MouseSensitivity = Mathf.Clamp(sensitivity, MinSensitivity, MaxSensitivity);
            PlayerPrefs.SetFloat(SensitivityPrefKey, MouseSensitivity);
            PlayerPrefs.Save();
        }

        public static void SetMasterVolume(float volume)
        {
            EnsureInitialized();
            MasterVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(MasterVolumePrefKey, MasterVolume);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        public static void SetMusicVolume(float volume)
        {
            EnsureInitialized();
            MusicVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(MusicVolumePrefKey, MusicVolume);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        public static void SetSFXVolume(float volume)
        {
            EnsureInitialized();
            SFXVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SFXVolumePrefKey, SFXVolume);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        public static void ResetToDefaults()
        {
            EnsureInitialized();
            IsFullscreen = true;
            ResolutionIndex = Mathf.Max(0, uniqueResolutions.Count - 1);
            int count = QualitySettings.names != null ? QualitySettings.names.Length : 1;
            QualityIndex = Mathf.Max(0, count - 1);
            MouseSensitivity = DefaultSensitivity;
            MasterVolume = DefaultMasterVolume;
            MusicVolume = DefaultMusicVolume;
            SFXVolume = DefaultSFXVolume;

            PlayerPrefs.SetInt(FullscreenPrefKey, IsFullscreen ? 1 : 0);
            PlayerPrefs.SetInt(ResolutionPrefKey, ResolutionIndex);
            PlayerPrefs.SetInt(QualityPrefKey, QualityIndex);
            PlayerPrefs.SetFloat(SensitivityPrefKey, MouseSensitivity);
            PlayerPrefs.SetFloat(MasterVolumePrefKey, MasterVolume);
            PlayerPrefs.SetFloat(MusicVolumePrefKey, MusicVolume);
            PlayerPrefs.SetFloat(SFXVolumePrefKey, SFXVolume);
            PlayerPrefs.Save();

            ApplyDisplaySettings();
            ApplyAudioSettings();
        }

        private static void ApplyAudioSettings()
        {
            AudioListener.volume = MasterVolume;
            if (Audio.AudioManager.Instance != null)
            {
                Audio.AudioManager.Instance.ApplyVolumes(MusicVolume, SFXVolume);
            }
        }

        private static void ApplyDisplaySettings()
        {
            if (uniqueResolutions.Count > 0 && ResolutionIndex >= 0 && ResolutionIndex < uniqueResolutions.Count)
            {
                Resolution res = uniqueResolutions[ResolutionIndex];
                Screen.SetResolution(res.width, res.height, IsFullscreen);
            }
            else
            {
                Screen.fullScreen = IsFullscreen;
            }

            if (QualitySettings.names != null && QualityIndex >= 0 && QualityIndex < QualitySettings.names.Length)
            {
                QualitySettings.SetQualityLevel(QualityIndex, true);
            }
        }
    }
}
