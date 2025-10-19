using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewLevelDataCollection", menuName = "SO/Level Data Collection", order = 1)]
public class LevelDataCollection : ScriptableObject
{
    public List<LevelData> levels = new List<LevelData>();
}
