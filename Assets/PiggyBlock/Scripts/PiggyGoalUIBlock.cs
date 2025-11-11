using DG.Tweening;
using System;
using TMPro;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// UI element that displays piggy block goal counter with animated entrance
    /// Shows the number of piggy blocks required and animates into position
    /// </summary>
    public class PiggyGoalUIBlock : MonoBehaviour
    {
        [Header("UI References")]
        public CanvasGroup parentGroup;
        public TMP_Text pigCountText;

        [Header("Animation Settings")]
        public float animTime = 1;

        private float animationTargetPosY = 820f;
        private Action onAnimationComplete;

        // ===== INITIALIZATION =====

        /// <summary>
        /// Configures the piggy goal UI block with count and animation parameters
        /// </summary>
        /// <param name="count">Number of piggy blocks required for this goal</param>
        /// <param name="animationTargetPosY">Final Y position for the animation</param>
        /// <param name="onAnimationComplete">Callback triggered when animation finishes</param>
        public void SetupPiggyBlock(int count, float animationTargetPosY, Action onAnimationComplete = null)
        {
            UpdatePiggyCount(count);
            this.animationTargetPosY = animationTargetPosY;
            this.onAnimationComplete = onAnimationComplete;
        }

        // ===== ANIMATION SEQUENCE =====

        /// <summary>
        /// Starts the entrance animation sequence on object creation
        /// Moves the UI element to target position with easing and destroys on completion
        /// </summary>
        private void Start()
        {
            transform.DOMoveY(animationTargetPosY, animTime).SetDelay(0.2f).SetEase(Ease.InBack)
                .OnComplete(() =>
                {
                    onAnimationComplete?.Invoke();
                    Destroy(gameObject);
                });
        }

        // ===== UTILITY METHODS =====

        /// <summary>
        /// Updates the piggy count display while animation is active
        /// </summary>
        /// <param name="newCount">Updated count of remaining piggy blocks</param>
        public void UpdatePiggyCount(int newCount)
        {
            pigCountText.text = newCount.ToString();
        }

        /// <summary>
        /// Immediately completes the animation and triggers completion callback
        /// Useful for skipping animation when needed
        /// </summary>
        public void CompleteAnimationImmediately()
        {
            // Kill any ongoing tween
            DOTween.Kill(transform);

            // Set final position
            transform.position = new Vector3(transform.position.x, animationTargetPosY, transform.position.z);

            // Trigger completion callback
            onAnimationComplete?.Invoke();
            Destroy(gameObject);
        }

        /// <summary>
        /// Cancels the animation without triggering completion callback
        /// Useful when the goal is no longer relevant
        /// </summary>
        public void CancelAnimation()
        {
            DOTween.Kill(transform);
            Destroy(gameObject);
        }
    }
}