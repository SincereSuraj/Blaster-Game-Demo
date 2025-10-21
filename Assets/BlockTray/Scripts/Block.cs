using DG.Tweening;
using Solo.MOST_IN_ONE;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Represents a single block in the column.
/// Handles material assignment, break logic, and returning to pool.
/// </summary>
public class Block : MonoBehaviour
{
    [SerializeField] private MeshRenderer meshRenderer; // Reference to the block's mesh renderer
    [SerializeField] private Collider boxCollider;
    [SerializeField] private AudioClip blockbreakClip;
    public Transform shootTarget;

    private FeedingBlockInfo _assignedinfo;                  // Info assigned to this block
    private Func<FeedingBlockInfo, bool> _onBlockBreakRef;       // Callback when block breaks

    private bool isBreakable = false;
    public bool IsBreakable { get { return isBreakable; } }
    public BlockColor BlockColor { get { return _assignedinfo != null ? _assignedinfo.color : BlockColor.Unassigned; } }
    public void CanBreakNow() => isBreakable = true;

    private float stackPosY = 0;
    private BlockFeederColumn columnController;

    [Header("Jiggle Settings")]
    public float zStretchMultiplier = 5f;     // how strongly z-stretch reacts
    public float xSquashMultiplier = 0.4f;    // how much x compresses when z stretches
    public float smoothSpeed = 10f;           // how fast scaling interpolates
    public float settleSpeed = 3f;            // how fast it relaxes to normal when still

    private Vector3 originalScale;
    private Vector3 targetScale;
    private float jiggleVelocity;

    public int updateTimerId;
    void Start()
    {
        columnController = GetComponentInParent<BlockFeederColumn>();
        if (columnController != null)
            columnController.OnSlideDeltaZ += HandleSlideDeltaZ;

        originalScale = transform.localScale;
        targetScale = originalScale;
        updateTimerId = transform.GetSiblingIndex() % 2;
    }

    void OnDestroy()
    {
        if (columnController != null)
            columnController.OnSlideDeltaZ -= HandleSlideDeltaZ;
    }

    private float lastDeltaZ = 0;
    void HandleSlideDeltaZ(float deltaZ)
    {
        lastDeltaZ = deltaZ;
    }
    private void Update()
    {
        if (Time.time % 2 == updateTimerId)
            return;
        // If there’s movement, stretch based on deltaZ
        if (Mathf.Abs(lastDeltaZ) > 0.01f)
        {
            float stretchZ = Mathf.Clamp(lastDeltaZ * zStretchMultiplier, -0.3f, 0.3f);
        }
        else
        {
            // When no movement, softly jiggle back to original
            float springForce = (originalScale.z - targetScale.z) * settleSpeed;
            jiggleVelocity += springForce * Time.deltaTime;
            jiggleVelocity *= 0.9f; // damping
            targetScale.z += jiggleVelocity;
            targetScale.x = originalScale.x - (targetScale.z - originalScale.z) * xSquashMultiplier;
        }

        // Smooth interpolation toward target scale
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * smoothSpeed);

        // Reset lastDeltaZ after applying
        lastDeltaZ = 0f;
    }
    /// <summary>
    /// Set up the block with material, info, and break callback.
    /// </summary>
    /// <param name="colorMaterial">Material to assign</param>
    /// <param name="assignedInfo">Block info</param>
    /// <param name="onBlockBreak">Callback when block breaks</param>
    public void SetBlockConfig(Material colorMaterial, FeedingBlockInfo assignedInfo, float stackPosY, Func<FeedingBlockInfo, bool> onBlockBreak, bool isBreakable = false)
    {
        meshRenderer.sharedMaterial = colorMaterial;
        _assignedinfo = assignedInfo;
        _onBlockBreakRef = onBlockBreak;
        this.isBreakable = isBreakable;
        boxCollider.enabled = true;
        this.stackPosY = stackPosY;
        transform.localScale = Vector3.one;

        initialPosition = transform.localPosition;

        gameObject.SetActive(true);
    }

    /// <summary>
    /// Resets and returns this block back to the pool.
    /// </summary>
    public void GoBackToPool()
    {
        ResetBlock();
        BlockPool.Instance.ReturnBlock(this);
    }
    public void Recover()
    {
        DOTween.Kill(gameObject);
        GetComponent<Collider>().enabled = transform;
        transform.localScale = Vector3.one;
    }

    public void BreakBlock()
    {
        Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.MediumImpact);
        AudioManager.Instance.PlaySFX(blockbreakClip);
        DOTween.Kill(gameObject);
        if ((bool)(_onBlockBreakRef?.Invoke(_assignedinfo)))
        {
            TrayDataController.onBlockBroken?.Invoke(this);
            GetComponent<Collider>().enabled = false;
            transform.parent = null;
            transform.DOScale(0, 0.25f).SetEase(Ease.OutSine).OnComplete(() => GoBackToPool());
        }
    }
    private bool isAnimatingPush = false;
    private Vector3 initialPosition;
    public void PushAwayBlock(Vector3 pushVector)
    {
        if (isAnimatingPush)
            return;

        pushVector.y = 0;
        isAnimatingPush = true;
        transform.DOLocalMove(initialPosition + pushVector, 0.2f).OnComplete(() => transform.DOLocalMove(initialPosition, 0.1f).OnComplete(() => isAnimatingPush = false));
    }
    public void MarkTarget()
    {
        if (isBreakable)
        {
            isBreakable = false;
            if (gameObject.activeSelf) StartCoroutine(RevokeTarget());
        }
    }
    private IEnumerator RevokeTarget()  //this is a fail safe
    {
        yield return new WaitForSeconds(0.5f);
        isBreakable = true;
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Roof"))
        {
            transform.DOLocalMoveY(stackPosY, 0.2f);
        }
    }

    /// <summary>
    /// Resets the block.
    /// </summary>
    public void ResetBlock()
    {
        _assignedinfo = null;
        _onBlockBreakRef = null;
        meshRenderer.sharedMaterial = null;
        transform.localPosition = new Vector3(0, -20, 300);
        gameObject.SetActive(false);
    }
}
