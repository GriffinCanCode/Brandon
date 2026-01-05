using UnityEngine;

namespace Brandon.Player
{
    /// <summary>
    /// Flashlight controller with battery management for tension.
    /// </summary>
    public class PlayerFlashlight : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Light flashlightLight;
        [SerializeField] private AudioSource toggleSound;
        
        [Header("Settings")]
        [SerializeField] private float maxBattery = 100f;
        [SerializeField] private float drainRate = 2f;
        [SerializeField] private float flickerThreshold = 20f;
        [SerializeField] private float flickerFrequency = 0.3f;
        
        [Header("Light Properties")]
        [SerializeField] private float baseIntensity = 1.5f;
        [SerializeField] private float baseRange = 15f;
        [SerializeField] private Color lightColor = Color.white;

        private float currentBattery;
        private bool isOn;
        private float flickerTimer;

        public float BatteryPercent => currentBattery / maxBattery;
        public bool IsOn => isOn;
        public bool IsLowBattery => currentBattery <= flickerThreshold;

        public event System.Action<float> OnBatteryChanged;
        public event System.Action OnBatteryDepleted;

        void Start()
        {
            currentBattery = maxBattery;
            if (flashlightLight)
            {
                flashlightLight.color = lightColor;
                flashlightLight.intensity = baseIntensity;
                flashlightLight.range = baseRange;
                flashlightLight.enabled = false;
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F)) Toggle();
            
            if (!isOn || !flashlightLight) return;

            // Drain battery
            float previousBattery = currentBattery;
            currentBattery = Mathf.Max(0f, currentBattery - drainRate * Time.deltaTime);
            
            if (!Mathf.Approximately(currentBattery, previousBattery))
                OnBatteryChanged?.Invoke(BatteryPercent);

            // Low battery flicker effect
            if (IsLowBattery)
            {
                flickerTimer -= Time.deltaTime;
                if (flickerTimer <= 0f)
                {
                    flashlightLight.enabled = !flashlightLight.enabled;
                    flickerTimer = Random.Range(flickerFrequency * 0.5f, flickerFrequency * 1.5f);
                }
                
                float batteryRatio = currentBattery / flickerThreshold;
                flashlightLight.intensity = baseIntensity * Mathf.Lerp(0.3f, 1f, batteryRatio);
            }

            // Battery depleted
            if (currentBattery <= 0f && previousBattery > 0f)
            {
                TurnOff();
                OnBatteryDepleted?.Invoke();
            }
        }

        public void Toggle()
        {
            if (currentBattery <= 0f && !isOn) return;
            
            isOn = !isOn;
            if (flashlightLight) flashlightLight.enabled = isOn;
            if (toggleSound) toggleSound.Play();
        }

        void TurnOff()
        {
            isOn = false;
            if (flashlightLight) flashlightLight.enabled = false;
        }

        public void AddBattery(float amount)
        {
            currentBattery = Mathf.Min(maxBattery, currentBattery + amount);
            OnBatteryChanged?.Invoke(BatteryPercent);
        }
    }
}
