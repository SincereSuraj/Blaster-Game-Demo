using System;
using System.Collections.Generic;
using UnityEngine;

public class TrayDataController : Singleton<TrayDataController>
{
    [Header("References")]
    [SerializeField] private LevelDataCollection levelDataCollection;
    [SerializeField] private List<BlockFeederColumn> feederColumns = new();
    [SerializeField] private GameObject winConfetti;
    [SerializeField] private Transform confettiPosition;


    private int currentLevel = 1;
    private List<ColumnData> columns = new();
    private int numberOfBlocksLeft = 0;
    private int totalNumberofBlocks = 0;
    public int TotalNumberOfBlocks { get { return totalNumberofBlocks; } }
    public static Action<Block> onBlockBroken;
    public static Action<int> onGameWon;        // pass in winCoin
    private void Start()
    {
        currentLevel = GameManager.Instance.CurreLevel;
        columns = levelDataCollection.levels[currentLevel].columns;
        for (int i = 0; i < feederColumns.Count; i++)
        {
            feederColumns[i].SetLevelLayoutInfo(columns[i]);
        }
        totalNumberofBlocks = levelDataCollection.levels[currentLevel].totalBlockCount;
        numberOfBlocksLeft = totalNumberofBlocks;

        onBlockBroken += DecreamentLiveBlockCount;
    }

    private void DecreamentLiveBlockCount(Block _)
    {
        numberOfBlocksLeft--;
        if (numberOfBlocksLeft <= 0)
        {
            //WinState
            Debug.Log("Game Won");
            Instantiate(winConfetti, confettiPosition.position, Quaternion.identity);
            onGameWon?.Invoke(currentLevel * 10);
        }
    }
    private void OnDestroy()
    {
        onBlockBroken -= DecreamentLiveBlockCount;
    }
}
