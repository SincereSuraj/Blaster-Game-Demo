using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Handles ball projectile behavior, targeting, and collision detection
    public class Ball : MonoBehaviour
    {
        public float speed = 3;
        [SerializeField] private Rigidbody rb;
        private Transform target;
        private GameObject targetGameObject;
        private Block targetBlock;
        private BlockColor towerColor;

        // Shoots ball towards specified target block with color matching
        public void Shoot(Vector3 shootPos, Block targetBlock, BlockColor color)
        {
            if (targetBlock == null)
                return;

            this.targetBlock = targetBlock;
            targetGameObject = targetBlock.gameObject;
            towerColor = color;
            target = targetBlock.transform;
            transform.position = shootPos;
            gameObject.SetActive(true);
        }

        // Updates ball movement and handles target reaching
        private void Update()
        {
            if (target != null && targetGameObject.activeSelf)
            {
                Vector3 direction = (target.position - transform.position);
                if (direction.magnitude < 0.2f)
                {
                    bool res = targetBlock.BreakBlock(towerColor);
                    if (res)
                    {
                        ResetAndPool();
                    }
                }
                else if (direction.magnitude > 0.4f)
                    direction.Normalize();

                transform.Translate(speed * direction * Time.deltaTime, Space.World);
            }
            else
            {
                ResetAndPool();
            }
        }

        // Handles collision with non-target blocks for push effects
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Block"))
            {
                Block hitBlock = other.GetComponent<Block>();
                if (hitBlock != targetBlock)
                {
                    Vector3 pushVector = hitBlock.transform.position - transform.position;
                    pushVector *= 0.15f;
                    hitBlock.PushAwayBlock(pushVector);
                }
            }
        }

        // Resets ball state and returns it to object pool
        private void ResetAndPool()
        {
            transform.position = new Vector3(0, 0, -50);
            towerColor = BlockColor.Unassigned;
            targetBlock = null;
            target = null;
            targetGameObject = null;
            BallPool.Instance.ReturnBall(this);
            gameObject.SetActive(false);
        }
    }
}