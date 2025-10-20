using System.Collections.Generic;
using UnityEngine;

public class TowerPool : MonoBehaviour
{
    [SerializeField] private Tower[] initialTowers;
    [SerializeField] private Tower towerPrefab;
    private Queue<Tower> towerPool = new Queue<Tower>();

    private void Awake()
    {
        foreach (var tower in initialTowers)
        {
            tower.gameObject.SetActive(false);
            towerPool.Enqueue(tower);
        }
    }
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
            return Instantiate(towerPrefab,transform.position,Quaternion.identity, transform);
        }
    }
    public void ReturnTower(Tower tower)
    {
        tower.gameObject.SetActive(false);
        towerPool.Enqueue(tower);
    }
}
