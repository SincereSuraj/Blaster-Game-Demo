using UnityEngine;

public class GameManager : Singleton<GameManager>
{
    private const string LEVELSAVE_KEY = "ThisisBlastCurrentLevel";
    private int currentLevel;

    public int CurreLevel { get { return currentLevel; } }

    void Start()
    {
        currentLevel = PlayerPrefs.GetInt(LEVELSAVE_KEY, 1);
    }

    public void LoadNextLevel(int completedLevel)
    {
        currentLevel++;

    }
    public void LoadSameLevel(int level)
    {
        
    }
}
