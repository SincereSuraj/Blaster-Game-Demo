using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ShooterLinePostionHandler : TowerGridPositionHandler
{
    Dictionary<Vector3, bool> ShooterPlatformAvailability;
    public override void SetupGridForCount(int gridX, int elementCount)
    {
        base.SetupGridForCount(gridX, elementCount);
        ShooterPlatformAvailability = activePlatform.ToDictionary(platform => platform.position, platform => true);
    }
    public override Vector3 GetWorldPosition(int index)
    {
        Vector3 availablePlatform = ShooterPlatformAvailability.FirstOrDefault(kv => kv.Value).Key;
        if(availablePlatform != null)
        {
            ShooterPlatformAvailability[availablePlatform] = false;
            return availablePlatform;
        }
        else
        {
            Debug.LogWarning("No available shooter platforms!");
            return Vector3.down;
        }
    }
    public override void FreePlatformAtPosition(Vector3 position)
    {
        Debug.Log("Releasing Position : " +  position);
        if(ShooterPlatformAvailability.ContainsKey(position))
            ShooterPlatformAvailability[position] = true;
    }
}
