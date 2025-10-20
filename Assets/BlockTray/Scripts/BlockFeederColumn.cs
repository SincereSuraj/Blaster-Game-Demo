using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages a column of blocks.
/// Handles Block placement, stacking, and breaking logic.
/// </summary>
public class BlockFeederColumn : MonoBehaviour
{
    [Header("Layout Settings")]
    [SerializeField] private int rowCount = 10;
    [SerializeField] private int maxStack = 2;

    [Header("Block Arrangement")]
    [SerializeField] private float bottomBlockPosY = -0.1f;
    [SerializeField] private float blockVerticalSpacing = 0.16f;
    [SerializeField] private float blockGapZ = 0.53f;
    [SerializeField] private float cloumnSlidingSpeed = 5f;

    [Header("References")]
    [SerializeField] private Transform slidingColumnParent;
    [SerializeField] private ColorMaterialReference colorMaterialRef;

    private int currentFillIndex = 0;
    private int currentBreakIndex = 0;

    private Dictionary<int, VertStack> blockStacks = new Dictionary<int, VertStack>();
    private VertStack targetingStack => blockStacks.ContainsKey(currentBreakIndex) ? blockStacks[currentBreakIndex] : null;
    private List<VertStackData> columnData;
    private Queue<Tween> slidingColumnTween = new();
    public void SetLevelLayoutInfo(ColumnData columnData)
    {
        this.columnData = new List<VertStackData>(columnData.vertStacks);
        InitialFill();
    }
    /// <summary>
    /// initializes the column with blocks to start the game.
    /// </summary>
    public void InitialFill()
    {
        ClearExistingBlocks();
        float startY = bottomBlockPosY;
        int stackCounter = 0;

        blockStacks.Add(currentFillIndex, new VertStack(currentFillIndex));

        while (currentFillIndex <= 0)
        {// Just to make 1st block breakable
            Block block = CreateNewBlock(startY, stackCounter);
            var feederInfo = new FeedingBlockInfo(currentFillIndex, columnData[currentFillIndex].color, block);
            block.SetBlockConfig(colorMaterialRef.GetMaterial(columnData[currentFillIndex].color), feederInfo, OnBlockBreak, currentFillIndex == 0 && stackCounter >= columnData[currentFillIndex].blockCount - 1);
            blockStacks[currentFillIndex].blocks.Push(feederInfo);

            // Decide whether to stack further in current row or move to next row
            if (stackCounter < columnData[currentFillIndex].blockCount - 1)
            {
                stackCounter++;
            }
            else
            {
                stackCounter = 0;
                currentFillIndex++;

                // Add to new row element
                if (!blockStacks.ContainsKey(currentFillIndex))
                    blockStacks.Add(currentFillIndex, new VertStack(currentFillIndex));
            }
            Tower.AddNewBlockIntoTarget(feederInfo.color, block);
        }

        while (currentFillIndex < rowCount)
        {
            // Get block from pool
            var block = CreateNewBlock(startY, stackCounter);

            var feederInfo = new FeedingBlockInfo(currentFillIndex, columnData[currentFillIndex].color, block);
            block.SetBlockConfig(colorMaterialRef.GetMaterial(columnData[currentFillIndex].color), feederInfo, OnBlockBreak);
            blockStacks[currentFillIndex].blocks.Push(feederInfo);

            // Decide whether to stack further in current row or move to next row
            if (stackCounter < columnData[currentFillIndex].blockCount - 1)
            {
                stackCounter++;
            }
            else
            {
                stackCounter = 0;
                currentFillIndex++;

                // Add to new row element
                if (!blockStacks.ContainsKey(currentFillIndex))
                    blockStacks.Add(currentFillIndex, new VertStack(currentFillIndex));
            }
        }

        StartCoroutine(IEPollTargetForTowers());
    }

    private Block CreateNewBlock(float startY, int stackCounter)
    {
        var block = BlockPool.Instance.GetBlock();
        block.transform.SetParent(slidingColumnParent, false);

        float posY = startY + (stackCounter * blockVerticalSpacing);
        float posZ = currentFillIndex * blockGapZ;
        block.transform.localPosition = new Vector3(0f, posY, posZ);
        block.transform.localRotation = Quaternion.identity;
        return block;
    }


    private Vector3 nextStartPosition = Vector3.zero;
    /// <summary>
    /// Called when a block breaks.
    /// Validates block breaking sequence.
    /// If the row is empty, moves to next row.
    /// </summary>
    /// <param name="brokenStackInfo">The block info that was broken.</param>
    private void OnBlockBreak(FeedingBlockInfo brokenStackInfo)
    {
        if (targetingStack == null || targetingStack.Top != brokenStackInfo)
        {
            Debug.LogError("Block break sequence mismatch!");
            return;
        }

        targetingStack.blocks.Pop();

        if (targetingStack.blocks.Count <= 0)
        {
            // Remove empty row
            blockStacks.Remove(currentBreakIndex++);

            // Animate sliding column down
            float slideDistance = blockGapZ;
            nextStartPosition -= new Vector3(0f, 0f, slideDistance);
            //Add new element at the top
            if (currentFillIndex < columnData.Count)
            {
                AddNewRowAtTop();
            }
            //Tweening Sliding animation using DOTween
            Tween newTween = slidingColumnParent.DOLocalMove(nextStartPosition, 0.15f).SetEase(Ease.OutCubic)
                .OnComplete(() => CheckTweenQueue())
                .Pause();
            slidingColumnTween.Enqueue(newTween);

            if (slidingColumnTween.Count <= 1)
                newTween.Play().SetDelay(0.25f);
        }

        if (targetingStack?.blocks.Count > 0)
        {
            targetingStack.Top.block.CanBreakNow();
            foreach (var feedingData in targetingStack.blocks)
            {
                Tower.AddNewBlockIntoTarget(feedingData.color, feedingData.block);
            }
        }
    }
    private IEnumerator IEPollTargetForTowers()
    {
        var pollingTimer = new WaitForSeconds(1f);
        while (currentFillIndex < columnData.Count)
        {
            if (targetingStack != null)
            {
                foreach (var feedingData in targetingStack.blocks)
                {
                    Tower.AddNewBlockIntoTarget(feedingData.color, feedingData.block);
                }
            }
            yield return pollingTimer;
        }
    }
    private void CheckTweenQueue()
    {
        slidingColumnTween.Dequeue();
        if (slidingColumnTween.Count > 0)
            slidingColumnTween.Peek().Play();
    }

    /// <summary>
    /// Spawns a new stack of blocks at the top of the column.
    /// </summary>
    private void AddNewRowAtTop()
    {
        float startY = bottomBlockPosY;
        int stackCounter = 0;
        int newRowIndex = currentFillIndex++;

        var blockColorPair = colorMaterialRef.GetColorMaterialPair(columnData[newRowIndex].color);
        if (blockColorPair.color.Equals(BlockColor.Unassigned))
        {
            return;
        }

        VertStack newVertStack;
        if (blockStacks.ContainsKey(newRowIndex))
        {
            newVertStack = blockStacks[newRowIndex];
        }
        else
        {
            newVertStack = new VertStack(newRowIndex);
            blockStacks.Add(newRowIndex, newVertStack);
        }

        // Fill row with blocks
        while (stackCounter < columnData[newRowIndex].blockCount)
        {
            var blockGO = BlockPool.Instance.GetBlock();
            blockGO.transform.SetParent(slidingColumnParent, false);

            float posY = startY + (stackCounter * blockVerticalSpacing);
            float posZ = newRowIndex * blockGapZ;

            blockGO.transform.localPosition = new Vector3(0f, posY, posZ);
            blockGO.transform.localRotation = Quaternion.identity;

            var feederInfo = new FeedingBlockInfo(newRowIndex, columnData[newRowIndex].color, blockGO);
            blockGO.SetBlockConfig(colorMaterialRef.GetMaterial(columnData[newRowIndex].color), feederInfo, OnBlockBreak);

            newVertStack.blocks.Push(feederInfo);
            stackCounter++;
        }
    }

    /// <summary>
    /// Clears all active blocks, resets and returns blocks to the pool
    /// </summary>
    private void ClearExistingBlocks()
    {
        foreach (var kvp in blockStacks)
        {
            var rowStack = kvp.Value;
            while (rowStack.blocks.Count > 0)
            {
                var info = rowStack.blocks.Pop();
                info.block?.GoBackToPool();
            }
        }

        blockStacks.Clear();
        currentFillIndex = 0;
        currentBreakIndex = 0;
    }
}

/// <summary>
/// Represents a row of blocks in the column.
/// </summary>
public class VertStack
{
    public int rowIndex;
    public Stack<FeedingBlockInfo> blocks = new Stack<FeedingBlockInfo>();

    public FeedingBlockInfo Top => blocks.Count > 0 ? blocks.Peek() : null;

    public VertStack(int index)
    {
        rowIndex = index;
    }
}

/// <summary>
/// Stores information about a block in a row.
/// </summary>
[Serializable]
public class FeedingBlockInfo
{
    public BlockColor color;
    public Block block;

    public FeedingBlockInfo() { color = BlockColor.Unassigned; block = null; }

    public FeedingBlockInfo(int index, BlockColor color, Block block)
    {
        this.color = color;
        this.block = block;
    }
}