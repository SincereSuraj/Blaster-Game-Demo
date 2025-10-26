using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Defines complete level layout with blocks and tower configuration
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
        [SerializeField]public List<TowerPair> towersConnect = new();

        [HideInInspector] public int totalTowerCount = 0;
        [HideInInspector] public int piggyBlockCount = 0;
        [HideInInspector] public int totalBlockCount = 0;
        public Dictionary<BlockColor, int> towerBallCount = new Dictionary<BlockColor, int>();
        private const int FixedColumnCount = 10;

        // Gets block count for specific color
        public int GetBlockCountByColor(BlockColor color)
        {
            return blocksCount != null && blocksCount.ContainsKey(color) ? blocksCount[color] : 0;
        }

        // Ensures level has exactly 10 columns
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

        // Calculates total number of blocks in level
        public int TotalBlockCount()
        {
            EnsureColumns();
            return columns.Sum(c => c.vertStacks.Sum(v => Mathf.Max(0, v.blockCount)));
        }

        // Finds maximum row count across all columns
        public int MaxRowCount()
        {
            EnsureColumns();
            int max = 0;
            foreach (var c in columns)
                if (c.vertStacks != null && c.vertStacks.Count > max)
                    max = c.vertStacks.Count;
            return max;
        }
    }
    [Serializable]
    public class TowerPair
    {
        public Vector2Int tower1Pos;   //x is row, y is column
        public Vector2Int tower2Pos;   //x is row, y is column
    }


    // Represents a row of towers in level layout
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

        // Ensures tower list is initialized
        private void EnsureTower()
        {
            if (towers == null)
                towers = new List<TowerInfo>();
        }

        // Adds new tower to row
        public void AddNewTower(TowerInfo newTower)
        {
            EnsureTower();
            towers.Add(newTower);
        }
    }

    // Contains data for a single column in level layout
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
    }

    // Defines vertical stack of blocks with color and count
    [Serializable]
    public class VertStackData
    {
        public BlockColor color = BlockColor.Unassigned;
        [Range(0, 10)] public int blockCount = 1;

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