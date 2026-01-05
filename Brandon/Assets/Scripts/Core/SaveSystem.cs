using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Brandon.Player;

namespace Brandon.Core
{
    /// <summary>
    /// Handles save/load operations with local disk persistence.
    /// Supports multiple slots and async I/O.
    /// </summary>
    public sealed class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        [Header("Config")]
        [SerializeField] private int maxSaveSlots = 3;
        [SerializeField] private bool autoSaveEnabled = true;
        [SerializeField] private float autoSaveInterval = 60f;

        private const string SaveFolder = "Saves";
        private const string SaveExtension = ".json";
        private const string SettingsFile = "settings.json";
        
        private string savePath;
        private float autoSaveTimer;
        private float sessionPlayTime;
        private bool isSaving;

        public int MaxSlots => maxSaveSlots;
        public bool IsSaving => isSaving;
        public float SessionTime => sessionPlayTime;

        public event Action<int> OnSaveStarted;
        public event Action<int, bool> OnSaveCompleted;
        public event Action<int> OnLoadStarted;
        public event Action<int, bool> OnLoadCompleted;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            savePath = Path.Combine(Application.persistentDataPath, SaveFolder);
            Directory.CreateDirectory(savePath);
        }

        void Update()
        {
            if (GameManager.Instance?.CurrentState == GameState.Playing)
            {
                sessionPlayTime += Time.deltaTime;
                
                if (autoSaveEnabled)
                {
                    autoSaveTimer -= Time.deltaTime;
                    if (autoSaveTimer <= 0f)
                    {
                        AutoSave();
                        autoSaveTimer = autoSaveInterval;
                    }
                }
            }
        }

        #region Save Operations

        public void Save(int slot) => _ = SaveAsync(slot);

        public async Task<bool> SaveAsync(int slot)
        {
            if (isSaving || slot < 0 || slot >= maxSaveSlots) return false;
            
            isSaving = true;
            OnSaveStarted?.Invoke(slot);

            try
            {
                var data = CaptureGameState();
                string json = JsonUtility.ToJson(data, true);
                string path = GetSlotPath(slot);
                
                await Task.Run(() => File.WriteAllText(path, json));
                
                // Update slot info cache
                CacheManager.Instance?.Set($"slot_{slot}", CreateSlotInfo(slot, data));
                
                Debug.Log($"[SaveSystem] Saved to slot {slot}");
                OnSaveCompleted?.Invoke(slot, true);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Save failed: {e.Message}");
                OnSaveCompleted?.Invoke(slot, false);
                return false;
            }
            finally
            {
                isSaving = false;
            }
        }

        SaveData CaptureGameState()
        {
            var data = new SaveData
            {
                sceneName = SceneManager.GetActiveScene().name,
                timestamp = DateTime.Now
            };

            // Player state
            var player = FindFirstObjectByType<PlayerController>();
            if (player)
            {
                data.player.Position = player.transform.position;
                data.player.Rotation = player.transform.eulerAngles;
                data.player.stamina = player.CurrentStamina;
            }

            var flashlight = FindFirstObjectByType<PlayerFlashlight>();
            if (flashlight)
            {
                data.player.flashlightBattery = flashlight.BatteryPercent * 100f;
                data.player.flashlightOn = flashlight.IsOn;
            }

            // Progress
            if (PageManager.Instance)
            {
                data.progress.totalPagesCollected = PageManager.Instance.CollectedCount;
                // Page IDs would be collected here if pages had unique IDs
            }
            data.progress.playTime = sessionPlayTime;

            // Settings from GameSettings
            if (GameManager.Instance?.Settings is { } s)
            {
                data.settings.masterVolume = s.masterVolume;
                data.settings.musicVolume = s.musicVolume;
                data.settings.sfxVolume = s.sfxVolume;
                data.settings.mouseSensitivity = s.mouseSensitivity;
            }

            return data;
        }

        void AutoSave() => Save(0); // Slot 0 = autosave

        #endregion

        #region Load Operations

        public void Load(int slot) => _ = LoadAsync(slot);

        public async Task<bool> LoadAsync(int slot)
        {
            if (slot < 0 || slot >= maxSaveSlots) return false;
            
            string path = GetSlotPath(slot);
            if (!File.Exists(path)) return false;

            OnLoadStarted?.Invoke(slot);

            try
            {
                string json = await Task.Run(() => File.ReadAllText(path));
                var data = JsonUtility.FromJson<SaveData>(json);
                
                // Cache the loaded data
                CacheManager.Instance?.Set($"save_{slot}", data, TimeSpan.FromMinutes(5));
                
                await ApplyGameState(data);
                
                Debug.Log($"[SaveSystem] Loaded slot {slot}");
                OnLoadCompleted?.Invoke(slot, true);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Load failed: {e.Message}");
                OnLoadCompleted?.Invoke(slot, false);
                return false;
            }
        }

        async Task ApplyGameState(SaveData data)
        {
            // Load scene if different
            if (SceneManager.GetActiveScene().name != data.sceneName)
            {
                var op = SceneManager.LoadSceneAsync(data.sceneName);
                while (!op.isDone) await Task.Yield();
                await Task.Delay(100); // Brief delay for scene initialization
            }

            // Apply player state
            var player = FindFirstObjectByType<PlayerController>();
            player?.SetPosition(data.player.Position);
            if (player) player.transform.eulerAngles = data.player.Rotation;

            // Restore session time
            sessionPlayTime = data.progress.playTime;
        }

        #endregion

        #region Slot Management

        public SaveSlotInfo[] GetAllSlotInfo()
        {
            var slots = new SaveSlotInfo[maxSaveSlots];
            for (int i = 0; i < maxSaveSlots; i++)
                slots[i] = GetSlotInfo(i);
            return slots;
        }

        public SaveSlotInfo GetSlotInfo(int slot)
        {
            // Check cache first
            if (CacheManager.Instance?.TryGet($"slot_{slot}", out SaveSlotInfo cached) == true)
                return cached;

            var info = new SaveSlotInfo { slotIndex = slot };
            string path = GetSlotPath(slot);
            
            if (!File.Exists(path)) return info;

            try
            {
                string json = File.ReadAllText(path);
                var data = JsonUtility.FromJson<SaveData>(json);
                info = CreateSlotInfo(slot, data);
                CacheManager.Instance?.Set($"slot_{slot}", info);
            }
            catch { /* Return empty slot */ }

            return info;
        }

        SaveSlotInfo CreateSlotInfo(int slot, SaveData data) => new()
        {
            slotIndex = slot,
            timestamp = data.timestamp,
            sceneName = data.sceneName,
            playTime = data.progress.playTime,
            pagesCollected = data.progress.totalPagesCollected,
            isEmpty = false
        };

        public bool DeleteSlot(int slot)
        {
            string path = GetSlotPath(slot);
            if (!File.Exists(path)) return false;
            
            try
            {
                File.Delete(path);
                CacheManager.Instance?.Remove($"slot_{slot}");
                CacheManager.Instance?.Remove($"save_{slot}");
                return true;
            }
            catch { return false; }
        }

        public bool SlotExists(int slot) => File.Exists(GetSlotPath(slot));

        string GetSlotPath(int slot) => Path.Combine(savePath, $"save_{slot}{SaveExtension}");

        #endregion

        #region Settings Persistence

        public void SaveSettings(SettingsSaveData settings)
        {
            try
            {
                string path = Path.Combine(savePath, SettingsFile);
                File.WriteAllText(path, JsonUtility.ToJson(settings, true));
                CacheManager.Instance?.Set("settings", settings);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Settings save failed: {e.Message}");
            }
        }

        public SettingsSaveData LoadSettings()
        {
            if (CacheManager.Instance?.TryGet("settings", out SettingsSaveData cached) == true)
                return cached;

            string path = Path.Combine(savePath, SettingsFile);
            if (!File.Exists(path)) return new SettingsSaveData();

            try
            {
                var settings = JsonUtility.FromJson<SettingsSaveData>(File.ReadAllText(path));
                CacheManager.Instance?.Set("settings", settings);
                return settings;
            }
            catch { return new SettingsSaveData(); }
        }

        #endregion

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
