using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HappyLemonGames.Blast
{
    // Manages scene loading with visual feedback and progress tracking
    public class GameSceneManager : Singleton<GameSceneManager>
    {
        public const string GAME_SCENE_NAME = "GameScene";
        public const string HARD_LEVEL_GAME_SCENE_NAME = "HardLevelGameScene";

        [SerializeField] private GameObject loadingScreenCanvas;
        [SerializeField] private Slider loadingBar;

        private AsyncOperation gameSceneLoadOperation;
        public Action<string> onSceneLoadComplete;

        // Starts asynchronous loading of game scene
        public void LoadGameSceneAsync()
        {
            gameSceneLoadOperation = SceneManager.LoadSceneAsync(GAME_SCENE_NAME, LoadSceneMode.Single);
            gameSceneLoadOperation.allowSceneActivation = false;
            StartCoroutine(IELoadingScreen(HARD_LEVEL_GAME_SCENE_NAME));
        }
        public void LoadHardLevelGameSceneAsync()
        {
            gameSceneLoadOperation = SceneManager.LoadSceneAsync(HARD_LEVEL_GAME_SCENE_NAME, LoadSceneMode.Single);
            gameSceneLoadOperation.allowSceneActivation = false;
            StartCoroutine(IELoadingScreen(HARD_LEVEL_GAME_SCENE_NAME));
        }
        // Manages loading screen display and progress updates
        private IEnumerator IELoadingScreen(string loadedSceneName)
        {
            loadingBar.maxValue = 1;
            loadingBar.minValue = 0;
            loadingBar.value = 0;
            loadingScreenCanvas.SetActive(true);

            while (gameSceneLoadOperation.progress < 0.85f)
            {
                loadingBar.value = gameSceneLoadOperation.progress;
                yield return null;
            }

            gameSceneLoadOperation.allowSceneActivation = true;
            loadingBar.value = 1;
            yield return new WaitForSeconds(1f);

            onSceneLoadComplete?.Invoke(loadedSceneName);
            loadingScreenCanvas.SetActive(false);
        }
    }
}