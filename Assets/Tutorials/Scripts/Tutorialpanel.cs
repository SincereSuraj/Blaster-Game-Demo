using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Manages tutorial sequence progression and screen transitions
    public class Tutorialpanel : MonoBehaviour
    {
        [SerializeField] private List<GameObject> tutorialSequence = new();
        [SerializeField] private bool hasTimeScaledPause = false;
        private int sequenceCounter = 0;
        private HUD parentHUD;

        // Initializes tutorial sequence and displays first screen
        void Start()
        {
            parentHUD = GetComponentInParent<HUD>();
            tutorialSequence[sequenceCounter].SetActive(true);
            if (hasTimeScaledPause) Time.timeScale = 0;
        }

        // Advances to next tutorial screen or closes tutorial when complete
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