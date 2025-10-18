using UnityEngine;
using UnityEngine.XR;

public class Ball : MonoBehaviour
{
    public float speed = 3;
    [SerializeField]private Rigidbody rb;
    private BlockColor targetColor = BlockColor.Unassigned;
    private Transform target;
    public void Shoot(Vector3 shootPos, Transform target, BlockColor targetColor)
    {
        this.targetColor = targetColor;
        this.target = target;
        transform.position = shootPos;
        gameObject.SetActive(true);
        validBreak = false;
    }

    private void FixedUpdate()
    {
        if (!validBreak && target != null)
        {
            Vector3 desiredVelocity = (target.position - transform.position).normalized;
            rb.MovePosition(rb.position + speed * desiredVelocity * Time.fixedDeltaTime);
        }
    }
    private bool validBreak = false;
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Block") && !validBreak)
        {
            Block hitBlock = other.GetComponent<Block>();
            if (targetColor.Equals(hitBlock.BlockColor)) 
            {
                validBreak = true;
                hitBlock.BreakBlock();
                ResetAndPool();
            }
            else
            {
                Vector3 pushVector = hitBlock.transform.position - transform.position;
                pushVector /= 3;
                hitBlock.PushAwayBlock(pushVector);
            }
        }
    }
    private void ResetAndPool()
    {
        transform.position = new Vector3(0, 0, -50);
        target = null;
        targetColor = BlockColor.Unassigned;
        BallPool.Instance.ReturnBall(this);
        gameObject.SetActive(false);
    }
}
