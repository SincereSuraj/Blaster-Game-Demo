using UnityEngine;

public class Ball : MonoBehaviour
{
    public float speed = 3;
    [SerializeField] private Rigidbody rb;
    private Transform target;
    private GameObject targetGameObject;
    private Tower shooterTower;
    private Block targetBlock;
    public void Shoot(Vector3 shootPos, Block targetBlock, Tower tower)
    {
        if (targetBlock == null)
            RevertShot();

        this.targetBlock = targetBlock;
        targetGameObject = targetBlock.gameObject;
        shooterTower = tower;

        target = targetBlock.shootTarget;
        transform.position = shootPos;
        gameObject.SetActive(true);
        validBreak = false;
    }

    private void Update()
    {
        if (target != null && targetGameObject.activeSelf)
        {
            Vector3 direction = (target.position - transform.position);
            if (direction.magnitude < 0.2f)
            {
                //Assume Collision
                validBreak = true;
                targetBlock.BreakBlock();
                ResetAndPool();
            }
            else if (direction.magnitude > 1)
                direction.Normalize();

            transform.Translate(speed * direction * Time.deltaTime, Space.World);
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
            if (hitBlock != targetBlock)
            {
                Vector3 pushVector = hitBlock.transform.position - transform.position;
                pushVector *= 0.15f;
                hitBlock.PushAwayBlock(pushVector);
            }
        }
    }
    private void ResetAndPool()
    {
        transform.position = new Vector3(0, 0, -50);
        target = null;
        BallPool.Instance.ReturnBall(this);
        gameObject.SetActive(false);
    }
}
