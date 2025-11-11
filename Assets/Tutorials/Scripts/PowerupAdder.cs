using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Provides debug functionality to add powerups during development and testing
    /// Allows quick addition of powerups through inspector button triggers
    /// </summary>
    public class PowerupAdder : MonoBehaviour
    {
        public RectTransform spawnPosition;
        public string powerupName = "slingshot";

        /// <summary>
        /// Adds 5 powerups of the specified type to the player's inventory
        /// Triggers the reward system through the parent HUD component
        /// </summary>
        public void Add5Powerups()
        {
            GetComponentInParent<HUD>().RewardPowerup(spawnPosition, powerupName, 5);
        }
    }
}