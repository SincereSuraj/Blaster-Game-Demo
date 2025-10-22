using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Manages progressive feature unlocks with visual progression
    [CreateAssetMenu(fileName = "newFeatureList", menuName = "SO/FeatureList", order = 3)]
    public class FeatureList : ScriptableObject
    {
        [SerializeField] private List<FeatureInfo> featureList = new();
        private Dictionary<int, FeatureInfo> featureDict;

        // Ensures dictionary is initialized for fast feature lookup
        private void EnsureDictionary()
        {
            if (featureList.Count > 0 && featureDict == null)
                featureDict = featureList.ToDictionary(feature => feature.index, feature => feature);
        }

        // Retrieves feature information by index
        public FeatureInfo GetFeatureOfIndex(int index)
        {
            EnsureDictionary();
            if (featureDict.ContainsKey(index))
                return featureDict[index];
            return null;
        }
    }

    // Contains data for progressive feature unlocks
    [Serializable]
    public class FeatureInfo
    {
        public string name;
        public int index;
        public float progressPerLevel;
        public Sprite featureSprite;
    }
}