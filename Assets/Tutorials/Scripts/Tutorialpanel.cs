using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages tutorial sequence progression and screen transitions
    /// Handles multi-step tutorial flows with optional time scaling pauses
    /// </summary>
    public class Tutorialpanel : MonoBehaviour
    {
        [SerializeField] private List<GameObject> tutorialSequence = new();
        [SerializeField] private bool hasTimeScaledPause = false;
        private int sequenceCounter = 0;
        private HUD parentHUD;

        /// <summary>
        /// Initializes tutorial sequence and displays first screen
        /// Sets up time scaling if configured for pause during tutorial
        /// </summary>
        void Start()
        {
            parentHUD = GetComponentInParent<HUD>();
            tutorialSequence[sequenceCounter].SetActive(true);
            if (hasTimeScaledPause) Time.timeScale = 0;
        }

        /// <summary>
        /// Advances to next tutorial screen or closes tutorial when complete
        /// Handles screen transitions and final tutorial cleanup
        /// </summary>
        public void TotorialClicked()
        {
            tutorialSequence[sequenceCounter++].SetActive(false);
            if (sequenceCounter >= tutorialSequence.Count)
            {
                if (hasTimeScaledPause) Time.timeScale = 1;
                parentHUD.CloseTutorial();
                return;
            }

            tutorialSequence[sequenceCounter].SetActive(true);
        }
    }
}