using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages object pooling system for Ball projectiles to optimize performance
    /// Handles ball instance reuse and prevents runtime instantiation overhead
    /// </summary>
    public class BallPool : Singleton<BallPool>
    {
        [SerializeField] private Ball[] preLoadBalls;
        [SerializeField] private Ball ballPrefab;
        private Queue<Ball> ballPool = new Queue<Ball>();
        private int counter = 0;

        /// <summary>
        /// Initializes pool with preloaded balls on awake
        /// Sets up initial ball instances and prepares them for object pooling
        /// </summary>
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

        /// <summary>
        /// Retrieves available ball from pool or instantiates new one if pool is empty
        /// Activates the ball and returns it ready for use
        /// </summary>
        /// <returns>Active Ball instance ready for shooting</returns>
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

        /// <summary>
        /// Returns ball to pool for future reuse
        /// Deactivates the ball and adds it back to available pool queue
        /// </summary>
        /// <param name="ball">Ball instance to return to the pool</param>
        public void ReturnBall(Ball ball)
        {
            if (!ballPool.Contains(ball))
            {
                ball.gameObject.SetActive(false);
                ballPool.Enqueue(ball);
            }
        }
    }
}