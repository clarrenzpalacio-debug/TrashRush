using System.Reflection;
using UnityEngine;
using TrashRush.Audio;
using TrashRush.Player;

namespace TrashRush.UI
{
    /// <summary>
    /// Applies GameSettings to the running game, without editing AudioManager or the
    /// camera script:
    ///  - Music / Sound effects: scales the volume of AudioManager's two audio sources.
    ///  - Mouse sensitivity: scales the camera's sensitivity values.
    ///  - Saves the settings a moment after the last change.
    /// </summary>
    public class SettingsApplier : MonoBehaviour
    {
        // Audio
        private AudioManager lastAudio;
        private AudioSource musicSource;
        private AudioSource sfxSource;
        private float baseMusic = 0.5f;
        private float baseSfx = 0.8f;

        // Camera
        private ThirdPersonCameraController lastCamera;
        private FieldInfo fieldX;
        private FieldInfo fieldY;
        private float baseX = 3f;
        private float baseY = 2.5f;
        private float nextCameraScan;

        // Saving
        private bool dirty;
        private float dirtyTime;

        private void Awake()
        {
            fieldX = typeof(ThirdPersonCameraController).GetField("mouseSensitivityX", BindingFlags.NonPublic | BindingFlags.Instance);
            fieldY = typeof(ThirdPersonCameraController).GetField("mouseSensitivityY", BindingFlags.NonPublic | BindingFlags.Instance);
            GameSettings.Changed += OnChanged;
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= OnChanged;
        }

        private void OnApplicationQuit()
        {
            PlayerPrefs.Save();
        }

        private void OnChanged()
        {
            dirty = true;
            dirtyTime = Time.unscaledTime;
            ApplyAudio();
            ApplyCamera();
        }

        private void Update()
        {
            // A (new) AudioManager appeared: remember its original volumes, then apply ours.
            if (AudioManager.Instance != lastAudio)
            {
                lastAudio = AudioManager.Instance;
                RefreshAudioSources();
            }

            // A (new) camera appeared (scene reload): remember its original sensitivity.
            if (Time.unscaledTime >= nextCameraScan)
            {
                nextCameraScan = Time.unscaledTime + 0.5f;
                ThirdPersonCameraController cam = FindObjectOfType<ThirdPersonCameraController>();
                if (cam != lastCamera)
                {
                    lastCamera = cam;
                    CaptureCamera();
                }
            }

            if (dirty && Time.unscaledTime - dirtyTime > 0.5f)
            {
                dirty = false;
                PlayerPrefs.Save();
            }
        }

        // ── Audio ───────────────────────────────────────────────────────
        private void RefreshAudioSources()
        {
            musicSource = null;
            sfxSource = null;
            if (lastAudio == null) return;

            AudioSource[] sources = lastAudio.GetComponents<AudioSource>();
            for (int i = 0; i < sources.Length; i++)
            {
                AudioSource s = sources[i];
                if (s.loop && musicSource == null)
                {
                    musicSource = s;
                    baseMusic = s.volume;
                }
                else if (!s.loop && sfxSource == null)
                {
                    sfxSource = s;
                    baseSfx = s.volume;
                }
            }

            ApplyAudio();
        }

        private void ApplyAudio()
        {
            if (musicSource != null) musicSource.volume = baseMusic * GameSettings.Music;
            if (sfxSource != null) sfxSource.volume = baseSfx * GameSettings.Sfx;
        }

        // ── Camera ──────────────────────────────────────────────────────
        private void CaptureCamera()
        {
            if (lastCamera != null && fieldX != null && fieldY != null)
            {
                baseX = (float)fieldX.GetValue(lastCamera);
                baseY = (float)fieldY.GetValue(lastCamera);
            }
            ApplyCamera();
        }

        private void ApplyCamera()
        {
            if (lastCamera == null || fieldX == null || fieldY == null) return;
            fieldX.SetValue(lastCamera, baseX * GameSettings.Sensitivity);
            fieldY.SetValue(lastCamera, baseY * GameSettings.Sensitivity);
        }
    }
}
