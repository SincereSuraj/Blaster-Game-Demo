using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages tower pairing system for connected tower mechanics
    /// Handles tower linking, partner coordination, and pairing data management
    /// </summary>
    public class TowerPairController : MonoBehaviour
    {
        [SerializeField] private TowerGridPositionHandler inLineGrid;

        private Dictionary<Vector2Int, Vector2Int> pairingData = new Dictionary<Vector2Int, Vector2Int>();    //pointer to pair index
        private Dictionary<Vector2, Tower> pairedTowerDict = new();
        private Dictionary<Vector2, Tower> pairWaitingTowerDict = new();

        // ===== PAIRING DATA MANAGEMENT =====

        /// <summary>
        /// Sets up tower pairing configuration from level data
        /// Creates bidirectional mapping between paired tower positions
        /// </summary>
        /// <param name="towerPairs">List of tower pair configurations from level data</param>
        public void SetPairingData(List<TowerPair> towerPairs)
        {
            foreach (var pair in towerPairs)
            {
                pairingData.Add(pair.tower1Pos, pair.tower2Pos);
                pairingData.Add(pair.tower2Pos, pair.tower1Pos);
            }
        }

        // ===== TOWER PAIRING LOGIC =====

        /// <summary>
        /// Pairs towers together based on grid position and pairing data
        /// Handles both immediate pairing and waiting for partner scenarios
        /// </summary>
        /// <param name="tower">Tower instance to pair</param>
        /// <param name="row">Row index in the tower grid</param>
        /// <param name="column">Column index in the tower grid</param>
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
                        // Partner is already waiting - complete the pairing
                        Tower partnerTower = pairWaitingTowerDict[pairingData[indexData]];
                        pairedTowerDict.Add(indexData, tower);
                        pairedTowerDict.Add(partnerIndexData, partnerTower);
                        pairWaitingTowerDict.Remove(partnerIndexData);
                        tower.LinkTower(pairedTowerDict[pairingData[indexData]], columnLocked);
                        partnerTower.LinkTower(tower, columnLocked);
                    }
                    else
                    {
                        // No partner yet - wait for partner to arrive
                        pairWaitingTowerDict.Add(indexData, tower);
                        tower.WaitForPartnerTower(inLineGrid.GetLastPosAtColumn(column), columnLocked);
                    }
                }
            }
        }

        // ===== PAIR QUERY METHODS =====

        /// <summary>
        /// Gets the paired Tower by passing in row and column indices
        /// Used to find partner towers for coordinated actions
        /// </summary>
        /// <param name="indexData">Grid position to find partner for</param>
        /// <returns>Paired tower instance, or null if not found</returns>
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

        /// <summary>
        /// Checks if a tower position has a pairing configuration
        /// </summary>
        /// <param name="indexData">Grid position to check</param>
        /// <returns>True if position has pairing data</returns>
        public bool HasPairingData(Vector2Int indexData)
        {
            return pairingData.ContainsKey(indexData);
        }

        /// <summary>
        /// Gets all currently active tower pairs
        /// </summary>
        /// <returns>Dictionary of all completed tower pairs</returns>
        public Dictionary<Vector2, Tower> GetAllPairedTowers()
        {
            return new Dictionary<Vector2, Tower>(pairedTowerDict);
        }

        /// <summary>
        /// Gets all towers currently waiting for partners
        /// </summary>
        /// <returns>Dictionary of waiting towers</returns>
        public Dictionary<Vector2, Tower> GetAllWaitingTowers()
        {
            return new Dictionary<Vector2, Tower>(pairWaitingTowerDict);
        }
    }
}