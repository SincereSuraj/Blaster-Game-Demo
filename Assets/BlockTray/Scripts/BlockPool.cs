using UnityEngine;
using System.Collections.Generic;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages object pooling system for Block instances to optimize performance
    /// Reuses block objects instead of frequent instantiation/destruction
    /// </summary>
    public class BlockPool : Singleton<BlockPool>
    {
        [Header("Pool Config")]
        [SerializeField] private List<Block> preLoadedBlocks;
        [SerializeField] private Block blockPrefab;
        [SerializeField] private Block piggyBlockPrefab;

        private Queue<Block> blockPool = new Queue<Block>();

        // ===== INITIALIZATION =====

        /// <summary>
        /// Initializes pool with preloaded blocks during Awake
        /// </summary>
        protected override void Awake()
        {
            base.Awake();
            PrewarmPool();
        }

        /// <summary>
        /// Adds preloaded blocks to available pool and deactivates them
        /// </summary>
        private void PrewarmPool()
        {
            foreach (var block in preLoadedBlocks)
            {
                block.gameObject.SetActive(false);
                blockPool.Enqueue(block);
            }
        }

        // ===== POOL ACCESS METHODS =====

        /// <summary>
        /// Retrieves available block from pool or instantiates new one if empty
        /// </summary>
        /// <returns>Active Block instance ready for use</returns>
        public Block GetBlock()
        {
            if (blockPool.Count <= 0)
            {
                var block = Instantiate(blockPrefab);
                preLoadedBlocks.Add(block);
                return block;
            }
            else
            {
                return blockPool.Dequeue();
            }
        }

        /// <summary>
        /// Instantiates new piggy block for special case (always creates new instance)
        /// Piggy blocks are not pooled due to their special nature
        /// </summary>
        /// <returns>New piggy block instance</returns>
        public Block GetPiggyBlock()
        {
            var block = Instantiate(piggyBlockPrefab);
            preLoadedBlocks.Add(block);
            return block;
        }

        /// <summary>
        /// Returns block to pool for future reuse
        /// Resets block parent and adds back to available queue
        /// </summary>
        /// <param name="block">Block instance to return to pool</param>
        public void ReturnBlock(Block block)
        {
            block.transform.SetParent(transform, false);
            blockPool.Enqueue(block);
        }
    }
}