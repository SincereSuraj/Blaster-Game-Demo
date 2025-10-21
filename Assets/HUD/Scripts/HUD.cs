using GIE;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    enum PanelType
    {
        TutorialPanel,
        MainPanel,
        SettingPanel,
        WinPanel,
        GiveupPanel,
        LosePanel
    }
    [Header("Panels Parent")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingPanel, winPanel, giveupPanel, losePanel, tutorialPanel;

    [Header("Main Panel UI")]
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Slider levelProgress;

    [Header("Coin Bar")]
    [SerializeField] private Transform coinIcon;
    [SerializeField] private TMP_Text coinValue;

    [Header("Win Panel")]
    [SerializeField] private TMP_Text winPanelLevelText;
    [SerializeField] private TMP_Text newFeatureLabel;
    [SerializeField] private Image newFeatureImage;
    [SerializeField] private Image newFeatureImageFill;
    [SerializeField] private TMP_Text newFeaturePercentage;
    [SerializeField] private Transform WinCoinGroup;
    [SerializeField] private TMP_Text winCoinValue;


    [Header("Setting Panel")]
    [SerializeField] private Slider sfxToggle;
    [SerializeField] private Slider bgToggle;
    [SerializeField] private Slider hapticsToggle;

    [Header("Audio Clip")]
    [SerializeField] private AudioClip popupOpen;
    [SerializeField] private AudioClip popupClose;

    [SerializeField] private AudioClip winConfetti;
    [SerializeField] private AudioClip coinFill;


    private PanelType activePanel;

    private CanvasGroup winPanelGroup;
    private int currentLevel;
    private int totalNumberOfBlocks = 0;
    private int numberofBlocksBroken = 0;
    private int coins;
    void Start()
    {
        activePanel = PanelType.MainPanel;
        winPanelGroup = winPanel.GetComponent<CanvasGroup>();

        GameSceneManager.Instance.onSceneLoadComplete += SceneStart;
        TrayDataController.onBlockBroken += LevelProgress;
        TrayDataController.onGameWon += GameWon;
        TowerContoller.onGameLost += GameLost;

        sfxToggle.onValueChanged.AddListener(SfxToggle);
        bgToggle.onValueChanged.AddListener(BgToggle);
        hapticsToggle.onValueChanged.AddListener(HapticsToggle);
    }
    public void SceneStart(string sceneName)
    {
        currentLevel = GameManager.Instance.CurreLevel;
        totalNumberOfBlocks = TrayDataController.Instance.TotalNumberOfBlocks;
        numberofBlocksBroken = 0;

        levelText.text = $"Level {currentLevel}";
        levelProgress.maxValue = totalNumberOfBlocks;
        levelProgress.minValue = 0;
        levelProgress.value = 0;

        CheckTutorial();
        coins = GameManager.Instance.Coins;
        coinValue.text = coins.ToString();
    }

    private void CheckTutorial()
    {
        GameObject tutorialRef = GameManager.Instance.GetTutorialPrefab(currentLevel);
        if (tutorialRef != null)
        {
            activePanel = PanelType.TutorialPanel;
            Instantiate(tutorialRef, tutorialPanel.transform);
            tutorialPanel.SetActive(true);
        }
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            switch (activePanel)
            {
                case PanelType.MainPanel:
                    activePanel = PanelType.SettingPanel;
                    settingPanel.SetActive(true);
                    break;
                case PanelType.SettingPanel:
                    activePanel = PanelType.MainPanel;
                    settingPanel.SetActive(false);
                    break;
                case PanelType.WinPanel:
                    //use main menu 
                    break;
                case PanelType.GiveupPanel:
                    activePanel = PanelType.LosePanel;
                    losePanel.SetActive(true);
                    break;
                case PanelType.LosePanel:
                    //go to main menu
                    break;
                default:
                    Debug.Log(activePanel + " has not been handled");
                    break;
            }
        }
    }
    private void OnDestroy()
    {
        TrayDataController.onBlockBroken -= LevelProgress;
        TrayDataController.onGameWon -= GameWon;
        TowerContoller.onGameLost -= GameLost;

        if (GameSceneManager.Instance != null)
            GameSceneManager.Instance.onSceneLoadComplete -= SceneStart;
    }

    private void GameWon(int winCoin)
    {
        GameManager.Instance.LevelCompleteAndRestingWinPanel(winCoin);
        activePanel = PanelType.WinPanel;
        setUiInfo(winCoin);
        AudioManager.Instance.PlaySFX(winConfetti);
    }

    private void GameLost()
    {
        activePanel = PanelType.GiveupPanel;
        giveupPanel.SetActive(true);
    }
    public void CloseTutorial()
    {
        activePanel = PanelType.MainPanel;
        tutorialPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    //UI, on button click methods
    public void OpenSettings()
    {
        activePanel = PanelType.SettingPanel;
        settingPanel.SetActive(true);
        AudioManager.Instance.PlaySFX(popupOpen);
    }
    public void CloseSettings()
    {
        activePanel = PanelType.MainPanel;
        settingPanel.SetActive(false);
        AudioManager.Instance.PlaySFX(popupClose);
    }
    public void OpenLostPanel()
    {
        activePanel = PanelType.LosePanel;
        losePanel.SetActive(true);
        AudioManager.Instance.PlaySFX(popupClose);
    }
    public void GoToHome()
    {
        //Go to main menu
        Application.Quit();
        AudioManager.Instance.PlaySFX(popupClose);
    }
    public void PlayNextLevel()
    {
        GameManager.Instance.LoadNextLevel(currentLevel);
        AudioManager.Instance.PlaySFX(popupOpen);
    }
    public void PlaySameLevel()
    {
        GameManager.Instance.LoadSameLevel(currentLevel);
        AudioManager.Instance.PlaySFX(popupOpen);
    }

    //Main Panel
    private void LevelProgress(Block _)
    {
        numberofBlocksBroken++;
        levelProgress.value = numberofBlocksBroken;
    }

    //Coin Bar
    public void AddOneCoin()
    {
        coins++;
        AudioManager.Instance.PlaySFX(coinFill);
        GameManager.Instance.AddCoin(1);
        coinValue.text = coins.ToString();
    }
    public void AddCoin(int addValue)
    {
        coins += addValue;
        GameManager.Instance.AddCoin(addValue);
        coinValue.text = coins.ToString();
    }
    public bool DecreaseCoin(int decValue)
    {
        if (decValue <= coins)
        {
            coins -= decValue;
            GameManager.Instance.DecreaseCoin(decValue);
            coinValue.text = coins.ToString();

            return true;
        }
        return false;
    }

    //Win Panel
    public void setUiInfo(int winCoin)
    {
        winPanelLevelText.text = $"Level {currentLevel}";

        FeatureInfo featureInfo = GameManager.Instance.GetActiveFeatureInfo();
        newFeatureImage.sprite = featureInfo.featureSprite;
        newFeatureImageFill.sprite = featureInfo.featureSprite;
        float increament = featureInfo.progressPerLevel * 0.01f;
        //reward Coins
        winCoinValue.text = winCoin.ToString();
        StartCoroutine(IEFadeInWinPanel(0.5f, winCoin, increament));
    }
    private IEnumerator IEFadeInWinPanel(float delay, int winCoin, float featureProgress)
    {
        winPanel.SetActive(true);
        winPanelGroup.alpha = 0f;
        yield return new WaitForSeconds(delay);
        while (winPanelGroup.alpha < 1f)
        {
            winPanelGroup.alpha += Time.deltaTime;
            yield return null;
        }
        GetItemEffect.mInstance.GetItem("coins", winCoin, WinCoinGroup.position, null,
           GetItemEffectType.Explostion_First,
           () => AddOneCoin());
        StartCoroutine(IENewFeatureFill(featureProgress));
    }
    private IEnumerator IENewFeatureFill(float featureProgress)
    {
        float currentFill = GameManager.Instance.NewFeatureProgress;
        float maxFill = currentFill + featureProgress;
        while (currentFill < maxFill)
        {
            currentFill += Time.deltaTime;
            newFeatureImageFill.fillAmount = currentFill;
            newFeaturePercentage.text = $"{currentFill * 100:0}%";
            yield return null;
        }
        if (maxFill > 0.98f)
        {
            maxFill = 1f;
            newFeatureLabel.text = "Feature Unlocked";
            newFeatureImageFill.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
        }
        currentFill = maxFill;
        newFeatureImageFill.fillAmount = currentFill;
        newFeaturePercentage.text = $"{currentFill * 100:0}%";
    }


    // setting Panel
    private void SfxToggle(float value)
    {
        AudioManager.Instance.MuteSfxSource(sfxToggle.value < 0.5f);
    }
    private void BgToggle(float value)
    {
        AudioManager.Instance.MuteBgSource(sfxToggle.value < 0.5f);
    }
    private void HapticsToggle(float value)
    {
        AudioManager.Instance.EnableHaptics(sfxToggle.value < 0.5f);
    }
}
