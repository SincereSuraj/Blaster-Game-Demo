using UnityEngine;
using System.Collections.Generic;

namespace HappyLemonGames.Blast
{
    // Manages object pooling system for Link reuse
    public class LinkPool : Singleton<LinkPool>
    {
        [Header("Pool Config")]
        [SerializeField] private List<Transform> preLoadedLinks;
        [SerializeField] private GameObject linkPrefab;

        private Queue<Transform> linkPool = new Queue<Transform>();

        // Initializes pool with preloaded links
        protected override void Awake()
        {
            base.Awake();
            PrewarmPool();
        } 

        // Adds preloaded line renders (links) to available pool
        private void PrewarmPool()
        {
            foreach (var link in preLoadedLinks)
            {
                linkPool.Enqueue(link);
            }
        }

        // Retrieves link from pool or instantiates new one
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
        // Returns Link to pool and reset for future reuse
        public void ReturnLink(Transform link)
        {
            link.position = new Vector3(0, 0.8f, -50);
            linkPool.Enqueue(link);
        }
    }
}