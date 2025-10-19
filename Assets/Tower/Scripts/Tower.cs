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
    [SerializeField] private ParticleSystem shootSmoke;
    [Header("Stats")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 180f;
    public float shootRate = 3f;
    public float merge3Yoffset = 0.9f;
    public BlockColor targetBlockColor { get; private set; } = BlockColor.Unassigned;
    public Vector3 shootingPosition { get; private set; } = Vector3.zero;

    public int ballCount { get; private set; } = 0;
    private TowerState currentState = TowerState.InLine;
    private Animator _animator;
    private int columnIndex, posIndex = 0;
    private BlockColorMaterialPair currentMaterialPair;
    private void Start()
    {
        _animator = GetComponent<Animator>();
        clickBox.onTowerClick += OnClick;
    }
    public void Merge3Towers(Vector3 mergePosition, bool resetAfterMerge, int newBallCount)
    {
        //if (shootPoll != null)
        //{
        //    StopCoroutine(shootPoll);
        //    shootPoll = null;
        //}
        //currentState = TowerState.InLine;
        //StartCoroutine(IEMergeSequence(mergePosition, resetAfterMerge, newBallCount));
    }
    private IEnumerator IEMergeSequence(Vector3 mergePosition, bool resetAfterMerge, int newBallCount)
    {
        yield return null;
        DOTween.Kill(gameObject, false);
        yield return new WaitForSeconds(0.1f);
        DOTween.Kill(gameObject, false);
        transform.rotation = Quaternion.identity;
        Debug.Log($"{gameObject.name} rotation reset : " + transform.rotation);
        yield return new WaitForSeconds(0.1f);
        Debug.Log($"{gameObject.name} rotation after 1 frame : " + transform.rotation);
        yield return null;
        mergePosition.y += merge3Yoffset; //merging offset y
        Sequence mergeSeq = DOTween.Sequence().SetTarget(gameObject);
        mergeSeq.Append(transform.DOMoveY(transform.position.y + merge3Yoffset, 0.6f))
                .Append(transform.DOMove(mergePosition, 0.8f))
                .OnComplete(() =>
                {
                    if (resetAfterMerge)
                    {
                        TowerContoller.Instance.FreeupShooterLine(this, shootingPosition);
                        TowerContoller.Instance.ReturnTowerToPool(this);
                        ResetTower();
                    }
                    else
                    {
                        currentState = TowerState.Selected;
                        ballCount = newBallCount;
                        ballCountText.text = ballCount.ToString();
                        MoveToNewIndex(posIndex, shootingPosition);
                    }
                });
    }
    public void SetupTower(BlockColorMaterialPair assignedMat, TowerState initState, int columnIndex, int posIndex, TowerInfo towerInfo)
    {
        currentMaterialPair = assignedMat;
        meshRenderer.sharedMaterial = assignedMat.material;
        currentState = initState;
        ballCountText.text = towerInfo.ballCount.ToString();
        if (currentState.Equals(TowerState.Ready))
        {
            meshRenderer.sharedMaterial = currentMaterialPair.outlineMaterial;
            shootPoll = StartCoroutine(IESuttleWave());
        }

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

        ////Calculating Look point far ahead that target position,
        ////otherwise, in Merge3block, the Look position would be directly below it.
        //Vector3 lookAtPosition = position + 100 * transform.forward;
        Sequence moveSeq = DOTween.Sequence().SetTarget(gameObject);
        if (newPosIndex != posIndex)
        {
            moveSeq.Join(transform.DOLookAt(position, 0.3f).SetEase(Ease.Linear))
                .onComplete += () => transform.LookAt(transform.position + Vector3.forward);
        }
        moveSeq.Join(transform.DOMove(position, tweenTime).SetEase(Ease.Linear))
                .onComplete += () => onComplete?.Invoke();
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
                StartCoroutine(IESuttleWave());
            }
            else if (newPosIndex == 0 && currentState.Equals(TowerState.Selected))
            {
                currentState = TowerState.Active;
                shootingPosition = position;
                //Start polling Coroutine to find target and shoot
                shootPoll = StartCoroutine(ShootingPoll());
                //start shooting
            }
        };
        Move(newPosIndex, position, afterMovementAction);
        StartCoroutine(IEInvokeSlotLeft());
    }
    private float maxWavePitch = 0.8f;
    public float waveSpeed = 0.1f;
    private IEnumerator IESuttleWave()
    {
        float timeModifier = 0, deltaTime = 0;
        int direction = 1;
        timeModifier = maxWavePitch / 2;
        WaitUntil waitForIdle = new WaitUntil(() => currentState.Equals(TowerState.Ready) || currentState.Equals(TowerState.Polling));
        while (gameObject.activeSelf)
        {
            deltaTime = Time.deltaTime;
            transform.Translate(Vector3.forward * deltaTime * waveSpeed * direction);
            transform.localScale += new Vector3(deltaTime * direction * 0.08f, 0, -direction * deltaTime * 0.15f);
            timeModifier += deltaTime;
            yield return null;
            if (timeModifier > maxWavePitch)
            {
                timeModifier = 0;
                direction *= -1;
            }
            if (!currentState.Equals(TowerState.Ready) || currentState.Equals(TowerState.Polling))
                yield return waitForIdle;
        }
    }
    private IEnumerator IEInvokeSlotLeft()
    {
        yield return new WaitForSeconds(0.1f);
        TowerContoller.Instance.WaitingSlotLeft(columnIndex, posIndex);
    }

    private Queue<Block> targetPoints = new Queue<Block>();
    public LayerMask targetLayer;
    public float scanRange = 5f;
    private Coroutine shootPoll = null;
    private IEnumerator ShootingPoll()
    {
        var cooldown = new WaitForSeconds(1f / shootRate);
        while (ballCount > 0)
        {
            FindTarget();
            TowerContoller.Instance.UpdateShootLineTowerState(this, currentState);
            while (targetPoints.Count > 0 && ballCount > 0)
            {
                if (ShootBall())
                {
                    Debug.Log($"{gameObject.name}Shoot 1if T", gameObject);
                    if (targetPoints.Count <= 0)
                    {
                        Debug.Log($"{gameObject.name}Shoot 2if T", gameObject);

                        FindTarget();
                        if (targetPoints.Count <= 0)
                        {
                            Debug.Log($"{gameObject.name}Shoot 3if T", gameObject);

                            transform.DORotate(Vector3.zero, 0.8f / shootRate).SetTarget(gameObject);
                        }
                        else
                            yield return cooldown;
                    }
                    else
                        yield return cooldown;
                }
                else
                    transform.DORotate(Vector3.zero, 0.8f / shootRate).SetTarget(gameObject);

                Debug.Log($"{gameObject.name}Shooting Poll in main Loop: {targetPoints.Count > 0}", gameObject);

            }
            Debug.Log($"{gameObject.name}Shooting Poll in main Loop", gameObject);
            yield return cooldown;
        }
        RunAwayAndPool();
        shootPoll = null;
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
        bool hasValidTarget = false;
        for (int i = 0; i < count; i++)
        {
            targetPoints.Enqueue(validTargets[i].target);
            hasValidTarget = hasValidTarget || validTargets[i].target.IsBreakable;
        }

        if (hasValidTarget)
            currentState = TowerState.Active;
        else
            currentState = TowerState.Polling;

        Debug.Log($"{gameObject.name}Find Target", gameObject);
    }
    public float recoil = 0.05f;
    private bool ShootBall()
    {
        //Shoot logic
        while (targetPoints.Count > 0)
        {
            Block targetBlock = targetPoints.Dequeue();
            if (targetBlock.CanBreakByTower(this))
            {
                targetBlock.IsTargetedBy(this);
                Debug.Log($"{gameObject.name}Shooting just before rotate", gameObject);
                Vector3 rayDirection = (targetBlock.shootTarget.position - shootPoint.position).normalized;
                transform.DOLookAt(transform.position + rayDirection, 0.8f / shootRate)
                    .OnComplete(() =>
                    {
                        Debug.Log($"{gameObject.name}State check : {currentState}", gameObject);

                        if (!currentState.Equals(TowerState.Active))
                            return;

                        Debug.Log($"{gameObject.name}Shooting Now", gameObject);

                        Ball newBall = BallPool.Instance.GetBall();
                        newBall.Shoot(shootPoint.position, targetBlock, targetBlockColor);

                        shootSmoke.Emit(1);
                        //Recoil Animation
                        Vector3 localPos = transform.localPosition;
                        transform.Rotate(new Vector3(-5, 0, 0));
                        transform.localPosition += -recoil * transform.forward;

                        transform.DOLocalMove(localPos, 0.4f / shootRate);
                        ballCount--;
                        ballCountText.text = ballCount.ToString();
                    });
                return true;
            }
            else
            {
                Debug.Log($"{targetBlock.gameObject.name}, target is not breakable", targetBlock.gameObject);
            }
        }
        return false;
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
        Move(-1, selectedRunAwayPos, onCompleteAction);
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
            currentState = TowerState.Selected;
            if (!TowerContoller.Instance.TowerSelected(columnIndex, posIndex))
            {
                //add sound for invalid:: sounds like Pop pop.
                Sequence clickSeq = DOTween.Sequence().SetTarget(gameObject);
                clickSeq.Append(transform.DOScale(1.1f, 0.4f))
                        .Append(transform.DOScale(1, 0.2f));
            }
        }
    }
}