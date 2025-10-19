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
    [SerializeField] private Collider boxCollider;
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
        boxCollider.enabled = true;
        transform.localScale = Vector3.one;
        subscriberTower = null;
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

    public void BreakBlock()
    {
        DOTween.Kill(gameObject);
        _onBlockBreakRef?.Invoke(_assignedinfo);
        TrayDataController.onBlockBroken?.Invoke();
        GetComponent<Collider>().enabled = false;
        transform.DOScale(0, 0.25f).SetEase(Ease.OutQuart).OnComplete(() => GoBackToPool());
    }
    private bool isAnimatingPush = false;
    public void PushAwayBlock(Vector3 pushVector)
    {
        if (isAnimatingPush)
            return;

        Vector3 initialPosition = transform.localPosition;
        pushVector.y = 0;
        isAnimatingPush = true;
        Sequence pushAwaySeq = DOTween.Sequence();
        pushAwaySeq.Append(transform.DOLocalMove(initialPosition + pushVector, 0.4f))
                .Append(transform.DOLocalMove(initialPosition, 0.3f))
                .OnComplete(() => isAnimatingPush = false);
    }
    private Tower subscriberTower = null;
    public void IsTargetedBy(Tower tower)
    {
        if (subscriberTower == null)
        {
            subscriberTower = tower;
        }

        if (subscriberTower == tower && isBreakable)
        {
            isBreakable = false;
            if (!gameObject.activeSelf)
                Debug.Log($"{gameObject.name}, Block is inactive when targeted", gameObject);

            Invoke(nameof(RevokeTarget), 0.5f);
        }
    }
    private void RevokeTarget()  //this is a fail safe, cannot be handled by coroutine because gameobject becomes inactive.
    {
        Debug.Log($"{gameObject.name}, breakable revoke", gameObject);
        isBreakable = true;
        subscriberTower = null;
    }
    public bool CanBreakByTower(Tower tower)
    {
        if (subscriberTower == null)
            return isBreakable;
        else
            return tower == subscriberTower && isBreakable;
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
