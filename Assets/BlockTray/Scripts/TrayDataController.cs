using System;
using System.Collections.Generic;
using UnityEngine;

public class TrayDataController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LevelDataCollection levelDataCollection;
    [SerializeField] private List<BlockFeederColumn> feederColumns = new();

    private int currentLevel = 1;
    private List<ColumnData> columns = new();
    private int numberOfBlocksLeft = 0;

    public static Action onBlockBroken;
    private void Start()
    {
        //currentLevel = GameManager.Instance.CurreLevel;
        columns = levelDataCollection.levels[currentLevel].columns;
        for (int i = 0; i < feederColumns.Count; i++)
        {
            feederColumns[i].SetLevelLayoutInfo(columns[i]);
        }
        numberOfBlocksLeft = levelDataCollection.levels[currentLevel].TotalBlockCount();
        onBlockBroken += DecreamentLiveBlockCount;
    }

    private void DecreamentLiveBlockCount()
    {
        numberOfBlocksLeft--;
        if (numberOfBlocksLeft <= 0)
        {
            Debug.Log("Game Won");
            //WinState
        }
        Debug.Log("Block Broken Notify : " + numberOfBlocksLeft);
    }
    private void OnDestroy()
    {
        onBlockBroken -= DecreamentLiveBlockCount;
    }
}
