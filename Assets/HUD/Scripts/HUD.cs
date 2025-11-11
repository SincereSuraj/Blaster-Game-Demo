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
    /// <summary>
    /// Manages all UI panels, game progress, and user interface interactions
    /// Handles game state transitions, powerups, settings, and visual feedback
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public const string CONFETTI_EFFECT_NAME = "confetti";

        /// <summary>
        /// Defines all available UI panel types for state management
        /// </summary>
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
        [SerializeField] private RectTransform powerupBar;
        [SerializeField] private PowerupSelectUI[] powerups;

        [Header("Pig Goal")]
        [SerializeField] private PiggyGoalUIBlock pigGoalRef;
        [SerializeField] private float pigGoalPosY = -300f;

        [Header("Win Panel")]
        [SerializeField] private RectTransform winConfettiRect;
        [SerializeField] private Image winPanelBackground;
        [SerializeField] private RectTransform winTitle;
        [SerializeField] private TMP_Text winPanelLevelText;
        [SerializeField] private RectTransform newFeatureParent;
        [SerializeField] private GameObject newFeatureLockedLabel, newFeatureUnlockedLabel;
        [SerializeField] private Image newFeatureImage;
        [SerializeField] private Image newFeatureImageFill;
        [SerializeField] private TMP_Text newFeaturePercentage;
        [SerializeField] private RectTransform WinCoinSpawnPos;
        [SerializeField] private TMP_Text winCoinValue;
        [SerializeField] private GameObject winPanelButtonsParent;

        [Header("Setting Panel")]
        [SerializeField] private Slider sfxToggle;
        [SerializeField] private Slider bgToggle;
        [SerializeField] private Slider hapticsToggle;

        [Header("Audio Clip")]
        [SerializeField] private AudioClip popupOpen;
        [SerializeField] private AudioClip popupClose;
        [SerializeField] private AudioClip winConfetti;
        [SerializeField] private AudioClip itemSpawn;
        [SerializeField] private AudioClip itemFill;

        private PanelType activePanel;
        private int currentLevel;
        private int totalNumberOfBlocks = 0;
        private int numberofBlocksBroken = 0;
        private int numberOfPiggyBlocks = 0;
        private int coins;

        // ===== INITIALIZATION =====

        /// <summary>
        /// Initializes UI components and subscribes to game events
        /// Sets up button listeners for settings panel
        /// </summary>
        void Start()
        {
            activePanel = PanelType.MainPanel;

            GameSceneManager.Instance.onSceneLoadComplete += SceneStart;
            TrayDataController.onBlockBroken += LevelProgress;
            TrayDataController.onGameWon += GameWon;
            TowerContoller.onGameLost += GameLost;

            sfxToggle.handleRect.GetComponent<Button>().onClick.AddListener(SfxToggle);
            bgToggle.handleRect.GetComponent<Button>().onClick.AddListener(BgToggle);
            hapticsToggle.handleRect.GetComponent<Button>().onClick.AddListener(HapticsToggle);
        }

        /// <summary>
        /// Sets up UI elements when game scene loads
        /// Configures level display, progress bars, and special objectives
        /// </summary>
        /// <param name="sceneName">Name of the loaded scene</param>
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

            powerupBar.DOMoveY(powerupBar.position.y + 200f, 0.3f).SetUpdate(true);
        }

        // ===== POWERUP MANAGEMENT =====

        /// <summary>
        /// Checks and updates powerup states based on current level
        /// Locks/unlocks powerups and updates their display
        /// </summary>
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

        /// <summary>
        /// Rewards powerup items with visual spawn animation
        /// Used when players unlock new powerups or receive rewards
        /// </summary>
        /// <param name="spawnPosition">UI position to spawn items from</param>
        /// <param name="powerupName">Name of the powerup to reward</param>
        /// <param name="quantity">Number of powerups to add</param>
        public void RewardPowerup(RectTransform spawnPosition, string powerupName, int quantity)
        {
            PowerupSelectUI powerup = powerups.Where(powerup => powerup.name == powerupName).FirstOrDefault();
            if (powerup != default)
            {
                TMP_Text counter = powerup.countText;
                int value = int.Parse(counter.text);
                Vector3 originalPosition = powerup.unlockedButton.transform.position;
                StartCoroutine(IESpawnItem(spawnPosition.position, powerupName, 5, () =>
                {
                    value++;
                    counter.text = value.ToString();
                    AudioManager.Instance.PlaySFX(itemFill);
                    powerup.unlockedButton.transform.DOShakePosition(0.3f);
                }));
            }
        }

        // ===== TUTORIAL SYSTEM =====

        /// <summary>
        /// Checks and displays tutorial panel for new players
        /// Shows level-specific tutorial content when available
        /// </summary>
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

        /// <summary>
        /// Closes tutorial panel and returns to main game UI
        /// </summary>
        public void CloseTutorial()
        {
            activePanel = PanelType.MainPanel;
            tutorialPanel.SetActive(false);
            mainPanel.SetActive(true);
        }

        // ===== INPUT HANDLING =====

        /// <summary>
        /// Handles escape key input for panel navigation
        /// Provides back button functionality throughout the UI
        /// </summary>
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

        // ===== GAME STATE HANDLERS =====

        /// <summary>
        /// Handles game win state with visual effects and rewards
        /// Triggers win panel animation sequence
        /// </summary>
        /// <param name="winCoin">Number of coins awarded for winning</param>
        private void GameWon(int winCoin)
        {
            GameManager.Instance.LevelCompleteAndRestingWinPanel(winCoin);
            activePanel = PanelType.WinPanel;
            setUiInfo(winCoin);
        }

        /// <summary>
        /// Handles game lose state and shows giveup panel
        /// </summary>
        private void GameLost()
        {
            activePanel = PanelType.GiveupPanel;
            giveupPanel.SetActive(true);
        }

        /// <summary>
        /// Updates level progress bar when blocks are broken
        /// Handles special piggy block counting and effects
        /// </summary>
        /// <param name="brokenBlock">The block that was broken</param>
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

        // ===== UI PANEL MANAGEMENT =====

        /// <summary>
        /// Opens settings panel with current audio/haptics state
        /// </summary>
        public void OpenSettings()
        {
            activePanel = PanelType.SettingPanel;
            settingPanel.SetActive(true);
            AudioManager.Instance.PlaySFX(popupOpen);
            SetSwitch();
        }

        /// <summary>
        /// Closes settings panel and returns to main game
        /// </summary>
        public void CloseSettings()
        {
            activePanel = PanelType.MainPanel;
            settingPanel.SetActive(false);
            AudioManager.Instance.PlaySFX(popupClose);
        }

        /// <summary>
        /// Opens lost/giveup panel for retry options
        /// </summary>
        public void OpenLostPanel()
        {
            activePanel = PanelType.LosePanel;
            losePanel.SetActive(true);
            AudioManager.Instance.PlaySFX(popupClose);
        }

        /// <summary>
        /// Exits application (for standalone builds)
        /// </summary>
        public void GoToHome()
        {
            Application.Quit();
            AudioManager.Instance.PlaySFX(popupClose);
        }

        /// <summary>
        /// Loads next level in progression
        /// </summary>
        public void PlayNextLevel()
        {
            GameManager.Instance.LoadNextLevel(currentLevel);
            AudioManager.Instance.PlaySFX(popupOpen);
        }

        /// <summary>
        /// Reloads current level for retry
        /// </summary>
        public void PlaySameLevel()
        {
            GameManager.Instance.LoadSameLevel(currentLevel);
            AudioManager.Instance.PlaySFX(popupOpen);
        }

        // ===== COIN MANAGEMENT =====

        /// <summary>
        /// Adds one coin to player's total
        /// </summary>
        public void AddOneCoin()
        {
            GameManager.Instance.AddCoin(1);
        }

        /// <summary>
        /// Coroutine: Spawns items with visual effects and incremental counting
        /// Used for coin rewards and powerup animations
        /// </summary>
        /// <param name="spawnPosition">World position to spawn items</param>
        /// <param name="itemName">Type of item to spawn</param>
        /// <param name="quantity">Number of items to spawn</param>
        /// <param name="incrementer">Callback for each item collected</param>
        /// <param name="interval">Time between item spawns</param>
        private IEnumerator IESpawnItem(Vector3 spawnPosition, string itemName = "coins", int quantity = 1, Action incrementer = null, float interval = 0.15f)
        {
            AudioManager.Instance.PlaySFX(itemSpawn);
            for (int i = 0; i < quantity; i++)
            {
                GetItemEffect.mInstance.GetItem(itemName, 1, spawnPosition, null, GetItemEffectType.Explostion_First, incrementer);
                yield return new WaitForSeconds(interval);
            }
        }

        // ===== WIN PANEL MANAGEMENT =====

        /// <summary>
        /// Configures win panel with level completion data and feature progress
        /// </summary>
        /// <param name="winCoin">Coins awarded for level completion</param>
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
            StartCoroutine(IEWinPanelSequence(winCoin, increament, currentFeatureProgress));
        }

        /// <summary>
        /// Coroutine: Animates win panel fade-in and coin reward effects
        /// Handles background fade, title animation, and feature progress display
        /// </summary>
        /// <param name="winCoin">Coins to award</param>
        /// <param name="featureProgress">Progress increment for new feature</param>
        /// <param name="currentValue">Current feature progress value</param>
        private IEnumerator IEWinPanelSequence(int winCoin, float featureProgress, float currentValue)
        {
            winPanel.SetActive(true);
            ParticleEffectsRenderer.Instance.ActivateEffect(CONFETTI_EFFECT_NAME, true);
            AudioManager.Instance.PlaySFX(winConfetti);
            RectTransform winLevel = winPanelLevelText.GetComponent<RectTransform>();
            float targetTitlePosY = winTitle.position.y, targetFeaturePosY = newFeatureParent.position.y;
            winTitle.localScale = Vector3.zero;
            winLevel.localScale = Vector3.zero;

            Color backgroundColor = winPanelBackground.color;
            backgroundColor.a = 0f;
            winPanelBackground.color = backgroundColor;
            //Fade-in background
            yield return new WaitForSeconds(0.4f);
            while (backgroundColor.a < 1f)
            {
                backgroundColor.a += Time.deltaTime * 3;
                winPanelBackground.color = backgroundColor;
                yield return null;
            }

            //Scale-in title
            float titleScale = 0f;
            winTitle.position = winConfettiRect.position;
            while (titleScale < 1.5f)
            {
                titleScale += Time.deltaTime * 50f;
                winTitle.localScale = Vector3.one * Mathf.Clamp01(titleScale);
                winLevel.localScale = Vector3.one * Mathf.Clamp01(titleScale - 0.5f);
                yield return null;
            }
            yield return new WaitForSeconds(0.7f);

            // Move title and next feature into position
            float winTitlePosY = winConfettiRect.position.y;
            float nextFeaturePosY = WinCoinSpawnPos.position.y;
            float centerX = WinCoinSpawnPos.position.x;
            newFeatureParent.position = WinCoinSpawnPos.position;
            newFeatureParent.gameObject.SetActive(true);

            StartCoroutine(IENewFeatureFill(featureProgress, currentValue));
            while (winTitlePosY <= targetTitlePosY)
            {
                winTitlePosY += Time.deltaTime * 1200f;
                nextFeaturePosY += Time.deltaTime * 1200f;
                winTitle.position = new Vector3(centerX, winTitlePosY, 0);
                newFeatureParent.position = new Vector3(centerX, nextFeaturePosY, 0);
                yield return null;
            }
            while (nextFeaturePosY <= targetFeaturePosY)
            {
                nextFeaturePosY += Time.deltaTime * 1200f;
                newFeatureParent.position = new Vector3(centerX, nextFeaturePosY, 0);
                yield return null;
            }

            //Enable win coin, spawn effect
            WinCoinSpawnPos.gameObject.SetActive(true);
            StartCoroutine(IESpawnItem(WinCoinSpawnPos.position, "coins", winCoin, () => AddOneCoin(), 0.1f));

            //Enable next and restart buttons after delay
            yield return new WaitForSeconds(0.5f);
            winPanelButtonsParent.SetActive(true);
        }

        /// <summary>
        /// Coroutine: Animates new feature progress fill with visual feedback
        /// Shows feature unlocking progression with percentage display
        /// </summary>
        /// <param name="featureProgress">Progress to add to current value</param>
        /// <param name="currentValue">Starting progress value</param>
        private IEnumerator IENewFeatureFill(float featureProgress, float currentValue)
        {
            float maxFill = currentValue + featureProgress;

            while (currentValue < maxFill)
            {
                currentValue += Time.deltaTime * 0.3f;      //slow down the next feature filling so that move animation ends first
                newFeatureImageFill.fillAmount = currentValue;
                newFeaturePercentage.text = $"{currentValue * 100:0}%";
                yield return null;
            }

            if (maxFill > 0.98f)
            {
                maxFill = 1f;
                newFeatureLockedLabel.SetActive(false);
                newFeatureUnlockedLabel.SetActive(true);
                ParticleEffectsRenderer.Instance.ActivateEffect(CONFETTI_EFFECT_NAME, true);
                AudioManager.Instance.PlaySFX(winConfetti);
                newFeatureImage.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
            }

            currentValue = maxFill;
            newFeatureImageFill.fillAmount = currentValue;
            newFeaturePercentage.text = $"{currentValue * 100:0}%";
        }

        // ===== SETTINGS PANEL CONTROLS =====

        /// <summary>
        /// Sets toggle switches to match current audio/haptics settings
        /// </summary>
        private void SetSwitch()
        {
            sfxToggle.value = GameManager.Instance.SfxMute ? 0 : 1;
            bgToggle.value = GameManager.Instance.BgMute ? 0 : 1;
            hapticsToggle.value = GameManager.Instance.HapticsEnabled ? 1 : 0;
        }

        /// <summary>
        /// Toggles SFX audio mute state
        /// </summary>
        private void SfxToggle()
        {
            bool newState = !GameManager.Instance.SfxMute;
            sfxToggle.value = newState ? 0 : 1;
            AudioManager.Instance.MuteSfxSource(newState);
        }

        /// <summary>
        /// Toggles background music mute state
        /// </summary>
        private void BgToggle()
        {
            bool newState = !GameManager.Instance.BgMute;
            bgToggle.value = newState ? 0 : 1;
            AudioManager.Instance.MuteBgSource(newState);
        }

        /// <summary>
        /// Toggles haptic feedback enabled state
        /// </summary>
        private void HapticsToggle()
        {
            bool newState = !GameManager.Instance.HapticsEnabled;
            hapticsToggle.value = newState ? 1 : 0;
            AudioManager.Instance.EnableHaptics(newState);
        }

        // ===== CLEANUP =====

        /// <summary>
        /// Clean up event subscriptions to prevent memory leaks
        /// </summary>
        private void OnDestroy()
        {
            TrayDataController.onBlockBroken -= LevelProgress;
            TrayDataController.onGameWon -= GameWon;
            TowerContoller.onGameLost -= GameLost;

            if (GameSceneManager.Instance != null)
                GameSceneManager.Instance.onSceneLoadComplete -= SceneStart;
        }
    }

    // ===== SUPPORTING CLASSES =====

    /// <summary>
    /// Represents a powerup UI element with unlock state and count display
    /// Used in the powerup selection bar at bottom of screen
    /// </summary>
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