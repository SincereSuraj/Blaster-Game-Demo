using DG.Tweening;
using Solo.MOST_IN_ONE;
using System;
using System.Collections;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Handles individual block behavior, visuals, and pool management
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

        // Initializes block components and event subscriptions
        void Start()
        {
            columnController = GetComponentInParent<BlockFeederColumn>();
            if (columnController != null)
                columnController.OnSlideDeltaZ += HandleSlideDeltaZ;

            originalScale = transform.localScale;
            targetScale = originalScale;
        }

        void OnDestroy()
        {
            if (columnController != null)
                columnController.OnSlideDeltaZ -= HandleSlideDeltaZ;
        }

        private float lastDeltaZ = 0;

        // Processes column sliding movement for jiggle effects
        void HandleSlideDeltaZ(float deltaZ) => lastDeltaZ += deltaZ;

        // Updates block scale for jiggle animation effects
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

        // Configures block with material, data, and break callback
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


        // Temporarily marks block as non-breakable (fail-safe)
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
        private IEnumerator IEMarkedCallback()
        {
            yield return new WaitForSeconds(0.02f); // this time should be less than the firing cooldown
            _onBlockMarkRef?.Invoke(stackPosY);
        }
        // Breaks block with visual/audio effects if color matches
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

        // Handles scale animation and pool return during break sequence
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

        // Pushes block away with animation when hit
        public void PushAwayBlock(Vector3 pushVector)
        {
            if (isAnimatingPush) return;

            pushVector.y = 0;
            isAnimatingPush = true;
            transform.DOLocalMove(initialPosition + pushVector, 0.2f)
                .OnComplete(() => transform.DOLocalMove(initialPosition, 0.1f)
                .OnComplete(() => isAnimatingPush = false));
        }

        // Restores breakable state after temporary mark
        private IEnumerator RevokeTarget()
        {
            yield return new WaitForSeconds(0.5f);
            isBreakable = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Roof"))
            {
                transform.localPosition = new Vector3(transform.localPosition.x, 0, transform.localPosition.z);
            }
        }
        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Roof"))
            {
                transform.DOLocalMoveY(stackPosY, 0.2f);
            }
        }

        // Returns block to pool for reuse
        public virtual void GoBackToPool()
        {
            ResetBlock();
            BlockPool.Instance.ReturnBlock(this);
        }

        // Resets block to default state for pooling
        private void ResetBlock()
        {
            _assignedinfo = null;
            _onBlockBreakRef = null;
            meshRenderer.sharedMaterial = null;
            DOTween.Kill(gameObject);
            DOTween.ClearCachedTweens();
            gameObject.SetActive(false);
        }

        public void CanBreakNow() => isBreakable = true;
    }
}