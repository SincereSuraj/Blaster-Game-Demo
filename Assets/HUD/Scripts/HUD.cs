using DG.Tweening;
using GIE;
using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HappyLemonGames.Blast
{
    // Manages all UI panels, game progress, and user interface interactions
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
        [SerializeField] private GameObject piggyMarkerGroup;
        [SerializeField] private TMP_Text piggyBlockText;
        [SerializeField] private GameObject piggyClearedTick;

        [Header("Powerup Bar")]
        [SerializeField] private PowerupSelectUI[] powerups;

        [Header("Coin Bar")]
        [SerializeField] private Transform coinIcon;
        [SerializeField] private TMP_Text coinValue;

        [Header("Pig Goal")]
        [SerializeField] private PiggyGoalUIBlock pigGoalRef;
        [SerializeField] private float pigGoalPosY = -300f;

        [Header("Win Panel")]
        [SerializeField] private TMP_Text winPanelLevelText;
        [SerializeField] private TMP_Text newFeatureLabel;
        [SerializeField] private Image newFeatureImage;
        [SerializeField] private Image newFeatureImageFill;
        [SerializeField] private TMP_Text newFeaturePercentage;
        [SerializeField] private RectTransform WinCoinSpawnPos;
        [SerializeField] private TMP_Text winCoinValue;

        [Header("Setting Panel")]
        [SerializeField] private Slider sfxToggle;
        [SerializeField] private Slider bgToggle;
        [SerializeField] private Slider hapticsToggle;

        [Header("Audio Clip")]
        [SerializeField] private AudioClip popupOpen;
        [SerializeField] private AudioClip popupClose;
        [SerializeField] private AudioClip winConfetti;
        [SerializeField] private AudioClip itemSpawn;
        [SerializeField] private AudioClip coinFill;
        [SerializeField] private AudioClip itemFill;

        private PanelType activePanel;
        private CanvasGroup winPanelGroup;
        private int currentLevel;
        private int totalNumberOfBlocks = 0;
        private int numberofBlocksBroken = 0;
        private int numberOfPiggyBlocks = 0;
        private int coins;

        // Initializes UI components and subscribes to game events
        void Start()
        {
            activePanel = PanelType.MainPanel;
            winPanelGroup = winPanel.GetComponent<CanvasGroup>();

            GameSceneManager.Instance.onSceneLoadComplete += SceneStart;
            TrayDataController.onBlockBroken += LevelProgress;
            TrayDataController.onGameWon += GameWon;
            TowerContoller.onGameLost += GameLost;

            sfxToggle.handleRect.GetComponent<Button>().onClick.AddListener(SfxToggle);
            bgToggle.handleRect.GetComponent<Button>().onClick.AddListener(BgToggle);
            hapticsToggle.handleRect.GetComponent<Button>().onClick.AddListener(HapticsToggle);

            coins = GameManager.Instance.Coins;
            coinValue.text = coins.ToString();
        }

        // Sets up UI elements when game scene loads
        public void SceneStart(string sceneName)
        {
            currentLevel = GameManager.Instance.CurrentLevel;
            totalNumberOfBlocks = TrayDataController.Instance.TotalNumberOfBlocks;
            numberofBlocksBroken = 0;

            levelText.text = $"Level <size=37px><voffset=-3px>{currentLevel}</voffset></size>";
            levelProgress.maxValue = totalNumberOfBlocks;
            levelProgress.minValue = 0;
            levelProgress.value = 0;

            checkPowerups();
            CheckTutorial();

            numberOfPiggyBlocks = TrayDataController.Instance.NumberOfPiggyBlocks;
            if (numberOfPiggyBlocks > 0)
            {
                levelProgress.transform.localScale = Vector3.zero;
                piggyMarkerGroup.SetActive(true);
                piggyBlockText.text = numberOfPiggyBlocks.ToString();
                Vector3 spawnPos = transform.position + new Vector3(0, pigGoalPosY, 0);
                Instantiate(pigGoalRef, spawnPos, Quaternion.identity, transform).SetupPiggyBlock(numberOfPiggyBlocks, 
                            levelProgress.transform.position.y,
                            () => levelProgress.transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack));
            }
        }

        //======Bottom Bar Powerups========
        //check state of powerup
        private void checkPowerups()
        {
            foreach (PowerupSelectUI powerup in powerups)
            {
                bool state = currentLevel >= powerup.unlockLevel;
                powerup.lockedButton.SetActive(!state);
                powerup.unlockedButton.SetActive(state);

                //Setting up dummy value for demo
                //read value and update UI for real case
                if (currentLevel == powerup.unlockLevel)
                    powerup.countText.text = 0.ToString();
            }
        }
        //Add 5 powerups for free when first unlocked
        public void RewardPowerup(RectTransform spawnPosition, string powerupName, int quantity)
        {
            PowerupSelectUI powerup = powerups.Where(powerup => powerup.name == powerupName).FirstOrDefault();
            if (powerup != default)
            {
                TMP_Text counter = powerup.countText;
                int value = int.Parse(counter.text);

                StartCoroutine(IESpawnItem(spawnPosition.position, powerupName, 5, () =>
                {
                    value++;
                    counter.text = value.ToString();
                    AudioManager.Instance.PlaySFX(itemFill);
                }));
            }
        }
        // Checks and displays tutorial panel for new players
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
                    case PanelType.GiveupPanel:
                        activePanel = PanelType.LosePanel;
                        losePanel.SetActive(true);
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

        // Handles game win state with visual effects and rewards
        private void GameWon(int winCoin)
        {
            GameManager.Instance.LevelCompleteAndRestingWinPanel(winCoin);
            activePanel = PanelType.WinPanel;
            setUiInfo(winCoin);
            AudioManager.Instance.PlaySFX(winConfetti);
        }

        // Handles game lose state and shows giveup panel
        private void GameLost()
        {
            activePanel = PanelType.GiveupPanel;
            giveupPanel.SetActive(true);
        }

        // Closes tutorial panel and returns to main game UI
        public void CloseTutorial()
        {
            activePanel = PanelType.MainPanel;
            tutorialPanel.SetActive(false);
            mainPanel.SetActive(true);
        }

        // UI Button Methods
        public void OpenSettings()
        {
            activePanel = PanelType.SettingPanel;
            settingPanel.SetActive(true);
            AudioManager.Instance.PlaySFX(popupOpen);
            SetSwitch();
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

        // Updates level progress bar when blocks are broken
        private void LevelProgress(Block brokenBlock)
        {
            if (brokenBlock.BlockColor.Equals(BlockColor.Pig))
            {
                GetItemEffect_3D.mInstance.GetItem("coins", 1, brokenBlock.transform.position, null, () => AddOneCoin());
                numberOfPiggyBlocks--;
                if (numberOfPiggyBlocks <= 0)
                {
                    piggyBlockText.gameObject.SetActive(false);
                    piggyClearedTick.SetActive(true);
                }
                else
                {
                    piggyBlockText.text = numberOfPiggyBlocks.ToString();
                }
            }

            //Default case
            numberofBlocksBroken++;
            levelProgress.value = numberofBlocksBroken;
        }

        // Coin Management Methods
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
        private IEnumerator IESpawnItem(Vector3 spawnPosition, string itemName = "coins", int quantity = 1, Action incrementer = null, float interval = 0.15f)
        {
            for (int i = 0; i < quantity; i++)
            {
                GetItemEffect.mInstance.GetItem(itemName, 1, spawnPosition, null, GetItemEffectType.Explostion_First, incrementer);
                AudioManager.Instance.PlaySFX(itemSpawn);
                yield return new WaitForSeconds(interval);
            }
        }
        // Configures win panel with level completion data
        public void setUiInfo(int winCoin)
        {
            winPanelLevelText.text = $"Level {currentLevel}";

            FeatureInfo featureInfo = GameManager.Instance.GetActiveFeatureInfo();

            newFeatureImage.sprite = featureInfo.featureSprite;
            newFeatureImageFill.sprite = featureInfo.featureSprite;
            float increament = featureInfo.progressPerLevel * 0.01f;
            float currentFeatureProgress = GameManager.Instance.NewFeatureProgress;

            newFeatureImageFill.fillAmount = currentFeatureProgress;
            newFeaturePercentage.text = $"{currentFeatureProgress * 100:0}%";

            winCoinValue.text = winCoin.ToString();
            StartCoroutine(IEFadeInWinPanel(0.5f, winCoin, increament, currentFeatureProgress));
        }

        // Animates win panel fade-in and coin reward effects
        private IEnumerator IEFadeInWinPanel(float delay, int winCoin, float featureProgress, float currentValue)
        {
            winPanel.SetActive(true);
            winPanelGroup.alpha = 0f;
            yield return new WaitForSeconds(delay);

            while (winPanelGroup.alpha < 1f)
            {
                winPanelGroup.alpha += Time.deltaTime;
                yield return null;
            }

            StartCoroutine(IESpawnItem(WinCoinSpawnPos.position, "coins", winCoin, () => AddOneCoin(), 0.1f));
            StartCoroutine(IENewFeatureFill(featureProgress, currentValue));
        }

        // Animates new feature progress fill with visual feedback
        private IEnumerator IENewFeatureFill(float featureProgress, float currentValue)
        {
            float maxFill = currentValue + featureProgress;

            while (currentValue < maxFill)
            {
                currentValue += Time.deltaTime;
                newFeatureImageFill.fillAmount = currentValue;
                newFeaturePercentage.text = $"{currentValue * 100:0}%";
                yield return null;
            }

            if (maxFill > 0.98f)
            {
                maxFill = 1f;
                newFeatureLabel.text = "Feature Unlocked";
                newFeatureImage.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
            }

            currentValue = maxFill;
            newFeatureImageFill.fillAmount = currentValue;
            newFeaturePercentage.text = $"{currentValue * 100:0}%";
        }

        // Settings Panel Audio/Haptics Controls
        private void SetSwitch()
        {
            sfxToggle.value = GameManager.Instance.SfxMute ? 0 : 1;
            bgToggle.value = GameManager.Instance.BgMute ? 0 : 1;
            hapticsToggle.value = GameManager.Instance.HapticsEnabled ? 1 : 0;
        }

        private void SfxToggle()
        {
            bool newState = !GameManager.Instance.SfxMute;
            sfxToggle.value = newState ? 0 : 1;
            AudioManager.Instance.MuteSfxSource(newState);
        }

        private void BgToggle()
        {
            bool newState = !GameManager.Instance.BgMute;
            bgToggle.value = newState ? 0 : 1;
            AudioManager.Instance.MuteBgSource(newState);
        }

        private void HapticsToggle()
        {
            bool newState = !GameManager.Instance.HapticsEnabled;
            hapticsToggle.value = newState ? 1 : 0;
            AudioManager.Instance.EnableHaptics(newState);
        }
    }
    [Serializable]
    public class PowerupSelectUI
    {
        public string name;
        public int unlockLevel;
        public GameObject lockedButton;
        public GameObject unlockedButton;
        public TMP_Text countText;
    }
}