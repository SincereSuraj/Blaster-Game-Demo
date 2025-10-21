using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System;
using Solo.MOST_IN_ONE;
using System.Linq;

public class Tower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MeshRenderer meshRenderer;
    [SerializeField] private TMP_Text ballCountText;
    [SerializeField] private Transform shootPoint;
    [SerializeField] private TowerClickMessageForward clickBox;
    [SerializeField] private ParticleSystem shootSmoke;
    [SerializeField] private GameObject surpriseColorCoverUp;

    [Header("Audio Clip")]
    [SerializeField] private AudioClip tapOnSelection;

    [Header("Stats")]
    public float moveSpeed = 5f;
    public float rotationRate = 30f;
    public float shootRate = 3f;
    public int towerId { get; private set; }
    public BlockColor targetBlockColor { get; private set; }
    public Vector3 shootingPosition { get; private set; }
    public int ballCount { get; private set; }

    private bool isSurpriseColor = false;
    private TowerState currentState = TowerState.InLine;
    private Animator _animator;
    private int columnIndex, posIndex = 0;
    private BlockColorMaterialPair currentMaterialPair;

    private static Dictionary<BlockColor, List<Block>> targetPoints = new()
    {
        {BlockColor.Red,new() },
        {BlockColor.Blue,new() },
        {BlockColor.Green,new() },
        {BlockColor.Yellow,new() },
        {BlockColor.Purple,new() },
        {BlockColor.Pink,new() },
        {BlockColor.Orange,new() }
    };
    private Block targetBlock;
    public static void AddNewBlockIntoTarget(BlockColor color, Block block)
    {
        if (!targetPoints.ContainsKey(color))
            targetPoints.Add(color, new List<Block>());

        if (!targetPoints[color].Contains(block))
            targetPoints[color].Add(block);
    }
    private void Start()
    {
        _animator = GetComponent<Animator>();
        clickBox.onTowerClick += OnClick;
        targetPoints =
            new(){
                    {BlockColor.Red,new() },
                    {BlockColor.Blue,new() },
                    {BlockColor.Green,new() },
                    {BlockColor.Yellow,new() },
                    {BlockColor.Purple,new() },
                    {BlockColor.Pink,new() },
                    {BlockColor.Orange,new() }
                };
        TrayDataController.onGameWon += RunAwayIfActive;
    }
    private void OnDestroy()
    {
        TrayDataController.onGameWon -= RunAwayIfActive;
    }
    public void SetupTower(int id, BlockColorMaterialPair assignedMat, TowerState initState, int columnIndex, int posIndex, TowerInfo towerInfo)
    {
        towerId = id;
        currentMaterialPair = assignedMat;
        currentState = initState;
        willResetAfterMerge = false;

        isSurpriseColor = towerInfo.isSurpriseColor;
        targetBlockColor = towerInfo.towerColor;
        ballCount = towerInfo.ballCount;
        ballCountText.text = ballCount.ToString();

        if (currentState.Equals(TowerState.Ready))
        {
            meshRenderer.sharedMaterial = currentMaterialPair.outlineMaterial;
            StartCoroutine(IESuttleWave());
        }
        else
        {
            meshRenderer.sharedMaterial = assignedMat.material;
        }

        surpriseColorCoverUp.SetActive(isSurpriseColor);

        this.columnIndex = columnIndex;
        this.posIndex = posIndex;
        targetBlockColor = towerInfo.towerColor;
        willResetAfterMerge = false;
        returnedBall = 0;
        ballCount = towerInfo.ballCount;
        ballCountText.text = ballCount.ToString();
    }

    //Merge 3
    private Coroutine shootPoll = null;
    public float merge3Yoffset = 0.9f;
    public void Merge3Towers(Vector3 mergePosition, bool resetAfterMerge, int newBallCount)
    {
        currentState = TowerState.InLine;
        if (shootPoll != null)
        {
            StopCoroutine(shootPoll);
            shootPoll = null;
        }
        DOTween.Kill(gameObject);
        transform.rotation = Quaternion.identity;
        willResetAfterMerge = resetAfterMerge;
        StartCoroutine(IEMergeBlocks(mergePosition, newBallCount));
    }

    //exclusively using flat to stop updating towerState to controller
    private bool willResetAfterMerge = false;
    private IEnumerator IEMergeBlocks(Vector3 mergePosition, int newBallCount)
    {
        mergePosition.y += merge3Yoffset; //merging offset y 
        transform.DOMoveY(transform.position.y + merge3Yoffset, 0.3f);
        yield return new WaitForSeconds(0.3f);
        transform.DOMove(mergePosition, 0.2f).SetEase(Ease.InCubic);
        yield return new WaitForSeconds(0.2f);
        if (willResetAfterMerge)
        {
            TowerContoller.Instance.ReturnTowerToPool(this);
            ResetTower();
        }
        else
        {
            transform.DOMove(shootingPosition, 0.15f);
            yield return new WaitForSeconds(0.15f);
            currentState = TowerState.Active;
            ballCount = newBallCount;
            ballCountText.text = ballCount.ToString();

            if (shootPoll == null)
                shootPoll = StartCoroutine(IEShootingPoll());
        }
    }

    public IEnumerator IEMove(int newPosIndex, Vector3 position, Action<int> onComplete)
    {
        _animator.SetBool("walking", true);
        float tweenTime = Vector3.Distance(transform.position, position) / moveSpeed;

        StartCoroutine(LookAtOverTime(transform, position, 0.3f));
        transform.DOMove(position, tweenTime).SetEase(Ease.Linear);

        if (newPosIndex >= 0 && posIndex > newPosIndex)
        {
            yield return new WaitForSeconds(0.05f);
            TowerContoller.Instance.WaitingSlotLeft(columnIndex, posIndex);
        }

        yield return new WaitForSeconds(tweenTime);
        if (newPosIndex == 0)
            meshRenderer.sharedMaterial = currentMaterialPair.material;

        transform.LookAt(transform.position + Vector3.forward);
        onComplete?.Invoke(newPosIndex);

    }
    IEnumerator LookAtOverTime(Transform targetTransform, Vector3 lookAtPosition, float duration)
    {
        Quaternion startRotation = targetTransform.rotation;
        Quaternion targetRotation = Quaternion.LookRotation(lookAtPosition - targetTransform.position);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration; // Linear ease
            targetTransform.rotation = Quaternion.Slerp(startRotation, targetRotation, t);
            yield return null;
        }

        targetTransform.rotation = targetRotation; // ensure exact finish
    }

    public void MoveToNewIndex(int newPosIndex, Vector3 position)
    {
        if (newPosIndex == 0)
            shootingPosition = position;

        Action<int> afterMovementAction = (newPosIndex) =>
        {
            posIndex = newPosIndex;
            _animator.SetBool("walking", false);
            //check if can be selected or start shooting
            if (newPosIndex == 1 && currentState.Equals(TowerState.InLine))
            {
                if (isSurpriseColor) surpriseColorCoverUp.SetActive(false);
                currentState = TowerState.Ready;
                meshRenderer.sharedMaterial = currentMaterialPair.outlineMaterial;
                StartCoroutine(IESuttleWave());
            }
            else if (newPosIndex == 0 && currentState.Equals(TowerState.Selected))
            {
                currentState = TowerState.Active;
                TowerContoller.Instance.UpdateShootLineTowerState(towerId, this);

                //Start polling Coroutine to find target and shoot
                if (shootPoll == null)
                    shootPoll = StartCoroutine(IEShootingPoll());
            }
        };
        StartCoroutine(IEMove(newPosIndex, position, afterMovementAction));

    }
    private float maxWavePitch = 0.8f;
    public float waveSpeed = 0.1f;
    private IEnumerator IESuttleWave()
    {
        float timeModifier = 0, deltaTime = 0;
        int direction = 1;
        timeModifier = maxWavePitch / 2f;
        WaitUntil waitForIdle = new WaitUntil(() => !willResetAfterMerge
                && (currentState.Equals(TowerState.Ready) || currentState.Equals(TowerState.Polling)));
        while (!currentState.Equals(TowerState.InLine))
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
            if (willResetAfterMerge || !(currentState.Equals(TowerState.Ready) || currentState.Equals(TowerState.Polling)))
                yield return waitForIdle;
        }
    }

    private Vector3 lastTargetPoition = Vector3.zero;
    private IEnumerator IEShootingPoll()
    {
        lastTargetPoition = transform.position;
        float cooldownTime = 1 / shootRate;
        var cooldown = new WaitForSeconds(cooldownTime);
        FindTarget();
        while (ballCount > 0)
        {
            while (targetPoints[targetBlockColor].Count > 0 && ballCount > 0)
            {
                if (FindTarget())
                {
                    yield return IEShootBall(cooldownTime);
                }
                else
                {
                    yield return StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, cooldownTime));
                    lastTargetPoition.x *= -1;
                }
                yield return null;
            }
            if (ballCount > 0)
            {
                yield return StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, cooldownTime));
                lastTargetPoition.x *= -1;
                yield return cooldown;
            }
        }
        RunAwayAndPool();
    }
    private bool FindTarget()
    {
        if (willResetAfterMerge)
            return false;

        if (targetPoints[targetBlockColor].Count <= 0)
        {
            targetBlock = null;
            currentState = TowerState.Polling;
        }
        else
        {
            var targetBlockSortedList = targetPoints[targetBlockColor].Where(block => block.IsBreakable && block != null && block.gameObject.activeSelf)
                .OrderBy(block =>
                {
                    return Vector3.SqrMagnitude(block.transform.position - lastTargetPoition);
                }).Take(1).ToList();

            if (targetBlockSortedList.Count > 0)
            {
                targetBlock = targetBlockSortedList[0];
                targetPoints[targetBlockColor].Remove(targetBlock);
                lastTargetPoition = targetBlock.transform.position;
                currentState = TowerState.Active;
            }
            else if (targetBlock != null)
            {
                lastTargetPoition = targetBlock.transform.position;
                currentState = TowerState.Active;
            }
            else
            {
                //go to rotate and look idle
                targetBlock = null;
                currentState = TowerState.Polling;
            }
        }
        TowerContoller.Instance.UpdateShootLineTowerState(towerId, this);

        return currentState == TowerState.Active;
    }
    public float recoil = 0.05f;
    private IEnumerator IEShootBall(float cooldownTime)
    {
        targetBlock.MarkTarget();
        Vector3 lookAtPos = targetBlock.transform.position;
        lookAtPos.y = transform.position.y;

        yield return StartCoroutine(LookAtOverTime(transform, lookAtPos, cooldownTime * 0.55f));

        if (willResetAfterMerge)
            yield break;

        Ball newBall = BallPool.Instance.GetBall();
        newBall.Shoot(shootPoint.position, targetBlock, this);

        //Recoil Animation
        shootSmoke.Emit(1);
        transform.Rotate(new Vector3(-5, 0, 0));
        transform.localPosition += -recoil * transform.forward;
        transform.DOMove(shootingPosition, cooldownTime * 0.25f);
        targetBlock = null;
        ballCount--;
        ballCountText.text = ballCount.ToString();
        yield return new WaitForSeconds(cooldownTime * 0.45f);  // handle extra time to make equal to cooldown time.
    }
    int returnedBall = 0;
    public void TakeBackUnUsedBall()
    {
        returnedBall++;
        ballCount++;
        ballCountText.text = ballCount.ToString();
        Debug.LogWarning("Ball Returned because invalid Block, Returned Ball count : " + returnedBall);
    }
    private void RunAwayIfActive(int _)
    {
        if (ballCount > 0)
        {
            if (shootPoll != null)
            {
                StopCoroutine(shootPoll);
                shootPoll = null;
            }
            ballCountText.text = 0.ToString();
            RunAwayAndPool();
        }
    }
    private void RunAwayAndPool()
    {
        TowerContoller.Instance.FreeupShooterLine(towerId, this);
        Action<int> onCompleteAction = (int newPosIndex) =>
        {
            TowerContoller.Instance.ReturnTowerToPool(this);
            ResetTower();
        };
        Vector3 leftRunAwayPos = TowerContoller.Instance.atLeft.position;
        float distanceToleft = Vector3.Distance(transform.position, leftRunAwayPos);
        Vector3 rightRunAwayPos = TowerContoller.Instance.atRight.position;
        float distanceToRight = Vector3.Distance(transform.position, rightRunAwayPos);
        Vector3 selectedRunAwayPos = distanceToRight < distanceToleft ? rightRunAwayPos : leftRunAwayPos;
        StartCoroutine(IEMove(-1, selectedRunAwayPos, onCompleteAction));       //using non existing index for resting position
    }
    private void ResetTower()
    {
        currentMaterialPair = null;
        currentState = TowerState.InLine;
        columnIndex = 0;
        posIndex = 0;
        targetBlockColor = BlockColor.Unassigned;
        ballCount = 0;
        willResetAfterMerge = false;
        transform.position = new Vector3(0, 0, -20);
        gameObject.SetActive(false);
    }
    public void OnClick(PointerEventData eventData)
    {
        if (currentState.Equals(TowerState.Ready))
        {
            AudioManager.Instance.PlaySFX(tapOnSelection);
            if (TowerContoller.Instance.TowerSelected(columnIndex, posIndex))
            {
                currentState = TowerState.Selected;
            }
            else
            {
                Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.MediumImpact);
                transform.DOScale(1.1f, 0.4f).OnComplete(() => transform.DOScale(1, 0.2f));
                currentState = TowerState.Ready;
            }
        }
    }
}