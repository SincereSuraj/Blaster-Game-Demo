using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameSceneManager : Singleton<GameSceneManager>
{
    private const string GAME_SCENE_NAME = "GameSene";

    [SerializeField] private GameObject loadingScreenCanvas;
    [SerializeField] private Slider loadingBar;
    [SerializeField] private TMP_Text loadPercentage;

    private AsyncOperation gameSceneLoadOperation;
    public Action<string> onSceneLoadComplete;
    public void LoadGameSceneAsync()
    {
        gameSceneLoadOperation = SceneManager.LoadSceneAsync(GAME_SCENE_NAME, LoadSceneMode.Additive);
        gameSceneLoadOperation.allowSceneActivation = false;
        StartCoroutine(IELoadingScreen());
    }
    private IEnumerator IELoadingScreen()
    {
        loadingBar.value = 0;
        loadingScreenCanvas.SetActive(true);
        while (gameSceneLoadOperation.isDone)
        {
            loadingBar.value = gameSceneLoadOperation.progress;
            loadPercentage.text = $"{gameSceneLoadOperation.progress:d2}%";
            yield return null;
        }
        gameSceneLoadOperation.allowSceneActivation = true;
        yield return new WaitForSeconds(1f);
        onSceneLoadComplete?.Invoke(GAME_SCENE_NAME);
        loadingScreenCanvas.SetActive(false);
    }
}
