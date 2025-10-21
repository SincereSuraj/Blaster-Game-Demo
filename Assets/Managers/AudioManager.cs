using Solo.MOST_IN_ONE;
using UnityEngine;

public class AudioManager : Singleton<AudioManager>
{
    [SerializeField] private AudioSource backgroundMusic;
    [SerializeField] private AudioSource sfxSource;

    private void Start()
    {
        GameSceneManager.Instance.onSceneLoadComplete += StartBgSound;
    }
    private void StartBgSound(string sceneName)
    {
        PlayBackgroundMusic();
        MuteSfxSource(GameManager.Instance.SfxMute < 0.5f);
        MuteBgSource(GameManager.Instance.BgMute < 0.5f);
        EnableHaptics(GameManager.Instance.HapticsEnabled < 0.5f);
    }
    public void PlaySFX(AudioClip clip)
    {
        sfxSource.PlayOneShot(clip);
    }
    public void PlayBackgroundMusic()
    {
        backgroundMusic.loop = true;
        backgroundMusic.Play();
    }
    public void MuteBgSource(bool newState)
    {
        backgroundMusic.mute = newState;
        GameManager.Instance.BgMute = newState ? 0 : 1;
    }
    public void MuteSfxSource(bool newState)
    {
        sfxSource.mute = newState;
        GameManager.Instance.SfxMute = newState ? 0 : 1;
    }
    public void EnableHaptics(bool newState)
    {
        Most_HapticFeedback.HapticsEnabled = newState;
        GameManager.Instance.HapticsEnabled = newState ? 0 : 1;
    }
}
