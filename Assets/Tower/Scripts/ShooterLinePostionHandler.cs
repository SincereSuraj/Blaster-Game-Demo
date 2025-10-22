using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Manages shooter platform positions and availability for tower placement
    public class ShooterLinePostionHandler : TowerGridPositionHandler
    {
        Dictionary<Vector3, bool> ShooterPlatformAvailability;

        // Sets up grid positions and initializes platform availability
        public override int SetupGridForCount(int gridX, int elementCount)
        {
            base.SetupGridForCount(gridX, elementCount);
            ShooterPlatformAvailability = activePlatform.ToDictionary(platform => platform.position, platform => true);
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

        // Frees platform position when shooter is removed
        public override void FreePlatformAtPosition(Vector3 position)
        {
            if (ShooterPlatformAvailability.ContainsKey(position))
                ShooterPlatformAvailability[position] = true;
        }
    }
}