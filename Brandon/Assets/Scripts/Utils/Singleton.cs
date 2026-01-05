using UnityEngine;

namespace Brandon.Utils
{
    /// <summary>
    /// Generic singleton base class for managers.
    /// </summary>
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T instance;
        private static readonly object lockObj = new();
        private static bool isQuitting;

        public static T Instance
        {
            get
            {
                if (isQuitting) return null;

                lock (lockObj)
                {
                    if (instance) return instance;

                    instance = FindFirstObjectByType<T>();
                    if (instance) return instance;

                    var obj = new GameObject($"{typeof(T).Name} (Singleton)");
                    instance = obj.AddComponent<T>();
                    return instance;
                }
            }
        }

        public static bool HasInstance => instance != null;

        protected virtual void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this as T;
        }

        protected virtual void OnApplicationQuit() => isQuitting = true;

        protected virtual void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }

    /// <summary>
    /// Singleton that persists across scene loads.
    /// </summary>
    public abstract class PersistentSingleton<T> : Singleton<T> where T : MonoBehaviour
    {
        protected override void Awake()
        {
            base.Awake();
            if (Instance == this)
                DontDestroyOnLoad(gameObject);
        }
    }
}
