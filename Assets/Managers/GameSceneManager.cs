using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameSceneManager : Singleton<GameSceneManager>
{
    private const string GAME_SCENE_NAME = "GameScene";

    [SerializeField] private GameObject loadingScreenCanvas;
    [SerializeField] private Slider loadingBar;
    [SerializeField] private TMP_Text loadPercentage;

    private AsyncOperation gameSceneLoadOperation;
    public Action<string> onSceneLoadComplete;
    public void LoadGameSceneAsync()
    {
        gameSceneLoadOperation = SceneManager.LoadSceneAsync(GAME_SCENE_NAME, LoadSceneMode.Single);
        gameSceneLoadOperation.allowSceneActivation = false;
        StartCoroutine(IELoadingScreen());
    }
    private IEnumerator IELoadingScreen()
    {
        loadingBar.maxValue = 1;
        loadingBar.minValue = 0;
        loadingBar.value = 0;
        loadingScreenCanvas.SetActive(true);
        while (gameSceneLoadOperation.progress < 0.85f)
        {
            loadingBar.value = gameSceneLoadOperation.progress;
            loadPercentage.text = $"{gameSceneLoadOperation.progress * 100:00.00}%";
            yield return null;
        }
        gameSceneLoadOperation.allowSceneActivation = true;
        loadingBar.value = 1;
        loadPercentage.text = "100%";
        yield return new WaitForSeconds(1f);
        onSceneLoadComplete?.Invoke(GAME_SCENE_NAME);
        loadingScreenCanvas.SetActive(false);
    }
}
