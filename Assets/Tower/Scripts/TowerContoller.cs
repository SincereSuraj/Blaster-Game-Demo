using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Manages tower placement, merging, and game state progression
    public class TowerContoller : Singleton<TowerContoller>
    {
        [Header("References")]
        [SerializeField] private LevelDataCollection levelDataCollection;
        [SerializeField] private ColorMaterialReference colorMaterialRef;
        [SerializeField] private TowerPairController _towerPairController;
        [SerializeField] private TowerPool towerPool;
        [SerializeField] private GlobalMaterialScroll surpriseColorScroller;

        [Header("Tower Grids")]
        [SerializeField] private TowerGridPositionHandler shooterGrid;
        [SerializeField] private TowerGridPositionHandler inlineGrid;

        [Header("Tower Run Away Target")]
        public Transform atLeft;
        public Transform atRight;

        private int shooterGridX = 4;
        private int inlineGridX = 3, gridZ = 3;
        private Dictionary<int, Tower> activeTowers = new Dictionary<int, Tower>();
        private Dictionary<int, int> loadTowerPointer = new Dictionary<int, int>();
        private List<Tower> shootLineTowerState = new List<Tower>();
        private int currentLevel = 1;
        private LevelData levelData;
        private bool gameWon = false;
        private int numberOfBlockBroken = 0;
        private float newTowerSelectedTime = 0;
        private bool hasTowerPairs = false;

        public static Action onGameLost;

        // Initializes tower system with level data and grid setup
        public void Start()
        {
            activeTowers = new Dictionary<int, Tower>();
            loadTowerPointer = new Dictionary<int, int>();
            shootLineTowerState = new List<Tower>();
            currentLevel = GameManager.Instance.CurrentLevel;
            levelData = levelDataCollection.levels[currentLevel];
            shooterGridX = levelData.shooterLinePosCount;
            inlineGridX = levelData.inlineGridX;
            DetectSurpriseColor();
            shooterGrid.SetupGridForCount(shooterGridX, shooterGridX);
            gridZ = Mathf.Min(inlineGrid.SetupGridForCount(inlineGridX, levelData.totalTowerCount), 3);

            hasTowerPairs = levelData.towersConnect.Count > 0;
            if (hasTowerPairs)
            {
                _towerPairController.SetPairingData(levelData.towersConnect);
            }

            InitialFill();
        }
        // Detect Surprise color presence and remove global material scroll if not found.
        private void DetectSurpriseColor()
        {
            bool hasSurpriseColor = false;
            foreach (var towerRow in levelData.towerSequence)
            {
                foreach (var towerInfo in towerRow.towers)
                {
                    if (towerInfo.isSurpriseColor)
                    {
                        hasSurpriseColor = true;
                        break;
                    }
                }
                if (hasSurpriseColor)
                    break;
            }

            if (!hasSurpriseColor)
                Destroy(surpriseColorScroller);
        }

        // Fills initial tower layout from level data
        private void InitialFill()
        {
            Tower.targetPoints = new(){
                {BlockColor.Red,new() },
                {BlockColor.Blue,new() },
                {BlockColor.Green,new() },
                {BlockColor.Yellow,new() },
                {BlockColor.Purple,new() },
                {BlockColor.Pink,new() },
                {BlockColor.Skyblue,new() },
                {BlockColor.Orange,new() },
                {BlockColor.Pig,new() },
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
                    tower.SetupTower(colorMaterialRef.GetColorMaterialPair(towerInfo.towerColor), towerInfo, new Vector2Int(iterateRow, iterateColumn), iterateRow + 1);
                    activeTowers.Add(towerIterator, tower);
                    _towerPairController.PairTower(tower, iterateRow, iterateColumn);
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

        // Adds new tower at bottom of column when space opens
        private void AddTowerAtbottom(int column, int emptiedIndex)
        {
            if (loadTowerPointer[column] >= levelData.towerSequence.Count)
                return;

            int row = loadTowerPointer[column]++;
            TowerInfo towerInfo = levelData.towerSequence[row].towers[column];

            if (towerInfo.towerColor.Equals(BlockColor.Unassigned))
                return;

            int key = column + ((emptiedIndex - 1) * inlineGridX);
            Tower tower = towerPool.GetTower();
            Vector3 newPos = inlineGrid.GetWorldPosition(key);
            tower.transform.position = newPos;
            tower.transform.rotation = Quaternion.identity;
            tower.SetupTower(colorMaterialRef.GetColorMaterialPair(towerInfo.towerColor), towerInfo, new Vector2Int(row, column), emptiedIndex);
            activeTowers.Add(key, tower);
            _towerPairController.PairTower(tower, row, column);
        }

        // Handles tower movement when waiting slot becomes available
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


        // ======== Linked Tower Section ========
        //linked Tower Selection
        public bool LinkedTowerSelected(bool columnLocked, int column, int emptiedIndex)
        {
            Debug.Log($"linked tower selected : {column}");
            if (!shooterGrid.HasSpotForTowerPair())
                return false;

            int key = column + ((emptiedIndex - 1) * inlineGridX);
            Tower towerToMove = activeTowers[key];
            Tower partnerTower = _towerPairController.GetPairedTower(towerToMove.indexData);

            Debug.Log($"linked tower : {towerToMove.name}", towerToMove.gameObject);
            Debug.Log($"linked tower : {partnerTower.name}", partnerTower.gameObject);


            if (columnLocked)
            {
                if (!partnerTower.currentState.Equals(TowerState.Ready))
                    return false;
            }
            var positions = shooterGrid.GetConsecutivePositionsForPair();

            if (positions.Count >= 2)
            {
                Debug.Log($"consecutive positions: {positions[0]}, {positions[1]}");
                TowerSelectedToPos(column, emptiedIndex, positions[0]);
                if (columnLocked)
                {
                    partnerTower.SelectedWithPartner();
                    TowerSelectedToPos(partnerTower.indexData.y, partnerTower.posIndex, positions[1]);
                }
                else
                {
                    //waiting unitil selectable
                    StartCoroutine(IEWaitForPartnerTowerToBeReady(partnerTower, positions[1]));
                }
            }
            else
            {
                //Reposition
                if (RepositionCommand(columnLocked, column, emptiedIndex))
                {
                    LinkedTowerSelected(columnLocked, column, emptiedIndex);
                }
            }
            return true;
        }

        //Reposition shooting linr to fit linked towers
        private bool RepositionCommand(bool columnLocked, int column, int emptiedIndex)
        {
            Vector3 newPos = shooterGrid.GetWorldPosition(0);   //filler key: doesnot work for shooter grid
            int i = 0;
            for (; i < shootLineTowerState.Count; i++)
            {
                Tower tower = shootLineTowerState[i];
                if (newPos.x > tower.shootingPosition.x || newPos == Vector3.down)
                {
                    continue;
                }
                shooterGrid.FreePlatformAtPosition(tower.shootingPosition);
                tower.RePositionTo(newPos);
                return true;
            }
            if (i >= shootLineTowerState.Count)
            {
                shooterGrid.FreePlatformAtPosition(newPos);
            }
            return false;
        }

        private IEnumerator IEWaitForPartnerTowerToBeReady(Tower tower, Vector3 newPos)
        {
            yield return null;
            yield return new WaitUntil(() => tower.posIndex == 1);
            yield return null;
            tower.SelectedWithPartner();
            TowerSelectedToPos(tower.indexData.y, tower.posIndex, newPos);
        }
        public void TowerSelectedToPos(int column, int emptiedIndex, Vector3 newPos)
        {
            newTowerSelectedTime = Time.time;
            int key = column + ((emptiedIndex - 1) * inlineGridX);
            if (activeTowers.ContainsKey(key))
            {
                Tower towerToMove = activeTowers[key];
                activeTowers.Remove(key);
                towerToMove.MoveToNewIndex(0, newPos);
            }
        }



        // Handles tower selection and movement to shooter line
        public bool TowerSelected(int column, int emptiedIndex)
        {
            if (Time.time - newTowerSelectedTime < 0.2f)
                return false;

            newTowerSelectedTime = Time.time;
            int key = column + ((emptiedIndex - 1) * inlineGridX);
            if (activeTowers.ContainsKey(key))
            {
                Tower towerToMove = activeTowers[key];
                Vector3 newPos = shooterGrid.GetWorldPosition(key);
                if (newPos == Vector3.down)
                {
                    return false;
                }
                activeTowers.Remove(key);
                towerToMove.MoveToNewIndex(0, newPos);
                return true;
            }
            return false;
        }
        //Add new tower into ShooterLineTowerState
        public void AddShootLineTowerState(Tower tower)
        {
            if (!shootLineTowerState.Contains(tower))
            {
                shootLineTowerState.Add(tower);
            }
            CheckMergeByColor(tower.targetBlockColor);
        }

        // Checks and executes tower merging for same color groups
        public void CheckMergeByColor(BlockColor towerColor)
        {
            if (shootLineTowerState.Count >= 3)
            {
                List<Tower> matchingTowers = new List<Tower>();
                int totalBall = 0;
                foreach (var selectTower in shootLineTowerState)
                {
                    if (selectTower.targetBlockColor.Equals(towerColor) && !selectTower.isLinkedToAnotherTower)
                    {
                        totalBall += selectTower.ballCount;
                        matchingTowers.Add(selectTower);
                        if (matchingTowers.Count >= 3)
                            break;
                    }
                }
                if (matchingTowers.Count == 3)
                {
                    var sorted = matchingTowers.OrderBy(t => t.shootingPosition.x).ToList();

                    FreeupShooterLine(sorted[0]);
                    sorted[0].Merge3Towers(sorted[1].shootingPosition, true, totalBall);
                    FreeupShooterLine(sorted[2]);
                    sorted[2].Merge3Towers(sorted[1].shootingPosition, true, totalBall);

                    sorted[1].Merge3Towers(sorted[1].shootingPosition, false, totalBall);
                }
            }
        }

        // Frees shooter platform and removes tower from active line
        public void FreeupShooterLine(Tower tower)
        {
            shootLineTowerState.Remove(tower);
            shooterGrid.FreePlatformAtPosition(tower.shootingPosition);
        }

        // Returns tower to object pool for reuse
        public void ReturnTowerToPool(Tower tower)
        {
            towerPool.ReturnTower(tower);
        }

        // Handles game win state
        private void GameWon(int _)
        {
            gameWon = true;
        }

        // Monitors game state for lose conditions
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
                    lastTrackedBrokenBlockCount = numberOfBlockBroken;
                }
                yield return timer;
            }
        }

        // Tracks block breaks for game state monitoring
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

    // Contains tower configuration data for level design
    [Serializable]
    public class TowerInfo
    {
        public BlockColor towerColor;
        public int ballCount;
        public bool isSurpriseColor;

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

    // Defines tower behavior states throughout gameplay
    public enum TowerState
    {
        InLine,     // Moving through line, waiting in positions
        Ready,      // At front of line, ready for selection
        Selected,   // Chosen by player, moving toward the attack platform
        Active,     // Placed and will shoot if targets are visible
        Shooting,   // Has marked a block and will Shoot after looking at target
        Polling     // Searching for targets
    }
}