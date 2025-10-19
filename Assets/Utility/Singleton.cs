using UnityEngine;

public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T _instance;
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
