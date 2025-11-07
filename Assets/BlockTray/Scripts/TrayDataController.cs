using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions.Must;

namespace HappyLemonGames.Blast
{
    // Manages game level data, win conditions, and column coordination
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
        private int numberOfPiggyBlocks = 0;
        public int TotalNumberOfBlocks => totalNumberofBlocks;
        public int NumberOfPiggyBlocks => numberOfPiggyBlocks;

        public static Action<Block> onBlockBroken;
        public static Action<int> onGameWon;

        // Initializes level data and sets up columns
        private void Start()
        {
            currentLevel = GameManager.Instance.CurrentLevel;
            columns = levelDataCollection.levels[currentLevel].columns;
            for (int i = 0; i < feederColumns.Count; i++)
                feederColumns[i].SetLevelLayoutInfo(columns[i]);

            numberOfPiggyBlocks = levelDataCollection.levels[currentLevel].piggyBlockCount;
            totalNumberofBlocks = levelDataCollection.levels[currentLevel].totalBlockCount + numberOfPiggyBlocks;
            numberOfBlocksLeft = totalNumberofBlocks;
            onBlockBroken += DecreamentLiveBlockCount;
        }

        // Tracks remaining blocks and triggers win condition
        private void DecreamentLiveBlockCount(Block _)
        {
            numberOfBlocksLeft--;
            if (numberOfBlocksLeft <= 0)
            {
                Debug.Log("Game Won");
                Instantiate(winConfetti, confettiPosition.position, Quaternion.identity);
                onGameWon?.Invoke(10);      //Reward 10 coins in each level complete
            }
        }

        private void OnDestroy()
        {
            onBlockBroken -= DecreamentLiveBlockCount;
        }
    }
}