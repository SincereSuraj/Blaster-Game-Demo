using DG.Tweening;
using Solo.MOST_IN_ONE;
using System;
using System.Collections;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Handles individual block behavior, visual effects, physics interactions, and object pool management
    /// Manages block breaking, jiggle animations, and collision responses
    /// </summary>
    public class Block : MonoBehaviour
    {
        [SerializeField] private MeshRenderer meshRenderer;
        public Collider boxCollider;
        public Transform shootingTarget;
        [SerializeField] protected AudioClip blockbreakClip;

        private FeedingBlockInfo _assignedinfo;
        private Func<float, bool> _onBlockMarkRef;
        private Func<FeedingBlockInfo, bool> _onBlockBreakRef;
        protected bool isBreakable = false;
        private float stackPosY = 0;
        private BlockFeederColumn columnController;

        [Header("Jiggle Settings")]
        public float zStretchMultiplier = 5f;
        public float xSquashMultiplier = 0.4f;
        public float smoothSpeed = 10f;
        public float settleSpeed = 3f;

        private Vector3 originalScale;
        private Vector3 targetScale;
        private float jiggleVelocity;

        private bool isAnimatingPush = false;
        private Vector3 initialPosition;
        private bool isBreaking;

        public bool IsBreakable => isBreakable;
        public BlockColor BlockColor => _assignedinfo?.color ?? BlockColor.Unassigned;

        // ===== LIFECYCLE METHODS =====

        /// <summary>
        /// Initialize component references and subscribe to column events
        /// </summary>
        void Start()
        {
            columnController = GetComponentInParent<BlockFeederColumn>();
            if (columnController != null)
                columnController.OnSlideDeltaZ += HandleSlideDeltaZ;

            originalScale = transform.localScale;
            targetScale = originalScale;
        }

        /// <summary>
        /// Clean up event subscriptions to prevent memory leaks
        /// </summary>
        void OnDestroy()
        {
            if (columnController != null)
                columnController.OnSlideDeltaZ -= HandleSlideDeltaZ;
        }

        // ===== PHYSICS & ANIMATION =====

        private float lastDeltaZ = 0;

        /// <summary>
        /// Processes column sliding movement for jiggle effects
        /// Accumulates delta Z changes for physics-based animation
        /// </summary>
        /// <param name="deltaZ">Change in Z position from column sliding</param>
        void HandleSlideDeltaZ(float deltaZ) => lastDeltaZ += deltaZ;

        /// <summary>
        /// Updates block scale for jiggle animation effects based on column movement
        /// Uses spring physics for smooth settling after movement
        /// </summary>
        private void FixedUpdate()
        {
            if (!isBreaking)
            {
                if (Mathf.Abs(lastDeltaZ) > 0.01f)
                {
                    float stretchZ = Mathf.Clamp(lastDeltaZ * zStretchMultiplier, -0.3f, 0.3f);

                    targetScale.z = originalScale.z + stretchZ;
                    targetScale.x = originalScale.x - stretchZ * xSquashMultiplier;
                    transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.fixedDeltaTime * smoothSpeed);
                    lastDeltaZ = 0f;
                }
                else if (targetScale.z != originalScale.z)
                {
                    float springForce = (originalScale.z - targetScale.z) * settleSpeed;
                    jiggleVelocity += springForce * Time.fixedDeltaTime;
                    jiggleVelocity *= 0.9f;
                    targetScale.z += jiggleVelocity;
                    targetScale.x = originalScale.x - (targetScale.z - originalScale.z) * xSquashMultiplier;
                    transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.fixedDeltaTime * smoothSpeed);
                }
            }
        }

        // ===== INITIALIZATION & CONFIGURATION =====

        /// <summary>
        /// Configures block with material, data, and break callback functions
        /// Sets up block for specific position in the column stack
        /// </summary>
        /// <param name="colorMaterial">Material for block visual appearance</param>
        /// <param name="assignedInfo">Block data including color and reference</param>
        /// <param name="stackPosY">Y position in the vertical stack</param>
        /// <param name="onBlockMark">Callback when block is marked as target</param>
        /// <param name="onBlockBreak">Callback when block is broken</param>
        /// <param name="isBreakable">Whether block can be broken initially</param>
        public virtual void SetBlockConfig(Material colorMaterial, FeedingBlockInfo assignedInfo, float stackPosY,
            Func<float, bool> onBlockMark, Func<FeedingBlockInfo, bool> onBlockBreak, bool isBreakable = false)
        {
            meshRenderer.sharedMaterial = colorMaterial;
            _assignedinfo = assignedInfo;
            _onBlockMarkRef = onBlockMark;
            _onBlockBreakRef = onBlockBreak;
            this.isBreakable = isBreakable;
            boxCollider.enabled = true;
            isBreaking = false;
            this.stackPosY = stackPosY;
            transform.localScale = Vector3.one;
            initialPosition = transform.localPosition;
            gameObject.SetActive(true);
        }

        // ===== BLOCK INTERACTIONS =====

        /// <summary>
        /// Temporarily marks block as non-breakable when targeted (fail-safe mechanism)
        /// Prevents multiple towers from targeting the same block simultaneously
        /// </summary>
        public virtual void MarkTarget()
        {
            if (isBreakable)
            {
                isBreakable = false;
                boxCollider.enabled = false;
                StartCoroutine(IEMarkedCallback());
                //if (gameObject.activeSelf) StartCoroutine(RevokeTarget());
            }
        }

        /// <summary>
        /// Coroutine: Handles marked callback after brief delay
        /// Delay ensures timing is less than firing cooldown to prevent race conditions
        /// </summary>
        private IEnumerator IEMarkedCallback()
        {
            yield return new WaitForSeconds(0.02f); // this time should be less than the firing cooldown
            _onBlockMarkRef?.Invoke(stackPosY);
        }

        /// <summary>
        /// Breaks block with visual/audio effects if color matches shooter
        /// Triggers haptic feedback, sound, and particle effects
        /// </summary>
        /// <param name="color">Color of the shooting tower for validation</param>
        /// <returns>True if block was successfully broken</returns>
        public virtual bool BreakBlock(BlockColor color)
        {
            if (_onBlockBreakRef?.Invoke(_assignedinfo) == true && color.Equals(BlockColor))
            {
                Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.MediumImpact);
                AudioManager.Instance.PlaySFX(blockbreakClip);
                DOTween.Kill(gameObject);
                TrayDataController.onBlockBroken?.Invoke(this);
                BlockBreakParticleEffectPool.Instance.PlayEffectAt(transform.position);
                StartCoroutine(IEScaleAnimateAndReturn());
                return true;
            }
            return false;
        }

        /// <summary>
        /// Coroutine: Handles scale animation and pool return during break sequence
        /// Creates shrinking effect before returning block to pool
        /// </summary>
        protected virtual IEnumerator IEScaleAnimateAndReturn()
        {
            isBreaking = true;
            transform.SetParent(null);
            Vector3 positionSave = transform.position;
            float scaleModifier = 1f;
            while (scaleModifier > 0f)
            {
                yield return null;
                scaleModifier -= Time.deltaTime * 3f;
                transform.position = positionSave;
                transform.localScale = scaleModifier * Vector3.one;
            }
            GoBackToPool();
        }

        /// <summary>
        /// Pushes block away with animation when hit (visual feedback)
        /// Prevents multiple simultaneous push animations
        /// </summary>
        /// <param name="pushVector">Direction and distance to push block</param>
        public void PushAwayBlock(Vector3 pushVector)
        {
            if (isAnimatingPush) return;

            pushVector.y = 0;
            isAnimatingPush = true;
            transform.DOLocalMove(initialPosition + pushVector, 0.2f)
                .OnComplete(() => transform.DOLocalMove(initialPosition, 0.1f)
                .OnComplete(() => isAnimatingPush = false));
        }

        // ===== COLLISION HANDLING =====

        /// <summary>
        /// Handles collision with roof trigger to prevent blocks from going too high
        /// </summary>
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Roof"))
            {
                transform.localPosition = new Vector3(transform.localPosition.x, 0, transform.localPosition.z);
            }
        }

        /// <summary>
        /// Handles exit from roof trigger to return block to proper stack position
        /// </summary>
        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Roof"))
            {
                transform.DOLocalMoveY(stackPosY, 0.2f);
            }
        }

        // ===== POOL MANAGEMENT =====

        /// <summary>
        /// Returns block to pool for reuse after resetting state
        /// </summary>
        public virtual void GoBackToPool()
        {
            ResetBlock();
            BlockPool.Instance.ReturnBlock(this);
        }

        /// <summary>
        /// Resets block to default state for object pooling
        /// Clears all references and stops active animations
        /// </summary>
        private void ResetBlock()
        {
            _assignedinfo = null;
            _onBlockBreakRef = null;
            meshRenderer.sharedMaterial = null;
            DOTween.Kill(gameObject);
            DOTween.ClearCachedTweens();
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Enables block breaking capability
        /// Used when block becomes the topmost breakable block in stack
        /// </summary>
        public void CanBreakNow() => isBreakable = true;
    }
}