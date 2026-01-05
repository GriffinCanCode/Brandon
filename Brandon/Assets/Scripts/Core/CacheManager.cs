using System;
using System.Collections.Generic;
using UnityEngine;

namespace Brandon.Core
{
    /// <summary>
    /// Runtime caching with TTL support and automatic cleanup.
    /// Reduces disk I/O and computation for frequently accessed data.
    /// </summary>
    public sealed class CacheManager : MonoBehaviour
    {
        public static CacheManager Instance { get; private set; }

        [Header("Config")]
        [SerializeField] private float cleanupInterval = 30f;
        [SerializeField] private int maxCacheEntries = 100;
        [SerializeField] private float defaultTTLSeconds = 300f;

        private readonly Dictionary<string, CacheEntry> cache = new();
        private readonly Queue<string> evictionQueue = new();
        private float cleanupTimer;

        public int Count => cache.Count;
        public int MaxEntries => maxCacheEntries;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Update()
        {
            cleanupTimer -= Time.unscaledDeltaTime;
            if (cleanupTimer <= 0f)
            {
                Cleanup();
                cleanupTimer = cleanupInterval;
            }
        }

        #region Core Operations

        public void Set<T>(string key, T value, TimeSpan? ttl = null)
        {
            if (string.IsNullOrEmpty(key)) return;

            // Evict oldest if at capacity
            while (cache.Count >= maxCacheEntries && evictionQueue.Count > 0)
            {
                string oldest = evictionQueue.Dequeue();
                cache.Remove(oldest);
            }

            var expiry = DateTime.UtcNow.Add(ttl ?? TimeSpan.FromSeconds(defaultTTLSeconds));
            
            if (cache.ContainsKey(key))
                cache[key] = new CacheEntry(value, expiry);
            else
            {
                cache[key] = new CacheEntry(value, expiry);
                evictionQueue.Enqueue(key);
            }
        }

        public T Get<T>(string key, T fallback = default)
        {
            if (!TryGet(key, out T value))
                return fallback;
            return value;
        }

        public bool TryGet<T>(string key, out T value)
        {
            value = default;
            
            if (!cache.TryGetValue(key, out var entry))
                return false;

            if (entry.IsExpired)
            {
                cache.Remove(key);
                return false;
            }

            if (entry.Value is T typed)
            {
                value = typed;
                entry.Touch(); // Update access time
                return true;
            }

            return false;
        }

        public bool Contains(string key) => 
            cache.TryGetValue(key, out var e) && !e.IsExpired;

        public void Remove(string key) => cache.Remove(key);

        public void Clear()
        {
            cache.Clear();
            evictionQueue.Clear();
        }

        #endregion

        #region Specialized Accessors

        /// <summary>
        /// Get or compute value if not cached.
        /// </summary>
        public T GetOrSet<T>(string key, Func<T> factory, TimeSpan? ttl = null)
        {
            if (TryGet(key, out T cached))
                return cached;

            var value = factory();
            Set(key, value, ttl);
            return value;
        }

        /// <summary>
        /// Invalidate all entries matching prefix.
        /// </summary>
        public void InvalidateByPrefix(string prefix)
        {
            var toRemove = new List<string>();
            foreach (var key in cache.Keys)
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                    toRemove.Add(key);

            foreach (var key in toRemove)
                cache.Remove(key);
        }

        /// <summary>
        /// Extend TTL for existing entry.
        /// </summary>
        public void Refresh(string key, TimeSpan? ttl = null)
        {
            if (!cache.TryGetValue(key, out var entry)) return;
            entry.Expiry = DateTime.UtcNow.Add(ttl ?? TimeSpan.FromSeconds(defaultTTLSeconds));
        }

        #endregion

        #region Cleanup

        void Cleanup()
        {
            var expired = new List<string>();
            foreach (var kvp in cache)
                if (kvp.Value.IsExpired)
                    expired.Add(kvp.Key);

            foreach (var key in expired)
                cache.Remove(key);

            if (expired.Count > 0)
                Debug.Log($"[CacheManager] Cleaned {expired.Count} expired entries");
        }

        #endregion

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Internal cache entry with metadata.
        /// </summary>
        private class CacheEntry
        {
            public object Value { get; }
            public DateTime Expiry { get; set; }
            public DateTime LastAccess { get; private set; }
            
            public bool IsExpired => DateTime.UtcNow > Expiry;

            public CacheEntry(object value, DateTime expiry)
            {
                Value = value;
                Expiry = expiry;
                LastAccess = DateTime.UtcNow;
            }

            public void Touch() => LastAccess = DateTime.UtcNow;
        }
    }
}
