using UnityEngine;
using UnityEngine.SceneManagement;

namespace Brandon.Core
{
    /// <summary>
    /// Central game state manager using singleton pattern.
    /// Handles game flow, pause states, scene transitions, and save/load coordination.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game State")]
        [SerializeField] private GameState currentState = GameState.Playing;
        
        [Header("References")]
        [SerializeField] private GameSettings settings;

        [Header("Save System")]
        [SerializeField] private bool autoLoadSettings = true;
        [SerializeField] private int lastUsedSlot = -1;

        public GameState CurrentState => currentState;
        public GameSettings Settings => settings;
        public bool IsPaused => currentState == GameState.Paused;
        public bool IsGameOver => currentState == GameState.GameOver;
        public int LastSaveSlot => lastUsedSlot;

        public event System.Action<GameState> OnGameStateChanged;
        public event System.Action OnPlayerCaught;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeGame();
        }

        void InitializeGame()
        {
            // Load saved settings on startup
            if (autoLoadSettings && SaveSystem.Instance)
                ApplySettings(SaveSystem.Instance.LoadSettings());
            
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SetState(GameState.Playing);
        }
        
        void ApplySettings(SettingsSaveData data)
        {
            if (!settings) return;
            settings.masterVolume = data.masterVolume;
            settings.musicVolume = data.musicVolume;
            settings.sfxVolume = data.sfxVolume;
            settings.mouseSensitivity = data.mouseSensitivity;
            QualitySettings.SetQualityLevel(data.qualityLevel);
        }

        public void SetState(GameState newState)
        {
            if (currentState == newState) return;
            
            currentState = newState;
            Time.timeScale = newState == GameState.Paused ? 0f : 1f;
            
            Cursor.lockState = newState == GameState.Playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = newState != GameState.Playing;
            
            OnGameStateChanged?.Invoke(newState);
        }

        public void TogglePause()
        {
            SetState(currentState == GameState.Paused ? GameState.Playing : GameState.Paused);
        }

        public void TriggerPlayerCaught()
        {
            if (IsGameOver) return;
            SetState(GameState.GameOver);
            OnPlayerCaught?.Invoke();
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public void QuitGame()
        {
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }

        #region Save/Load API

        public void SaveGame(int slot = 0)
        {
            if (!SaveSystem.Instance) return;
            lastUsedSlot = slot;
            SaveSystem.Instance.Save(slot);
        }

        public void LoadGame(int slot = 0)
        {
            if (!SaveSystem.Instance) return;
            lastUsedSlot = slot;
            SaveSystem.Instance.Load(slot);
        }

        public void QuickSave() => SaveGame(lastUsedSlot >= 0 ? lastUsedSlot : 1);
        
        public void QuickLoad() => LoadGame(lastUsedSlot >= 0 ? lastUsedSlot : 1);

        public bool HasSaveData(int slot = 0) => SaveSystem.Instance?.SlotExists(slot) ?? false;

        public SaveSlotInfo[] GetSaveSlots() => SaveSystem.Instance?.GetAllSlotInfo() ?? System.Array.Empty<SaveSlotInfo>();

        public void DeleteSave(int slot) => SaveSystem.Instance?.DeleteSlot(slot);

        public void SaveCurrentSettings()
        {
            if (!SaveSystem.Instance || !settings) return;
            
            var data = new SettingsSaveData
            {
                masterVolume = settings.masterVolume,
                musicVolume = settings.musicVolume,
                sfxVolume = settings.sfxVolume,
                mouseSensitivity = settings.mouseSensitivity,
                qualityLevel = QualitySettings.GetQualityLevel()
            };
            SaveSystem.Instance.SaveSettings(data);
        }

        #endregion

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }

    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        GameOver,
        Victory
    }
}
