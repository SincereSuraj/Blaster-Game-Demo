using UnityEngine;
using System.Collections.Generic;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Manages object pooling system for Link visualization reuse
    /// Optimizes performance by reusing link objects between connected towers
    /// </summary>
    public class LinkPool : Singleton<LinkPool>
    {
        [Header("Pool Config")]
        [SerializeField] private List<Transform> preLoadedLinks;
        [SerializeField] private GameObject linkPrefab;

        private Queue<Transform> linkPool = new Queue<Transform>();

        // ===== INITIALIZATION =====

        /// <summary>
        /// Initializes pool with preloaded links during Awake
        /// </summary>
        protected override void Awake()
        {
            base.Awake();
            PrewarmPool();
        }

        /// <summary>
        /// Adds preloaded line renders (links) to available pool
        /// Prepares link objects for immediate use
        /// </summary>
        private void PrewarmPool()
        {
            foreach (var link in preLoadedLinks)
            {
                linkPool.Enqueue(link);
            }
        }

        // ===== POOL ACCESS METHODS =====

        /// <summary>
        /// Retrieves available link from pool or instantiates new one
        /// Used when towers need visual connection lines
        /// </summary>
        /// <returns>Transform of the link object ready for use</returns>
        public Transform GetNewLine()
        {
            if (linkPool.Count <= 0)
            {
                var newLine = Instantiate(linkPrefab).transform;
                preLoadedLinks.Add(newLine);
                return newLine;
            }
            else
            {
                return linkPool.Dequeue();
            }
        }

        /// <summary>
        /// Returns Link to pool and resets for future reuse
        /// Moves link to off-screen position to hide it
        /// </summary>
        /// <param name="link">Link transform to return to pool</param>
        public void ReturnLink(Transform link)
        {
            link.position = new Vector3(0, 0.8f, -50);
            linkPool.Enqueue(link);
        }
    }
}