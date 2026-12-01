using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrashRush.Maps
{
    /// <summary>
    /// Manages map unlock progression, selected map persistence, and safe scene loading.
    /// </summary>
    public class MapProgressionManager : MonoBehaviour
    {
        public static MapProgressionManager Instance { get; private set; }

        private const string UnlockedMapsPrefKey = "TrashRush_Maps_Unlocked";
        private const string SelectedMapPrefKey = "TrashRush_Maps_Selected";

        private readonly HashSet<string> unlockedMapIds = new HashSet<string>();
        private string selectedMapId = MapCatalog.DefaultMapId;

        public event Action<MapData> OnMapSelected;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LoadSavedData();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool IsMapUnlocked(string mapId)
        {
            return !string.IsNullOrEmpty(mapId) && unlockedMapIds.Contains(mapId);
        }

        public bool IsMapPlayable(string mapId)
        {
            MapData map = MapCatalog.GetMap(mapId);
            if (map == null) return false;
            if (!IsMapUnlocked(map.Id)) return false;
            if (string.IsNullOrEmpty(map.SceneName)) return false;
            return Application.CanStreamedLevelBeLoaded(map.SceneName);
        }

        public bool SelectMap(string mapId)
        {
            MapData map = MapCatalog.GetMap(mapId);
            if (map == null || !IsMapUnlocked(map.Id)) return false;
            if (string.IsNullOrEmpty(map.SceneName)) return false;

            selectedMapId = map.Id;
            PlayerPrefs.SetString(SelectedMapPrefKey, selectedMapId);
            PlayerPrefs.Save();
            OnMapSelected?.Invoke(map);
            return true;
        }

        public string GetSelectedMapId() => selectedMapId;

        public MapData GetSelectedMapData() => MapCatalog.GetMap(selectedMapId);

        public bool LoadSelectedMap()
        {
            if (!IsMapPlayable(selectedMapId))
            {
                Debug.LogWarning($"[MapProgressionManager] Cannot load map '{selectedMapId}': locked or scene unavailable.");
                return false;
            }

            MapData map = MapCatalog.GetMap(selectedMapId);
            Time.timeScale = 1f;
            SceneManager.LoadScene(map.SceneName);
            return true;
        }

        private void LoadSavedData()
        {
            unlockedMapIds.Clear();
            IReadOnlyList<MapData> allMaps = MapCatalog.GetAllMaps();
            for (int i = 0; i < allMaps.Count; i++)
            {
                if (allMaps[i].UnlockedByDefault)
                {
                    unlockedMapIds.Add(allMaps[i].Id);
                }
            }

            string rawUnlocked = PlayerPrefs.GetString(UnlockedMapsPrefKey, string.Empty);
            if (!string.IsNullOrEmpty(rawUnlocked))
            {
                string[] parts = rawUnlocked.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    string id = parts[i].Trim();
                    if (MapCatalog.GetMap(id) != null)
                    {
                        unlockedMapIds.Add(id);
                    }
                }
            }

            string savedSelected = PlayerPrefs.GetString(SelectedMapPrefKey, MapCatalog.DefaultMapId);
            selectedMapId = IsMapUnlocked(savedSelected) ? savedSelected : MapCatalog.DefaultMapId;
        }
    }
}
