using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Stores full level layout data for the tray.
/// 10 fixed columns (Z-axis), variable rows (X-axis),
/// each cell defines color and vertical block count (Y-axis).
/// </summary>
[CreateAssetMenu(fileName = "LevelData_", menuName = "SO/Level Data", order = 1)]
public class LevelData : ScriptableObject
{
    public int level = 0;
    [Header("3D Layout")]
    public List<ColumnData> columns = new List<ColumnData>();

    public Dictionary<BlockColor, int> blocksCount = null;

    private const int FixedColumnCount = 10;

    public int GetBlockCountByColor(BlockColor color)
    {
        return blocksCount != null && blocksCount.ContainsKey(color) ? blocksCount[color] : 0;
    }

    /// <summary>
    /// Ensures 10 columns (Z-axis) exist in layout.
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
    /// Counts all blocks in the level by summing each stack's block count.
    /// </summary>
    public int TotalBlockCount()
    {
        EnsureColumns();
        if (blocksCount != null)
            return blocksCount.Sum(c => (!c.Key.Equals(BlockColor.Unassigned)) ? c.Value : 0);
        else
            return columns.Sum(c => c.vertStacks.Sum(v => Mathf.Max(0, v.blockCount)));

    }

    /// <summary>
    /// Returns the maximum number of rows (X-axis) across all columns.
    /// </summary>
    public int MaxRowCount()
    {
        EnsureColumns();
        int max = 0;
        foreach (var c in columns)
            if (c.vertStacks != null && c.vertStacks.Count > max)
                max = c.vertStacks.Count;
        return max;
    }

    // === Tower Region Configurations ===

    [Header("Tower Configuration")]
    public int shooterLinePosCount = 1;
    public int inlineGridX = 1;
    public List<TowerRow> towerSequence = new List<TowerRow>();
    [HideInInspector] public int totalTowerCount = 0;
    public Dictionary<BlockColor, int> towerBallCount = new Dictionary<BlockColor, int>();

}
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
    private void EnsureTower()
    {
        if (towers == null)
            towers = new List<TowerInfo>();
    }
    public void AddNewTower(TowerInfo newTower)
    {
        EnsureTower();
        towers.Add(newTower);
    }
}

/// <summary>
/// Represents one column (Z-axis) holding a list of vertical stacks along X-axis.
/// </summary>
[Serializable]
public class ColumnData
{
    public string columnID = "";
    public int columnIndex = 0; // 0 to 9 for the 10 fixed columns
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

/// <summary>
/// Represents a vertical stack (Y-axis) at specific (X,Z) position.
/// Defines color and how many blocks are stacked.
/// </summary>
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
