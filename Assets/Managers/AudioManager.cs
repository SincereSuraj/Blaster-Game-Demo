using Solo.MOST_IN_ONE;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Handles all audio playback, background music, and haptic feedback
    public class AudioManager : Singleton<AudioManager>
    {
        [SerializeField] private AudioSource backgroundMusic;
        [SerializeField] private AudioSource sfxSource;

        // Subscribes to scene load events for audio initialization
        private void Start()
        {
            GameSceneManager.Instance.onSceneLoadComplete += StartBgSound;
        }

        // Initializes audio settings when new scene loads
        private void StartBgSound(string sceneName)
        {
            PlayBackgroundMusic();
            MuteSfxSource(GameManager.Instance.SfxMute < 0.5f);
            MuteBgSource(GameManager.Instance.BgMute < 0.5f);
            EnableHaptics(GameManager.Instance.HapticsEnabled < 0.5f);
        }

        // Plays single sound effect clip
        public void PlaySFX(AudioClip clip)
        {
            sfxSource.PlayOneShot(clip);
        }

        // Starts looping background music
        public void PlayBackgroundMusic()
        {
            backgroundMusic.loop = true;
            backgroundMusic.Play();
        }

        // Toggles background music mute state
        public void MuteBgSource(bool newState)
        {
            backgroundMusic.mute = newState;
            GameManager.Instance.BgMute = newState ? 0 : 1;
        }

        // Toggles sound effects mute state
        public void MuteSfxSource(bool newState)
        {
            sfxSource.mute = newState;
            GameManager.Instance.SfxMute = newState ? 0 : 1;
        }

        // Enables or disables haptic feedback
        public void EnableHaptics(bool newState)
        {
            Most_HapticFeedback.HapticsEnabled = newState;
            GameManager.Instance.HapticsEnabled = newState ? 0 : 1;
        }
    }
}