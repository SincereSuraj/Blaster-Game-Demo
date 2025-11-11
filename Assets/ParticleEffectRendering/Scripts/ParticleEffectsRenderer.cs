using UnityEngine;
using System.Collections.Generic;
using System;
using System.Collections;

public class ParticleEffectsRenderer : Singleton<ParticleEffectsRenderer>
{
    [Serializable]
    public class RenderEffectPair
    {
        public string name;
        public Camera renderCamera;
        public ParticleSystem effect;
        public RenderTexture renderTexture;
        [HideInInspector] public bool isActive;
        public Coroutine activeCoroutine;
    }

    [Header("Registered Effect Pairs")]
    public List<RenderEffectPair> effectPairs = new List<RenderEffectPair>();

    private Dictionary<string, RenderEffectPair> effectDict;
    private void Start()
    {
        effectDict = new Dictionary<string, RenderEffectPair>();
        foreach (var pair in effectPairs)
        {
            if (pair.renderCamera == null || pair.renderTexture == null)
            {
                Debug.LogWarning($"ParticleEffectsRenderer: RenderEffectPair '{pair.name}' is missing a Camera or RenderTexture reference.");
                continue;
            }

            effectDict.Add(pair.name, pair);
            ClearRenderTexture(pair.renderTexture);
            pair.effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pair.effect.gameObject.SetActive(false);
            pair.renderCamera.enabled = false;
            pair.isActive = false;
        }
    }
    /// <summary>
    /// Clears the specified RenderTexture by setting it as active and clearing it.
    /// </summary>
    public void ClearRenderTexture(RenderTexture renderTexture)
    {
        RenderTexture.active = renderTexture;
        GL.Clear(true, true, Color.clear);
        RenderTexture.active = null;
    }
    /// <summary>
    /// Activates a specific render effect by name.
    /// </summary>
    public void ActivateEffect(string effectName,bool allowOverlap = false)
    {
        if (!effectDict.ContainsKey(effectName))
        {
            Debug.LogWarning($"ParticleEffectsRenderer: No effect found with the name '{effectName}'.");
            return;
        }
        SetActive(effectDict[effectName],allowOverlap);
    }

    /// <summary>
    /// Starts rendering the active camera/effect to its RenderTexture.
    /// </summary>
    private void SetActive(RenderEffectPair pair, bool allowOverlap)
    {
        if (pair.isActive)
        {
            if(!allowOverlap)
                return;

            pair.effect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            pair.effect.Clear();
            StopCoroutine(pair.activeCoroutine);
        }
        else
        {
            pair.renderCamera.enabled = true;
            pair.effect.gameObject.SetActive(true);
            pair.isActive = true;
        }
        pair.effect.Play();
        pair.activeCoroutine = StartCoroutine(IERenderEffectStop(pair));
    }
    private IEnumerator IERenderEffectStop(RenderEffectPair pair)
    {
        yield return new WaitForSeconds(pair.effect.main.duration);
        pair.effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        pair.effect.gameObject.SetActive(false);
        yield return null;
        pair.renderCamera.Render();
        yield return null;
        pair.renderCamera.enabled = false;
        pair.isActive = false;
    }


    /// <summary>
    /// Updates all active cameras to ensure rendering is refreshed.
    /// </summary>
    private void LateUpdate()
    {
        foreach (var pair in effectPairs)
        {
            if (pair.isActive)
            {
                pair.renderCamera.Render();
            }
        }
    }
}

