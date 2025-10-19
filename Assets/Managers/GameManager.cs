using UnityEngine;

public class GameManager : Singleton<GameManager>
{
    private const string LEVELSAVE_KEY = "ThisisBlastCurrentLevel";
    private const string COIN_KEY = "ThisisBlastCoins";
    private const string NEW_FEATURE_INDEX_KEY = "ThisisBlastNewFeatureIndex";
    private const string NEW_FEATURE_PROGRESS_KEY = "ThisisBlastNewFeatureProgress";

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
            PlayerPrefs.SetInt(NEW_FEATURE_INDEX_KEY, coins);
        }
    }
    public float NewFeatureProgress
    {
        get { return newFeatureProgress; }
        private set
        {
            newFeatureProgress = value;
            PlayerPrefs.SetFloat(NEW_FEATURE_PROGRESS_KEY, coins);
        }
    }
    void Start()
    {
        currentLevel = PlayerPrefs.GetInt(LEVELSAVE_KEY, 1);
        coins = PlayerPrefs.GetInt(COIN_KEY, 0);
        newFeatureIndex = PlayerPrefs.GetInt(NEW_FEATURE_INDEX_KEY, 0);
        newFeatureProgress = PlayerPrefs.GetFloat(NEW_FEATURE_PROGRESS_KEY, 0);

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
        NewFeatureProgress += 0.25f;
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

    public Sprite GetActiveFeatureImage()
    {
        FeatureInfo newFeatureInfo = newFeatureListController.GetFeatureOfIndex(NewFeatureIndex);
        if (newFeatureInfo != null)
            return newFeatureInfo.featureSprite;

        return null;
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
