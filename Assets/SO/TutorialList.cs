using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Manages tutorial content for different game levels
    [CreateAssetMenu(fileName = "newTutorialList", menuName = "SO/TutorialList", order = 2)]
    public class TutorialList : ScriptableObject
    {
        [SerializeField] private List<TutorialInfo> tutorialRef = new();
        private Dictionary<int, GameObject> tutorialPrefabsDict;

        // Ensures dictionary is initialized for tutorial lookup
        private void EnsureDictionary()
        {
            if (tutorialRef.Count > 0 && tutorialPrefabsDict == null)
                tutorialPrefabsDict = tutorialRef.ToDictionary(a => a.level, a => a.messagePrefab);
        }

        // Retrieves tutorial prefab for specific level
        public GameObject GetTutorialPrefab(int level)
        {
            EnsureDictionary();
            if (tutorialPrefabsDict.ContainsKey(level))
                return tutorialPrefabsDict[level];
            return null;
        }
    }

    // Contains tutorial data for specific level
    [Serializable]
    public class TutorialInfo
    {
        public int level;
        public GameObject messagePrefab;
    }
}