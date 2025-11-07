using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Manages vertical column of blocks, stacking, and breaking logic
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
        private int currentBreakIndex = 0;
        private Dictionary<int, VertStack> blockStacks = new Dictionary<int, VertStack>();
        private List<VertStackData> columnData;

        private Vector3 nextStartingPos = Vector3.zero;
        private Queue<Vector3> slideTargets = new Queue<Vector3>();
        private Coroutine slideRoutine;
        public event Action<float> OnSlideDeltaZ;

        private VertStack targetingStack => blockStacks.ContainsKey(currentBreakIndex) ? blockStacks[currentBreakIndex] : null;

        // Applies level layout data to initialize column
        public void SetLevelLayoutInfo(ColumnData columnData)
        {
            this.columnData = new List<VertStackData>(columnData.vertStacks);
            InitialFill();
        }

        // Fills column with initial blocks from level data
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

        // Creates and positions new block in column
        private Block CreateNewBlock(float posY = 0f, BlockColor color = BlockColor.Red)
        {
            var block = color.Equals(BlockColor.Pig) ? BlockPool.Instance.GetPiggyBlock() : BlockPool.Instance.GetBlock();
            block.transform.SetParent(slidingColumnParent, false);
            float posZ = currentFillIndex * blockGapZ;
            block.transform.localPosition = new Vector3(0f, posY, posZ);
            block.transform.localRotation = Quaternion.identity;
            return block;
        }
        //Handle Block mark and make next block breakable
        private bool OnBlockMark(float posY)
        {
            int stackCounter = Mathf.RoundToInt((posY - bottomBlockPosY) / blockVerticalSpacing);
            int stackIndex = targetingStack.Count - stackCounter;       // 1 to convert count into index, 1 to decrease index and get next : cancel out
            targetingStack.GetFromIndex(stackIndex)?.block.CanBreakNow();
            return true;
        }

        // Handles block break column sliding
        private bool OnBlockBreak(FeedingBlockInfo brokenStackInfo)
        {
            if (targetingStack.Top != brokenStackInfo)
            {
                // this problem might occure due to multiple towers, and ball speed: Hence handled.
                Debug.LogWarning("Block break sequence mismatch!");
                return false;
            }
            targetingStack.RemoveTop();

            if (targetingStack.Count <= 0)
            {
                blockStacks.Remove(currentBreakIndex++);
                if (currentFillIndex < columnData.Count - 1)
                    AddNewRowAtTop();


                if (targetingStack?.Count > 0)
                {
                    targetingStack.Top?.block.CanBreakNow();
                    foreach (var feedingData in targetingStack.GetList())
                    {
                        Tower.AddNewBlockIntoTarget(feedingData.color, feedingData.block);
                    }
                }

                nextStartingPos.z -= blockGapZ;
                slideTargets.Enqueue(nextStartingPos);
                if (slideRoutine == null)
                    slideRoutine = StartCoroutine(IESlideColumn());
            }
            return true;
        }

        // Animates column sliding movement with easing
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

                    OnSlideDeltaZ?.Invoke(deltaZ);
                    slidingColumnParent.localPosition = newPos;
                    previousPos = newPos;
                    yield return null;
                }

                slidingColumnParent.localPosition = target;
                OnSlideDeltaZ?.Invoke(0f);
                yield return new WaitForSeconds(0.15f);
            }
            slideRoutine = null;
        }

        float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        // Periodically updates tower targeting for current stack
        private IEnumerator IEPollTargetForTowers()
        {
            var pollingTimer = new WaitForSeconds(1f);
            while (true)
            {
                if (targetingStack != null)
                {
                    foreach (var feedingData in targetingStack.GetList())
                        Tower.AddNewBlockIntoTarget(feedingData.color, feedingData.block);
                }
                yield return pollingTimer;
            }
        }

        // Adds new row of blocks at top of column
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

        // Clears all blocks and resets column state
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
            currentBreakIndex = 0;
        }
    }

    // Represents vertical stack of blocks in column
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

    // Stores block color and reference data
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