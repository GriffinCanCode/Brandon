using System.Collections.Generic;
using UnityEngine;

namespace Brandon.Utils
{
    /// <summary>
    /// Generic object pooling for performance optimization.
    /// Use for frequently spawned/despawned objects like effects, sounds, etc.
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly T prefab;
        private readonly Transform parent;
        private readonly Queue<T> pool = new();
        private readonly HashSet<T> active = new();
        private readonly int maxSize;

        public int ActiveCount => active.Count;
        public int PooledCount => pool.Count;

        public ObjectPool(T prefab, int initialSize = 10, int maxSize = 100, Transform parent = null)
        {
            this.prefab = prefab;
            this.maxSize = maxSize;
            this.parent = parent;

            for (int i = 0; i < initialSize; i++)
                pool.Enqueue(CreateNew());
        }

        T CreateNew()
        {
            var obj = Object.Instantiate(prefab, parent);
            obj.gameObject.SetActive(false);
            return obj;
        }

        public T Get()
        {
            T obj = pool.Count > 0 ? pool.Dequeue() : CreateNew();
            obj.gameObject.SetActive(true);
            active.Add(obj);
            return obj;
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            T obj = Get();
            obj.transform.SetPositionAndRotation(position, rotation);
            return obj;
        }

        public void Return(T obj)
        {
            if (!active.Contains(obj)) return;
            
            active.Remove(obj);
            obj.gameObject.SetActive(false);
            
            if (pool.Count < maxSize)
                pool.Enqueue(obj);
            else
                Object.Destroy(obj.gameObject);
        }

        public void ReturnAll()
        {
            foreach (var obj in active)
            {
                obj.gameObject.SetActive(false);
                if (pool.Count < maxSize)
                    pool.Enqueue(obj);
                else
                    Object.Destroy(obj.gameObject);
            }
            active.Clear();
        }

        public void Clear()
        {
            ReturnAll();
            while (pool.Count > 0)
                Object.Destroy(pool.Dequeue().gameObject);
        }
    }

    /// <summary>
    /// MonoBehaviour wrapper for easy prefab pooling in Unity.
    /// </summary>
    public class PrefabPool : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private int initialSize = 10;
        [SerializeField] private int maxSize = 100;

        private readonly Queue<GameObject> pool = new();
        private readonly HashSet<GameObject> active = new();

        void Awake()
        {
            for (int i = 0; i < initialSize; i++)
                pool.Enqueue(CreateNew());
        }

        GameObject CreateNew()
        {
            var obj = Instantiate(prefab, transform);
            obj.SetActive(false);
            return obj;
        }

        public GameObject Get() => Get(Vector3.zero, Quaternion.identity);

        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            GameObject obj = pool.Count > 0 ? pool.Dequeue() : CreateNew();
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            active.Add(obj);
            return obj;
        }

        public void Return(GameObject obj)
        {
            if (!active.Remove(obj)) return;
            
            obj.SetActive(false);
            obj.transform.SetParent(transform);
            
            if (pool.Count < maxSize)
                pool.Enqueue(obj);
            else
                Destroy(obj);
        }
    }
}
