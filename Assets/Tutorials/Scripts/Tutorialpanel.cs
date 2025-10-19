using System.Collections.Generic;
using UnityEngine;

public class Tutorialpanel : MonoBehaviour
{
    [SerializeField] private List<GameObject> tutorialSequence = new();

    private int sequenceCounter = 0;
    private HUD parentHUD;
    void Start()
    {
        parentHUD = GetComponentInParent<HUD>();
        tutorialSequence[sequenceCounter].SetActive(true);
    }
    public void TotorialClicked()
    {
        tutorialSequence[sequenceCounter++].SetActive(false);
        if (sequenceCounter >= tutorialSequence.Count)
        {
            parentHUD.CloseTutorial();
            return;
        }

        tutorialSequence[sequenceCounter].SetActive(true);
    }
}
