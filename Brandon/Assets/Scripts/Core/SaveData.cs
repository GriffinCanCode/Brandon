using System;
using System.Collections.Generic;
using UnityEngine;

namespace Brandon.Core
{
    /// <summary>
    /// Serializable game state data for save/load operations.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public string version = "1.0";
        public DateTime timestamp;
        public string sceneName;
        public PlayerSaveData player;
        public GameProgressData progress;
        public SettingsSaveData settings;
        
        public SaveData()
        {
            timestamp = DateTime.Now;
            player = new PlayerSaveData();
            progress = new GameProgressData();
            settings = new SettingsSaveData();
        }
    }

    [Serializable]
    public class PlayerSaveData
    {
        public float[] position = new float[3];
        public float[] rotation = new float[3];
        public float stamina = 100f;
        public float flashlightBattery = 100f;
        public bool flashlightOn;

        public Vector3 Position
        {
            get => new(position[0], position[1], position[2]);
            set { position[0] = value.x; position[1] = value.y; position[2] = value.z; }
        }

        public Vector3 Rotation
        {
            get => new(rotation[0], rotation[1], rotation[2]);
            set { rotation[0] = value.x; rotation[1] = value.y; rotation[2] = value.z; }
        }
    }

    [Serializable]
    public class GameProgressData
    {
        public List<string> collectedPageIds = new();
        public int totalPagesCollected;
        public float playTime;
        public int deathCount;
    }

    [Serializable]
    public class SettingsSaveData
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.7f;
        public float sfxVolume = 1f;
        public float mouseSensitivity = 2f;
        public bool invertY;
        public int qualityLevel = 2;
    }

    /// <summary>
    /// Metadata for save slot display without loading full data.
    /// </summary>
    [Serializable]
    public class SaveSlotInfo
    {
        public int slotIndex;
        public DateTime timestamp;
        public string sceneName;
        public float playTime;
        public int pagesCollected;
        public bool isEmpty = true;
    }
}
