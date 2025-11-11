using System;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages game state, player progress, and persistent data across sessions
    /// Central hub for game configuration, progression, and player preferences
    /// </summary>
    public class GameManager : Singleton<GameManager>
    {
        private const string LEVELSAVE_KEY = "ThisisBlastCurrentLevel";
        private const string COIN_KEY = "ThisisBlastCoins";
        private const string NEW_FEATURE_INDEX_KEY = "ThisisBlastNewFeatureIndex";
        private const string NEW_FEATURE_PROGRESS_KEY = "ThisisBlastNewFeatureProgress";
        private const string BACKGROUP_MUSIC_MUTE_KEY = "ThisisBlastBgMute";
        private const string SFX_MUTE_KEY = "ThisisBlastSfxMute";
        private const string HAPTICS_ENABLED_KEY = "ThisisBlastHapticsEnabled";
        public static readonly int[] powerupUnlockLevel = new int[4] { 10, 15, 20, 25 };

        [SerializeField] private TutorialList tutorialdataController;
        [SerializeField] private FeatureList newFeatureListController;
        [SerializeField] private int MaxLevel = 20;

        private int currentLevel;
        private int coins;
        private int newFeatureIndex;
        private float newFeatureProgress;
        private bool sfxMute = false;
        private bool bgMuted = false;
        private bool hapticsEnabled = true;
        private int cacheCoin = 0;

        // ===== PUBLIC PROPERTIES WITH PERSISTENCE =====

        /// <summary>
        /// Current player level with automatic PlayerPrefs saving
        /// </summary>
        public int CurrentLevel
        {
            get { return currentLevel; }
            private set
            {
                currentLevel = value;
                PlayerPrefs.SetInt(LEVELSAVE_KEY, currentLevel);
            }
        }

        /// <summary>
        /// Player coin balance with automatic PlayerPrefs saving
        /// </summary>
        public int Coins
        {
            get { return coins; }
            private set
            {
                coins = value;
                PlayerPrefs.SetInt(COIN_KEY, coins);
            }
        }

        /// <summary>
        /// Index of currently active new feature with automatic saving
        /// </summary>
        public int NewFeatureIndex
        {
            get { return newFeatureIndex; }
            private set
            {
                newFeatureIndex = value;
                PlayerPrefs.SetInt(NEW_FEATURE_INDEX_KEY, newFeatureIndex);
            }
        }

        /// <summary>
        /// Progress toward unlocking next feature (0-1 range) with automatic saving
        /// </summary>
        public float NewFeatureProgress
        {
            get { return newFeatureProgress; }
            private set
            {
                newFeatureProgress = value;
                PlayerPrefs.SetFloat(NEW_FEATURE_PROGRESS_KEY, newFeatureProgress);
            }
        }

        /// <summary>
        /// SFX mute state with automatic PlayerPrefs saving
        /// </summary>
        public bool SfxMute
        {
            get { return sfxMute; }
            set
            {
                sfxMute = value;
                PlayerPrefs.SetInt(SFX_MUTE_KEY, sfxMute ? 1 : 0);
            }
        }

        /// <summary>
        /// Background music mute state with automatic PlayerPrefs saving
        /// </summary>
        public bool BgMute
        {
            get { return bgMuted; }
            set
            {
                bgMuted = value;
                PlayerPrefs.SetInt(BACKGROUP_MUSIC_MUTE_KEY, bgMuted ? 1 : 0);
            }
        }

        /// <summary>
        /// Haptic feedback enabled state with automatic PlayerPrefs saving
        /// </summary>
        public bool HapticsEnabled
        {
            get { return hapticsEnabled; }
            set
            {
                hapticsEnabled = value;
                PlayerPrefs.SetInt(HAPTICS_ENABLED_KEY, hapticsEnabled ? 1 : 0);
            }
        }

        /// <summary>
        /// Event triggered when coin value changes, providing old and new values
        /// </summary>
        public static Action<int, int> onCoinValueChanged;      // < old coin value, new coin value>

        // ===== INITIALIZATION =====

        /// <summary>
        /// Initializes game data from player preferences on startup
        /// Sets up default values for new players and configures application settings
        /// </summary>
        void Start()
        {
            currentLevel = PlayerPrefs.GetInt(LEVELSAVE_KEY, 1);
            coins = PlayerPrefs.GetInt(COIN_KEY, 0);
            newFeatureIndex = PlayerPrefs.GetInt(NEW_FEATURE_INDEX_KEY, 0);
            newFeatureProgress = PlayerPrefs.GetFloat(NEW_FEATURE_PROGRESS_KEY, 0);
            sfxMute = PlayerPrefs.GetInt(SFX_MUTE_KEY, 0) == 1;
            bgMuted = PlayerPrefs.GetInt(BACKGROUP_MUSIC_MUTE_KEY, 0) == 1;
            hapticsEnabled = PlayerPrefs.GetInt(HAPTICS_ENABLED_KEY, 1) == 1;

            GameSceneSelect();
            Application.targetFrameRate = 60;
            onCoinValueChanged?.Invoke(coins, coins);
        }

        /// <summary>
        /// Saves cached coins when application quits to prevent data loss
        /// </summary>
        private void OnApplicationQuit()
        {
            if (cacheCoin > 0)
            {
                Coins += cacheCoin;
                SaveLevelCompleteData();
            }
        }

        // ===== SCENE MANAGEMENT =====

        /// <summary>
        /// Determines which game scene to load based on current level progression
        /// Loads hard levels every 10th level for variety
        /// </summary>
        private void GameSceneSelect()
        {
            if (currentLevel % 10 == 9)
            {
                GameSceneManager.Instance.LoadHardLevelGameSceneAsync();
            }
            else
            {
                GameSceneManager.Instance.LoadGameSceneAsync();
            }
        }

        /// <summary>
        /// Loads next level and saves progression data
        /// </summary>
        /// <param name="completedLevel">The level that was just completed</param>
        public void LoadNextLevel(int completedLevel)
        {
            SaveLevelCompleteData();
            GameSceneSelect();
        }

        /// <summary>
        /// Saves level completion data and updates feature progression
        /// Advances to next feature when progress reaches 100%
        /// </summary>
        private void SaveLevelCompleteData()
        {
            CurrentLevel++;
            CurrentLevel = Mathf.Clamp(currentLevel, 0, MaxLevel);
            NewFeatureProgress += newFeatureListController.GetFeatureOfIndex(NewFeatureIndex).progressPerLevel * 0.01f;
            if (NewFeatureProgress > 0.98f)
            {
                NewFeatureIndex++;
                NewFeatureProgress = 0f;
            }
            cacheCoin = 0;
        }

        /// <summary>
        /// Restarts current level without saving progress or awarding coins
        /// </summary>
        /// <param name="level">Current level to restart</param>
        public void LoadSameLevel(int level)
        {
            cacheCoin = 0;
            GameSceneSelect();
        }

        // ===== PROGRESSION MANAGEMENT =====

        /// <summary>
        /// Caches win coins for later saving when level completion is confirmed
        /// </summary>
        /// <param name="winCoin">Number of coins earned from level completion</param>
        public void LevelCompleteAndRestingWinPanel(int winCoin)
        {
            cacheCoin = winCoin;
        }

        /// <summary>
        /// Retrieves tutorial prefab for specific level if available
        /// </summary>
        /// <param name="level">Level number to get tutorial for</param>
        /// <returns>Tutorial prefab or null if no tutorial for this level</returns>
        public GameObject GetTutorialPrefab(int level)
        {
            return tutorialdataController.GetTutorialPrefab(level);
        }

        /// <summary>
        /// Gets current active feature information for UI display
        /// </summary>
        /// <returns>FeatureInfo containing sprite and progression data</returns>
        public FeatureInfo GetActiveFeatureInfo()
        {
            return newFeatureListController.GetFeatureOfIndex(NewFeatureIndex);
        }

        // ===== CURRENCY MANAGEMENT =====

        /// <summary>
        /// Adds coins to player inventory and triggers change event
        /// </summary>
        /// <param name="addValue">Number of coins to add</param>
        public void AddCoin(int addValue)
        {
            onCoinValueChanged?.Invoke(Coins, Coins + addValue);
            Coins += addValue;
        }

        /// <summary>
        /// Removes coins from player inventory (for purchases)
        /// </summary>
        /// <param name="decValue">Number of coins to remove</param>
        public void DecreaseCoin(int decValue)
        {
            Coins -= decValue;
        }
    }
}