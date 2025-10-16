using System;
using UnityEngine;

/// <summary>
/// Represents a single block in the column.
/// Handles material assignment, break logic, and returning to pool.
/// </summary>
public class Block : MonoBehaviour
{
    [SerializeField] private MeshRenderer meshRenderer; // Reference to the block's mesh renderer

    private FeedingBlockInfo _assignedinfo;                  // Info assigned to this block
    private Action<FeedingBlockInfo> _onBlockBreakRef;       // Callback when block breaks


    /// <summary>
    /// Set up the block with material, info, and break callback.
    /// </summary>
    /// <param name="colorMaterial">Material to assign</param>
    /// <param name="assignedInfo">Block info</param>
    /// <param name="onBlockBreak">Callback when block breaks</param>
    public void SetBlockConfig(Material colorMaterial, FeedingBlockInfo assignedInfo, Action<FeedingBlockInfo> onBlockBreak)
    {
        meshRenderer.sharedMaterial = colorMaterial;
        _assignedinfo = assignedInfo;
        _onBlockBreakRef = onBlockBreak;
        gameObject.SetActive(true);
        done = true;
    }

    /// <summary>
    /// Simulates block breaking (for testing or editor use).
    /// Invokes break callback and returns block to pool.
    /// </summary>
    private void AnimateBreakingBlock()
    {
        // TODO: Animate block breaking
        _onBlockBreakRef?.Invoke(_assignedinfo);
        GoBackToPool();
    }

#region Test code
    public bool destroyed = false;
    bool done = true;
    private void Update()
    {
        if(destroyed && done)
        {
            done = false;
            destroyed = false;
            AnimateBreakingBlock();
        }
    }
#endregion

    /// <summary>
    /// Resets and returns this block back to the pool.
    /// </summary>
    public void GoBackToPool()
    {
        ResetBlock();
        BlockPool.Instance.ReturnBlock(this);
    }

    private void OnTriggerEnter(Collider other)
    {
        // TODO: Implement trigger logic if needed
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
