using System.Collections.Generic;
using UnityEngine;

public class BallPool : Singleton<BallPool>
{
    [SerializeField] private Ball[] preLoadBalls;
    [SerializeField] private Ball ballPrefab;
    private Queue<Ball> ballPool = new Queue<Ball>();

    protected override void Awake()
    {
        base.Awake();
        foreach (var ball in preLoadBalls)
        {
            ball.gameObject.SetActive(false);
            ballPool.Enqueue(ball);
        }
    }
    public Ball GetBall()
    {
        if (ballPool.Count > 0)
        {
            var ball = ballPool.Dequeue();
            ball.gameObject.SetActive(true);
            return ball;
        }
        else
        {
            return Instantiate(ballPrefab, transform);
        }
    }
    public void ReturnBall(Ball ball)
    {
        ball.gameObject.SetActive(false);
        ballPool.Enqueue(ball);
    }
}
