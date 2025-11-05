using UnityEngine;
using System.Collections;
using HappyLemonGames.Blast;

public class CameraShake : MonoBehaviour
{
    private Coroutine shakeCoroutine = null;
    private void Start()
    {
        TrayDataController.onBlockBroken += ShakeOnBlockBreak;
    }
    private void OnDestroy()
    {
        TrayDataController.onBlockBroken -= ShakeOnBlockBreak;
    }
    private void ShakeOnBlockBreak(Block _)
    {
        if (shakeCoroutine == null)
            shakeCoroutine = StartCoroutine(Shake());
    }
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
