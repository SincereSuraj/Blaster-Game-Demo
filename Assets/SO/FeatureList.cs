using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages progressive feature unlocks with visual progression tracking
    /// ScriptableObject that defines feature unlock progression throughout the game
    /// </summary>
    [CreateAssetMenu(fileName = "newFeatureList", menuName = "SO/FeatureList", order = 3)]
    public class FeatureList : ScriptableObject
    {
        [SerializeField] private List<FeatureInfo> featureList = new();
        private Dictionary<int, FeatureInfo> featureDict;

        // ===== INITIALIZATION =====

        /// <summary>
        /// Ensures dictionary is initialized for fast feature lookup
        /// Called automatically on first access
        /// </summary>
        private void EnsureDictionary()
        {
            if (featureList.Count > 0 && featureDict == null)
                featureDict = featureList.ToDictionary(feature => feature.index, feature => feature);
        }

        // ===== FEATURE ACCESS METHODS =====

        /// <summary>
        /// Retrieves feature information by index
        /// </summary>
        /// <param name="index">Feature index to retrieve</param>
        /// <returns>FeatureInfo for the specified index, or null if not found</returns>
        public FeatureInfo GetFeatureOfIndex(int index)
        {
            EnsureDictionary();
            if (featureDict.ContainsKey(index))
                return featureDict[index];
            return null;
        }

        /// <summary>
        /// Gets all features in the list
        /// </summary>
        /// <returns>Read-only list of all features</returns>
        public IReadOnlyList<FeatureInfo> GetAllFeatures()
        {
            return featureList.AsReadOnly();
        }

        /// <summary>
        /// Gets the total number of features available
        /// </summary>
        /// <returns>Count of features in the list</returns>
        public int GetFeatureCount()
        {
            return featureList.Count;
        }

        /// <summary>
        /// Checks if a feature index exists in the list
        /// </summary>
        /// <param name="index">Feature index to check</param>
        /// <returns>True if feature exists</returns>
        public bool HasFeature(int index)
        {
            EnsureDictionary();
            return featureDict.ContainsKey(index);
        }
    }

    /// <summary>
    /// Contains data for progressive feature unlocks
    /// Defines new game features that unlock as players progress through levels
    /// </summary>
    [Serializable]
    public class FeatureInfo
    {
        [Tooltip("Display name of the feature")]
        public string name;

        [Tooltip("Unique index for this feature in progression order")]
        public int index;

        [Tooltip("Progress percentage added per level completion (0-100)")]
        public float progressPerLevel;

        [Tooltip("Sprite representing this feature in UI")]
        public Sprite featureSprite;
    }
}