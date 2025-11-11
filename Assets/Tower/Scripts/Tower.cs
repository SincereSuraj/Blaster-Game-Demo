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
    /// <summary>
    /// Manages tower behavior including shooting mechanics, movement, merging, and state transitions
    /// Handles tower interactions with blocks, partner towers, and game state changes
    /// </summary>
    public class Tower : MonoBehaviour
    {
        // ===== SERIALIZED REFERENCES =====
        [Header("References")]
        [SerializeField] private MeshRenderer[] targetMeshRenderers;
        [SerializeField] private TMP_Text ballCountText;
        [SerializeField] private Transform shootPoint;
        [SerializeField] private TowerClickMessageForward clickBox;
        [SerializeField] private ParticleSystem shootSmoke;
        [SerializeField] private Material surpriseColorMaterial;
        [SerializeField] private MeshRenderer blinkerSurface;
        [SerializeField] private GameObject mergeLandingParticleEffectRef;

        [Header("Audio Clip")]
        [SerializeField] private AudioClip tapOnSelection;
        [SerializeField] private AudioClip mergeSound, landSound;

        [Header("Stats")]
        public float moveSpeed = 5f;
        public float shootRate = 3f;
        public float shootRange = 4f;
        public LayerMask blockLayer;
        public float waveSpeed = 0.1f;
        public float merge3Yoffset = 0.9f;
        public float recoil = 0.05f;
        public int linkSubdivisionCount = 5;

        // ===== PUBLIC PROPERTIES =====
        public int towerId { get; private set; }
        public BlockColor targetBlockColor { get; private set; }
        public Vector3 shootingPosition { get; private set; }
        public Vector2Int indexData { get; private set; } = Vector2Int.zero;
        public int posIndex { get; private set; } = 0;
        public int ballCount { get; private set; }
        public bool isLinkedToAnotherTower { get; private set; }
        public TowerState currentState { get; private set; } = TowerState.InLine;
        public bool isPartnerSelected { get; private set; }
        public bool canRunAwayWithPartner { get; private set; } = false;

        // ===== PRIVATE VARIABLES =====
        private bool isSurpriseColor = false;
        private Animator _animator;
        private BlockColorMaterialPair currentMaterialPair;
        private Block targetBlock;
        private Material whiteColorMat;
        private bool isTargetPiggyBlock = false;
        private Coroutine shootPoll = null;
        private bool willResetAfterMerge = false;
        private float maxWavePitch = 0.8f;
        private bool isColumnLocked;
        private Tower partnerTower;
        private bool isWaitingForPartner = false;
        private Vector3 linkedPartnerWaitingPos = Vector3.zero;
        private Transform link;

        // ===== STATIC TARGET MANAGEMENT =====
        /// <summary>
        /// Global dictionary tracking all active target blocks by color for efficient targeting
        /// </summary>
        public static Dictionary<BlockColor, List<Block>> targetPoints = new()
        {
            {BlockColor.Red,new() },
            {BlockColor.Blue,new() },
            {BlockColor.Green,new() },
            {BlockColor.Yellow,new() },
            {BlockColor.Purple,new() },
            {BlockColor.Skyblue,new() },
            {BlockColor.Pink,new() },
            {BlockColor.Orange,new() },
            {BlockColor.Pig,new() },
        };

        // ===== LIFECYCLE METHODS =====

        /// <summary>
        /// Initialize component references and event subscriptions
        /// </summary>
        private void Start()
        {
            _animator = GetComponent<Animator>();
            clickBox.onTowerClick += OnClick;
            TrayDataController.onGameWon += RunAwayIfActive;
            whiteColorMat = Instantiate(blinkerSurface.sharedMaterial);
            blinkerSurface.sharedMaterial = whiteColorMat;
        }

        /// <summary>
        /// Clean up event subscriptions and materials to prevent memory leaks
        /// </summary>
        private void OnDestroy()
        {
            Destroy(whiteColorMat);
            TrayDataController.onGameWon -= RunAwayIfActive;
        }

        // ===== INITIALIZATION & SETUP =====

        /// <summary>
        /// Initialize tower with configuration data and set initial state
        /// </summary>
        /// <param name="assignedMat">Color and material pair for this tower</param>
        /// <param name="towerInfo">Tower configuration data including color and ball count</param>
        /// <param name="indexData">Grid position index for tower placement</param>
        /// <param name="posIndex">Position in the tower queue (0 = shooting position)</param>
        public void SetupTower(BlockColorMaterialPair assignedMat, TowerInfo towerInfo, Vector2Int indexData, int posIndex)
        {
            currentMaterialPair = assignedMat;
            currentState = (posIndex - 1 == 0) ? TowerState.Ready : TowerState.InLine;

            willResetAfterMerge = false;

            isSurpriseColor = towerInfo.isSurpriseColor;
            targetBlockColor = towerInfo.towerColor;
            ballCount = towerInfo.ballCount;
            ballCountText.text = ballCount.ToString();
            ballCountText.color = new Color(1, 1, 1, 0.2f);

            if (currentState.Equals(TowerState.Ready))
            {
                UpdateMeshMaterials(currentMaterialPair.outlineMaterial);
                UpdateLinkMaterial();
                ballCountText.color = Color.white;
                StartCoroutine(IESuttleWave());
            }
            else
            {
                UpdateMeshMaterials(assignedMat.material);
            }

            isWaitingForPartner = false;
            isLinkedToAnotherTower = false;
            canRunAwayWithPartner = false;

            if (isSurpriseColor)
                UpdateMeshMaterials(surpriseColorMaterial);
            ballCountText.gameObject.SetActive(!isSurpriseColor);

            this.indexData = indexData;
            this.posIndex = posIndex;
        }

        // ===== MOVEMENT & POSITIONING =====

        /// <summary>
        /// Smoothly reposition tower to new world position with walking animation
        /// </summary>
        /// <param name="position">Target world position to move to</param>
        public void RePositionTo(Vector3 position)
        {
            StartCoroutine(IERePositionSeq(position));
        }

        /// <summary>
        /// Move tower to new grid position and update internal state accordingly
        /// </summary>
        /// <param name="newPosIndex">New position index in the tower queue</param>
        /// <param name="position">Target world position</param>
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
                        ballCountText.gameObject.SetActive(true);

                    currentState = TowerState.Ready;
                    ballCountText.color = Color.white;
                    UpdateMeshMaterials(currentMaterialPair.outlineMaterial);
                    UpdateLinkMaterial();
                    if (isLinkedToAnotherTower && !isColumnLocked)
                    {
                        partnerTower.HighlightWithPartner();
                    }

                    StartCoroutine(IESuttleWave());
                }
                else if (newPosIndex == 0 && currentState.Equals(TowerState.Selected))
                {
                    currentState = TowerState.Active;
                    TowerContoller.Instance.AddShootLineTowerState(this);
                    if (shootPoll == null)
                        shootPoll = StartCoroutine(IEShootingPoll());
                }
            };
            StartCoroutine(IEMove(newPosIndex, position, afterMovementAction));
        }

        /// <summary>
        /// Coroutine: Smoothly reposition tower with walking animation and linear movement
        /// </summary>
        private IEnumerator IERePositionSeq(Vector3 newPosition)
        {
            shootingPosition = newPosition;
            _animator.SetBool("walking", true);
            float tweenTime = Vector3.Distance(transform.position, newPosition) / moveSpeed;
            transform.DOMove(newPosition, tweenTime).SetEase(Ease.Linear);
            yield return new WaitForSeconds(tweenTime);
            _animator.SetBool("walking", false);
        }

        /// <summary>
        /// Coroutine: Move tower with rotation animation and walking state
        /// </summary>
        private IEnumerator IEMove(int newPosIndex, Vector3 position, Action<int> onComplete)
        {
            _animator.SetBool("walking", true);
            float tweenTime = Vector3.Distance(transform.position, position) / moveSpeed;

            StartCoroutine(LookAtOverTime(transform, position, 0.3f));
            transform.DOMove(position, tweenTime).SetEase(Ease.Linear);
            if (newPosIndex >= 0 && posIndex > newPosIndex)
            {
                yield return new WaitForSeconds(0.01f);
                TowerContoller.Instance.WaitingSlotLeft(indexData.y, posIndex);
            }

            yield return new WaitForSeconds(tweenTime);
            _animator.SetBool("walking", false);
            if (newPosIndex == 0)
            {
                UpdateMeshMaterials(currentMaterialPair.material);
                UpdateLinkMaterial();
            }

            transform.LookAt(transform.position + Vector3.forward);
            onComplete?.Invoke(newPosIndex);
        }

        /// <summary>
        /// Coroutine: Smoothly rotate transform to look at target position over time
        /// </summary>
        /// <param name="targetTransform">Transform to rotate</param>
        /// <param name="lookAtPosition">World position to look at</param>
        /// <param name="duration">Rotation duration in seconds</param>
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

        /// <summary>
        /// Coroutine: Main shooting loop that finds targets and shoots until out of balls
        /// Handles cooldown between shots and state transitions
        /// </summary>
        private IEnumerator IEShootingPoll()
        {
            float cooldownTime = 1f / shootRate;
            var cooldownOnAnalyze = new WaitForSeconds(cooldownTime / 5);

            while (ballCount > 0)
            {
                while ((targetPoints[targetBlockColor].Count > 0 || targetPoints[BlockColor.Pig].Count > 0) && ballCount > 0)
                {
                    if (FindTarget())
                    {
                        yield return IEShootBall(cooldownTime);
                    }
                    else
                    {
                        yield return StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, cooldownTime));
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
                    StartCoroutine(IEFadeWhiteMaterial(0.4f));
                }

                // Reset to default facing direction between cycles
                yield return StartCoroutine(LookAtOverTime(transform, transform.position + Vector3.forward, cooldownTime));
            }

            shootPoll = null;
            HandleShootingCompletion();
        }

        /// <summary>
        /// Find valid target block for shooting, prioritizing piggy blocks
        /// Uses raycasting to ensure line of sight is clear
        /// </summary>
        /// <returns>True if valid target found and acquired</returns>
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
                    // Handle piggy block targeting - piggy blocks have highest priority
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
                }

                if (!isTargetPiggyBlock)
                {
                    // Target regular colored blocks, sorted by distance for efficiency
                    targetBlockSortedList = targetPoints[targetBlockColor].Where(block => block.IsBreakable && block != null && block.gameObject.activeSelf)
                        .OrderBy(block => Vector3.SqrMagnitude(block.shootingTarget.position - shootPoint.position))
                        .ToList();

                    isTargetPiggyBlock = false;
                    canRemoveElementRightAway = true;
                }

                if (targetBlockSortedList.Count > 0)
                {
                    foreach (var block in targetBlockSortedList)
                    {
                        if (Physics.Raycast(shootPoint.position, (block.shootingTarget.position - shootPoint.position).normalized, out RaycastHit hitInfo, shootRange, blockLayer))
                        {
                            if (hitInfo.collider == block.boxCollider)
                            {
                                targetBlock = targetBlockSortedList[0];
                                if (canRemoveElementRightAway)
                                {
                                    targetPoints[targetBlockColor].Remove(targetBlock);
                                }
                                break;
                            }
                        }
                    }
                    if (targetBlock == null)
                    {
                        currentState = TowerState.Polling;
                    }
                    else if (!(targetBlock.BlockColor.Equals(targetBlockColor) || targetBlock.BlockColor.Equals(BlockColor.Pig)))
                    {
                        Debug.LogError($"target block found but doesnot match color {targetBlockColor}", targetBlock.gameObject);
                        targetBlock = null;
                    }
                    else
                    {
                        currentState = TowerState.Active;
                    }
                }
                else
                {
                    targetBlock = null;
                    currentState = TowerState.Polling;
                }
            }
            return currentState == TowerState.Active;
        }

        /// <summary>
        /// Coroutine: Shoot a ball at target with visual effects and recoil animation
        /// Handles ball creation, smoke effects, and count updates
        /// </summary>
        /// <param name="cooldownTime">Time between shots for animation timing</param>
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
            transform.localPosition += -recoil * transform.forward;
            transform.DOMove(shootingPosition, cooldownTime * 0.25f);

            if (!isTargetPiggyBlock)
            {
                ballCount--;
                ballCountText.text = ballCount.ToString();
            }
            currentState = TowerState.Active;

            targetBlock = null;
            yield return new WaitForSeconds(cooldownTime * 0.45f);
        }

        // ===== MERGE SYSTEM =====

        /// <summary>
        /// Merge three towers with animation and state updates
        /// Used for tower combination mechanics
        /// </summary>
        /// <param name="mergePosition">World position where merge occurs</param>
        /// <param name="resetAfterMerge">Whether to reset tower after merge</param>
        /// <param name="newBallCount">New ball count after merge</param>
        public void Merge3Towers(Vector3 mergePosition, bool resetAfterMerge, int newBallCount)
        {
            StartCoroutine(IEMergeBlocks(mergePosition, resetAfterMerge, newBallCount));
        }

        /// <summary>
        /// Coroutine: Animate tower merging sequence with hovering movement, merging and landing back
        /// </summary>
        private IEnumerator IEMergeBlocks(Vector3 mergePosition, bool resetAfterMerge, int newBallCount)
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
                StartCoroutine(IEFadeWhiteMaterial(0.4f));
                ballCount = newBallCount;
                ballCountText.text = ballCount.ToString();
                AudioManager.Instance.PlaySFX(mergeSound);
                transform.DOMove(shootingPosition, 0.15f);
                yield return new WaitForSeconds(0.1f);
                Instantiate(mergeLandingParticleEffectRef, transform.position, Quaternion.identity);
                yield return new WaitForSeconds(0.05f);
                AudioManager.Instance.PlaySFX(landSound);
                currentState = TowerState.Active;

                if (shootPoll == null) shootPoll = StartCoroutine(IEShootingPoll());
            }
        }

        // ===== ANIMATION & VISUALS =====

        /// <summary>
        /// Coroutine: Create subtle waving animation for towers in ready state and polling state
        /// </summary>
        private IEnumerator IESuttleWave()
        {
            float timeModifier = 0, deltaTime = 0;
            int direction = 1;
            timeModifier = maxWavePitch / 2f;
            WaitUntil waitForIdle = new WaitUntil(() => !willResetAfterMerge && (currentState.Equals(TowerState.Ready) || currentState.Equals(TowerState.Polling)));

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
                    yield return waitForIdle;
                }
            }
        }

        // ===== TOWER LINKING SYSTEM =====

        /// <summary>
        /// Set up tower to wait for partner connection with visual link
        /// </summary>
        /// <param name="partnerWaitingPosition">Position where partner will appear</param>
        /// <param name="isColumnLocked">Whether the linked column is locked</param>
        public void WaitForPartnerTower(Vector3 partnerWaitingPosition, bool isColumnLocked)
        {
            isWaitingForPartner = true;
            linkedPartnerWaitingPos = partnerWaitingPosition;

            isLinkedToAnotherTower = true;
            this.isColumnLocked = isColumnLocked;
            link = LinkPool.Instance.GetNewLine();
            UpdateLinkMaterial();
        }

        /// <summary>
        /// Link this tower with partner tower and establish connection
        /// </summary>
        /// <param name="partnerTower">Tower to link with</param>
        /// <param name="isColumnLocked">Whether the linked column is locked</param>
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
            {
                isWaitingForPartner = false;
                if (currentState.Equals(TowerState.Ready))
                {
                    if (isLinkedToAnotherTower && !isColumnLocked)
                        partnerTower.HighlightWithPartner();
                }
            }
        }

        /// <summary>
        /// Position and scale link visualization between two points in world space
        /// </summary>
        /// <param name="startPoint">Starting position of the link</param>
        /// <param name="endPoint">Ending position of the link</param>
        /// <param name="thickness">Visual thickness of the link</param>
        public void AlignLinkBetweenPoints(Vector3 startPoint, Vector3 endPoint, float thickness = 1f)
        {
            startPoint.y = 0.6f;
            endPoint.y = 0.6f;
            Vector3 direction = endPoint - startPoint;
            link.position = startPoint;
            link.rotation = Quaternion.FromToRotation(Vector3.up, direction);
            float length = direction.magnitude;
            link.localScale = new Vector3(thickness, length, thickness);
        }

        /// <summary>
        /// Update link visualization between connected towers every frame
        /// </summary>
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

        /// <summary>
        /// Mark tower as ready and highlight with partner connection
        /// </summary>
        public void HighlightWithPartner()
        {
            currentState = TowerState.Ready;
            ballCountText.color = Color.white;
            UpdateMeshMaterials(currentMaterialPair.outlineMaterial);
            UpdateLinkMaterial();
        }

        /// <summary>
        /// Mark tower as selected when partner is selected
        /// </summary>
        public void SelectedWithPartner()
        {
            currentState = TowerState.Selected;
        }

        /// <summary>
        /// Update link visual material based on tower state
        /// Uses outline material for ready state, regular material for others
        /// </summary>
        private void UpdateLinkMaterial()
        {
            if (!isLinkedToAnotherTower) return;

            if (currentState.Equals(TowerState.Ready))
                link.GetComponent<MeshRenderer>().sharedMaterial = currentMaterialPair.outlineMaterial;
            else
                link.GetComponent<MeshRenderer>().sharedMaterial = currentMaterialPair.material;
        }

        // ===== CLEANUP & RESET =====

        /// <summary>
        /// Clean up tower when game is won - stop shooting and prepare for removal
        /// </summary>
        /// <param name="_">Game win parameter (unused)</param>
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

        /// <summary>
        /// Coordinate exit with linked partner tower for synchronized removal
        /// </summary>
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

        /// <summary>
        /// Move tower off-screen and return to object pool for reuse
        /// </summary>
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

        /// <summary>
        /// Coroutine: Handles the RunAway animation with walking and movement
        /// </summary>
        /// <param name="position">Target position to run away to</param>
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

        /// <summary>
        /// Reset tower to default state for object pooling and reuse
        /// Clears all references and resets properties to initial values
        /// </summary>
        private void ResetTower()
        {
            if (isLinkedToAnotherTower) LinkPool.Instance.ReturnLink(link);

            currentMaterialPair = null;
            shootPoll = null;
            currentState = TowerState.InLine;
            indexData = Vector2Int.zero;
            posIndex = 0;
            targetBlockColor = BlockColor.Unassigned;
            ballCount = 0;
            willResetAfterMerge = false;
            isWaitingForPartner = false;
            isLinkedToAnotherTower = false;
            transform.position = new Vector3(0, 0, -20);
            gameObject.SetActive(false);
        }

        // ===== EVENT HANDLERS =====

        /// <summary>
        /// Handle tower click for selection with visual feedback and audio
        /// </summary>
        /// <param name="eventData">Pointer event data from click interaction</param>
        private void OnClick(PointerEventData eventData)
        {
            if (currentState.Equals(TowerState.Ready) && posIndex == 1)
            {
                AudioManager.Instance.PlaySFX(tapOnSelection);
                bool selectionSuccess = false;

                if (isLinkedToAnotherTower)
                    selectionSuccess = TowerContoller.Instance.LinkedTowerSelected(isColumnLocked, indexData.y, posIndex);
                else
                    selectionSuccess = TowerContoller.Instance.TowerSelected(indexData.y, posIndex);

                transform.DOScale(new Vector3(1.3f, 0.8f, 1), 0.1f).OnComplete(() => transform.DOScale(Vector3.one, 0.1f));

                if (selectionSuccess)
                {
                    currentState = TowerState.Selected;
                    return;
                }

                // Selection failed - provide haptic feedback
                Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.MediumImpact);
                currentState = TowerState.Ready;
            }
        }

        // ===== UTILITY METHODS =====

        /// <summary>
        /// Update material to reflect the current state of tower
        /// Applies material to all mesh renderers in the tower
        /// </summary>
        /// <param name="newMaterial">Material to apply to tower meshes</param>
        private void UpdateMeshMaterials(Material newMaterial)
        {
            foreach (var item in targetMeshRenderers)
            {
                item.sharedMaterial = newMaterial;
            }
        }

        /// <summary>
        /// Add block to targeting system for specific color
        /// Static method for global target management
        /// </summary>
        /// <param name="color">Block color to add target for</param>
        /// <param name="block">Block instance to add to targeting</param>
        public static void AddNewBlockIntoTarget(BlockColor color, Block block)
        {
            if (!targetPoints.ContainsKey(color)) targetPoints.Add(color, new List<Block>());
            if (!targetPoints[color].Contains(block)) targetPoints[color].Add(block);
        }

        /// <summary>
        /// Coroutine: Create bright blink effect on tower surface
        /// Used for visual feedback during merges and completion
        /// </summary>
        /// <param name="fadeTime">Total duration of the fade effect</param>
        private IEnumerator IEFadeWhiteMaterial(float fadeTime)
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

            // Slowly fade out over remaining time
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

        /// <summary>
        /// Handle cleanup when tower runs out of balls
        /// Coordinates with partner towers for synchronized removal
        /// </summary>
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