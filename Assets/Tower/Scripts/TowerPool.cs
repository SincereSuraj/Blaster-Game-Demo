using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Manages object pooling system for Tower instances
    public class TowerPool : MonoBehaviour
    {
        [SerializeField] private Tower[] initialTowers;
        [SerializeField] private Tower towerPrefab;
        private Queue<Tower> towerPool = new Queue<Tower>();

        // Initializes pool with preloaded tower instances
        private void Awake()
        {
            foreach (var tower in initialTowers)
            {
                tower.gameObject.SetActive(false);
                towerPool.Enqueue(tower);
            }
        }

        // Retrieves available tower from pool or instantiates new one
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

        // Returns tower to pool for future reuse
        public void ReturnTower(Tower tower)
        {
            tower.gameObject.SetActive(false);
            towerPool.Enqueue(tower);
        }
    }
}