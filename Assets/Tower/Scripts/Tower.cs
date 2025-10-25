using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System;
using Solo.MOST_IN_ONE;
using System.Linq;

namespace HappyLemonGames.Blast
{
    // Manages tower behavior, shooting mechanics, and state transitions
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
        public Vector2Int indexData { get; private set; } = Vector2Int.zero;
        public int ballCount { get; private set; }
        public int ballCountForUI { get; private set; } = 0;
        public bool isLinkedToAnotherTower { get; private set; }
        public TowerState currentState { get; private set; } = TowerState.InLine;


        private int columnIndex = 0;
        private int posIndex = 0;
        private bool isSurpriseColor = false;
        private Animator _animator;
        private BlockColorMaterialPair currentMaterialPair;
        private Block targetBlock;
        private bool isTargetPiggyBlock = false;
        private Coroutine shootPoll = null;
        private bool willResetAfterMerge = false;
        private bool isWaving = false;
        private Vector3 lastTargetPoition = Vector3.zero;
        private float maxWavePitch = 0.8f;
        public float waveSpeed = 0.1f;
        public float merge3Yoffset = 0.9f;
        public float recoil = 0.05f;
        private bool isColumnLocked;
        private Tower partnerTower;

        public List<Block> shotBlocks { get; private set; } = new();

        // Static dictionary for tracking target blocks by color
        public static Dictionary<BlockColor, List<Block>> targetPoints = new()
        {
            {BlockColor.Red,new() },
            {BlockColor.Blue,new() },
            {BlockColor.Green,new() },
            {BlockColor.Yellow,new() },
            {BlockColor.Purple,new() },
            {BlockColor.Pink,new() },
            {BlockColor.Orange,new() },
            {BlockColor.Pig,new() },
        };

        // Adds block to targeting system for specific color
        public static void AddNewBlockIntoTarget(BlockColor color, Block block)
        {
            if (!targetPoints.ContainsKey(color))
                targetPoints.Add(color, new List<Block>());

            if (!targetPoints[color].Contains(block))
                targetPoints[color].Add(block);
        }

        // Initializes tower components and event subscriptions
        private void Start()
        {
            _animator = GetComponent<Animator>();
            clickBox.onTowerClick += OnClick;
            TrayDataController.onBlockBroken += VerifyBlockBreak;
            TrayDataController.onGameWon += RunAwayIfActive;
        }

        private void OnDestroy()
        {
            TrayDataController.onBlockBroken -= VerifyBlockBreak;
            TrayDataController.onGameWon -= RunAwayIfActive;
        }

        // Configures tower with initial settings and materials
        public void SetupTower(int id, BlockColorMaterialPair assignedMat, TowerState initState, int columnIndex, int posIndex, TowerInfo towerInfo)
        {
            towerId = id;
            currentMaterialPair = assignedMat;
            currentState = initState;
            willResetAfterMerge = false;

            isSurpriseColor = towerInfo.isSurpriseColor;
            targetBlockColor = towerInfo.towerColor;
            ballCount = towerInfo.ballCount;
            ballCountForUI = ballCount;
            ballCountText.text = ballCountForUI.ToString();

            if (currentState.Equals(TowerState.Ready))
            {
                meshRenderer.sharedMaterial = currentMaterialPair.outlineMaterial;
                StartCoroutine(IESuttleWave());
            }
            else
            {
                meshRenderer.sharedMaterial = assignedMat.material;
            }

            isWaitingForPartner = false;
            isLinkedToAnotherTower = false;
            canRunAwayWithPartner = false;
            surpriseColorCoverUp.SetActive(isSurpriseColor);
            indexData = new Vector2Int(posIndex - 1, columnIndex);
            this.columnIndex = columnIndex;
            this.posIndex = posIndex;
            shotBlocks = new();
        }

        // Merges three towers with visual animation and state updates
        public void Merge3Towers(Vector3 mergePosition, bool resetAfterMerge, int newBallCount, int newBallCountForUI, List<Block> shotBlocks = null)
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

            if (!resetAfterMerge)
                this.shotBlocks.AddRange(shotBlocks);

            StartCoroutine(IEMergeBlocks(mergePosition, newBallCount, newBallCountForUI));
        }

        // Handles merge animation and state transition
        private IEnumerator IEMergeBlocks(Vector3 mergePosition, int newBallCount, int newBallCoutForUI)
        {
            mergePosition.y += merge3Yoffset;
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
                ballCountForUI = newBallCount;
                ballCountText.text = ballCountForUI.ToString();

                if (shootPoll == null)
                    shootPoll = StartCoroutine(IEShootingPoll());
            }
        }

        public void RePositionTo(Vector3 position)
        {
            StartCoroutine(IERePositionSeq(position));
        }
        private IEnumerator IERePositionSeq(Vector3 newPosition)
        {
            shootingPosition = newPosition;
            _animator.SetBool("walking", true);
            float tweenTime = Vector3.Distance(transform.position, newPosition) / moveSpeed;
            transform.DOMove(newPosition, tweenTime).SetEase(Ease.Linear);
            yield return new WaitForSeconds(tweenTime);
            _animator.SetBool("walking", false);
        }

        // Moves tower to new position with animation
        private IEnumerator IEMove(int newPosIndex, Vector3 position, Action<int> onComplete)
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
            {
                meshRenderer.sharedMaterial = currentMaterialPair.material;
                UpdateLinkMaterial();
            }

            transform.LookAt(transform.position + Vector3.forward);

            onComplete?.Invoke(newPosIndex);
        }

        // Smoothly rotates tower to look at target position
        IEnumerator LookAtOverTime(Transform targetTransform, Vector3 lookAtPosition, float duration)
        {
            Quaternion startRotation = targetTransform.rotation;
            Quaternion targetRotation = Quaternion.LookRotation(lookAtPosition - targetTransform.position);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                targetTransform.rotation = Quaternion.Slerp(startRotation, targetRotation, t);
                yield return null;
            }

            targetTransform.rotation = targetRotation;
        }

        // Moves tower to new grid position and updates state
        public void MoveToNewIndex(int newPosIndex, Vector3 position)
        {
            if (newPosIndex == 0)
                shootingPosition = position;

            Action<int> afterMovementAction = (newPosIndex) =>
            {
                posIndex = newPosIndex;
                _animator.SetBool("walking", false);

                if (newPosIndex == 1 && currentState.Equals(TowerState.InLine))
                {
                    if (isSurpriseColor) surpriseColorCoverUp.SetActive(false);
                    currentState = TowerState.Ready;
                    meshRenderer.sharedMaterial = currentMaterialPair.outlineMaterial;
                    UpdateLinkMaterial();

                    StartCoroutine(IESuttleWave());
                }
                else if (newPosIndex == 0 && currentState.Equals(TowerState.Selected))
                {
                    currentState = TowerState.Active;
                    TowerContoller.Instance.AddShootLineTowerState(this);
                    UpdateLinkMaterial();
                    if (shootPoll == null)
                        shootPoll = StartCoroutine(IEShootingPoll());
                }
            };
            StartCoroutine(IEMove(newPosIndex, position, afterMovementAction));
        }

        // Creates waving animation for ready state towers
        private IEnumerator IESuttleWave()
        {
            float timeModifier = 0, deltaTime = 0;
            int direction = 1;
            timeModifier = maxWavePitch / 2f;
            WaitUntil waitForIdle = new WaitUntil(() => !willResetAfterMerge
                    && (currentState.Equals(TowerState.Ready) || currentState.Equals(TowerState.Polling)));
            isWaving = true;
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
                {
                    isWaving = false;
                    yield return waitForIdle;
                    isWaving = true;
                }
            }
        }

        // Main shooting loop for active towers
        private IEnumerator IEShootingPoll()
        {
            lastTargetPoition = transform.position;
            float cooldownTime = 1 / shootRate;
            var cooldown = new WaitForSeconds(cooldownTime);
            var cooldownOnAnalyze = new WaitForSeconds(cooldownTime / 5);
            FindTarget();
            while (ballCount > 0)
            {
                while ((targetPoints[targetBlockColor].Count > 0 || targetPoints[BlockColor.Pig].Count > 0)
                    && ballCount > 0)
                {
                    if (shotBlocks.Count > 0)
                        AnalyzeShotBlocks();

                    if (shotBlocks.Count >= ballCount)
                    {
                        yield return cooldownOnAnalyze;
                    }
                    else if (FindTarget())
                    {
                        yield return IEShootBall(cooldownTime);
                    }
                    else
                    {
                        int retries = 0;
                        while (!FindTarget() && retries < 4)
                        {
                            yield return StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, cooldownTime));
                            lastTargetPoition.x *= -1;
                            retries++;
                        }

                        if (retries >= 4)
                        {
                            // No valid target found after multiple rotations, break out of the inner loop
                            break;
                        }

                        // If target found during retries, shoot immediately
                        if (FindTarget())
                        {
                            yield return IEShootBall(cooldownTime);
                        }
                    }
                }
                if (ballCount > 0)
                {
                    targetBlock = null;
                    currentState = TowerState.Polling;
                    TowerContoller.Instance.CheckMergeByColor(targetBlockColor);
                    yield return StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, cooldownTime));
                    lastTargetPoition.x *= -1;
                    yield return cooldown;
                }
            }

            shootPoll = null;
            if (isLinkedToAnotherTower)
            {
                canRunAwayWithPartner = true;
                if (partnerTower.canRunAwayWithPartner)
                {
                    RunAwayAndPool();
                    partnerTower.RunAwayWithPartner();
                }
                else
                {
                    targetBlock = null;
                    currentState = TowerState.Polling;
                    yield return StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, cooldownTime));
                }
            }
            else
            {
                RunAwayAndPool();
            }
        }

        // Finds valid target block for shooting
        private bool FindTarget()
        {
            if (willResetAfterMerge)
                return false;

            if (targetPoints[targetBlockColor].Count <= 0 && targetPoints[BlockColor.Pig].Count <= 0)
            {
                targetBlock = null;
                currentState = TowerState.Polling;
            }
            else
            {
                List<Block> targetBlockSortedList = new List<Block>();
                bool canRemoveElementRightAway = false;
                isTargetPiggyBlock = false;
                if (targetPoints[BlockColor.Pig].Count > 0)
                {
                    targetBlock = null;
                    int i = 0;
                    while (i < targetPoints[BlockColor.Pig].Count)
                    {
                        var block = targetPoints[BlockColor.Pig][i];
                        if (block == null)
                        {
                            targetPoints[BlockColor.Pig].RemoveAt(i);
                            continue;
                        }
                        else if (block.IsBreakable && block.gameObject.activeSelf)
                        {
                            targetBlockSortedList.Add(block);
                            isTargetPiggyBlock = true;
                            canRemoveElementRightAway = false;
                            break;
                        }
                        i++;
                    }
                    if (i >= targetPoints[BlockColor.Pig].Count)
                    {
                        isTargetPiggyBlock = false;
                    }

                }
                else if (!isTargetPiggyBlock)
                {
                    targetBlockSortedList = targetPoints[targetBlockColor].Where(block => block.IsBreakable && block != null && block.gameObject.activeSelf)
                        .OrderBy(block =>
                        {
                            return Vector3.SqrMagnitude(block.transform.position - lastTargetPoition);
                        }).Take(1).ToList();
                    isTargetPiggyBlock = false;
                    canRemoveElementRightAway = true;
                }

                if (targetBlock != null)
                {
                    lastTargetPoition = targetBlock.transform.position;
                    currentState = TowerState.Active;
                }
                else if (targetBlockSortedList.Count > 0)
                {
                    targetBlock = targetBlockSortedList[0];

                    if (canRemoveElementRightAway)
                        targetPoints[targetBlockColor].Remove(targetBlock);

                    if (!(targetBlock.BlockColor.Equals(targetBlockColor) || targetBlock.BlockColor.Equals(BlockColor.Pig)))
                    {
                        targetBlock = null;
                        FindTarget();
                    }
                    else
                    {
                        lastTargetPoition = targetBlock.transform.position;
                        currentState = TowerState.Active;
                    }
                }
                else
                {
                    targetBlock = null;
                    currentState = TowerState.Polling;
                }
            }
            TowerContoller.Instance.CheckMergeByColor(targetBlockColor);
            return currentState == TowerState.Active;
        }

        // Shoots ball at target with visual effects
        private IEnumerator IEShootBall(float cooldownTime)
        {
            targetBlock.MarkTarget();
            Vector3 lookAtPos = targetBlock.transform.position;
            lookAtPos.y = transform.position.y;

            yield return StartCoroutine(LookAtOverTime(transform, lookAtPos, cooldownTime * 0.55f));

            Ball newBall = BallPool.Instance.GetBall();
            newBall.Shoot(shootPoint.position, targetBlock, targetBlockColor);

            shootSmoke.Emit(1);
            transform.Rotate(new Vector3(-5, 0, 0));
            transform.localPosition += -recoil * transform.forward;
            transform.DOMove(shootingPosition, cooldownTime * 0.25f);

            if (!(shotBlocks.Contains(targetBlock) || isTargetPiggyBlock))
            {
                ballCountForUI--;
                ballCountForUI = Mathf.Clamp(ballCountForUI, 0, 200);
                ballCountText.text = ballCountForUI.ToString();
                shotBlocks.Add(targetBlock);
            }

            targetBlock = null;
            yield return new WaitForSeconds(cooldownTime * 0.45f);
        }

        // Analyzes and cleans up shot blocks list
        private void AnalyzeShotBlocks()
        {
            if (shotBlocks.Count > 0)
            {
                for (int i = 0; i < shotBlocks.Count;)
                {
                    Block peekBlock = shotBlocks[i];
                    if (!(peekBlock.gameObject.activeSelf && peekBlock.BlockColor.Equals(targetBlockColor)))
                        shotBlocks.Remove(peekBlock);
                    else
                        i++;
                }
            }

            if (shotBlocks.Count == 0)
            {
                ballCountForUI = ballCount;
                ballCountText.text = ballCountForUI.ToString();
            }
        }

        // Verifies block break and updates tower state
        private void VerifyBlockBreak(Block brokenBlock)
        {
            if (shotBlocks.Contains(brokenBlock))
            {
                ballCount--;
                shotBlocks.Remove(brokenBlock);
            }

            if (brokenBlock.BlockColor.Equals(targetBlockColor) && currentState.Equals(TowerState.Active) && ballCountForUI > 0)
            {
                if (!isWaving)
                {
                    if (shootPoll == null)
                    {
                        shootPoll = StartCoroutine(IEShootingPoll());
                    }
                }
            }
        }

        private bool isWaitingForPartner = false;
        private Vector3 linkedPartnerWaitingPos = Vector3.zero;
        private Transform link;
        public int linkSubdivisionCount = 5;
        public bool isPartnerSelected = false;
        public bool canRunAwayWithPartner { get; private set; } = false;

        public void WaitForPartnerTower(Vector3 partnerWaitingPosition, bool isColumnLocked)
        {
            isWaitingForPartner = true;
            isLinkedToAnotherTower = true;
            linkedPartnerWaitingPos = partnerWaitingPosition;
            this.isColumnLocked = isColumnLocked;

            link = LinkPool.Instance.GetNewLine();
            UpdateLinkMaterial();
        }
        public void LinkTower(Tower partnerTower, bool isColumnLocked)
        {
            this.partnerTower = partnerTower;
            if (!isWaitingForPartner)
            {
                isLinkedToAnotherTower = true;
                this.isColumnLocked = isColumnLocked;
                link = LinkPool.Instance.GetNewLine();
                UpdateLinkMaterial();
            }
            else
                isWaitingForPartner = false;
        }
        private void UpdateLinkMaterial()
        {
            if (!isLinkedToAnotherTower)
                return;
            if (currentState.Equals(TowerState.Ready))
            {
                link.GetComponent<MeshRenderer>().sharedMaterial = currentMaterialPair.outlineMaterial;
            }
            else
            {
                link.GetComponent<MeshRenderer>().sharedMaterial = currentMaterialPair.material;
            }
        }
        public void AlignLinkBetweenPoints(Vector3 startPoint, Vector3 endPoint, float thickness = 1f)
        {
            startPoint.y = 0.8f;
            endPoint.y = 0.8f;
            // Position
            Vector3 direction = endPoint - startPoint;
            link.position = startPoint;

            // Rotation
            link.rotation = Quaternion.FromToRotation(Vector3.up, direction);

            // Scale (Unity default cylinder height = 2 units)
            float length = direction.magnitude;
            link.localScale = new Vector3(thickness, length, thickness);
        }
        public void SelectedWithPartner()
        {
            currentState = TowerState.Selected;
        }

        private void Update()
        {
            if (isLinkedToAnotherTower)
            {
                if (isWaitingForPartner)
                    AlignLinkBetweenPoints(transform.position, linkedPartnerWaitingPos);
                else
                    AlignLinkBetweenPoints(transform.position, partnerTower.transform.position);
            }
        }
        // Handles tower cleanup when game is won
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
        public void RunAwayWithPartner()
        {
            TowerContoller.Instance.FreeupShooterLine(this);
            Action<int> onCompleteAction = (int newPosIndex) =>
            {
                TowerContoller.Instance.ReturnTowerToPool(this);
                ResetTower();
            };
            Vector3 leftRunAwayPos = TowerContoller.Instance.atLeft.position;
            float distanceToleft = Vector3.Distance(partnerTower.transform.position, leftRunAwayPos);
            Vector3 rightRunAwayPos = TowerContoller.Instance.atRight.position;
            float distanceToRight = Vector3.Distance(partnerTower.transform.position, rightRunAwayPos);
            Vector3 selectedRunAwayPos = distanceToRight < distanceToleft ? rightRunAwayPos : leftRunAwayPos;
            StartCoroutine(IEMove(-1, selectedRunAwayPos, onCompleteAction));
        }
        // Moves tower off-screen and returns to pool
        private void RunAwayAndPool()
        {
            TowerContoller.Instance.FreeupShooterLine(this);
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
            StartCoroutine(IEMove(-1, selectedRunAwayPos, onCompleteAction));
        }

        // Resets tower to default state for pooling
        private void ResetTower()
        {
            if (isLinkedToAnotherTower)
                LinkPool.Instance.ReturnLink(link);

            currentMaterialPair = null;
            shootPoll = null;
            currentState = TowerState.InLine;
            columnIndex = 0;
            posIndex = 0;
            targetBlockColor = BlockColor.Unassigned;
            ballCount = 0;
            ballCountForUI = 0;
            willResetAfterMerge = false;
            isWaitingForPartner = false;
            isLinkedToAnotherTower = false;
            transform.position = new Vector3(0, 0, -20);
            gameObject.SetActive(false);
        }

        // Handles tower click input for selection
        private void OnClick(PointerEventData eventData)
        {
            if (currentState.Equals(TowerState.Ready))
            {
                AudioManager.Instance.PlaySFX(tapOnSelection);
                if (isLinkedToAnotherTower)
                {
                    if (TowerContoller.Instance.LinkedTowerSelected(isColumnLocked, columnIndex, posIndex))
                    {
                        currentState = TowerState.Selected;
                        return;
                    }
                }
                else if (TowerContoller.Instance.TowerSelected(columnIndex, posIndex))
                {
                    currentState = TowerState.Selected;
                    return;
                }

                //False case common for both
                Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.MediumImpact);
                transform.DOScale(1.1f, 0.4f).OnComplete(() => transform.DOScale(1, 0.2f));
                currentState = TowerState.Ready;
            }
        }
    }
}