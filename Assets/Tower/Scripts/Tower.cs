using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System;

public class Tower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MeshRenderer meshRenderer;
    [SerializeField] private TMP_Text ballCountText;
    [SerializeField] private Transform shootPoint;
    [SerializeField] private TowerClickMessageForward clickBox;

    [Header("Stats")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 180f;
    public float shootRate = 3f;

    private TowerState currentState = TowerState.InLine;
    private Animator _animator;
    private int columnIndex, posIndex = 0;
    private BlockColor targetBlockColor;
    private int ballCount;
    private BlockColorMaterialPair currentMaterialPair;
    private Vector3 shootingPosition;
    private void Start()
    {
        _animator = GetComponent<Animator>();
        clickBox.onTowerClick += OnClick;
    }
    public void SetupTower(BlockColorMaterialPair assignedMat, TowerState initState, int columnIndex, int posIndex, TowerInfo towerInfo)
    {
        currentMaterialPair = assignedMat;
        meshRenderer.sharedMaterial = assignedMat.material;
        currentState = initState;
        ballCountText.text = towerInfo.ballCount.ToString();
        if (currentState.Equals(TowerState.Ready))
            meshRenderer.sharedMaterial = currentMaterialPair.outlineMaterial;

        this.columnIndex = columnIndex;
        this.posIndex = posIndex;
        targetBlockColor = towerInfo.towerColor;
        ballCount = towerInfo.ballCount;
    }

    public void Move(int newPosIndex, Vector3 position, Action onComplete)
    {
        _animator.SetBool("walking", true);
        float tweenTime = Vector3.Distance(transform.position, position) / moveSpeed;

        if (newPosIndex == 0)
        {
            meshRenderer.sharedMaterial = currentMaterialPair.material;
        }

        transform.DOLookAt(position, 0.3f).SetEase(Ease.Linear)
            .OnComplete(() => transform.LookAt(transform.position + Vector3.forward));
        transform.DOMove(position, tweenTime).SetEase(Ease.Linear)
            .OnComplete(() =>
            {
                onComplete?.Invoke();
            });
    }
    public void MoveToNewIndex(int newPosIndex, Vector3 position)
    {
        Action afterMovementAction = () =>
        {
            posIndex = newPosIndex;
            _animator.SetBool("walking", false);
            //check if can be selected or start shooting
            if (newPosIndex == 1 && currentState.Equals(TowerState.InLine))
            {
                currentState = TowerState.Ready;
                meshRenderer.sharedMaterial = currentMaterialPair.outlineMaterial;
            }
            else if (newPosIndex == 0 && currentState.Equals(TowerState.Ready))
            {
                currentState = TowerState.Active;
                shootingPosition = position;
                //Start polling Coroutine to find target and shoot
                StartCoroutine(ShootingPoll());
                //start shooting
            }
        };
        Move(newPosIndex, position, afterMovementAction);
        StartCoroutine(InvokeSlotLeft());
    }

    private IEnumerator InvokeSlotLeft()
    {
        yield return new WaitForSeconds(0.1f);
        TowerContoller.Instance.WaitingSlotLeft(columnIndex, posIndex);
    }

    private Queue<Block> targetPoints = new Queue<Block>();
    public LayerMask targetLayer;
    public float scanRange = 5f;
    private IEnumerator ShootingPoll()
    {
        var cooldown = new WaitForSeconds(1f / shootRate);
        while (ballCount > 0)
        {
            FindTarget();
            while (targetPoints.Count > 0 && ballCount > 0)
            {
                ShootBall();
                yield return cooldown;
            }
            yield return cooldown;
        }
        RunAwayAndPool();
    }
    private static readonly Collider[] overlapResults = new Collider[256]; // Reuse globally (no alloc)
    private void FindTarget()
    {
        //Non-alloc sphere overlap
        int numTargets = Physics.OverlapSphereNonAlloc(transform.position, scanRange, overlapResults, targetLayer);

        var shootPos = shootPoint.position;
        var validTargets = new List<(Block target, float distSqr)>();

        for (int i = 0; i < numTargets; i++)
        {
            Block targetBlock = overlapResults[i].GetComponent<Block>();
            if (targetBlock != null && targetBlockColor.Equals(targetBlock.BlockColor))
            {
                float distSqr = (shootPos - targetBlock.shootTarget.position).magnitude;
                validTargets.Add((targetBlock, distSqr));
            }
        }
        //Sort, ascending order by distance
        validTargets.Sort((a, b) => a.distSqr.CompareTo(b.distSqr));

        //Clear queue and enqueue the nearest targets
        targetPoints.Clear();
        int count = Mathf.Min(ballCount, validTargets.Count);
        for (int i = 0; i < count; i++)
        {
            targetPoints.Enqueue(validTargets[i].target);
        }
        if (targetPoints.Count > 0)
            currentState = TowerState.Active;
        else
            currentState = TowerState.Polling;

        TowerContoller.Instance.UpdateShootLineTowerState(this, currentState);
    }

    private void ShootBall()
    {
        //Shoot logic
        while (targetPoints.Count > 0)
        {
            Block targetBlock = targetPoints.Dequeue();
            if (targetBlock.IsBreakable)
            {
                targetBlock.IsTargeted();
                Vector3 rayDirection = (targetBlock.shootTarget.position - shootPoint.position).normalized;
                transform.DOLookAt(transform.position + rayDirection, 0.8f / shootRate).OnComplete(() =>
                {
                    Ball newBall = BallPool.Instance.GetBall();
                    newBall.Shoot(shootPoint.position, targetBlock, targetBlockColor);
                    ballCount--;
                    ballCountText.text = ballCount.ToString();
                });
                return;
            }
        }
    }
    private void RunAwayAndPool()
    {
        TowerContoller.Instance.FreeupShooterLine(this, shootingPosition);
        Action onCompleteAction = () =>
        {
            TowerContoller.Instance.ReturnTowerToPool(this);
            ResetTower();
        };
        Vector3 leftRunAwayPos = TowerContoller.Instance.atLeft.position;
        float distanceToleft = Vector3.Distance(transform.position, leftRunAwayPos);
        Vector3 rightRunAwayPos = TowerContoller.Instance.atRight.position;
        float distanceToRight = Vector3.Distance(transform.position, rightRunAwayPos);
        Vector3 selectedRunAwayPos = distanceToRight < distanceToleft ? rightRunAwayPos : leftRunAwayPos;
        Move(0, selectedRunAwayPos, onCompleteAction);
    }
    private void ResetTower()
    {
        currentMaterialPair = null;
        currentState = TowerState.InLine;
        columnIndex = 0;
        posIndex = 0;
        targetBlockColor = BlockColor.Unassigned;
        ballCount = 0;
        gameObject.SetActive(false);
    }
    public void OnClick(PointerEventData eventData)
    {
        if (currentState.Equals(TowerState.Ready))
        {
            TowerContoller.Instance.TowerSelected(columnIndex, posIndex);
        }
    }
}