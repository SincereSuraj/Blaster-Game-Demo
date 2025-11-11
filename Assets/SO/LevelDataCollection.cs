using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Collection of all game levels for progression management
    /// ScriptableObject that contains the complete set of playable levels
    /// </summary>
    [CreateAssetMenu(fileName = "NewLevelDataCollection", menuName = "SO/Level Data Collection", order = 1)]
    public class LevelDataCollection : ScriptableObject
    {
        public List<LevelData> levels = new List<LevelData>();

        // ===== LEVEL ACCESS METHODS =====

        /// <summary>
        /// Gets level data for specific level number
        /// </summary>
        /// <param name="levelNumber">Level number to retrieve (1-based)</param>
        /// <returns>LevelData for specified level, or null if not found</returns>
        public LevelData GetLevel(int levelNumber)
        {
            if (levelNumber >= levels.Count)
                return null;

            return levels[levelNumber];
        }

        /// <summary>
        /// Gets the total number of levels available
        /// </summary>
        /// <returns>Count of levels in collection</returns>
        public int GetLevelCount()
        {
            return levels.Count;
        }

        /// <summary>
        /// Checks if a specific level exists in the collection
        /// </summary>
        /// <param name="levelNumber">Level number to check</param>
        /// <returns>True if level exists</returns>
        public bool HasLevel(int levelNumber)
        {
            return levelNumber >= 1 && levelNumber <= levels.Count;
        }

        /// <summary>
        /// Gets all levels in the collection
        /// </summary>
        /// <returns>Read-only list of all levels</returns>
        public IReadOnlyList<LevelData> GetAllLevels()
        {
            return levels.AsReadOnly();
        }
    }
}