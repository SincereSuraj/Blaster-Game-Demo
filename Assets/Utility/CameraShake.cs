using UnityEngine;
using System.Collections;
using HappyLemonGames.Blast;

/// <summary>
/// Provides camera shake effects for impactful game events
/// Creates screen vibration feedback when blocks are broken
/// </summary>
public class CameraShake : MonoBehaviour
{
    private Coroutine shakeCoroutine = null;

    /// <summary>
    /// Sets up event subscription for block break notifications
    /// </summary>
    private void Start()
    {
        TrayDataController.onBlockBroken += ShakeOnBlockBreak;
    }

    /// <summary>
    /// Cleans up event subscriptions to prevent memory leaks
    /// </summary>
    private void OnDestroy()
    {
        TrayDataController.onBlockBroken -= ShakeOnBlockBreak;
    }

    /// <summary>
    /// Triggers camera shake effect when any block is broken
    /// Prevents multiple simultaneous shake coroutines
    /// </summary>
    /// <param name="_">Block parameter (unused)</param>
    private void ShakeOnBlockBreak(Block _)
    {
        if (shakeCoroutine == null)
            shakeCoroutine = StartCoroutine(Shake());
    }

    /// <summary>
    /// Coroutine: Creates camera shake effect with random offset movements
    /// Returns camera to original position after shake completion
    /// </summary>
    /// <param name="duration">Total time the shake effect lasts</param>
    /// <param name="magnitude">Intensity of the shake movement</param>
    private IEnumerator Shake(float duration = 0.03f, float magnitude = 0.005f)
    {
        Vector3 originalPos = transform.localPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            transform.localPosition = originalPos + new Vector3(x, y, 0f);

            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.localPosition = originalPos;
        shakeCoroutine = null;
    }
}