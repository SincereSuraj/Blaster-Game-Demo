using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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
    private Dictionary<int, Tower> shootLineTowerState = new Dictionary<int, Tower>();
    private int currentLevel = 1;
    private LevelData levelData;
    private int nextTowerGenId = 0;
    public static Action onGameLost;
    public void Start()
    {
        activeTowers = new Dictionary<int, Tower>();
        loadTowerPointer = new Dictionary<int, int>();
        shootLineTowerState = new Dictionary<int, Tower>();
        currentLevel = GameManager.Instance.CurreLevel;
        levelData = levelDataCollection.levels[currentLevel];
        shooterGridX = levelData.shooterLinePosCount;
        inlineGridX = levelData.inlineGridX;
        nextTowerGenId = 0;

        shooterGrid.SetupGridForCount(shooterGridX, shooterGridX);
        gridZ = Mathf.Min(inlineGrid.SetupGridForCount(inlineGridX, levelData.totalTowerCount), 3);
        InitialFill();
    }
    private void InitialFill()
    {
        Tower.targetPoints = new(){
                    {BlockColor.Red,new() },
                    {BlockColor.Blue,new() },
                    {BlockColor.Green,new() },
                    {BlockColor.Yellow,new() },
                    {BlockColor.Purple,new() },
                    {BlockColor.Pink,new() },
                    {BlockColor.Orange,new() }
                };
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
                tower.SetupTower(nextTowerGenId++, colorMaterialRef.GetColorMaterialPair(towerInfo.towerColor), initState, iterateColumn, iterateRow + 1, towerInfo);
                activeTowers.Add(towerIterator, tower);
            }
        }
        for (int i = 0; i < inlineGridX; i++)
        {
            loadTowerPointer.Add(i, gridZ);
        }

        TrayDataController.onGameWon += GameWon;
        TrayDataController.onBlockBroken += BlockBroken;
        StartCoroutine(IEGameLostStateCheck());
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
        tower.SetupTower(nextTowerGenId++, colorMaterialRef.GetColorMaterialPair(towerInfo.towerColor), TowerState.InLine, column, emptiedIndex, towerInfo);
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
    public void UpdateShootLineTowerState(int towerId, Tower tower)
    {
        AddShootLineTower(towerId, tower);
        if (CheckMergeForColor(tower.targetBlockColor))
            return;
    }
    private bool CheckMergeForColor(BlockColor newColor)
    {
        if (shootLineTowerState.Count >= 3) //merge 3
        {
            List<Tower> matchingTowers = new List<Tower>();
            int totalBall = 0;
            foreach (var selectTower in shootLineTowerState)
            {
                if (selectTower.Value.targetBlockColor.Equals(newColor))
                {
                    totalBall += selectTower.Value.ballCount;
                    matchingTowers.Add(selectTower.Value);
                    if (matchingTowers.Count >= 3)
                        break;
                }
            }
            if (matchingTowers.Count == 3) //merge 3
            {
                var sorted = matchingTowers.OrderBy(t => t.shootingPosition.x).ToList();

                List<Block> shotBlocks = new List<Block>();
                shotBlocks.AddRange(sorted[0].shotBlocks);
                shotBlocks.AddRange(sorted[1].shotBlocks);

                FreeupShooterLine(sorted[0].towerId, sorted[0]);
                sorted[0].Merge3Towers(sorted[1].shootingPosition, true, totalBall);
                FreeupShooterLine(sorted[2].towerId, sorted[2]);
                sorted[2].Merge3Towers(sorted[1].shootingPosition, true, totalBall);

                //middle element stays
                sorted[1].Merge3Towers(sorted[1].shootingPosition, false, totalBall, shotBlocks);

                return true;
            }
        }
        return false;
    }
    public void FreeupShooterLine(int towerId, Tower tower)
    {
        RemoveShootLineTower(towerId);

        shooterGrid.FreePlatformAtPosition(tower.shootingPosition);
    }

    private void AddShootLineTower(int towerId, Tower tower)
    {
        if (!shootLineTowerState.ContainsKey(towerId))
        {
            shootLineTowerState.Add(towerId, tower);
        }

        shootLineTowerState[towerId] = tower;
    }
    private void RemoveShootLineTower(int towerId)
    {
        if (shootLineTowerState.ContainsKey(towerId))
        {
            shootLineTowerState.Remove(towerId);
        }
    }

    public void ReturnTowerToPool(Tower tower)
    {
        towerPool.ReturnTower(tower);
    }

    private void GameWon(int _)
    {
        gameWon = true;
    }
    //check Game Lost
    private bool gameWon = false;
    private int numberOfBlockBroken = 0;
    private IEnumerator IEGameLostStateCheck()
    {
        WaitForSeconds timer = new(0.05f);
        gameWon = false;
        numberOfBlockBroken = 0;
        int lastTrackedBrokenBlockCount = 0;
        float shooterGridFillTime = 0;
        while (!gameWon)
        {
            if (shootLineTowerState.Count >= shooterGridX)
            {
                if (lastTrackedBrokenBlockCount == numberOfBlockBroken)
                {
                    shooterGridFillTime += 0.05f;
                    //GameOver case
                    if (shooterGridFillTime > 2f)
                    {
                        onGameLost?.Invoke();
                        yield break;
                    }
                }
                else
                {
                    shooterGridFillTime = 0;
                    lastTrackedBrokenBlockCount = numberOfBlockBroken;
                }
            }
            else
            {
                shooterGridFillTime = 0;
            }
            yield return timer;
        }
    }
    private void BlockBroken(Block _)
    {
        numberOfBlockBroken++;
    }
    private void OnDestroy()
    {
        TrayDataController.onGameWon -= GameWon;
        TrayDataController.onBlockBroken -= BlockBroken;
    }
}

[Serializable]
public class TowerInfo
{
    public BlockColor towerColor;
    public int ballCount;
    public bool isSurpriseColor;        //Edit in inspector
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