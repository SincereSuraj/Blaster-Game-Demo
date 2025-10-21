using UnityEngine;

public class GameManager : Singleton<GameManager>
{
    private const string LEVELSAVE_KEY = "ThisisBlastCurrentLevel";
    private const string COIN_KEY = "ThisisBlastCoins";
    private const string NEW_FEATURE_INDEX_KEY = "ThisisBlastNewFeatureIndex";
    private const string NEW_FEATURE_PROGRESS_KEY = "ThisisBlastNewFeatureProgress";
    private const string BACKGROUP_MUSIC_MUTE_KEY = "ThisisBlastBgMute";
    private const string SFX_MUTE_KEY = "ThisisBlastSfxMute";
    private const string HAPTICS_ENABLED_KEY = "ThisisBlastHapticsEnabled";

    [SerializeField] private TutorialList tutorialdataController;
    [SerializeField] private FeatureList newFeatureListController;

    //Player Stats, Stored in Playerprefs for easier save system
    private int currentLevel;
    private int coins;
    private int newFeatureIndex;
    private float newFeatureProgress;
    public int CurreLevel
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


    private int sfxMute = 1;
    private int bgMuted = 1;
    private int hapticsEnabled = 1;
    public int SfxMute
    {
        get { return sfxMute; }
        set
        {
            sfxMute = value;
            PlayerPrefs.SetInt(SFX_MUTE_KEY, sfxMute);
        }
    }
    public int BgMute
    {
        get { return bgMuted; }
        set
        {
            bgMuted = value;
            PlayerPrefs.SetInt(BACKGROUP_MUSIC_MUTE_KEY, bgMuted);
        }
    }
    public int HapticsEnabled
    {
        get { return hapticsEnabled; }
        set
        {
            hapticsEnabled = value;
            PlayerPrefs.SetInt(HAPTICS_ENABLED_KEY, hapticsEnabled);
        }
    }

    [SerializeField] private int MaxLevel = 20;
    void Start()
    {
        currentLevel = PlayerPrefs.GetInt(LEVELSAVE_KEY, 1);
        coins = PlayerPrefs.GetInt(COIN_KEY, 0);
        newFeatureIndex = PlayerPrefs.GetInt(NEW_FEATURE_INDEX_KEY, 0);
        newFeatureProgress = PlayerPrefs.GetFloat(NEW_FEATURE_PROGRESS_KEY, 0);
        sfxMute = PlayerPrefs.GetInt(SFX_MUTE_KEY, 1);
        bgMuted = PlayerPrefs.GetInt(BACKGROUP_MUSIC_MUTE_KEY, 1);
        hapticsEnabled = PlayerPrefs.GetInt(HAPTICS_ENABLED_KEY, 1);

        GameSceneManager.Instance.LoadGameSceneAsync();
    }
    private void OnApplicationQuit()
    {
        if (cacheCoin > 0)
        {
            Coins += cacheCoin;
            SaveLevelCompleteData();
        }
    }
    public void LoadNextLevel(int completedLevel)
    {
        SaveLevelCompleteData();
        GameSceneManager.Instance.LoadGameSceneAsync();
    }
    private void SaveLevelCompleteData()
    {
        CurreLevel++;
        Mathf.Clamp(currentLevel, 0, MaxLevel);
        NewFeatureProgress += newFeatureListController.GetFeatureOfIndex(NewFeatureIndex).progressPerLevel * 0.01f;
        if (NewFeatureProgress > 0.98f)
        {
            NewFeatureIndex++;
            NewFeatureProgress = 0f;
        }
        cacheCoin = 0;
    }
    public void LoadSameLevel(int level)
    {
        cacheCoin = 0;
        GameSceneManager.Instance.LoadGameSceneAsync();
    }

    private int cacheCoin = 0;
    public void LevelCompleteAndRestingWinPanel(int winCoin)
    {
        cacheCoin = winCoin;
    }
    public GameObject GetTutorialPrefab(int level)
    {
        return tutorialdataController.GetTutorialPrefab(level);
    }

    public FeatureInfo GetActiveFeatureInfo()
    {
        return newFeatureListController.GetFeatureOfIndex(NewFeatureIndex);
    }

    public void AddCoin(int addValue)
    {
        Coins += addValue;
    }
    public void DecreaseCoin(int decValue)
    {
        Coins -= decValue;
    }

}
