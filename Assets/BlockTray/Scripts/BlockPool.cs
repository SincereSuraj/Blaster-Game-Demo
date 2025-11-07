using UnityEngine;
using System.Collections.Generic;

namespace HappyLemonGames.Blast
{
    // Manages object pooling system for Block reuse
    public class BlockPool : Singleton<BlockPool>
    {
        [Header("Pool Config")]
        [SerializeField] private List<Block> preLoadedBlocks;
        [SerializeField] private Block blockPrefab;
        [SerializeField] private Block piggyBlockPrefab;

        private Queue<Block> blockPool = new Queue<Block>();

        // Initializes pool with preloaded blocks
        protected override void Awake()
        {
            base.Awake();
            PrewarmPool();
        }

        // Adds preloaded blocks to available pool
        private void PrewarmPool()
        {
            foreach (var block in preLoadedBlocks)
            {
                block.gameObject.SetActive(false);
                blockPool.Enqueue(block);
            }
        }

        // Retrieves available block from pool or instantiates new one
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
        //instantiates new piggy block of special case
        public Block GetPiggyBlock()
        {
            var block = Instantiate(piggyBlockPrefab);
            preLoadedBlocks.Add(block);
            return block;
        }

        // Returns block to pool for future reuse
        public void ReturnBlock(Block block)
        {
            block.transform.SetParent(transform,false);
            blockPool.Enqueue(block);
        }
    }
}