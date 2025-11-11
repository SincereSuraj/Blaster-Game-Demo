using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Handles shooter line position management for tower placement on attack platforms
    /// Manages platform availability and consecutive position allocation for linked towers
    /// </summary>
    public class ShooterLinePostionHandler : TowerGridPositionHandler
    {
        private Dictionary<Vector3, bool> ShooterPlatformAvailability;
        private List<Vector3> platformPositionsInOrder;

        /// <summary>
        /// Sets up grid positions and initializes platform availability tracking
        /// Configures shooter line layout and prepares platform management system
        /// </summary>
        /// <param name="gridX">Number of horizontal grid positions available</param>
        /// <param name="elementCount">Total number of elements to accommodate in grid</param>
        /// <returns>Always returns 1 as shooter line operates in single row</returns>
        public override int SetupGridForCount(int gridX, int elementCount)
        {
            this.gridX = gridX;

            float totalWidth = gridX * spacingX;
            startX = spacingX / 2f - totalWidth / 2f;

            int i = 0;
            int count = Mathf.Min(elementCount, basePlatforms.Count);
            for (; i < count; i++)
            {
                basePlatforms[i].gameObject.SetActive(true);
                activePlatform.Add(basePlatforms[i]);
            }
            for (; i < basePlatforms.Count; i++)
            {
                basePlatforms[i].gameObject.SetActive(false);
            }

            ShooterPlatformAvailability = activePlatform.OrderBy(grid => grid.position.x).ToDictionary(platform => platform.position, platform => true);
            platformPositionsInOrder = ShooterPlatformAvailability.Select(platform => platform.Key).ToList();

            return 1;
        }

        /// <summary>
        /// Gets next available world position for shooter placement
        /// Returns first available platform position in the shooter line
        /// </summary>
        /// <param name="index">Index parameter (unused in shooter line implementation)</param>
        /// <returns>Available platform position or Vector3.down if no positions available</returns>
        public override Vector3 GetWorldPosition(int index)
        {
            Vector3 availablePlatform = ShooterPlatformAvailability.FirstOrDefault(kv => kv.Value).Key;
            if (availablePlatform == default || availablePlatform == null)
            {
                return Vector3.down;
            }
            else
            {
                ShooterPlatformAvailability[availablePlatform] = false;
                return availablePlatform;
            }
        }

        /// <summary>
        /// Checks if there are at least 2 available spots for tower pairs
        /// Used for linked tower placement validation
        /// </summary>
        /// <returns>True if 2 or more platform positions are available</returns>
        public override bool HasSpotForTowerPair()
        {
            return ShooterPlatformAvailability.Where(kv => kv.Value).Count() >= 2;
        }

        /// <summary>
        /// Gets consecutive platform positions for linked tower pairs
        /// Finds and reserves two adjacent platform positions for partner towers
        /// </summary>
        /// <returns>List containing two consecutive platform positions or empty list if none available</returns>
        public override List<Vector3> GetConsecutivePositionsForPair()
        {
            var consecutivePairs = new List<Vector3>();

            for (int i = 0; i < platformPositionsInOrder.Count - 1; i++)
            {
                Vector3 currentPos = platformPositionsInOrder[i];
                Vector3 nextPos = platformPositionsInOrder[i + 1];

                if (ShooterPlatformAvailability[currentPos] && ShooterPlatformAvailability[nextPos])
                {
                    consecutivePairs.Add(currentPos);
                    ShooterPlatformAvailability[currentPos] = false;
                    consecutivePairs.Add(nextPos);
                    ShooterPlatformAvailability[nextPos] = false;
                    break;
                }
            }

            return consecutivePairs;
        }

        /// <summary>
        /// Frees platform position when shooter is removed or relocated
        /// Makes the position available for new tower placements
        /// </summary>
        /// <param name="position">World position of the platform to free</param>
        public override void FreePlatformAtPosition(Vector3 position)
        {
            if (ShooterPlatformAvailability.ContainsKey(position))
                ShooterPlatformAvailability[position] = true;
        }
    }
}