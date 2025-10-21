using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Singleton pool for managing Blocks.
/// </summary>
public class BlockPool : Singleton<BlockPool>
{
    [Header("Pool Config")]
    [SerializeField] private List<Block> preLoadedBlocks;   // Blocks added in editor to prefill the pool
    [SerializeField] private Block blockPrefab;         // Prefab used when pool runs out

    private Queue<Block> blockPool = new Queue<Block>(); // Internal pool of inactive blocks

    /// <summary>
    /// Initialize singleton and prewarm pool.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();  // ensures singleton logic is applied
        PrewarmPool();
    }

    /// <summary>
    /// Adds preloaded blocks to the pool.
    /// </summary>
    private void PrewarmPool()
    {
        foreach (var block in preLoadedBlocks)
        {
            block.gameObject.SetActive(false);
            blockPool.Enqueue(block);
        }
    }

    /// <summary>
    /// Get a block from the pool.
    /// </summary>
    /// <returns>A ready-to-use Block instance.</returns>
    public Block GetBlock()
    {
        if (blockPool.Count <= 0)
        {
            var block = Instantiate(blockPrefab);
            preLoadedBlocks.Add(block);
            block.updateTimerId = preLoadedBlocks.Count % 2;
            return block;
        }
        else
        {
            var obj = blockPool.Dequeue();
            return obj;
        }
    }

    /// <summary>
    /// Returns a block back to the pool.
    /// </summary>
    /// <param name="block">The Block instance to return.</param>
    public void ReturnBlock(Block block)
    {
        block.transform.SetParent(transform); // optional, keeps hierarchy clean
        blockPool.Enqueue(block);
    }


}
