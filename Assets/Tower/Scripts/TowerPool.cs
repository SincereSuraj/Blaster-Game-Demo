using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages object pooling system for Tower instances
    /// Handles tower instance reuse and provides efficient tower allocation
    /// </summary>
    public class TowerPool : MonoBehaviour
    {
        [SerializeField] private Tower[] initialTowers;
        [SerializeField] private Tower towerPrefab;
        private Queue<Tower> towerPool = new Queue<Tower>();

        /// <summary>
        /// Initializes pool with preloaded tower instances
        /// Prepares initial tower set for object pooling system
        /// </summary>
        private void Awake()
        {
            foreach (var tower in initialTowers)
            {
                tower.gameObject.SetActive(false);
                towerPool.Enqueue(tower);
            }
        }

        /// <summary>
        /// Retrieves available tower from pool or instantiates new one
        /// Activates the tower and returns it ready for gameplay use
        /// </summary>
        /// <returns>Active Tower instance ready for placement</returns>
        public Tower GetTower()
        {
            if (towerPool.Count > 0)
            {
                var tower = towerPool.Dequeue();
                tower.gameObject.SetActive(true);
                return tower;
            }
            else
            {
                return Instantiate(towerPrefab, transform.position, Quaternion.identity, transform);
            }
        }

        /// <summary>
        /// Returns tower to pool for future reuse
        /// Deactivates the tower and adds it back to available pool queue
        /// </summary>
        /// <param name="tower">Tower instance to return to the pool</param>
        public void ReturnTower(Tower tower)
        {
            tower.gameObject.SetActive(false);
            towerPool.Enqueue(tower);
        }
    }
}