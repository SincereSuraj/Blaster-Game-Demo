using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Handles ball projectile behavior, targeting, collision detection, and object pooling integration
    /// Manages ball movement, target acquisition, and collision effects with blocks
    /// </summary>
    public class Ball : MonoBehaviour
    {
        public float speed = 3;
        [SerializeField] private Rigidbody rb;
        private Transform target;
        private GameObject targetGameObject;
        private Block targetBlock;
        private BlockColor towerColor;

        // ===== SHOOTING =====

        /// <summary>
        /// Shoots ball towards specified target block with color matching
        /// Initializes ball position, target reference, and activates the projectile
        /// </summary>
        /// <param name="shootPos">Starting world position for the ball launch</param>
        /// <param name="targetBlock">Block component to target and attempt to break</param>
        /// <param name="color">Color type of the attacking tower for block matching logic</param>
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

        // ===== MOVEMENT & TARGETING =====

        /// <summary>
        /// Updates ball movement each frame and handles target reaching logic
        /// Manages continuous movement towards target and triggers break attempts on proximity
        /// </summary>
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

        /// <summary>
        /// Handles collision with non-target blocks to apply push effects
        /// Creates visual feedback when balls pass near blocks without targeting them
        /// </summary>
        /// <param name="other">The collider of the block that was hit</param>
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

        // ===== CLEANUP AND POOLING =====

        /// <summary>
        /// Resets ball state and returns it to object pool for reuse
        /// Clears all target references and deactivates the ball GameObject
        /// </summary>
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