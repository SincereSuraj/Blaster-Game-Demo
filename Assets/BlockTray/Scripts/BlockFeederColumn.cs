using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages vertical column of blocks, stacking logic, and breaking mechanics
    /// Handles block arrangement, column sliding, and progression through level data
    /// </summary>
    public class BlockFeederColumn : MonoBehaviour
    {
        [Header("Layout Settings")]
        [SerializeField] private int rowCount = 10;
        [SerializeField] private float idleToSlidingDelay = 0.2f;
        [SerializeField] private float slideSpeed = 8f;

        [Header("Block Arrangement")]
        [SerializeField] private float bottomBlockPosY = -0.1f;
        [SerializeField] private float blockVerticalSpacing = 0.16f;
        [SerializeField] private float blockGapZ = 0.53f;

        [Header("References")]
        [SerializeField] private Transform slidingColumnParent;
        [SerializeField] private ColorMaterialReference colorMaterialRef;

        private int currentFillIndex = 0;
        private int currentMarkIndex = 0, currentBreakIndex = 0;
        private Dictionary<int, VertStack> blockStacks = new Dictionary<int, VertStack>();
        private List<VertStackData> columnData;

        private Vector3 nextStartingPos = Vector3.zero;
        private Queue<Vector3> slideTargets = new Queue<Vector3>();
        private Coroutine slideRoutine;
        public event Action<float> OnSlideDeltaZ;

        // ===== INITIALIZATION =====

        /// <summary>
        /// Applies level layout data to initialize column structure
        /// </summary>
        /// <param name="columnData">Level data defining block arrangement and colors</param>
        public void SetLevelLayoutInfo(ColumnData columnData)
        {
            this.columnData = new List<VertStackData>(columnData.vertStacks);
            InitialFill();
        }

        /// <summary>
        /// Fills column with initial blocks from level data
        /// Creates breakable rows and sets up initial block configuration
        /// </summary>
        public void InitialFill()
        {
            ClearExistingBlocks();
            nextStartingPos = slidingColumnParent.localPosition;
            float startY = bottomBlockPosY;
            int stackCounter = columnData[currentFillIndex].blockCount - 1;


            blockStacks.Add(currentFillIndex, new VertStack(currentFillIndex));

            // Create first breakable row
            while (currentFillIndex <= 0)
            {
                float posY = startY + (stackCounter * blockVerticalSpacing);
                Block block = CreateNewBlock(posY, columnData[currentFillIndex].color);
                var feederInfo = new FeedingBlockInfo(columnData[currentFillIndex].color, block);
                bool makeBreakable = currentFillIndex == 0 && stackCounter >= columnData[currentFillIndex].blockCount - 1;
                block.SetBlockConfig(colorMaterialRef.GetMaterial(columnData[currentFillIndex].color), feederInfo, posY, OnBlockMark, OnBlockBreak, makeBreakable);
                blockStacks[currentFillIndex].Add(feederInfo);

                if (stackCounter > 0)
                    stackCounter--;
                else
                {
                    currentFillIndex++;
                    stackCounter = columnData[currentFillIndex].blockCount - 1;
                    if (!blockStacks.ContainsKey(currentFillIndex))
                        blockStacks.Add(currentFillIndex, new VertStack(currentFillIndex));
                }
                Tower.AddNewBlockIntoTarget(feederInfo.color, block);
            }

            // Fill remaining rows
            while (currentFillIndex < rowCount - 2)
            {
                float posY = startY + (stackCounter * blockVerticalSpacing);
                var block = CreateNewBlock(posY, columnData[currentFillIndex].color);
                var feederInfo = new FeedingBlockInfo(columnData[currentFillIndex].color, block);
                block.SetBlockConfig(colorMaterialRef.GetMaterial(columnData[currentFillIndex].color), feederInfo, posY, OnBlockMark, OnBlockBreak);
                blockStacks[currentFillIndex].Add(feederInfo);

                if (stackCounter > 0)
                    stackCounter--;
                else
                {
                    currentFillIndex++;
                    stackCounter = columnData[currentFillIndex].blockCount - 1;
                    if (!blockStacks.ContainsKey(currentFillIndex))
                        blockStacks.Add(currentFillIndex, new VertStack(currentFillIndex));
                }
            }

            if (currentFillIndex < columnData.Count - 1) AddNewRowAtTop();
            if (currentFillIndex < columnData.Count - 1) AddNewRowAtTop();

            //StartCoroutine(IEPollTargetForTowers());
        }

        /// <summary>
        /// Creates and positions new block in column at specified height
        /// </summary>
        /// <param name="posY">Y position in the column stack</param>
        /// <param name="color">Color of block to create</param>
        /// <returns>Newly created block instance</returns>
        private Block CreateNewBlock(float posY = 0f, BlockColor color = BlockColor.Red)
        {
            var block = color.Equals(BlockColor.Pig) ? BlockPool.Instance.GetPiggyBlock() : BlockPool.Instance.GetBlock();
            block.transform.SetParent(slidingColumnParent, false);
            float posZ = currentFillIndex * blockGapZ;
            block.transform.localPosition = new Vector3(0f, posY, posZ);
            block.transform.localRotation = Quaternion.identity;
            return block;
        }

        // ===== BLOCK INTERACTION HANDLERS =====

        /// <summary>
        /// Handle block mark and make next block breakable in sequence
        /// Manages progression through vertical stacks when blocks are targeted
        /// </summary>
        /// <param name="posY">Y position of marked block</param>
        /// <returns>True if mark was processed successfully</returns>
        private bool OnBlockMark(float posY)
        {
            int stackCounter = Mathf.RoundToInt((posY - bottomBlockPosY) / blockVerticalSpacing);
            int stackIndex = blockStacks[currentMarkIndex].Count - stackCounter;       // 1 to convert count into index, 1 to decrease index and get next : cancel out
            FeedingBlockInfo blockInfo = blockStacks[currentMarkIndex].GetFromIndex(stackIndex);
            if (blockInfo != null)
            {
                blockInfo.block.CanBreakNow();
            }
            else
            {
                //go to next stack
                currentMarkIndex++;
                if (blockStacks.ContainsKey(currentMarkIndex))
                {
                    VertStack nextStack = blockStacks[currentMarkIndex];
                    if (nextStack?.Count > 0)
                    {
                        nextStack.Top?.block.CanBreakNow();
                        foreach (var feedingData in nextStack.GetList())
                        {
                            Tower.AddNewBlockIntoTarget(feedingData.color, feedingData.block);
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Handles block break column sliding and stack progression
        /// Triggers column movement when stack is depleted
        /// </summary>
        /// <param name="brokenStackInfo">Information about the broken block</param>
        /// <returns>True if break was processed successfully</returns>
        private bool OnBlockBreak(FeedingBlockInfo brokenStackInfo)
        {
            if (blockStacks[currentBreakIndex].Top != brokenStackInfo)
            {
                // this problem might occure due to multiple towers, and ball speed: Hence handled.
                Debug.LogWarning("Block break sequence mismatch!");
                return false;
            }
            blockStacks[currentBreakIndex].RemoveTop();

            if (blockStacks[currentBreakIndex].Count <= 0)
            {
                blockStacks.Remove(currentBreakIndex++);
                if (currentFillIndex < columnData.Count - 1)
                    AddNewRowAtTop();

                nextStartingPos.z -= blockGapZ;
                slideTargets.Enqueue(nextStartingPos);
                if (slideRoutine == null)
                    slideRoutine = StartCoroutine(IESlideColumn());
            }
            return true;
        }

        // ===== COLUMN ANIMATION =====

        /// <summary>
        /// Coroutine: Animates column sliding movement with easing
        /// Smoothly moves column to new position after block removal
        /// </summary>
        IEnumerator IESlideColumn()
        {
            yield return new WaitForSeconds(idleToSlidingDelay);
            Vector3 previousPos = slidingColumnParent.localPosition;

            while (slideTargets.Count > 0)
            {
                Vector3 start = slidingColumnParent.localPosition;
                Vector3 target = slideTargets.Dequeue();
                float totalDist = Vector3.Distance(start, target);
                float duration = totalDist / slideSpeed;
                float elapsed = 0f;

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    t = EaseOutCubic(t);

                    Vector3 newPos = Vector3.Lerp(start, target, t);
                    float deltaZ = newPos.z - previousPos.z;

                    OnSlideDeltaZ?.Invoke(-deltaZ);
                    slidingColumnParent.localPosition = newPos;
                    previousPos = newPos;
                    yield return null;
                }

                slidingColumnParent.localPosition = target;
                OnSlideDeltaZ?.Invoke(0f);
            }
            slideRoutine = null;
        }

        /// <summary>
        /// Cubic easing function for smooth animation
        /// </summary>
        /// <param name="t">Normalized time value (0-1)</param>
        /// <returns>Eased time value</returns>
        float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        // ===== COLUMN MANAGEMENT =====

        /// <summary>
        /// Adds new row of blocks at top of column
        /// Used when column slides and needs new blocks at the back
        /// </summary>
        private void AddNewRowAtTop()
        {
            float startY = bottomBlockPosY;
            int newRowIndex = currentFillIndex++;
            int stackCounter = columnData[newRowIndex].blockCount - 1;

            if (columnData[newRowIndex].color.Equals(BlockColor.Unassigned)) return;

            if (!blockStacks.ContainsKey(newRowIndex))
                blockStacks.Add(newRowIndex, new VertStack(newRowIndex));

            var newVertStack = blockStacks[newRowIndex];

            while (stackCounter >= 0)
            {
                var blockGO = columnData[newRowIndex].color.Equals(BlockColor.Pig) ? BlockPool.Instance.GetPiggyBlock() : BlockPool.Instance.GetBlock();
                blockGO.transform.SetParent(slidingColumnParent, false);

                float posY = startY + (stackCounter * blockVerticalSpacing);
                float posZ = newRowIndex * blockGapZ;
                blockGO.transform.localPosition = new Vector3(0f, 0f, posZ);

                var feederInfo = new FeedingBlockInfo(columnData[newRowIndex].color, blockGO);
                blockGO.SetBlockConfig(colorMaterialRef.GetMaterial(columnData[newRowIndex].color), feederInfo, posY, OnBlockMark, OnBlockBreak);
                newVertStack.Add(feederInfo);
                stackCounter--;
            }
        }

        /// <summary>
        /// Clears all blocks and resets column state to initial condition
        /// </summary>
        private void ClearExistingBlocks()
        {
            foreach (var kvp in blockStacks)
            {
                var rowStack = kvp.Value;
                while (rowStack.Count > 0)
                    rowStack.RemoveTop().block?.GoBackToPool();
            }
            blockStacks.Clear();
            currentFillIndex = 0;
            currentMarkIndex = 0;
            currentBreakIndex = 0;
        }
    }

    // ===== SUPPORTING CLASSES =====

    /// <summary>
    /// Represents vertical stack of blocks in a column row
    /// Manages block order and access within a single row
    /// </summary>
    public class VertStack
    {
        public int rowIndex;
        private Queue<FeedingBlockInfo> blocks = new Queue<FeedingBlockInfo>();
        public VertStack(int index) => rowIndex = index;
        public FeedingBlockInfo Top => Count > 0 ? blocks.Peek() : null;
        public int Count => blocks.Count;

        public void Add(FeedingBlockInfo block) => blocks.Enqueue(block);
        public FeedingBlockInfo RemoveTop() => blocks.Dequeue();
        public FeedingBlockInfo GetFromIndex(int index) => Count > index ? blocks.ElementAt(index) : null;
        public List<FeedingBlockInfo> GetList() => blocks.ToList();
    }

    /// <summary>
    /// Stores block color and reference data for feeding system
    /// Used to track block information throughout the column system
    /// </summary>
    [Serializable]
    public class FeedingBlockInfo
    {
        public BlockColor color;
        public Block block;

        public FeedingBlockInfo() { color = BlockColor.Unassigned; block = null; }
        public FeedingBlockInfo(BlockColor color, Block block)
        {
            this.color = color;
            this.block = block;
        }
    }
}