using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Defines complete level layout with blocks and tower configuration
    /// ScriptableObject that contains all data needed to generate a playable level
    /// </summary>
    [CreateAssetMenu(fileName = "LevelData_", menuName = "SO/Level Data", order = 1)]
    public class LevelData : ScriptableObject
    {
        public int level = 0;

        [Header("3D Layout")]
        public List<ColumnData> columns = new List<ColumnData>();
        public Dictionary<BlockColor, int> blocksCount = null;

        [Header("Tower Configuration")]
        public int shooterLinePosCount = 1;
        public int inlineGridX = 1;
        public List<TowerRow> towerSequence = new List<TowerRow>();
        [SerializeField] public List<TowerPair> towersConnect = new();

        [HideInInspector] public int totalTowerCount = 0;
        [HideInInspector] public int piggyBlockCount = 0;
        [HideInInspector] public int totalBlockCount = 0;
        public Dictionary<BlockColor, int> towerBallCount = new Dictionary<BlockColor, int>();
        private const int FixedColumnCount = 10;

        // ===== BLOCK COUNT METHODS =====

        /// <summary>
        /// Gets block count for specific color in this level
        /// </summary>
        /// <param name="color">Color to count blocks for</param>
        /// <returns>Number of blocks of the specified color</returns>
        public int GetBlockCountByColor(BlockColor color)
        {
            return blocksCount != null && blocksCount.ContainsKey(color) ? blocksCount[color] : 0;
        }

        // ===== LEVEL VALIDATION METHODS =====

        /// <summary>
        /// Ensures level has exactly 10 columns as required by the game system
        /// Adds or removes columns to maintain fixed column count
        /// </summary>
        public void EnsureColumns()
        {
            if (columns == null)
                columns = new List<ColumnData>();

            for (int i = 0; i < FixedColumnCount; i++)
            {
                columns.Add(new ColumnData($"Col_{i}", i, new()));
            }

            while (columns.Count > FixedColumnCount)
                columns.RemoveAt(columns.Count - 1);
        }

        /// <summary>
        /// Calculates total number of blocks in level
        /// Sums all blocks across all columns and vertical stacks
        /// </summary>
        /// <returns>Total block count</returns>
        public int TotalBlockCount()
        {
            EnsureColumns();
            return columns.Sum(c => c.vertStacks.Sum(v => Mathf.Max(0, v.blockCount)));
        }

        /// <summary>
        /// Finds maximum row count across all columns
        /// Used for level difficulty assessment and UI layout
        /// </summary>
        /// <returns>Maximum number of rows in any column</returns>
        public int MaxRowCount()
        {
            EnsureColumns();
            int max = 0;
            foreach (var c in columns)
                if (c.vertStacks != null && c.vertStacks.Count > max)
                    max = c.vertStacks.Count;
            return max;
        }

        /// <summary>
        /// Calculates and caches block counts by color for efficient access
        /// </summary>
        public void CalculateBlockCounts()
        {
            EnsureColumns();
            blocksCount = new Dictionary<BlockColor, int>();
            totalBlockCount = 0;
            piggyBlockCount = 0;

            foreach (var column in columns)
            {
                foreach (var stack in column.vertStacks)
                {
                    if (!blocksCount.ContainsKey(stack.color))
                        blocksCount[stack.color] = 0;

                    blocksCount[stack.color] += stack.blockCount;
                    totalBlockCount += stack.blockCount;

                    if (stack.color == BlockColor.Pig)
                        piggyBlockCount += stack.blockCount;
                }
            }
        }

        /// <summary>
        /// Gets the number of tower pairs in this level
        /// </summary>
        /// <returns>Count of connected tower pairs</returns>
        public int GetTowerPairCount()
        {
            return towersConnect?.Count ?? 0;
        }
    }

    // ===== SUPPORTING DATA STRUCTURES =====

    /// <summary>
    /// Represents a pair of connected towers for special gameplay mechanics
    /// Towers in a pair share selection state and have visual connections
    /// </summary>
    [Serializable]
    public class TowerPair
    {
        [Tooltip("Position of first tower in pair (x = row, y = column)")]
        public Vector2Int tower1Pos;

        [Tooltip("Position of second tower in pair (x = row, y = column)")]
        public Vector2Int tower2Pos;
    }

    /// <summary>
    /// Represents a row of towers in level layout
    /// Contains multiple TowerInfo objects for tower sequencing
    /// </summary>
    [Serializable]
    public class TowerRow
    {
        public List<TowerInfo> towers;

        public TowerRow()
        {
            EnsureTower();
        }

        public TowerRow(TowerRow clone)
        {
            towers = clone.towers.Select(t => t != null ? new TowerInfo(t) : null).ToList();
        }

        /// <summary>
        /// Ensures tower list is initialized
        /// </summary>
        private void EnsureTower()
        {
            if (towers == null)
                towers = new List<TowerInfo>();
        }

        /// <summary>
        /// Adds new tower to row
        /// </summary>
        /// <param name="newTower">TowerInfo to add to the row</param>
        public void AddNewTower(TowerInfo newTower)
        {
            EnsureTower();
            towers.Add(newTower);
        }

        /// <summary>
        /// Gets the number of towers in this row
        /// </summary>
        /// <returns>Count of towers in row</returns>
        public int GetTowerCount()
        {
            EnsureTower();
            return towers.Count;
        }
    }

    /// <summary>
    /// Contains data for a single column in level layout
    /// Represents one vertical stack of blocks in the game world
    /// </summary>
    [Serializable]
    public class ColumnData
    {
        public string columnID = "";
        public int columnIndex = 0;
        public List<VertStackData> vertStacks = new List<VertStackData>();

        public ColumnData(string columnID, int columnIndex, List<VertStackData> vertStacks)
        {
            this.columnID = columnID;
            this.columnIndex = columnIndex;
            this.vertStacks = vertStacks;
        }

        public ColumnData()
        {
            columnID = string.Empty;
            columnIndex = 0;
            vertStacks = new List<VertStackData>();
        }

        public ColumnData(ColumnData clone)
        {
            columnID = clone.columnID;
            columnIndex = clone.columnIndex;
            vertStacks = new List<VertStackData>(clone.vertStacks);
        }

        /// <summary>
        /// Gets the total number of blocks in this column
        /// </summary>
        /// <returns>Sum of all block counts in vertical stacks</returns>
        public int GetTotalBlockCount()
        {
            return vertStacks.Sum(stack => stack.blockCount);
        }
    }

    /// <summary>
    /// Defines vertical stack of blocks with color and count
    /// Represents a group of same-colored blocks stacked vertically
    /// </summary>
    [Serializable]
    public class VertStackData
    {
        [Tooltip("Color of blocks in this vertical stack")]
        public BlockColor color = BlockColor.Unassigned;

        [Tooltip("Number of blocks in this stack")]
        [Range(0, 10)]
        public int blockCount = 1;

        public VertStackData(BlockColor color, int blockCount)
        {
            this.color = color;
            this.blockCount = blockCount;
        }

        public VertStackData()
        {
            color = BlockColor.Unassigned;
            blockCount = 1;
        }

        public VertStackData(VertStackData clone)
        {
            color = clone.color;
            blockCount = clone.blockCount;
        }
    }
}