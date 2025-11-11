using UnityEngine;
using System.Collections.Generic;
using System;
using System.Collections;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages particle effect rendering to RenderTextures for UI integration
    /// Handles effect lifecycle, camera rendering, and texture management for visual effects
    /// </summary>
    public class ParticleEffectsRenderer : Singleton<ParticleEffectsRenderer>
    {
        /// <summary>
        /// Represents a particle effect paired with a dedicated camera and render texture
        /// Used for rendering particle effects to UI elements
        /// </summary>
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

        // ===== INITIALIZATION =====

        /// <summary>
        /// Initializes effect dictionary and sets up all particle effect systems
        /// Validates camera and texture references and prepares effects for activation
        /// </summary>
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

        // ===== RENDER TEXTURE MANAGEMENT =====

        /// <summary>
        /// Clears the specified RenderTexture by setting it as active and clearing it
        /// Ensures clean slate for particle effect rendering
        /// </summary>
        /// <param name="renderTexture">RenderTexture to clear</param>
        public void ClearRenderTexture(RenderTexture renderTexture)
        {
            RenderTexture.active = renderTexture;
            GL.Clear(true, true, Color.clear);
            RenderTexture.active = null;
        }

        // ===== EFFECT ACTIVATION CONTROL =====

        /// <summary>
        /// Activates a specific render effect by name with optional overlap control
        /// Used to trigger particle effects like confetti or coin stars in UI
        /// </summary>
        /// <param name="effectName">Name of the effect to activate</param>
        /// <param name="allowOverlap">Whether to allow overlapping activations of the same effect</param>
        public void ActivateEffect(string effectName, bool allowOverlap = false)
        {
            if (!effectDict.ContainsKey(effectName))
            {
                Debug.LogWarning($"ParticleEffectsRenderer: No effect found with the name '{effectName}'.");
                return;
            }
            SetActive(effectDict[effectName], allowOverlap);
        }

        /// <summary>
        /// Starts rendering the active camera/effect to its RenderTexture
        /// Manages effect state and handles overlapping activation requests
        /// </summary>
        /// <param name="pair">Effect pair to activate</param>
        /// <param name="allowOverlap">Whether to interrupt current effect for new activation</param>
        private void SetActive(RenderEffectPair pair, bool allowOverlap)
        {
            if (pair.isActive)
            {
                if (!allowOverlap)
                    return;

                // Stop current effect and prepare for restart
                pair.effect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                pair.effect.Clear();
                StopCoroutine(pair.activeCoroutine);
            }
            else
            {
                // First-time activation - enable camera and effect
                pair.renderCamera.enabled = true;
                pair.effect.gameObject.SetActive(true);
                pair.isActive = true;
            }

            pair.effect.Play();
            pair.activeCoroutine = StartCoroutine(IERenderEffectStop(pair));
        }

        // ===== EFFECT LIFECYCLE MANAGEMENT =====

        /// <summary>
        /// Coroutine: Manages particle effect lifecycle from start to completion
        /// Handles effect cleanup and camera deactivation after effect duration
        /// </summary>
        /// <param name="pair">Effect pair to manage</param>
        private IEnumerator IERenderEffectStop(RenderEffectPair pair)
        {
            // Wait for the full duration of the particle effect
            yield return new WaitForSeconds(pair.effect.main.duration);

            // Stop and clear the particle system
            pair.effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pair.effect.gameObject.SetActive(false);

            // Ensure final render before disabling camera
            yield return null;
            pair.renderCamera.Render();
            yield return null;

            // Disable camera and mark as inactive
            pair.renderCamera.enabled = false;
            pair.isActive = false;
        }

        // ===== RENDERING UPDATE =====

        /// <summary>
        /// Updates all active cameras to ensure rendering is refreshed every frame
        /// Maintains smooth particle animation in RenderTextures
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

        // ===== UTILITY METHODS =====

        /// <summary>
        /// Checks if a specific effect is currently active and playing
        /// </summary>
        /// <param name="effectName">Name of the effect to check</param>
        /// <returns>True if effect is currently active</returns>
        public bool IsEffectActive(string effectName)
        {
            return effectDict.ContainsKey(effectName) && effectDict[effectName].isActive;
        }

        /// <summary>
        /// Gets the remaining duration of an active effect
        /// </summary>
        /// <param name="effectName">Name of the effect to check</param>
        /// <returns>Remaining duration in seconds, or 0 if not active</returns>
        public float GetEffectRemainingTime(string effectName)
        {
            if (!effectDict.ContainsKey(effectName) || !effectDict[effectName].isActive)
                return 0f;

            var pair = effectDict[effectName];
            return Mathf.Max(0f, pair.effect.main.duration - pair.effect.time);
        }

        /// <summary>
        /// Stops a specific effect immediately before its natural completion
        /// </summary>
        /// <param name="effectName">Name of the effect to stop</param>
        public void StopEffect(string effectName)
        {
            if (!effectDict.ContainsKey(effectName) || !effectDict[effectName].isActive)
                return;

            var pair = effectDict[effectName];
            if (pair.activeCoroutine != null)
                StopCoroutine(pair.activeCoroutine);

            pair.effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pair.effect.gameObject.SetActive(false);
            pair.renderCamera.enabled = false;
            pair.isActive = false;
        }
    }
}