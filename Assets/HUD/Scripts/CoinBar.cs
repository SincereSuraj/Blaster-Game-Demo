using DG.Tweening;
using HappyLemonGames.Blast;
using TMPro;
using UnityEngine;

public class CoinBar : MonoBehaviour
{
    private const string COIN_STAR_PE_KEY = "stars";
    [SerializeField] private RectTransform coinIcon;
    [SerializeField] private TMP_Text coinValue;
    [SerializeField] private AudioClip coinFillSfx;

    private int coins;
    private bool isAnimating = false;
    void Start()
    {
        coins = GameManager.Instance.Coins;
        coinValue.text = coins.ToString();
        GameManager.onCoinValueChanged += OnCoinValueChanged;
    }
    private void OnCoinValueChanged(int oldValue, int newValue)
    {
        coins = newValue;
        coinValue.text = coins.ToString();
        if (newValue - oldValue == 1)
            AnimateCoin();
    }
    private void AnimateCoin()
    {
        AudioManager.Instance.PlaySFX(coinFillSfx);
        ParticleEffectsRenderer.Instance.ActivateEffect(COIN_STAR_PE_KEY);
        if (isAnimating)
            return;

        isAnimating = true;
        transform.DOShakePosition(0.3f).OnComplete(() =>
        {
            isAnimating = false;
        });
    }
}