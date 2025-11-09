using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BlockBreakParticleEffectPool : Singleton<BlockBreakParticleEffectPool>
{
    [Header("Pool Config")]
    [SerializeField] private List<ParticleSystem> preLoadedEffects;
    [SerializeField] private ParticleSystem particleSystemRef;

    private Queue<ParticleSystem> particlePool = new Queue<ParticleSystem>();

    // Initializes pool with preloaded effects
    protected override void Awake()
    {
        base.Awake();
        PrewarmPool();
    }

    // Adds preloaded effects to available pool
    private void PrewarmPool()
    {
        foreach (var ps in preLoadedEffects)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particlePool.Enqueue(ps);
        }
    }

    // emits particles once in given position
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

    private IEnumerator ReturnAfter(ParticleSystem ps, float time)
    {
        yield return new WaitForSeconds(time);
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        particlePool.Enqueue(ps);
    }
}
