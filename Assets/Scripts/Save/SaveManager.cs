using UnityEngine;

namespace TrashRush.Save
{
    /// <summary>
    /// Lightweight centralized save-lifecycle coordinator.
    /// Preserves all existing PlayerPrefs keys used by CoinManager, ShopManager,
    /// BagUpgradeManager, MapProgressionManager, and SettingsManager, and ensures
    /// PlayerPrefs are flushed on application pause, quit, and menu transitions.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureInstance()
        {
            if (Instance != null || FindObjectOfType<SaveManager>() != null) return;

            GameObject obj = new GameObject("SaveManager");
            obj.AddComponent<SaveManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveAll();
            }
        }

        private void OnApplicationQuit()
        {
            SaveAll();
        }

        /// <summary>
        /// Flushes all pending PlayerPrefs writes to disk.
        /// Individual managers already write their keys immediately on change.
        /// </summary>
        public static void SaveAll()
        {
            PlayerPrefs.Save();
        }
    }
}
