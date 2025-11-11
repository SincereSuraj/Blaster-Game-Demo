using System.Collections;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Special block type that requires multiple hits to break with scaling visual feedback
    /// Implements multi-hit mechanics with progressive visual scaling and special destruction behavior
    /// </summary>
    public class PiggyBlock : Block
    {
        [SerializeField] private int maxHitPoint = 20;
        [SerializeField] private float scaleFactor = 0.05f;

        private int currentHitPoint = 0;
        private int actualHitcount = 0;

        // ===== BLOCK INTERACTION OVERRIDES =====

        /// <summary>
        /// Handles piggy block break logic with hit counting and visual scaling
        /// Requires multiple hits to fully break, with visual growth feedback per hit
        /// </summary>
        /// <param name="color">Color of the shooting tower (unused for piggy blocks)</param>
        /// <returns>True if hit was processed, false if block was not breakable</returns>
        public override bool BreakBlock(BlockColor color)
        {
            actualHitcount++;
            transform.localScale += Vector3.one * scaleFactor;

            if (actualHitcount >= maxHitPoint)
            {
                // Final hit - break the block completely
                return base.BreakBlock(BlockColor.Pig);
            }
            else
            {
                // Intermediate hit - play sound but don't break yet
                AudioManager.Instance.PlaySFX(blockbreakClip);
            }
            return true;
        }

        /// <summary>
        /// Tracks hit points without disabling breakability for multi-hit mechanics
        /// Only marks as fully targeted when hit point threshold is reached
        /// </summary>
        public override void MarkTarget()
        {
            currentHitPoint++;
            if (currentHitPoint >= maxHitPoint)
                base.MarkTarget();
        }

        // ===== ANIMATION & POOLING OVERRIDES =====

        /// <summary>
        /// Overrides scale animation to use direct pool return without visual effects
        /// Piggy blocks use immediate destruction instead of shrink animation
        /// </summary>
        protected override IEnumerator IEScaleAnimateAndReturn()
        {
            GoBackToPool();
            yield break;
        }

        /// <summary>
        /// Destroys piggy block instead of returning to pool for special handling
        /// Prevents piggy blocks from being reused in the object pooling system
        /// </summary>
        public override void GoBackToPool()
        {
            Destroy(gameObject);
        }

        // ===== UTILITY METHODS =====

        /// <summary>
        /// Gets the current hit progress toward breaking the piggy block
        /// </summary>
        /// <returns>Current hit count and maximum hits required</returns>
        public (int current, int max) GetHitProgress()
        {
            return (actualHitcount, maxHitPoint);
        }
    }
}