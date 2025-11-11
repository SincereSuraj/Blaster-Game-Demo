using DG.Tweening;
using TMPro;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages coin display in the UI bar with animation effects
    /// Handles coin value updates and visual feedback for coin collection
    /// </summary>
    public class CoinBar : MonoBehaviour
    {
        private const string COIN_STAR_PE_KEY = "stars";
        [SerializeField] private RectTransform coinIcon;
        [SerializeField] private TMP_Text coinValue;
        [SerializeField] private AudioClip coinFillSfx;

        private int coins;
        private bool isAnimating = false;

        // ===== INITIALIZATION =====

        /// <summary>
        /// Initialize coin display with current coin value and subscribe to change events
        /// </summary>
        void Start()
        {
            coins = GameManager.Instance.Coins;
            coinValue.text = coins.ToString();
            GameManager.onCoinValueChanged += OnCoinValueChanged;
        }

        // ===== COIN VALUE MANAGEMENT =====

        /// <summary>
        /// Handles coin value changes with visual updates and animations
        /// Only animates for single coin increments to prevent spam
        /// </summary>
        /// <param name="oldValue">Previous coin count</param>
        /// <param name="newValue">Updated coin count</param>
        private void OnCoinValueChanged(int oldValue, int newValue)
        {
            coins = newValue;
            coinValue.text = coins.ToString();
            if (newValue - oldValue == 1)
                AnimateCoin();
        }

        /// <summary>
        /// Animates coin icon with shake effect and particle system
        /// Prevents multiple simultaneous animations
        /// </summary>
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

        /// <summary>
        /// Clean up event subscriptions to prevent memory leaks
        /// </summary>
        private void OnDestroy()
        {
            GameManager.onCoinValueChanged -= OnCoinValueChanged;
        }
    }
}