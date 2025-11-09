using DG.Tweening;
using System;
using TMPro;
using UnityEngine;

public class PiggyGoalUIBlock : MonoBehaviour
{
    public CanvasGroup parentGroup;
    public TMP_Text pigCountText;
    public float animTime = 1;
    private float animationTargetPosY = 820f;
    private Action onAnimationComplete;
    public void SetupPiggyBlock(int count, float animationTargetPosY, Action onAnimationComplete = null)
    {
        this.animationTargetPosY = animationTargetPosY;
        pigCountText.text = count.ToString();
        this.onAnimationComplete = onAnimationComplete;
    }

    private void Start()
    {
        transform.DOMoveY(animationTargetPosY, animTime).SetDelay(0.5f).SetEase(Ease.InBack)
            .OnComplete(() =>
            {
                onAnimationComplete?.Invoke();
                Destroy(gameObject);
            });
    }
}
