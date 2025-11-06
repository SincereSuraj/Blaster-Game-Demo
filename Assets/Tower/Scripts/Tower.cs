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
        // ===== SERIALIZED REFERENCES =====
        [Header("References")]
        [SerializeField] private MeshRenderer meshRenderer;
        [SerializeField] private TMP_Text ballCountText;
        [SerializeField] private Transform shootPoint;
        [SerializeField] private TowerClickMessageForward clickBox;
        [SerializeField] private ParticleSystem shootSmoke;
        [SerializeField] private GameObject surpriseColorCoverUp;
        [SerializeField] private MeshRenderer blinkerSurface;

        [Header("Audio Clip")]
        [SerializeField] private AudioClip tapOnSelection;

        [Header("Stats")]
        public float moveSpeed = 5f;
        public float shootRate = 3f;
        public float waveSpeed = 0.1f;
        public float merge3Yoffset = 0.9f;
        [Tooltip("Has divisor: 10000")]public float recoil = 5f;
        public int linkSubdivisionCount = 5;

        // ===== PUBLIC PROPERTIES =====
        public int towerId { get; private set; }
        public BlockColor targetBlockColor { get; private set; }
        public Vector3 shootingPosition { get; private set; }
        public Vector2Int indexData { get; private set; } = Vector2Int.zero;
        public int posIndex { get; private set; } = 0;
        public int columnIndex { get; private set; } = 0;
        public int ballCount { get; private set; }
        public int ballCountForUI { get; private set; } = 0;
        public bool isLinkedToAnotherTower { get; private set; }
        public TowerState currentState { get; private set; } = TowerState.InLine;
        public bool isPartnerSelected { get; private set; }
        public bool canRunAwayWithPartner { get; private set; } = false;
        public List<Block> shotBlocks { get; private set; } = new();

        // ===== PRIVATE VARIABLES =====
        private bool isSurpriseColor = false;
        private Animator _animator;
        private BlockColorMaterialPair currentMaterialPair;
        private Block targetBlock;
        private Material whiteColorMat;
        private bool isTargetPiggyBlock = false;
        private Coroutine shootPoll = null;
        private bool willResetAfterMerge = false;
        private bool isWaving = false;
        private Vector3 lastTargetPoition = Vector3.zero;
        private float maxWavePitch = 0.8f;
        private bool isColumnLocked;
        private Tower partnerTower;
        private bool isWaitingForPartner = false;
        private Vector3 linkedPartnerWaitingPos = Vector3.zero;
        private Transform link;

        // ===== STATIC TARGET MANAGEMENT =====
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

        // ===== LIFECYCLE METHODS =====
        private void Start()
        {
            _animator = GetComponent<Animator>();
            clickBox.onTowerClick += OnClick;
            TrayDataController.onBlockBroken += VerifyBlockBreak;
            TrayDataController.onGameWon += RunAwayIfActive;
            whiteColorMat = Instantiate(blinkerSurface.sharedMaterial);
            blinkerSurface.sharedMaterial = whiteColorMat;
        }

        private void OnDestroy()
        {
            Destroy(whiteColorMat);
            TrayDataController.onBlockBroken -= VerifyBlockBreak;
            TrayDataController.onGameWon -= RunAwayIfActive;
        }

        // Update link visualization between connected towers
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

        // ===== INITIALIZATION & SETUP =====

        // Initialize tower with provided configuration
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
            ballCountText.color = new Color(1, 1, 1, 0.2f);

            if (currentState.Equals(TowerState.Ready))
            {
                meshRenderer.sharedMaterial = currentMaterialPair.outlineMaterial;
                ballCountText.color = Color.white;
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
            ballCountText.gameObject.SetActive(!isSurpriseColor);

            indexData = new Vector2Int(posIndex - 1, columnIndex);
            this.columnIndex = columnIndex;
            this.posIndex = posIndex;
            shotBlocks = new();
        }

        // ===== MOVEMENT & POSITIONING =====
        public void RePositionTo(Vector3 position)
        {
            StartCoroutine(IERePositionSeq(position));
        }

        // Move tower to new grid position and update state accordingly
        public void MoveToNewIndex(int newPosIndex, Vector3 position)
        {
            if (newPosIndex == 0)
                shootingPosition = position;

            Action<int> afterMovementAction = (newPosIndex) =>
            {
                posIndex = newPosIndex;
                if (newPosIndex == 1 && currentState.Equals(TowerState.InLine))
                {
                    if (isSurpriseColor)
                    {
                        surpriseColorCoverUp.SetActive(false);
                        ballCountText.gameObject.SetActive(true);
                    }
                    currentState = TowerState.Ready;
                    meshRenderer.sharedMaterial = currentMaterialPair.outlineMaterial;
                    ballCountText.color = Color.white;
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

        // Smoothly reposition tower with walking animation
        private IEnumerator IERePositionSeq(Vector3 newPosition)
        {
            shootingPosition = newPosition;
            _animator.SetBool("walking", true);
            float tweenTime = Vector3.Distance(transform.position, newPosition) / moveSpeed;
            transform.DOMove(newPosition, tweenTime).SetEase(Ease.Linear);
            yield return new WaitForSeconds(tweenTime);
            _animator.SetBool("walking", false);
        }

        // Move tower with rotation and walking animation
        private IEnumerator IEMove(int newPosIndex, Vector3 position, Action<int> onComplete)
        {
            _animator.SetBool("walking", true);
            float tweenTime = Vector3.Distance(transform.position, position) / moveSpeed;

            StartCoroutine(LookAtOverTime(transform, position, 0.3f));
            transform.DOMove(position, tweenTime).SetEase(Ease.Linear);
            if (newPosIndex >= 0 && posIndex > newPosIndex)
            {
                yield return new WaitForSeconds(0.01f);
                TowerContoller.Instance.WaitingSlotLeft(columnIndex, posIndex);
            }

            yield return new WaitForSeconds(tweenTime);
            _animator.SetBool("walking", false);
            if (newPosIndex == 0)
            {
                meshRenderer.sharedMaterial = currentMaterialPair.material;
                UpdateLinkMaterial();
            }

            transform.LookAt(transform.position + Vector3.forward);
            onComplete?.Invoke(newPosIndex);
        }

        // Smoothly rotate transform to look at target position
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

        // ===== SHOOTING SYSTEM =====

        // Main shooting loop - finds targets and shoots until out of balls

        private IEnumerator IEShootingPoll()
        {
            lastTargetPoition = transform.position;
            float cooldownTime = 1f / shootRate;
            var cooldownOnAnalyze = new WaitForSeconds(cooldownTime / 5);
            FindTarget();

            while (ballCount > 0)
            {
                while ((targetPoints[targetBlockColor].Count > 0 || targetPoints[BlockColor.Pig].Count > 0) && ballCount > 0)
                {
                    if (shotBlocks.Count > 0)
                        AnalyzeShotBlocks();

                    if (shotBlocks.Count > 0 && shotBlocks.Count >= ballCount)
                    {
                        // When shot blocks are full, analyze slowly
                        yield return cooldownOnAnalyze;
                    }
                    else if (FindTarget())
                    {
                        yield return IEShootBall(cooldownTime);
                    }
                    else
                    {
                        yield return null;
                    }
                }

                if (ballCount > 0)
                {
                    targetBlock = null;
                    currentState = TowerState.Polling;
                }
                else
                {
                    // Flash effect when all balls are used
                    StartCoroutine(FadeWhiteMaterial(0.4f));
                }

                // Reset to default facing direction between cycles
                yield return StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, cooldownTime));
                lastTargetPoition.x *= -1;
            }

            shootPoll = null;
            HandleShootingCompletion();
        }



        //private IEnumerator IEShootingPoll()
        //{
        //    lastTargetPoition = transform.position;
        //    float cooldownTime = 1 / shootRate;
        //    var cooldown = new WaitForSeconds(cooldownTime);
        //    var cooldownOnAnalyze = new WaitForSeconds(cooldownTime / 5);
        //    FindTarget();

        //    while (ballCount > 0)
        //    {
        //        while ((targetPoints[targetBlockColor].Count > 0 || targetPoints[BlockColor.Pig].Count > 0) && ballCount > 0)
        //        {
        //            if (shotBlocks.Count > 0)
        //                AnalyzeShotBlocks();

        //            if (shotBlocks.Count >= ballCount)
        //            {
        //                yield return cooldownOnAnalyze;
        //            }
        //            else if (FindTarget())
        //            {
        //                yield return IEShootBall(cooldownTime);
        //            }
        //            else
        //            {
        //                int retries = 0;
        //                while (!FindTarget() && retries < 4)
        //                {
        //                    yield return StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, cooldownTime));
        //                    lastTargetPoition.x *= -1;
        //                    retries++;
        //                }

        //                if (retries >= 4) break;
        //                if (FindTarget()) yield return IEShootBall(cooldownTime);
        //            }
        //        }

        //        if (ballCount > 0)
        //        {
        //            targetBlock = null;
        //            currentState = TowerState.Polling;
        //        }
        //        else
        //        {
        //            // later move this white flash to the point where the ball is shot.
        //            StartCoroutine(FadeWhiteMaterial(0.4f));
        //        }
        //        //TowerContoller.Instance.CheckMergeByColor(targetBlockColor);
        //        yield return StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, cooldownTime));
        //        lastTargetPoition.x *= -1;
        //        yield return cooldown;
        //    }
        //    shootPoll = null;
        //    HandleShootingCompletion();
        //}

        // Find valid target block for shooting, prioritizing piggy blocks
        private bool FindTarget()
        {
            if (willResetAfterMerge) return false;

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
                    // Handle piggy block targeting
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
                    if (i >= targetPoints[BlockColor.Pig].Count) isTargetPiggyBlock = false;
                }
                else if (!isTargetPiggyBlock)
                {
                    // Target regular colored blocks, sorted by distance
                    targetBlockSortedList = targetPoints[targetBlockColor].Where(block => block.IsBreakable && block != null && block.gameObject.activeSelf)
                        .OrderBy(block => Vector3.SqrMagnitude(block.transform.position - lastTargetPoition)).Take(1).ToList();
                    isTargetPiggyBlock = false;
                    canRemoveElementRightAway = true;
                }

                if (targetBlock != null)
                {
                    lastTargetPoition = targetBlock.transform.position;
                    lastTargetPoition.y = 0;
                    currentState = TowerState.Active;
                }
                else if (targetBlockSortedList.Count > 0)
                {
                    targetBlock = targetBlockSortedList[0];
                    if (canRemoveElementRightAway)
                    {

                        targetPoints[targetBlockColor].Remove(targetBlock);
                    }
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

        // Shoot a ball at target with visual effects and recoil
        private IEnumerator IEShootBall(float cooldownTime)
        {
            currentState = TowerState.Shooting;
            targetBlock.MarkTarget();
            Vector3 lookAtPos = targetBlock.transform.position;
            lookAtPos.y = transform.position.y;

            yield return StartCoroutine(LookAtOverTime(transform, lookAtPos, cooldownTime * 0.55f));

            Ball newBall = BallPool.Instance.GetBall();
            newBall.Shoot(shootPoint.position, targetBlock, targetBlockColor);
            shootSmoke.Emit(1);
            transform.Rotate(new Vector3(-5, 0, 0));
            transform.localPosition += - recoil * transform.forward * 0.0001f;
            transform.DOMove(shootingPosition, cooldownTime * 0.25f);

            if (!(shotBlocks.Contains(targetBlock) || isTargetPiggyBlock))
            {
                ballCountForUI--;
                ballCountForUI = Mathf.Clamp(ballCountForUI, 0, 200);
                ballCountText.text = ballCountForUI.ToString();
                shotBlocks.Add(targetBlock);
            }
            currentState = TowerState.Active;

            targetBlock = null;
            yield return new WaitForSeconds(cooldownTime * 0.45f);
        }

        // ===== MERGE SYSTEM =====
        // Merge three towers with animation and state updates
        public void Merge3Towers(Vector3 mergePosition, bool resetAfterMerge, int newBallCount, int newBallCountForUI, List<Block> shotBlocks = null)
        {
            StartCoroutine(IEMergeBlocks(mergePosition, resetAfterMerge, newBallCount, newBallCountForUI));
        }

        // Animate tower merging process
        private IEnumerator IEMergeBlocks(Vector3 mergePosition, bool resetAfterMerge, int newBallCount, int newBallCoutForUI)
        {
            float mergeRequestedTime = Time.time;
            yield return new WaitUntil(() => currentState.Equals(TowerState.Active) || currentState.Equals(TowerState.Polling));
            float elapsedTime = Time.time - mergeRequestedTime;

            currentState = TowerState.InLine;
            if (shootPoll != null)
            {
                StopCoroutine(shootPoll);
                shootPoll = null;
            }
            DOTween.Kill(gameObject);
            transform.rotation = Quaternion.identity;
            willResetAfterMerge = resetAfterMerge;
            if (!resetAfterMerge) shotBlocks.AddRange(shotBlocks);


            mergePosition.y += merge3Yoffset;
            elapsedTime = Mathf.Min(elapsedTime, 0.3f); //just to be safe
            transform.DOMoveY(transform.position.y + merge3Yoffset, 0.3f - elapsedTime);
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

                if (shootPoll == null) shootPoll = StartCoroutine(IEShootingPoll());
            }
        }

        // ===== ANIMATION & VISUALS =====
        // Create waving animation for towers in ready state
        private IEnumerator IESuttleWave()
        {
            float timeModifier = 0, deltaTime = 0;
            int direction = 1;
            timeModifier = maxWavePitch / 2f;
            WaitUntil waitForIdle = new WaitUntil(() => !willResetAfterMerge && (currentState.Equals(TowerState.Ready) || currentState.Equals(TowerState.Polling)));
            isWaving = true;

            while (!currentState.Equals(TowerState.InLine))
            {
                deltaTime = Time.deltaTime;
                //transform.Translate(Vector3.forward * deltaTime * waveSpeed * direction);
                //transform.localScale += new Vector3(deltaTime * direction * 0.08f, 0, -direction * deltaTime * 0.15f);
                transform.localScale += new Vector3(0, direction * deltaTime * 0.2f, 0);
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

        // ===== TOWER LINKING SYSTEM =====
        // Set up tower to wait for partner connection
        public void WaitForPartnerTower(Vector3 partnerWaitingPosition, bool isColumnLocked)
        {
            isWaitingForPartner = true;
            isLinkedToAnotherTower = true;
            linkedPartnerWaitingPos = partnerWaitingPosition;
            this.isColumnLocked = isColumnLocked;
            link = LinkPool.Instance.GetNewLine();
            UpdateLinkMaterial();
        }

        // Link this tower with partner tower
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
            else isWaitingForPartner = false;
        }

        // Position and scale link visualization between two points
        public void AlignLinkBetweenPoints(Vector3 startPoint, Vector3 endPoint, float thickness = 1f)
        {
            startPoint.y = 0.8f;
            endPoint.y = 0.8f;
            Vector3 direction = endPoint - startPoint;
            link.position = startPoint;
            link.rotation = Quaternion.FromToRotation(Vector3.up, direction);
            float length = direction.magnitude;
            link.localScale = new Vector3(thickness, length, thickness);
        }

        // Mark tower as selected when partner is selected
        public void SelectedWithPartner()
        {
            currentState = TowerState.Selected;
        }

        // Update link visual material based on tower state
        private void UpdateLinkMaterial()
        {
            if (!isLinkedToAnotherTower) return;

            if (currentState.Equals(TowerState.Ready))
                link.GetComponent<MeshRenderer>().sharedMaterial = currentMaterialPair.outlineMaterial;
            else
                link.GetComponent<MeshRenderer>().sharedMaterial = currentMaterialPair.material;
        }

        // ===== CLEANUP & RESET =====

        // Clean up tower when game is won
        private void RunAwayIfActive(int _)
        {
            if (gameObject.activeSelf)
            {
                if (shootPoll != null)
                {
                    StopCoroutine(shootPoll);
                    shootPoll = null;
                }
                ballCountText.text = 0.ToString();

                HandleShootingCompletion();
            }
        }

        // Coordinate exit with linked partner tower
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
            StartCoroutine(IERunAway(selectedRunAwayPos));
        }

        // Move tower off-screen and return to object pool
        private void RunAwayAndPool()
        {
            TowerContoller.Instance.FreeupShooterLine(this);

            Vector3 leftRunAwayPos = TowerContoller.Instance.atLeft.position;
            float distanceToleft = Vector3.Distance(transform.position, leftRunAwayPos);
            Vector3 rightRunAwayPos = TowerContoller.Instance.atRight.position;
            float distanceToRight = Vector3.Distance(transform.position, rightRunAwayPos);
            Vector3 selectedRunAwayPos = distanceToRight < distanceToleft ? rightRunAwayPos : leftRunAwayPos;
            StartCoroutine(IERunAway(selectedRunAwayPos));
        }
        // Handles the RunAway Animation via Coroutine
        private IEnumerator IERunAway(Vector3 position)
        {
            _animator.SetBool("walking", true);
            float tweenTime = Vector3.Distance(transform.position, position) / moveSpeed;

            StartCoroutine(LookAtOverTime(transform, position, 0.3f));
            transform.DOMove(position, tweenTime).SetEase(Ease.Linear);

            yield return new WaitForSeconds(tweenTime);

            _animator.SetBool("walking", false);
            TowerContoller.Instance.ReturnTowerToPool(this);
            ResetTower();
        }
        // Reset tower to default state for object pooling
        private void ResetTower()
        {
            if (isLinkedToAnotherTower) LinkPool.Instance.ReturnLink(link);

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

        // ===== EVENT HANDLERS =====

        // Handle tower click for selection
        private void OnClick(PointerEventData eventData)
        {
            if (currentState.Equals(TowerState.Ready))
            {
                AudioManager.Instance.PlaySFX(tapOnSelection);
                bool selectionSuccess = false;

                if (isLinkedToAnotherTower)
                    selectionSuccess = TowerContoller.Instance.LinkedTowerSelected(isColumnLocked, columnIndex, posIndex);
                else
                    selectionSuccess = TowerContoller.Instance.TowerSelected(columnIndex, posIndex);

                transform.DOScale(new Vector3(1.3f, 0.8f, 1), 0.1f).OnComplete(() => transform.DOScale(Vector3.one, 0.1f));

                if (selectionSuccess)
                {
                    currentState = TowerState.Selected;
                    return;
                }

                // Selection failed - provide feedback
                Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.MediumImpact);
                currentState = TowerState.Ready;
            }
        }

        // ===== UTILITY METHODS =====
        // Add block to targeting system for specific color
        public static void AddNewBlockIntoTarget(BlockColor color, Block block)
        {
            if (!targetPoints.ContainsKey(color)) targetPoints.Add(color, new List<Block>());
            if (!targetPoints[color].Contains(block)) targetPoints[color].Add(block);
        }

        //Blink the Tower Bright
        private IEnumerator FadeWhiteMaterial(float fadeTime)
        {
            if (whiteColorMat == null)
                yield break;

            blinkerSurface.gameObject.SetActive(true);
            Color color = whiteColorMat.color;

            // Start fully transparent
            color.a = 0f;
            whiteColorMat.color = color;
            float fastDuration = 0.2f * fadeTime;
            float t = 0f;
            while (t < fastDuration)
            {
                t += Time.deltaTime;
                color.a = Mathf.Lerp(0f, 1f, t / fastDuration);
                whiteColorMat.color = color;
                yield return null;
            }

            // Slowly fade out over 1 second
            float slowDuration = 0.8f * fadeTime;
            t = 0f;
            color.a = 1f;
            whiteColorMat.color = color;
            while (t < slowDuration)
            {
                t += Time.deltaTime;
                color.a = Mathf.Lerp(1f, 0f, t / slowDuration);
                whiteColorMat.color = color;
                yield return null;
            }

            // Ensure it's fully transparent at the end
            color.a = 0f;
            whiteColorMat.color = color;
        }

        // Clean up shot blocks list by removing destroyed or invalid blocks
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

        // Update tower state when shot block is broken
        private void VerifyBlockBreak(Block brokenBlock)
        {
            if (shotBlocks.Contains(brokenBlock))
            {
                ballCount--;
                shotBlocks.Remove(brokenBlock);
            }

            if (brokenBlock.BlockColor.Equals(targetBlockColor) && currentState.Equals(TowerState.Active) && ballCountForUI > 0)
            {
                if (!isWaving && shootPoll == null) shootPoll = StartCoroutine(IEShootingPoll());
            }
        }

        // Handle cleanup when tower runs out of balls
        private void HandleShootingCompletion()
        {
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
                    StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, 1 / shootRate));
                }
            }
            else RunAwayAndPool();
        }
    }
}