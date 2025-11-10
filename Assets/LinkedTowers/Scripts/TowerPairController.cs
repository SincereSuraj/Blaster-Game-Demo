using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    public class TowerPairController : MonoBehaviour
    {
        [SerializeField] private TowerGridPositionHandler inLineGrid;

        private Dictionary<Vector2Int, Vector2Int> pairingData = new Dictionary<Vector2Int, Vector2Int>();    //pointer to pair index
        private Dictionary<Vector2, Tower> pairedTowerDict = new();
        private Dictionary<Vector2, Tower> pairWaitingTowerDict = new();

        public void SetPairingData(List<TowerPair> towerPairs)
        {
            foreach (var pair in towerPairs)
            {
                pairingData.Add(pair.tower1Pos, pair.tower2Pos);
                pairingData.Add(pair.tower2Pos, pair.tower1Pos);
            }
        }
        public void PairTower(Tower tower, int row, int column)
        {
            if (pairingData.Count > 0)
            {
                Vector2Int indexData = new Vector2Int(row, column);
                if (pairingData.ContainsKey(indexData))
                {
                    Vector2 partnerIndexData = pairingData[indexData];
                    bool columnLocked = indexData.y != pairingData[indexData].y;
                    if (pairWaitingTowerDict.ContainsKey(partnerIndexData))
                    {
                        Tower partnerTower = pairWaitingTowerDict[pairingData[indexData]];
                        pairedTowerDict.Add(indexData, tower);
                        pairedTowerDict.Add(partnerIndexData, partnerTower);
                        pairWaitingTowerDict.Remove(partnerIndexData);
                        tower.LinkTower(pairedTowerDict[pairingData[indexData]], columnLocked);
                        partnerTower.LinkTower(tower, columnLocked);
                    }
                    else
                    {
                        pairWaitingTowerDict.Add(indexData, tower);
                        tower.WaitForPartnerTower(inLineGrid.GetLastPosAtColumn(column), columnLocked);
                    }
                }
            }
        }

        // Get the paired Tower by passing in row and column
        public Tower GetPairedTower(Vector2Int indexData)
        {
            if (pairingData.ContainsKey(indexData))
            {
                Vector2Int partnerIndex = pairingData[indexData];
                if (pairedTowerDict.TryGetValue(partnerIndex, out Tower partnerTower))
                {
                    return partnerTower;
                }
                else
                {
                    Debug.LogWarning($"No paired tower found at index {partnerIndex}");
                }
            }
            else
            {
                Debug.LogWarning($"No pairing data found for index {indexData}");
            }

                return null;
        }
    }
}
