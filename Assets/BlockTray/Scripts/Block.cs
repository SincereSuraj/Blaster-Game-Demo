using DG.Tweening;
using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Represents a single block in the column.
/// Handles material assignment, break logic, and returning to pool.
/// </summary>
public class Block : MonoBehaviour
{
    [SerializeField] private MeshRenderer meshRenderer; // Reference to the block's mesh renderer
    public Transform shootTarget;

    private FeedingBlockInfo _assignedinfo;                  // Info assigned to this block
    private Action<FeedingBlockInfo> _onBlockBreakRef;       // Callback when block breaks

    private bool isBreakable = false;
    public bool IsBreakable { get { return isBreakable; } }
    public BlockColor BlockColor { get { return _assignedinfo != null ? _assignedinfo.color : BlockColor.Unassigned; } }
    public void CanBreakNow() => isBreakable = true;

    /// <summary>
    /// Set up the block with material, info, and break callback.
    /// </summary>
    /// <param name="colorMaterial">Material to assign</param>
    /// <param name="assignedInfo">Block info</param>
    /// <param name="onBlockBreak">Callback when block breaks</param>
    public void SetBlockConfig(Material colorMaterial, FeedingBlockInfo assignedInfo, Action<FeedingBlockInfo> onBlockBreak, bool isBreakable = false)
    {
        meshRenderer.sharedMaterial = colorMaterial;
        _assignedinfo = assignedInfo;
        _onBlockBreakRef = onBlockBreak;
        this.isBreakable = isBreakable;
        gameObject.SetActive(true);
    }

    /// <summary>
    /// Simulates block breaking (for testing or editor use).
    /// Invokes break callback and returns block to pool.
    /// </summary>
    private void AnimateBreakingBlock()
    {
        // TODO: Animate block breaking

    }

    /// <summary>
    /// Resets and returns this block back to the pool.
    /// </summary>
    public void GoBackToPool()
    {
        ResetBlock();
        BlockPool.Instance.ReturnBlock(this);
    }

    public void BreakBlock()
    {
        DOTween.Kill(gameObject);
        AnimateBreakingBlock();
        _onBlockBreakRef?.Invoke(_assignedinfo);
        TrayDataController.onBlockBroken?.Invoke();
        GoBackToPool();
    }
    private bool isAnimatingPush = false;
    public void PushAwayBlock(Vector3 pushVector)
    {
        if (isAnimatingPush)
            return;

        Debug.Log("pushed a block with " + pushVector, gameObject);
        Vector3 initialPosition = transform.localPosition;
        pushVector.y = 0;
        isAnimatingPush = true;
        transform.DOLocalMove(initialPosition + pushVector, 0.4f).OnComplete(() => transform.DOLocalMove(initialPosition, 0.3f).OnComplete(()=> isAnimatingPush = false));
    }
    public void IsTargeted()
    {
        isBreakable = false;
        if (gameObject.activeSelf) StartCoroutine(RevokeTarget());
    }
    private IEnumerator RevokeTarget()  //this is a fail safe
    {
        yield return new WaitForSeconds(0.5f);
        isBreakable = true;
    }

    /// <summary>
    /// Resets the block.
    /// </summary>
    public void ResetBlock()
    {
        _assignedinfo = null;
        _onBlockBreakRef = null;
        meshRenderer.sharedMaterial = null;
        gameObject.SetActive(false);
    }
}
