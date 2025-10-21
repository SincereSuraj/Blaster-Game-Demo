using UnityEngine;

public class Ball : MonoBehaviour
{
    public float speed = 3;
    [SerializeField] private Rigidbody rb;
    private Transform target;
    private GameObject targetGameObject;
    private Block targetBlock;
    private BlockColor towerColor;
    public void Shoot(Vector3 shootPos, Block targetBlock, BlockColor color)
    {
        if (targetBlock == null)
            return;

        this.targetBlock = targetBlock;
        targetGameObject = targetBlock.gameObject;
        towerColor = color;
        target = targetBlock.transform;
        transform.position = shootPos;
        gameObject.SetActive(true);
    }
    private void Update()
    {
        if (target != null && targetGameObject.activeSelf)
        {
            Vector3 direction = (target.position - transform.position);
            if (direction.magnitude < 0.2f)
            {
                //Assume Collision
                targetBlock.BreakBlock(towerColor);
                ResetAndPool();
            }
            else if (direction.magnitude > 1)
                direction.Normalize();

            transform.Translate(speed * direction * Time.deltaTime, Space.World);
        }
        else
        {
            ResetAndPool();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Block"))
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
        targetGameObject = null;
        BallPool.Instance.ReturnBall(this);
        gameObject.SetActive(false);
    }
}
