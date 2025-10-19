using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public class TowerContoller : Singleton<TowerContoller>
{
    [Header("References")]
    [SerializeField] private LevelDataCollection levelDataCollection;
    [SerializeField] private ColorMaterialReference colorMaterialRef;
    [SerializeField] private TowerPool towerPool;
    [SerializeField] private TowerGridPositionHandler shooterGrid, inlineGrid;

    [Header("Tower Run Away Target")]
    public Transform atLeft;
    public Transform atRight;

    private int shooterGridX = 4;
    private int inlineGridX = 3, gridZ = 3;

    private Dictionary<int, Tower> activeTowers = new Dictionary<int, Tower>();
    private Dictionary<int, int> loadTowerPointer = new Dictionary<int, int>();
    private Dictionary<Tower, TowerState> shootLineTowerState = new Dictionary<Tower, TowerState>();
    private int currentLevel = 1;
    private LevelData levelData;

    public static Action onGameLost;
    public void Start()
    {
        currentLevel = GameManager.Instance.CurreLevel;
        levelData = levelDataCollection.levels[currentLevel];
        shooterGridX = levelData.shooterLinePosCount;
        inlineGridX = levelData.inlineGridX;

        shooterGrid.SetupGridForCount(shooterGridX, shooterGridX);
        gridZ = inlineGrid.SetupGridForCount(inlineGridX, levelData.totalTowerCount);
        InitialFill();
    }
    private void InitialFill()
    {
        for (int iterateRow = 0; iterateRow < gridZ; iterateRow++)
        {
            for (int iterateColumn = 0; iterateColumn < inlineGridX; iterateColumn++)
            {
                int towerIterator = iterateColumn + (iterateRow * inlineGridX);
                Tower tower = towerPool.GetTower();
                TowerInfo towerInfo = levelData.towerSequence[iterateRow].towers[iterateColumn];
                Vector3 spawnPos = inlineGrid.GetWorldPosition(towerIterator);
                tower.transform.position = spawnPos;
                tower.transform.rotation = Quaternion.identity;
                TowerState initState = (iterateRow == 0) ? TowerState.Ready : TowerState.InLine;
                tower.SetupTower(colorMaterialRef.GetColorMaterialPair(towerInfo.towerColor), initState, iterateColumn, iterateRow + 1, towerInfo);
                activeTowers.Add(towerIterator, tower);
            }
        }
        for (int i = 0; i < inlineGridX; i++)
        {
            loadTowerPointer.Add(i, gridZ);
        }
    }
    private void AddTowerAtbottom(int column, int emptiedIndex)     //enptiedIndex is actual row.
    {
        //Add tower at bottom
        if (loadTowerPointer[column] >= levelData.towerSequence.Count)//all towers are used
            return;

        TowerInfo towerInfo = levelData.towerSequence[loadTowerPointer[column]++].towers[column];

        if (towerInfo.towerColor.Equals(BlockColor.Unassigned))    //all towers are used
            return;

        int key = column + ((emptiedIndex - 1) * inlineGridX);
        Tower tower = towerPool.GetTower();
        Vector3 newPos = inlineGrid.GetWorldPosition(key);
        tower.transform.position = newPos;
        tower.transform.rotation = Quaternion.identity;
        tower.SetupTower(colorMaterialRef.GetColorMaterialPair(towerInfo.towerColor), TowerState.InLine, column, emptiedIndex, towerInfo);
        activeTowers.Add(key, tower);
    }
    public void WaitingSlotLeft(int column, int emptiedIndex)
    {
        int key = column + ((emptiedIndex - 1) * inlineGridX);
        int nextKey = column + (emptiedIndex * inlineGridX);
        if (activeTowers.ContainsKey(nextKey))
        {
            Tower towerToMove = activeTowers[nextKey];
            Vector3 newPos = inlineGrid.GetWorldPosition(key);
            activeTowers.Remove(nextKey);
            activeTowers.Add(key, towerToMove);

            towerToMove.MoveToNewIndex(emptiedIndex, newPos);
        }
        else
        {
            AddTowerAtbottom(column, emptiedIndex);
        }
    }

    public bool TowerSelected(int column, int emptiedIndex)
    {
        int key = column + ((emptiedIndex - 1) * inlineGridX);
        if (activeTowers.ContainsKey(key))
        {
            Tower towerToMove = activeTowers[key];
            Vector3 newPos = shooterGrid.GetWorldPosition(key);
            if (newPos == Vector3.down)
            {
                //No available shooter platform
                return false;
            }
            activeTowers.Remove(key);
            towerToMove.MoveToNewIndex(0, newPos);
            return true;
        }
        return false;
    }
    public void UpdateShootLineTowerState(Tower tower, TowerState newState)
    {
        if (shootLineTowerState.ContainsKey(tower))
            shootLineTowerState[tower] = newState;
        else
        {
            shootLineTowerState.Add(tower, newState);
            CheckMergeForColor(tower.targetBlockColor);
        }


        if (newState.Equals(TowerState.Polling))
        {
            if (shootLineTowerState.Count(tower => tower.Value.Equals(TowerState.Polling)) >= shooterGridX)
            {
                //Lose State
                Debug.Log("Game Lost");
                onGameLost?.Invoke();
            }
        }
    }
    private void CheckMergeForColor(BlockColor newColor)
    {
        if (shootLineTowerState.Count >= 3) //merge 3
        {
            List<Tower> matchingTowers = new List<Tower>(3);
            int totalBall = 0;
            foreach (var selectTower in shootLineTowerState)
            {
                if (selectTower.Key.targetBlockColor.Equals(newColor))
                {
                    totalBall += selectTower.Key.ballCount;
                    matchingTowers.Add(selectTower.Key);
                    if (matchingTowers.Count >= 3)
                        break;
                }
            }
            if (matchingTowers.Count >= 3) //merge 3
            {
                for (int i = 0; i < 3; i++)
                {
                    matchingTowers[i].Merge3Towers(matchingTowers[1].shootingPosition, i != 1, totalBall);
                }
            }
        }
    }
    public void FreeupShooterLine(Tower tower, Vector3 position)
    {
        if (shootLineTowerState.ContainsKey(tower))
            shootLineTowerState.Remove(tower);

        shooterGrid.FreePlatformAtPosition(position);
    }
    public void ReturnTowerToPool(Tower tower)
    {
        towerPool.ReturnTower(tower);
    }
}

[Serializable]
public class TowerInfo
{
    public BlockColor towerColor;
    public int ballCount;

    public TowerInfo()
    {
        towerColor = BlockColor.Unassigned;
        ballCount = 5;
    }

    public TowerInfo(BlockColor towerColor, int ballCount)
    {
        this.towerColor = towerColor;
        this.ballCount = ballCount;
    }
    public TowerInfo(TowerInfo clone)
    {
        towerColor = clone.towerColor;
        ballCount = clone.ballCount;
    }
}
public enum TowerState
{
    InLine,     // Moving through line, waiting in positions
    Ready,      // At front of line, ready for selection
    Selected,   // Chosen by player, moving toward the attack platform
    Active,      // Placed and will shoot if targets are visible
    Polling
}