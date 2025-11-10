using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    public class ShooterLinePostionHandler : TowerGridPositionHandler
    {
        Dictionary<Vector3, bool> ShooterPlatformAvailability;
        private List<Vector3> platformPositionsInOrder; // Store positions in grid order

        // Sets up grid positions and initializes platform availability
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

        // Gets next available world position for shooter placement
        public override Vector3 GetWorldPosition(int index)
        {
            Vector3 availablePlatform = ShooterPlatformAvailability.FirstOrDefault(kv => kv.Value).Key;
            if (availablePlatform == default || availablePlatform == null)
            {
                return Vector3.down;    // Using Vector3.down to indicate no available position
            }
            else
            {
                ShooterPlatformAvailability[availablePlatform] = false;
                return availablePlatform;
            }
        }
        public override bool HasSpotForTowerPair()
        {
            return ShooterPlatformAvailability.Where(kv => kv.Value).Count() >= 2;
        }

        // Get consecutive positions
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
                    break; // Return first available consecutive pair
                }
            }

            return consecutivePairs;
        }

        // Frees platform position when shooter is removed
        public override void FreePlatformAtPosition(Vector3 position)
        {
            if (ShooterPlatformAvailability.ContainsKey(position))
                ShooterPlatformAvailability[position] = true;
        }
    }
}