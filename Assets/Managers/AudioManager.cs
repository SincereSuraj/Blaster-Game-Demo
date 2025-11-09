using Solo.MOST_IN_ONE;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Handles all audio playback, background music, and haptic feedback
    public class AudioManager : Singleton<AudioManager>
    {
        [SerializeField] private AudioSource backgroundMusic;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip hardLevelBackgroundSound;
        // Subscribes to scene load events for audio initialization
        private void Start()
        {
            GameSceneManager.Instance.onSceneLoadComplete += StartBgSound;
        }

        // Initializes audio settings when new scene loads
        private void StartBgSound(string sceneName)
        {
            PlayBackgroundMusic(sceneName);
            MuteSfxSource(GameManager.Instance.SfxMute);
            MuteBgSource(GameManager.Instance.BgMute);
            EnableHaptics(GameManager.Instance.HapticsEnabled);
        }

        // Plays single sound effect clip
        public void PlaySFX(AudioClip clip)
        {
            sfxSource.PlayOneShot(clip);
        }

        // Starts looping background music
        public void PlayBackgroundMusic(string sceneName)
        {
            if (sceneName.Equals(GameSceneManager.HARD_LEVEL_GAME_SCENE_NAME))
                backgroundMusic.clip = hardLevelBackgroundSound;

            backgroundMusic.loop = true;
            backgroundMusic.Play();
        }

        // Toggles background music mute state
        public void MuteBgSource(bool newState)
        {
            backgroundMusic.mute = newState;
            GameManager.Instance.BgMute = newState;
        }

        // Toggles sound effects mute state
        public void MuteSfxSource(bool newState)
        {
            sfxSource.mute = newState;
            GameManager.Instance.SfxMute = newState;
        }

        // Enables or disables haptic feedback
        public void EnableHaptics(bool newState)
        {
            Most_HapticFeedback.HapticsEnabled = newState;
            GameManager.Instance.HapticsEnabled = newState;
        }
    }
}