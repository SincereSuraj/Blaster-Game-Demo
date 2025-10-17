using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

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

        if(currentState.Equals(TowerState.Ready))
            meshRenderer.sharedMaterial = currentMaterialPair.outlineMaterial;

        this.columnIndex = columnIndex;
        this.posIndex = posIndex;
        targetBlockColor = towerInfo.towerColor;
        ballCount = towerInfo.ballCount;
    }

    public void MoveToNewIndex(int newPosIndex, Vector3 position)
    {
        _animator.SetBool("walking", true);
        float tweenTime = Vector3.Distance(transform.position, position) / moveSpeed;
        StartCoroutine(InvokeSlotLeft());

        if(newPosIndex == 0)
        {
            meshRenderer.sharedMaterial = currentMaterialPair.material;
        }
        transform.DOLookAt(position, 0.3f).SetEase(Ease.Linear)
            .OnComplete(()=>transform.LookAt(transform.position + Vector3.forward));
        transform.DOMove(position, tweenTime).SetEase(Ease.Linear)
            .OnComplete(() => {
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
                //Start polling Coroutine to find target and shoot
                
                //start shooting
            }
        });
    }
    private IEnumerator InvokeSlotLeft()
    {
        yield return new WaitForSeconds(0.1f);
        TowerContoller.Instance.WaitingSlotLeft(columnIndex, posIndex);
    }

    private Queue<Transform> targetPoints = new Queue<Transform>();
    public LayerMask targetLayer;
    public float scanRange = 5f;
    private IEnumerator ShootinPoll()
    {
        while(targetPoints.Count > 0 && ballCount > 0)
        {
            Transform target = targetPoints.Dequeue();
            ShootBall(target);
            yield return new WaitForSeconds(1f / shootRate);
        }
    }
    private void FindTarget()
    {
        var targets = Physics.OverlapSphere(transform.position, scanRange, targetLayer);


    }
    private void ShootBall(Transform TargetBlock)
    {
        //Shoot logic
        ballCount--;
        ballCountText.text = ballCount.ToString();
    }
    public void OnClick(PointerEventData eventData)
    {
        if (currentState.Equals(TowerState.Ready))
        {
            TowerContoller.Instance.TowerSelected(columnIndex, posIndex);
        }
    }
}