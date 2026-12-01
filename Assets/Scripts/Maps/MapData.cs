using System.Collections.Generic;
using UnityEngine;

namespace TrashRush.Maps
{
    /// <summary>
    /// Immutable definition for a map entry in the MapCatalog.
    /// </summary>
    public class MapData
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public string SceneName { get; }
        public bool UnlockedByDefault { get; }
        public int UnlockPrice { get; }
        public Color PreviewColor { get; }
        public Sprite PreviewSprite { get; }

        public MapData(
            string id,
            string displayName,
            string description,
            string sceneName,
            bool unlockedByDefault,
            int unlockPrice,
            Color previewColor,
            Sprite previewSprite = null)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            SceneName = sceneName;
            UnlockedByDefault = unlockedByDefault;
            UnlockPrice = unlockPrice;
            PreviewColor = previewColor;
            PreviewSprite = previewSprite;
        }
    }

    /// <summary>
    /// Centralized catalog of playable and upcoming maps.
    /// </summary>
    public static class MapCatalog
    {
        public const string DefaultMapId = "map_park";

        private static readonly List<MapData> Maps = new List<MapData>
        {
            new MapData(
                DefaultMapId,
                "Greenwood Park",
                "Clean up and sort trash across the city park.",
                "GameScene",
                true,
                0,
                new Color(0.25f, 0.70f, 0.35f)),

            new MapData(
                "map_beach",
                "Sunny Beach (Coming Soon)",
                "Coastal cleanup environment — currently locked.",
                string.Empty,
                false,
                0,
                new Color(0.90f, 0.78f, 0.40f))
        };

        private static readonly Dictionary<string, MapData> Lookup;

        static MapCatalog()
        {
            Lookup = new Dictionary<string, MapData>(Maps.Count);
            foreach (MapData map in Maps)
            {
                Lookup[map.Id] = map;
            }
        }

        public static IReadOnlyList<MapData> GetAllMaps() => Maps;

        public static MapData GetMap(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return null;
            return Lookup.TryGetValue(mapId, out MapData map) ? map : null;
        }
    }
}
