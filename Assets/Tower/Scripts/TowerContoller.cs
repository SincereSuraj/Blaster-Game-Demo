using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TowerContoller : Singleton<TowerContoller>
{
    [SerializeField] private LevelDataCollection levelDataCollection;
    [SerializeField] private ColorMaterialReference colorMaterialRef;
    [SerializeField] private TowerPool towerPool;
    [SerializeField] private TowerGridPositionHandler shooterGrid, inlineGrid;
    
    public Transform towerRunAwayTarget;

    public int shooterGridX = 4;
    public int inlineGridX = 3, gridZ = 4;

    private Dictionary<int, Tower> activeTowers = new Dictionary<int, Tower>();

    public void Start()
    {
        //load level data
        shooterGrid.SetupGridForCount(shooterGridX, shooterGridX);
        inlineGrid.SetupGridForCount(inlineGridX, gridZ * inlineGridX);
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
                TowerInfo towerInfo = new TowerInfo((BlockColor)Random.Range(1, 6), 20);
                Vector3 spawnPos = inlineGrid.GetWorldPosition(towerIterator);
                tower.transform.position = spawnPos;
                tower.transform.rotation = Quaternion.identity;
                TowerState initState = (iterateRow == 0) ? TowerState.Ready : TowerState.InLine;
                tower.SetupTower(colorMaterialRef.GetColorMaterialPair(towerInfo.towerColor), initState, iterateColumn, iterateRow + 1, towerInfo);
                activeTowers.Add(towerIterator, tower);
            }
        }
    }
    private void AddTowerAtbottm()
    {
        //Add tower at bottom
    }
    public void WaitingSlotLeft(int column, int emptiedIndex)
    {
        Debug.Log($"Slot left at column {column}, index {emptiedIndex}");
        int key = column + ((emptiedIndex-1) * inlineGridX);
        int nextKey = column + (emptiedIndex * inlineGridX);
        if (activeTowers.ContainsKey(nextKey))
        {
            Tower towerToMove = activeTowers[nextKey];
            Vector3 newPos = inlineGrid.GetWorldPosition(key);
            activeTowers.Remove(nextKey);
            activeTowers.Add(key, towerToMove);
            StartCoroutine(TowerMoveToNextIndexFrameGap(towerToMove, emptiedIndex, newPos));
        }
        else
        {
            //Handle adding new tower at bottom
        }
    }

    public void TowerSelected(int column, int emptiedIndex)
    {
        Debug.Log($"Tower selected at column {column}, index {emptiedIndex}");
        int key = column + ((emptiedIndex - 1) * inlineGridX);
        if (activeTowers.ContainsKey(key))
        {
            Tower towerToMove = activeTowers[key];
            Vector3 newPos = shooterGrid.GetWorldPosition(key);
            if(newPos == Vector3.down)
            {
                Debug.LogWarning("No available shooter platform!");
                return;
            }
            activeTowers.Remove(key);
            StartCoroutine(TowerMoveToNextIndexFrameGap(towerToMove, 0, newPos));
        }
    }
    private IEnumerator TowerMoveToNextIndexFrameGap(Tower tower, int newPosIndex, Vector3 position)
    {
        yield return null; //wait for one frame
        tower.MoveToNewIndex(newPosIndex, position);
    }
    public void FreeupShooterLine(Vector3 position)
    {
        shooterGrid.FreePlatformAtPosition(position);
    }
    public void ReturnTowerToPool(Tower tower)
    {
        towerPool.ReturnTower(tower);
    }
}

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
}
public enum TowerState
{
    InLine,     // Moving through line, waiting in positions
    Ready,      // At front of line, ready for selection
    Selected,   // Chosen by player, moving toward the attack platform
    Active      // Placed and will shoot if targets are visible
}