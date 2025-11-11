using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages tutorial content for different game levels
    /// ScriptableObject that provides tutorial prefabs for specific level introductions
    /// </summary>
    [CreateAssetMenu(fileName = "newTutorialList", menuName = "SO/TutorialList", order = 2)]
    public class TutorialList : ScriptableObject
    {
        [SerializeField] private List<TutorialInfo> tutorialRef = new();
        private Dictionary<int, GameObject> tutorialPrefabsDict;

        // ===== INITIALIZATION =====

        /// <summary>
        /// Ensures dictionary is initialized for fast tutorial lookup
        /// Called automatically on first access
        /// </summary>
        private void EnsureDictionary()
        {
            if (tutorialRef.Count > 0 && tutorialPrefabsDict == null)
                tutorialPrefabsDict = tutorialRef.ToDictionary(a => a.level, a => a.messagePrefab);
        }

        // ===== TUTORIAL ACCESS METHODS =====

        /// <summary>
        /// Retrieves tutorial prefab for specific level
        /// </summary>
        /// <param name="level">Level number to get tutorial for</param>
        /// <returns>Tutorial prefab GameObject, or null if no tutorial for this level</returns>
        public GameObject GetTutorialPrefab(int level)
        {
            EnsureDictionary();
            if (tutorialPrefabsDict.ContainsKey(level))
                return tutorialPrefabsDict[level];
            return null;
        }

        /// <summary>
        /// Gets all tutorial information in the list
        /// </summary>
        /// <returns>Read-only list of all tutorials</returns>
        public IReadOnlyList<TutorialInfo> GetAllTutorials()
        {
            return tutorialRef.AsReadOnly();
        }

        /// <summary>
        /// Gets the levels that have tutorials available
        /// </summary>
        /// <returns>Array of level numbers with tutorials</returns>
        public int[] GetTutorialLevels()
        {
            EnsureDictionary();
            return tutorialPrefabsDict.Keys.ToArray();
        }

        /// <summary>
        /// Checks if a specific level has a tutorial
        /// </summary>
        /// <param name="level">Level number to check</param>
        /// <returns>True if tutorial exists for this level</returns>
        public bool HasTutorial(int level)
        {
            EnsureDictionary();
            return tutorialPrefabsDict.ContainsKey(level);
        }
    }

    /// <summary>
    /// Contains tutorial data for specific level
    /// Defines which tutorial prefab to show for a particular level introduction
    /// </summary>
    [Serializable]
    public class TutorialInfo
    {
        [Tooltip("Level number this tutorial is for")]
        public int level;

        [Tooltip("Prefab containing the tutorial UI and logic")]
        public GameObject messagePrefab;
    }
}