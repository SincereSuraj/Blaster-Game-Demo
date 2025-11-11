using Solo.MOST_IN_ONE;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages all audio playback, background music, sound effects, and haptic feedback
    /// Centralized audio controller that handles mute states and scene-specific audio
    /// </summary>
    public class AudioManager : Singleton<AudioManager>
    {
        [SerializeField] private AudioSource backgroundMusic;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip hardLevelBackgroundSound;

        // ===== INITIALIZATION =====

        /// <summary>
        /// Subscribes to scene load events for audio initialization
        /// Ensures audio starts when new scene is fully loaded
        /// </summary>
        private void Start()
        {
            GameSceneManager.Instance.onSceneLoadComplete += StartBgSound;
        }

        /// <summary>
        /// Initializes audio settings when new scene loads
        /// Applies saved mute states and starts appropriate background music
        /// </summary>
        /// <param name="sceneName">Name of the loaded scene for music selection</param>
        private void StartBgSound(string sceneName)
        {
            PlayBackgroundMusic(sceneName);
            MuteSfxSource(GameManager.Instance.SfxMute);
            MuteBgSource(GameManager.Instance.BgMute);
            EnableHaptics(GameManager.Instance.HapticsEnabled);
        }

        // ===== AUDIO PLAYBACK METHODS =====

        /// <summary>
        /// Plays single sound effect clip without interrupting other SFX
        /// </summary>
        /// <param name="clip">Audio clip to play as sound effect</param>
        public void PlaySFX(AudioClip clip)
        {
            sfxSource.PlayOneShot(clip);
        }

        /// <summary>
        /// Starts looping background music based on scene type
        /// Uses different music for hard levels vs normal levels
        /// </summary>
        /// <param name="sceneName">Scene name to determine appropriate background music</param>
        public void PlayBackgroundMusic(string sceneName)
        {
            if (sceneName.Equals(GameSceneManager.HARD_LEVEL_GAME_SCENE_NAME))
                backgroundMusic.clip = hardLevelBackgroundSound;

            backgroundMusic.loop = true;
            backgroundMusic.Play();
        }

        // ===== AUDIO SETTINGS CONTROL =====

        /// <summary>
        /// Toggles background music mute state and saves preference
        /// </summary>
        /// <param name="newState">True to mute, false to unmute background music</param>
        public void MuteBgSource(bool newState)
        {
            backgroundMusic.mute = newState;
            GameManager.Instance.BgMute = newState;
        }

        /// <summary>
        /// Toggles sound effects mute state and saves preference
        /// </summary>
        /// <param name="newState">True to mute, false to unmute sound effects</param>
        public void MuteSfxSource(bool newState)
        {
            sfxSource.mute = newState;
            GameManager.Instance.SfxMute = newState;
        }

        /// <summary>
        /// Enables or disables haptic feedback system-wide
        /// </summary>
        /// <param name="newState">True to enable haptics, false to disable</param>
        public void EnableHaptics(bool newState)
        {
            Most_HapticFeedback.HapticsEnabled = newState;
            GameManager.Instance.HapticsEnabled = newState;
        }

        /// <summary>
        /// Clean up event subscriptions to prevent memory leaks
        /// </summary>
        private void OnDestroy()
        {
            if (GameSceneManager.Instance != null)
                GameSceneManager.Instance.onSceneLoadComplete -= StartBgSound;
        }
    }
}