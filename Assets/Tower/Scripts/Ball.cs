using UnityEngine;
using UnityEngine.XR;

public class Ball : MonoBehaviour
{
    public float speed = 3;
    [SerializeField]private Rigidbody rb;
    private BlockColor targetColor = BlockColor.Unassigned;

    private Vector3 desiredVelocity = Vector3.zero;
    public void Shoot(Vector3 shootPos, Vector3 direction, BlockColor targetColor)
    {
        this.targetColor = targetColor;
        transform.position = shootPos;
        desiredVelocity = speed * direction; // Store desired velocity
        gameObject.SetActive(true);
        validBreak = false;
    }

    private void FixedUpdate()
    {
        if (!validBreak)
        {
            rb.MovePosition(rb.position + desiredVelocity * Time.fixedDeltaTime);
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
        desiredVelocity = Vector3.zero;
        targetColor = BlockColor.Unassigned;
        BallPool.Instance.ReturnBall(this);
        gameObject.SetActive(false);
    }
}
