using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Brandon.Core
{
    /// <summary>
    /// Unified game entry point handling initialization sequence.
    /// Ensures proper boot order: CacheManager -> SaveSystem -> GameManager.
    /// </summary>
    public class GameEntryPoint : MonoBehaviour
    {
        [Header("Boot Config")]
        [SerializeField] private bool autoInitialize = true;
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string gameplayScene = "DarkForestLevel";
        
        [Header("Prefabs (Optional)")]
        [SerializeField] private GameObject gameManagerPrefab;
        [SerializeField] private GameObject saveSystemPrefab;
        [SerializeField] private GameObject cacheManagerPrefab;

        [Header("Continue Game")]
        [SerializeField] private bool checkForContinue = true;
        [SerializeField] private int continueSlot = 0;

        private static bool isInitialized;
        
        public static bool IsInitialized => isInitialized;
        public bool CanContinue => SaveSystem.Instance?.SlotExists(continueSlot) ?? false;

        public event System.Action OnInitialized;
        public event System.Action<float> OnInitProgress; // 0-1 progress

        async void Awake()
        {
            if (isInitialized) { Destroy(gameObject); return; }
            
            if (autoInitialize)
                await Initialize();
        }

        public async Task Initialize()
        {
            if (isInitialized) return;
            
            Debug.Log("[GameEntryPoint] Initializing game systems...");
            
            // Step 1: Cache Manager (first, others depend on it)
            OnInitProgress?.Invoke(0.1f);
            EnsureManager<CacheManager>(cacheManagerPrefab);
            await Task.Yield();

            // Step 2: Save System
            OnInitProgress?.Invoke(0.3f);
            EnsureManager<SaveSystem>(saveSystemPrefab);
            await Task.Yield();

            // Step 3: Game Manager
            OnInitProgress?.Invoke(0.6f);
            EnsureManager<GameManager>(gameManagerPrefab);
            await Task.Yield();

            // Step 4: Load settings
            OnInitProgress?.Invoke(0.8f);
            SaveSystem.Instance?.LoadSettings();
            
            // Step 5: Finalize
            OnInitProgress?.Invoke(1f);
            isInitialized = true;
            
            Debug.Log("[GameEntryPoint] Initialization complete");
            OnInitialized?.Invoke();
        }

        void EnsureManager<T>(GameObject prefab) where T : MonoBehaviour
        {
            if (FindFirstObjectByType<T>()) return;
            
            if (prefab)
                Instantiate(prefab);
            else
                new GameObject($"{typeof(T).Name}").AddComponent<T>();
        }

        #region Scene Navigation

        public void StartNewGame()
        {
            if (!isInitialized) return;
            
            // Clear any existing save in the auto-save slot
            SaveSystem.Instance?.DeleteSlot(0);
            
            CacheManager.Instance?.Clear();
            LoadGameplayScene();
        }

        public void ContinueGame()
        {
            if (!CanContinue) { StartNewGame(); return; }
            
            SaveSystem.Instance?.Load(continueSlot);
        }

        public void LoadGameplayScene() => SceneManager.LoadScene(gameplayScene);

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            GameManager.Instance?.SetState(GameState.MainMenu);
            SceneManager.LoadScene(mainMenuScene);
        }

        #endregion

        #region Quick Access

        public void QuickSave() => GameManager.Instance?.QuickSave();
        
        public void QuickLoad() => GameManager.Instance?.QuickLoad();

        public SaveSlotInfo[] GetSaveSlots() => GameManager.Instance?.GetSaveSlots();

        public void LoadSlot(int slot) => GameManager.Instance?.LoadGame(slot);

        public void SaveToSlot(int slot) => GameManager.Instance?.SaveGame(slot);

        public void DeleteSlot(int slot) => GameManager.Instance?.DeleteSave(slot);

        #endregion

        /// <summary>
        /// Reset initialization state (for editor testing).
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void ResetInitialization() => isInitialized = false;
    }
}
