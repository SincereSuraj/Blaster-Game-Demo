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
                Debug.Log("tower reached Active state");
                currentState = TowerState.Active;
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

    private Queue<Transform> targetPoints = new Queue<Transform>();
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
    private void FindTarget()
    {
        // Use non-alloc version to reduce GC
        Collider[] overlapResults = new Collider[50]; // Reuse or make class-level
        int numTargets = Physics.OverlapSphereNonAlloc(transform.position, scanRange, overlapResults, targetLayer);

        List<Transform> validTargets = new List<Transform>();
        // Collect valid targets
        for (int i = 0; i < numTargets; i++)
        {
            Block targetBlock = overlapResults[i].GetComponent<Block>();
            if (targetBlock != null && targetBlockColor.Equals(targetBlock.BlockColor))
            {
                validTargets.Add(targetBlock.shootTarget);
            }
        }

        // Sort by distance
        validTargets.Sort((a, b) =>
            Vector3.Distance(shootPoint.position, a.position)
            .CompareTo(Vector3.Distance(shootPoint.position, b.position)));

        int targetsToTake = Mathf.Min(validTargets.Count, ballCount);
        // Enqueue sorted targets directly
        for (int iterator = 0; iterator < targetsToTake; iterator++)
        {
            targetPoints.Enqueue(validTargets[iterator]);
        }
    }
    private void ShootBall()
    {
        //Shoot logic
        while (targetPoints.Count > 0)
        {
            Transform TargetBlock = targetPoints.Dequeue();
            Vector3 rayDirection = (TargetBlock.position - shootPoint.position).normalized;
            if (Physics.Raycast(shootPoint.position, rayDirection, out RaycastHit hit, 5, targetLayer))
            {
                if (TargetBlock == hit.transform.GetComponent<Block>().shootTarget)
                {
                    transform.DOLookAt(transform.position + rayDirection, 0.8f / shootRate).OnComplete(() =>
                    {
                        Ball newBall = BallPool.Instance.GetBall();
                        newBall.Shoot(shootPoint.position, rayDirection, targetBlockColor);
                        ballCount--;
                        ballCountText.text = ballCount.ToString();
                    });
                    return;
                }
            }
        }
    }
    private void RunAwayAndPool()
    {
        Action onCompleteAction = () =>
        {
            TowerContoller.Instance.ReturnTowerToPool(this);
            ResetTower();
        };
        TowerContoller.Instance.FreeupShooterLine(transform.position);
        Move(0, TowerContoller.Instance.towerRunAwayTarget.position, onCompleteAction);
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