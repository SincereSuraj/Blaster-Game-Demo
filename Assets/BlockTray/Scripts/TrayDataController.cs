using System.Collections.Generic;
using UnityEngine;

public class TrayDataController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LevelDataCollection levelDataCollection; 
    [SerializeField] private List<BlockFeederColumn> feederColumns = new();

    private int currentLevel = 1;
    private void Start()
    {
        for (int i = 0; i < feederColumns.Count; i++)
        {
            feederColumns[i].SetLevelLayoutInfo(levelDataCollection.levels[currentLevel].columns[i]);
        }
    }
}
