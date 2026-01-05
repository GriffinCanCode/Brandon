using UnityEngine;

namespace Brandon.Core
{
    /// <summary>
    /// ScriptableObject for game configuration - easily tweakable without code changes.
    /// </summary>
    [CreateAssetMenu(fileName = "GameSettings", menuName = "Brandon/Game Settings")]
    public class GameSettings : ScriptableObject
    {
        [Header("Player Settings")]
        [Range(1f, 10f)] public float playerWalkSpeed = 4f;
        [Range(2f, 15f)] public float playerRunSpeed = 7f;
        [Range(0f, 100f)] public float maxStamina = 100f;
        [Range(1f, 50f)] public float staminaDrainRate = 15f;
        [Range(1f, 50f)] public float staminaRegenRate = 10f;
        
        [Header("Brandon (Enemy) Settings")]
        [Range(1f, 15f)] public float brandonWalkSpeed = 3f;
        [Range(2f, 20f)] public float brandonChaseSpeed = 6f;
        [Range(5f, 100f)] public float brandonDetectionRange = 25f;
        [Range(1f, 20f)] public float brandonCatchDistance = 2f;
        [Range(0f, 30f)] public float brandonLostPlayerTime = 8f;
        
        [Header("Camera Settings")]
        [Range(0.1f, 10f)] public float mouseSensitivity = 2f;
        [Range(-90f, 0f)] public float minVerticalAngle = -80f;
        [Range(0f, 90f)] public float maxVerticalAngle = 80f;
        
        [Header("Audio Settings")]
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float musicVolume = 0.7f;
        [Range(0f, 1f)] public float sfxVolume = 1f;
        [Range(0f, 1f)] public float ambienceVolume = 0.8f;
        
        [Header("Horror Effects")]
        [Range(0f, 1f)] public float fearIntensityMultiplier = 1f;
        [Range(5f, 50f)] public float proximityFearRange = 20f;
        public bool enableScreenShake = true;
        public bool enableHeartbeatSound = true;
    }
}
