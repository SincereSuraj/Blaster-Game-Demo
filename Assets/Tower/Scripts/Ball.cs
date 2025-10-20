using UnityEngine;

public class Ball : MonoBehaviour
{
    public float speed = 3;
    [SerializeField] private Rigidbody rb;
    private BlockColor targetColor = BlockColor.Unassigned;
    private Transform target;
    private GameObject targetGameObject;
    private Tower shooterTower;
    public void Shoot(Vector3 shootPos, Block targetBlock, BlockColor targetColor, Tower tower)
    {
        this.targetColor = targetColor;

        if (targetBlock == null)
            RevertShot();

        targetGameObject = targetBlock.gameObject;
        shooterTower = tower;
        target = targetBlock.transform;
        transform.position = shootPos;
        gameObject.SetActive(true);
        validBreak = false;
    }

    private void Update()
    {
        if (!validBreak && target != null && targetGameObject.activeSelf)
        {
            Vector3 direction = (target.position - transform.position).normalized;
            transform.Translate(speed * direction * Time.deltaTime, Space.World);
        }
        else if (validBreak)
        {
            ResetAndPool();
        }
        else
        {
            RevertShot();
        }
    }

    private void RevertShot()
    {
        shooterTower.TakeBackUnUsedBall();
        ResetAndPool();
    }

    private bool validBreak = false;
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Block") && !validBreak)
        {
            Block hitBlock = other.GetComponent<Block>();
            if (hitBlock.transform.Equals(target))
            {
                if (!hitBlock.BlockColor.Equals(targetColor))
                {
                    //Validation
                    Debug.Log("Target block is not of right color");
                    RevertShot();
                    return;
                }

                validBreak = true;
                hitBlock.BreakBlock();
                ResetAndPool();
            }
            else
            {
                Vector3 pushVector = hitBlock.transform.position - transform.position;
                pushVector *= 0.3f;
                hitBlock.PushAwayBlock(pushVector);
            }
        }
    }
    private void ResetAndPool()
    {
        transform.position = new Vector3(0, 0, -50);
        target = null;
        targetColor = BlockColor.Unassigned;
        shooterTower = null;
        BallPool.Instance.ReturnBall(this);
        gameObject.SetActive(false);
    }
}
