using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Collection of all game levels for progression management
    [CreateAssetMenu(fileName = "NewLevelDataCollection", menuName = "SO/Level Data Collection", order = 1)]
    public class LevelDataCollection : ScriptableObject
    {
        public List<LevelData> levels = new List<LevelData>();
    }
}