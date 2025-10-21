using System.Collections.Generic;
using UnityEngine;

public class BallPool : Singleton<BallPool>
{
    [SerializeField] private Ball[] preLoadBalls;
    [SerializeField] private Ball ballPrefab;
    private Queue<Ball> ballPool = new Queue<Ball>();
    private int counter = 0;
    protected override void Awake()
    {
        base.Awake();

        foreach (var ball in preLoadBalls)
        {
            ball.gameObject.SetActive(false);
            ballPool.Enqueue(ball);
        }
        counter = preLoadBalls.Length;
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
            Ball newBall = Instantiate(ballPrefab, transform);
            newBall.gameObject.name = $"Ball ({counter++})";
            return newBall;
        }
    }
    public void ReturnBall(Ball ball)
    {
        if (!ballPool.Contains(ball))
        {
            ball.gameObject.SetActive(false);
            ballPool.Enqueue(ball);
        }
    }
}
