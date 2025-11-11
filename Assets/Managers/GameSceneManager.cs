using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages scene loading with visual feedback and progress tracking
    /// Handles asynchronous scene transitions with loading screen display
    /// </summary>
    public class GameSceneManager : Singleton<GameSceneManager>
    {
        public const string GAME_SCENE_NAME = "GameScene";
        public const string HARD_LEVEL_GAME_SCENE_NAME = "HardLevelGameScene";

        [SerializeField] private GameObject loadingScreen;
        [SerializeField] private Slider loadingBar;

        private AsyncOperation gameSceneLoadOperation;

        /// <summary>
        /// Event triggered when scene loading is complete
        /// Provides name of the loaded scene for initialization purposes
        /// </summary>
        public Action<string> onSceneLoadComplete;

        // ===== SCENE LOADING METHODS =====

        /// <summary>
        /// Starts asynchronous loading of normal game scene
        /// Shows loading screen and prevents immediate scene activation
        /// </summary>
        public void LoadGameSceneAsync()
        {
            gameSceneLoadOperation = SceneManager.LoadSceneAsync(GAME_SCENE_NAME, LoadSceneMode.Single);
            gameSceneLoadOperation.allowSceneActivation = false;
            StartCoroutine(IELoadingScreen(GAME_SCENE_NAME));
        }

        /// <summary>
        /// Starts asynchronous loading of hard level game scene
        /// Shows loading screen and prevents immediate scene activation
        /// </summary>
        public void LoadHardLevelGameSceneAsync()
        {
            gameSceneLoadOperation = SceneManager.LoadSceneAsync(HARD_LEVEL_GAME_SCENE_NAME, LoadSceneMode.Single);
            gameSceneLoadOperation.allowSceneActivation = false;
            StartCoroutine(IELoadingScreen(HARD_LEVEL_GAME_SCENE_NAME));
        }

        // ===== LOADING SCREEN MANAGEMENT =====

        /// <summary>
        /// Coroutine: Manages loading screen display and progress updates
        /// Handles the visual progression bar and scene activation timing
        /// </summary>
        /// <param name="loadedSceneName">Name of the scene being loaded</param>
        private IEnumerator IELoadingScreen(string loadedSceneName)
        {
            loadingBar.maxValue = 1;
            loadingBar.minValue = 0;
            loadingBar.value = 0;
            loadingScreen.SetActive(true);

            // Update progress bar until scene is 85% loaded
            while (gameSceneLoadOperation.progress < 0.85f)
            {
                loadingBar.value = gameSceneLoadOperation.progress;
                yield return null;
            }

            // Allow scene activation and complete the loading process
            gameSceneLoadOperation.allowSceneActivation = true;
            loadingBar.value = 1;
            yield return new WaitForSeconds(1f);

            // Notify subscribers that loading is complete
            onSceneLoadComplete?.Invoke(loadedSceneName);
            loadingScreen.SetActive(false);
        }

        /// <summary>
        /// Gets the current loading progress (0-1) for external monitoring
        /// </summary>
        /// <returns>Current loading progress as float</returns>
        public float GetLoadingProgress()
        {
            return gameSceneLoadOperation?.progress ?? 0f;
        }

        /// <summary>
        /// Checks if a scene load operation is currently in progress
        /// </summary>
        /// <returns>True if currently loading a scene</returns>
        public bool IsLoading()
        {
            return gameSceneLoadOperation != null && !gameSceneLoadOperation.isDone;
        }
    }
}