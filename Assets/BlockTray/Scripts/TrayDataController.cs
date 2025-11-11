using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages game level data, win conditions, and column coordination
    /// Tracks block counts, handles game progression, and triggers win state
    /// </summary>
    public class TrayDataController : Singleton<TrayDataController>
    {
        [Header("References")]
        [SerializeField] private LevelDataCollection levelDataCollection;
        [SerializeField] private List<BlockFeederColumn> feederColumns = new();

        private int currentLevel = 1;
        private List<ColumnData> columns = new();
        private int numberOfBlocksLeft = 0;
        private int totalNumberofBlocks = 0;
        private int numberOfPiggyBlocks = 0;
        public int TotalNumberOfBlocks => totalNumberofBlocks;
        public int NumberOfPiggyBlocks => numberOfPiggyBlocks;

        public static Action<Block> onBlockBroken;
        public static Action<int> onGameWon;

        // ===== INITIALIZATION =====

        /// <summary>
        /// Initializes level data and sets up columns based on current level
        /// </summary>
        private void Start()
        {
            currentLevel = GameManager.Instance.CurrentLevel;
            columns = levelDataCollection.GetLevel(currentLevel).columns;
            for (int i = 0; i < feederColumns.Count; i++)
                feederColumns[i].SetLevelLayoutInfo(columns[i]);

            numberOfPiggyBlocks = levelDataCollection.levels[currentLevel].piggyBlockCount;
            totalNumberofBlocks = levelDataCollection.levels[currentLevel].totalBlockCount + numberOfPiggyBlocks;
            numberOfBlocksLeft = totalNumberofBlocks;
            onBlockBroken += DecreamentLiveBlockCount;
        }

        // ===== GAME PROGRESSION =====

        /// <summary>
        /// Tracks remaining blocks and triggers win condition when all are broken
        /// </summary>
        /// <param name="_">Block that was broken (unused)</param>
        private void DecreamentLiveBlockCount(Block _)
        {
            numberOfBlocksLeft--;
            if (numberOfBlocksLeft <= 0)
            {
                Debug.Log("Game Won");
                onGameWon?.Invoke(10);      //Reward 10 coins in each level complete
            }
        }

        /// <summary>
        /// Clean up event subscriptions to prevent memory leaks
        /// </summary>
        private void OnDestroy()
        {
            onBlockBroken -= DecreamentLiveBlockCount;
        }
    }
}