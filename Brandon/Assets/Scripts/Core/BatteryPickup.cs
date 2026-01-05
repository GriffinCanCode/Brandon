using UnityEngine;
using Brandon.Player;
using Brandon.Inventory;

namespace Brandon.Core
{
    /// <summary>
    /// Battery pickup - adds to inventory or directly recharges flashlight.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BatteryPickup : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float batteryAmount = 50f;
        [SerializeField] private bool addToInventory = true;
        [SerializeField] private AudioClip pickupSound;
        
        [Header("Animation")]
        [SerializeField] private float bobSpeed = 1.5f;
        [SerializeField] private float bobHeight = 0.15f;
        [SerializeField] private float rotateSpeed = 30f;
        
        [Header("Glow")]
        [SerializeField] private Light glowLight;
        [SerializeField] private float glowIntensity = 0.4f;
        
        private Vector3 startPosition;
        private bool collected;

        void Start()
        {
            startPosition = transform.position;
            GetComponent<Collider>().isTrigger = true;
            
            // Auto-create glow if missing
            if (!glowLight)
            {
                var lightObj = new GameObject("Glow");
                lightObj.transform.SetParent(transform, false);
                glowLight = lightObj.AddComponent<Light>();
                glowLight.type = LightType.Point;
                glowLight.color = new Color(1f, 0.9f, 0.3f);
                glowLight.intensity = glowIntensity;
                glowLight.range = 2.5f;
            }
        }

        void Update()
        {
            if (collected) return;
            
            float yOffset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = startPosition + Vector3.up * yOffset;
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
            
            if (glowLight)
                glowLight.intensity = glowIntensity * (0.8f + Mathf.Sin(Time.time * 2f) * 0.2f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (collected || !other.CompareTag("Player")) return;
            
            collected = true;
            
            // Add to inventory if available and enabled
            if (addToInventory && InventoryManager.Instance?.BatteryItem)
            {
                InventoryManager.Instance.AddItem(InventoryManager.Instance.BatteryItem, 1);
            }
            else
            {
                // Direct flashlight recharge fallback
                var flashlight = other.GetComponentInChildren<PlayerFlashlight>();
                flashlight?.AddBattery(batteryAmount);
            }
            
            if (pickupSound) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
            gameObject.SetActive(false);
        }
    }
}
