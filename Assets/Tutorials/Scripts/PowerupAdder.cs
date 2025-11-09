using UnityEngine;

namespace HappyLemonGames.Blast
{
    public class PowerupAdder : MonoBehaviour
    {
        public RectTransform spawnPosition;
        public string powerupName = "slingshot";
        public void Add5Powerups()
        {
            GetComponentInParent<HUD>().RewardPowerup(spawnPosition, powerupName, 5);
        }
    }
}
