using NUnit;
using System;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Manages game state, player progress, and persistent data across sessions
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

        public int CurrentLevel
        {
            get { return currentLevel; }
            private set
            {
                currentLevel = value;
                PlayerPrefs.SetInt(LEVELSAVE_KEY, currentLevel);
            }
        }

        public int Coins
        {
            get { return coins; }
            private set
            {
                coins = value;
                PlayerPrefs.SetInt(COIN_KEY, coins);
            }
        }

        public int NewFeatureIndex
        {
            get { return newFeatureIndex; }
            private set
            {
                newFeatureIndex = value;
                PlayerPrefs.SetInt(NEW_FEATURE_INDEX_KEY, newFeatureIndex);
            }
        }

        public float NewFeatureProgress
        {
            get { return newFeatureProgress; }
            private set
            {
                newFeatureProgress = value;
                PlayerPrefs.SetFloat(NEW_FEATURE_PROGRESS_KEY, newFeatureProgress);
            }
        }

        public bool SfxMute
        {
            get { return sfxMute; }
            set
            {
                sfxMute = value;
                PlayerPrefs.SetInt(SFX_MUTE_KEY, sfxMute ? 1 : 0);
            }
        }

        public bool BgMute
        {
            get { return bgMuted; }
            set
            {
                bgMuted = value;
                PlayerPrefs.SetInt(BACKGROUP_MUSIC_MUTE_KEY, bgMuted ? 1 : 0);
            }
        }

        public bool HapticsEnabled
        {
            get { return hapticsEnabled; }
            set
            {
                hapticsEnabled = value;
                PlayerPrefs.SetInt(HAPTICS_ENABLED_KEY, hapticsEnabled ? 1 : 0);
            }
        }

        public static Action<int, int> onCoinValueChanged;      // < old coin value, new coin value>
        // Initializes game data from player preferences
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

        // Saves cached coins when application quits
        private void OnApplicationQuit()
        {
            if (cacheCoin > 0)
            {
                Coins += cacheCoin;
                SaveLevelCompleteData();
            }
        }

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

        // Loads next level and saves progress
        public void LoadNextLevel(int completedLevel)
        {
            SaveLevelCompleteData();
            GameSceneSelect();
        }

        // Saves level completion data and updates feature progress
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

        // Restarts current level without saving progress
        public void LoadSameLevel(int level)
        {
            cacheCoin = 0;
            GameSceneSelect();
        }

        // Caches win coins for later saving
        public void LevelCompleteAndRestingWinPanel(int winCoin)
        {
            cacheCoin = winCoin;
        }

        // Retrieves tutorial prefab for specific level
        public GameObject GetTutorialPrefab(int level)
        {
            return tutorialdataController.GetTutorialPrefab(level);
        }

        // Gets current active feature information
        public FeatureInfo GetActiveFeatureInfo()
        {
            return newFeatureListController.GetFeatureOfIndex(NewFeatureIndex);
        }

        // Adds coins to player inventory
        public void AddCoin(int addValue)
        {
            onCoinValueChanged?.Invoke(Coins, Coins + addValue);
            Coins += addValue;
        }

        // Removes coins from player inventory
        public void DecreaseCoin(int decValue)
        {
            Coins -= decValue;
        }
    }
}