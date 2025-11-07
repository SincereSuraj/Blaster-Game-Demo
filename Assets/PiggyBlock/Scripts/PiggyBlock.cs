using System.Collections;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Special block type that requires multiple hits to break with scaling visual feedback
    public class PiggyBlock : Block
    {
        [SerializeField] private int maxHitPoint = 20;
        [SerializeField] private float scaleFactor = 0.05f;

        private int currentHitPoint = 0;
        private int actualHitcount = 0;

        // Handles piggy block break logic with hit counting and visual scaling
        public override bool BreakBlock(BlockColor color)
        {
            actualHitcount++;
            transform.localScale += Vector3.one * scaleFactor;
            if (actualHitcount >= maxHitPoint)
            {
                 return base.BreakBlock(BlockColor.Pig);
            }
            else
            {
                AudioManager.Instance.PlaySFX(blockbreakClip);
            }
            return true;
        }

        // Overrides scale animation to use direct pool return
        protected override IEnumerator IEScaleAnimateAndReturn()
        {
            GoBackToPool();
            yield break;
        }

        // Updates block behavior only when hit points change
        protected override void Update()
        {
            if (actualHitcount == currentHitPoint && actualHitcount < maxHitPoint)
            {
                base.Update();
            }
        }

        // Tracks hit points without disabling breakability for multi-hit mechanics
        public override void MarkTarget()
        {
            currentHitPoint++;
            if (currentHitPoint >= maxHitPoint)
                base.MarkTarget();
        }

        // Destroys piggy block instead of returning to pool for special handling
        public override void GoBackToPool()
        {
            Destroy(gameObject);
        }
    }
}