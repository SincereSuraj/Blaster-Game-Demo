using System.Collections;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    public class PiggyBlock : Block
    {
        [SerializeField] private int maxHitPoint = 20;
        [SerializeField] private float scaleFactor = 0.05f;

        private int currentHitPoint = 0;
        private int actualHitcount = 0;

        public override void BreakBlock(BlockColor color)
        {
            actualHitcount++;
            transform.localScale += Vector3.one * scaleFactor;
            if (actualHitcount >= maxHitPoint)
            {
                //break Animation
                base.BreakBlock(BlockColor.Pig);
            }
            else
            {
                AudioManager.Instance.PlaySFX(blockbreakClip);
            }
        }
        protected override IEnumerator IEScaleAnimateAndReturn()
        {
            GoBackToPool();
            yield break;
        }
        protected override void Update()
        {
            if (actualHitcount == currentHitPoint && actualHitcount < maxHitPoint)
            {
                base.Update();
            }
        }
        public override void MarkTarget()
        {
            currentHitPoint++;
            //donot set isbreakable to false on mark.
            if (currentHitPoint >= maxHitPoint)
                base.MarkTarget();
        }
        public override void GoBackToPool()
        {
            Destroy(gameObject);
        }
    }
}
