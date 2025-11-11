using UnityEngine;

/// <summary>
/// Generic singleton implementation for MonoBehaviour classes
/// Provides global access point with scene persistence options
/// </summary>
/// <typeparam name="T">Component type to create singleton for</typeparam>
public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T _instance;

    /// <summary>
    /// Global access point for singleton instance
    /// Performs lazy initialization if instance not found
    /// </summary>
    public static T Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<T>();
                if (_instance == null)
                {
                    Debug.LogWarning($"[Singleton] Instance of {typeof(T)} not found in scene!");
                }
            }
            return _instance;
        }
    }

    [Header("Singleton Settings")]
    [Tooltip("If true, this singleton persists across scenes.")]
    [SerializeField] private bool dontDestroyOnLoad = true;

    /// <summary>
    /// Initializes singleton instance and handles duplicate prevention
    /// Sets up scene persistence based on configuration
    /// </summary>
    protected virtual void Awake()
    {
        if (_instance == null)
        {
            _instance = this as T;
            if (dontDestroyOnLoad)
                DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Debug.LogWarning($"[Singleton] Duplicate {typeof(T)} found. Destroying new instance.");
            Destroy(gameObject);
        }
    }
}