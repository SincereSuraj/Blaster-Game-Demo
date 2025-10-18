using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ShooterLinePostionHandler : TowerGridPositionHandler
{
    Dictionary<Vector3, bool> ShooterPlatformAvailability;
    public override int SetupGridForCount(int gridX, int elementCount)
    {
        base.SetupGridForCount(gridX, elementCount);
        ShooterPlatformAvailability = activePlatform.ToDictionary(platform => platform.position, platform => true);
        return 1;
    }
    public override Vector3 GetWorldPosition(int index)
    {
        Vector3 availablePlatform = ShooterPlatformAvailability.FirstOrDefault(kv => kv.Value).Key;
        if (availablePlatform == default || availablePlatform == null)
        {
            return Vector3.down;    // using Vector3.Down for false result
        }
        else
        {
            ShooterPlatformAvailability[availablePlatform] = false;
            return availablePlatform;
        }
    }
    public override void FreePlatformAtPosition(Vector3 position)
    {
        if (ShooterPlatformAvailability.ContainsKey(position))
            ShooterPlatformAvailability[position] = true;
    }
}
