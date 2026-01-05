using UnityEngine;
using System.Collections.Generic;

namespace Brandon.Core
{
    /// <summary>
    /// Manages page collection progress and win condition.
    /// Slenderman-style: collect all pages to escape the forest.
    /// </summary>
    public sealed class PageManager : MonoBehaviour
    {
        public static PageManager Instance { get; private set; }

        [Header("Settings")]
        [SerializeField] private int pagesToWin = 8;
        [SerializeField] private AudioClip pageCollectSound;
        [SerializeField] private AudioClip victorySound;
        
        [Header("Difficulty Scaling")]
        [SerializeField] private bool scaleDifficulty = true;
        [SerializeField] private float enemySpeedBoostPerPage = 0.5f;
        [SerializeField] private float detectionRangeBoostPerPage = 2f;

        private readonly List<CollectiblePage> collectedPages = new();
        private int totalPagesInScene;

        public int CollectedCount => collectedPages.Count;
        public int TotalPages => pagesToWin;
        public float Progress => (float)collectedPages.Count / pagesToWin;
        public bool AllPagesCollected => collectedPages.Count >= pagesToWin;

        public event System.Action<int, int> OnPageCollected; // (collected, total)
        public event System.Action OnAllPagesCollected;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        void Start()
        {
            totalPagesInScene = FindObjectsByType<CollectiblePage>(FindObjectsSortMode.None).Length;
            if (pagesToWin > totalPagesInScene && totalPagesInScene > 0)
                pagesToWin = totalPagesInScene;
        }

        public void CollectPage(CollectiblePage page)
        {
            if (collectedPages.Contains(page)) return;
            
            collectedPages.Add(page);
            
            if (pageCollectSound)
                AudioSource.PlayClipAtPoint(pageCollectSound, Camera.main.transform.position);
            
            OnPageCollected?.Invoke(collectedPages.Count, pagesToWin);
            
            if (scaleDifficulty)
                ScaleDifficulty();
            
            if (AllPagesCollected)
                TriggerVictory();
        }

        void ScaleDifficulty()
        {
            // Brandon gets faster/more aggressive as you collect pages
            var brandon = FindFirstObjectByType<Enemy.BrandonAI>();
            if (!brandon) return;
            
            // Access via reflection or add public methods to BrandonAI
            // For now, this is a hook for future implementation
            Debug.Log($"[PageManager] Difficulty scaled - {collectedPages.Count}/{pagesToWin} pages");
        }

        void TriggerVictory()
        {
            Debug.Log("[PageManager] ALL PAGES COLLECTED - VICTORY!");
            
            if (victorySound)
                AudioSource.PlayClipAtPoint(victorySound, Camera.main.transform.position);
            
            OnAllPagesCollected?.Invoke();
            GameManager.Instance?.SetState(GameState.Victory);
        }

        public void ResetPages()
        {
            collectedPages.Clear();
            foreach (var page in FindObjectsByType<CollectiblePage>(FindObjectsSortMode.None))
                page.gameObject.SetActive(true);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
