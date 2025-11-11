using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages object pooling for block break particle effects
/// Optimizes performance by reusing particle systems instead of instantiating new ones
/// </summary>
public class BlockBreakParticleEffectPool : Singleton<BlockBreakParticleEffectPool>
{
    [Header("Pool Config")]
    [SerializeField] private List<ParticleSystem> preLoadedEffects;
    [SerializeField] private ParticleSystem particleSystemRef;

    private Queue<ParticleSystem> particlePool = new Queue<ParticleSystem>();

    // ===== INITIALIZATION =====

    /// <summary>
    /// Initialize pool with preloaded effects during Awake
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        PrewarmPool();
    }

    /// <summary>
    /// Adds preloaded effects to available pool and resets their state
    /// </summary>
    private void PrewarmPool()
    {
        foreach (var ps in preLoadedEffects)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particlePool.Enqueue(ps);
        }
    }

    // ===== PARTICLE EFFECT MANAGEMENT =====

    /// <summary>
    /// Plays particle effect at specified position using pooled system
    /// Creates new particle system if pool is empty
    /// </summary>
    /// <param name="position">World position to play effect at</param>
    public void PlayEffectAt(Vector3 position)
    {
        ParticleSystem ps;
        if (particlePool.Count <= 0)
            ps = Instantiate(particleSystemRef);
        else
            ps = particlePool.Dequeue();

        ps.transform.position = position;
        ps.Play();

        StartCoroutine(ReturnAfter(ps, ps.main.duration));
    }

    /// <summary>
    /// Coroutine: Returns particle system to pool after effect duration
    /// </summary>
    /// <param name="ps">Particle system to return</param>
    /// <param name="time">Duration to wait before returning</param>
    private IEnumerator ReturnAfter(ParticleSystem ps, float time)
    {
        yield return new WaitForSeconds(time);
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        particlePool.Enqueue(ps);
    }
}