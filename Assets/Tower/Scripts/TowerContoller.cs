using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages tower placement, merging, game state progression, and level initialization
    /// Coordinates tower movement, selection, merging logic, and win/lose condition monitoring
    /// </summary>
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

        /// <summary>
        /// Initializes tower system with level data and grid setup
        /// Configures level parameters, grid systems, and initial tower placement
        /// </summary>
        public void Start()
        {
            activeTowers = new Dictionary<int, Tower>();
            loadTowerPointer = new Dictionary<int, int>();
            shootLineTowerState = new List<Tower>();
            currentLevel = GameManager.Instance.CurrentLevel;
            levelData = levelDataCollection.GetLevel(currentLevel);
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

        /// <summary>
        /// Detect Surprise color presence and remove global material scroll if not found
        /// Optimizes performance by disabling unnecessary visual effects
        /// </summary>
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

        /// <summary>
        /// Fills initial tower layout from level data
        /// Sets up target tracking system and places towers in starting positions
        /// </summary>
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

        /// <summary>
        /// Adds new tower at bottom of column when space opens
        /// Progressively loads level towers as gameplay advances
        /// </summary>
        /// <param name="column">Column index where tower should be added</param>
        /// <param name="emptiedIndex">Row position that became available</param>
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

        /// <summary>
        /// Handles tower movement when waiting slot becomes available
        /// Advances towers in column and triggers new tower loading if needed
        /// </summary>
        /// <param name="column">Column index where movement occurred</param>
        /// <param name="emptiedIndex">Row position that became available</param>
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

        /// <summary>
        /// Handles linked tower selection and coordinated movement to shooter line
        /// Manages partner tower synchronization and consecutive position allocation
        /// </summary>
        /// <param name="columnLocked">Whether the column pairing requires simultaneous movement</param>
        /// <param name="column">Column index of the selected tower</param>
        /// <param name="emptiedIndex">Row position of the selected tower</param>
        /// <returns>True if linked tower selection and placement was successful</returns>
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
                    StartCoroutine(IEWaitForPartnerTowerToBeReady(partnerTower, positions[1]));
                }
            }
            else
            {
                if (RepositionCommand(columnLocked, column, emptiedIndex))
                {
                    LinkedTowerSelected(columnLocked, column, emptiedIndex);
                }
            }
            return true;
        }

        /// <summary>
        /// Reposition shooting line to fit linked towers
        /// Attempts to rearrange existing shooter line towers to create space for pairs
        /// </summary>
        /// <param name="columnLocked">Whether the column pairing requires simultaneous movement</param>
        /// <param name="column">Column index of the selected tower</param>
        /// <param name="emptiedIndex">Row position of the selected tower</param>
        /// <returns>True if successful repositioning created space for linked towers</returns>
        private bool RepositionCommand(bool columnLocked, int column, int emptiedIndex)
        {
            Vector3 newPos = shooterGrid.GetWorldPosition(0);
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

        /// <summary>
        /// Coroutine: Waits for partner tower to become ready for selection
        /// Ensures linked towers move to shooter line in proper sequence
        /// </summary>
        /// <param name="tower">Partner tower to wait for</param>
        /// <param name="newPos">Target position for the partner tower</param>
        private IEnumerator IEWaitForPartnerTowerToBeReady(Tower tower, Vector3 newPos)
        {
            yield return null;
            yield return new WaitUntil(() => tower.posIndex == 1);
            yield return null;
            tower.SelectedWithPartner();
            TowerSelectedToPos(tower.indexData.y, tower.posIndex, newPos);
        }

        /// <summary>
        /// Moves selected tower to specified shooter line position
        /// Updates active towers dictionary and triggers tower movement
        /// </summary>
        /// <param name="column">Column index of the selected tower</param>
        /// <param name="emptiedIndex">Row position of the selected tower</param>
        /// <param name="newPos">Target world position in shooter line</param>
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

        /// <summary>
        /// Handles tower selection and movement to shooter line
        /// Validates selection timing and platform availability
        /// </summary>
        /// <param name="column">Column index of the selected tower</param>
        /// <param name="emptiedIndex">Row position of the selected tower</param>
        /// <returns>True if tower selection and movement was successful</returns>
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

        /// <summary>
        /// Adds new tower into ShooterLineTowerState tracking list
        /// Triggers merge checking when towers enter shooter line
        /// </summary>
        /// <param name="tower">Tower instance to add to shooter line state</param>
        public void AddShootLineTowerState(Tower tower)
        {
            if (!shootLineTowerState.Contains(tower))
            {
                shootLineTowerState.Add(tower);
            }
            CheckMergeByColor(tower.targetBlockColor);
        }

        /// <summary>
        /// Checks and executes tower merging for same color groups
        /// Combines three towers of same color into single enhanced tower
        /// </summary>
        /// <param name="towerColor">Color type to check for merge opportunities</param>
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

        /// <summary>
        /// Frees shooter platform and removes tower from active line
        /// Updates platform availability and state tracking
        /// </summary>
        /// <param name="tower">Tower instance to remove from shooter line</param>
        public void FreeupShooterLine(Tower tower)
        {
            shootLineTowerState.Remove(tower);
            shooterGrid.FreePlatformAtPosition(tower.shootingPosition);
        }

        /// <summary>
        /// Returns tower to object pool for reuse
        /// Handles tower cleanup and pool management
        /// </summary>
        /// <param name="tower">Tower instance to return to pool</param>
        public void ReturnTowerToPool(Tower tower)
        {
            towerPool.ReturnTower(tower);
        }

        /// <summary>
        /// Handles game win state
        /// Stops game progression monitoring and updates win flag
        /// </summary>
        /// <param name="_">Game win parameter (unused)</param>
        private void GameWon(int _)
        {
            gameWon = true;
        }

        /// <summary>
        /// Monitors game state for lose conditions
        /// Checks for gridlock situations where no progress is being made
        /// </summary>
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

        /// <summary>
        /// Tracks block breaks for game state monitoring
        /// Updates progress counter for lose condition checking
        /// </summary>
        /// <param name="_">Block parameter (unused)</param>
        private void BlockBroken(Block _)
        {
            numberOfBlockBroken++;
        }

        /// <summary>
        /// Cleanup event subscriptions to prevent memory leaks
        /// </summary>
        private void OnDestroy()
        {
            TrayDataController.onGameWon -= GameWon;
            TrayDataController.onBlockBroken -= BlockBroken;
        }
    }

    /// <summary>
    /// Contains tower configuration data for level design
    /// Defines tower properties including color, ball count, and special attributes
    /// </summary>
    [Serializable]
    public class TowerInfo
    {
        public BlockColor towerColor;
        public int ballCount;
        public bool isSurpriseColor;

        /// <summary>
        /// Default constructor for unassigned tower configuration
        /// </summary>
        public TowerInfo()
        {
            towerColor = BlockColor.Unassigned;
            ballCount = 5;
        }

        /// <summary>
        /// Parameterized constructor for specific tower configuration
        /// </summary>
        /// <param name="towerColor">Color type for the tower</param>
        /// <param name="ballCount">Number of balls the tower contains</param>
        public TowerInfo(BlockColor towerColor, int ballCount)
        {
            this.towerColor = towerColor;
            this.ballCount = ballCount;
        }

        /// <summary>
        /// Copy constructor for duplicating tower configuration
        /// </summary>
        /// <param name="clone">TowerInfo instance to copy values from</param>
        public TowerInfo(TowerInfo clone)
        {
            towerColor = clone.towerColor;
            ballCount = clone.ballCount;
        }
    }

    /// <summary>
    /// Defines tower behavior states throughout gameplay
    /// Tracks tower progression from waiting to active shooting states
    /// </summary>
    public enum TowerState
    {
        InLine,
        Ready,
        Selected,
        Active,
        Shooting,
        Polling
    }
}