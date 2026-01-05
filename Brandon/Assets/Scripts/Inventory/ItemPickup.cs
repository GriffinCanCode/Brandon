using UnityEngine;

namespace Brandon.Inventory
{
    /// <summary>
    /// World pickup that adds item to player inventory.
    /// Features spooky bobbing animation.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ItemPickup : MonoBehaviour
    {
        [Header("Item")]
        [SerializeField] private InventoryItem item;
        [SerializeField] private int quantity = 1;
        
        [Header("Audio")]
        [SerializeField] private AudioClip pickupSound;
        
        [Header("Animation")]
        [SerializeField] private float bobSpeed = 1.5f;
        [SerializeField] private float bobHeight = 0.15f;
        [SerializeField] private float rotateSpeed = 45f;
        [SerializeField] private bool enableGlow = true;
        
        [Header("Glow")]
        [SerializeField] private Light glowLight;
        [SerializeField] private Color glowColor = new(0.8f, 0.2f, 0.2f);
        [SerializeField] private float glowIntensity = 0.5f;
        [SerializeField] private float glowRange = 3f;
        
        private Vector3 startPosition;
        private bool collected;
        
        void Start()
        {
            startPosition = transform.position;
            GetComponent<Collider>().isTrigger = true;
            
            if (enableGlow && !glowLight)
            {
                var lightObj = new GameObject("Glow");
                lightObj.transform.SetParent(transform, false);
                glowLight = lightObj.AddComponent<Light>();
                glowLight.type = LightType.Point;
                glowLight.color = glowColor;
                glowLight.intensity = glowIntensity;
                glowLight.range = glowRange;
            }
        }
        
        void Update()
        {
            if (collected) return;
            
            // Eerie floating animation
            float yOffset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = startPosition + Vector3.up * yOffset;
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
            
            // Pulsing glow
            if (glowLight)
            {
                float pulse = 0.7f + Mathf.Sin(Time.time * 2f) * 0.3f;
                glowLight.intensity = glowIntensity * pulse;
            }
        }
        
        void OnTriggerEnter(Collider other)
        {
            if (collected || !other.CompareTag("Player")) return;
            if (!item || InventoryManager.Instance == null) return;
            
            if (InventoryManager.Instance.AddItem(item, quantity))
            {
                collected = true;
                
                if (pickupSound)
                    AudioSource.PlayClipAtPoint(pickupSound, transform.position);
                
                // Brief flash before disappearing
                if (glowLight)
                {
                    glowLight.intensity = glowIntensity * 3f;
                    glowLight.range = glowRange * 2f;
                }
                
                Destroy(gameObject, 0.1f);
            }
        }
        
        public void SetItem(InventoryItem newItem, int newQuantity = 1)
        {
            item = newItem;
            quantity = newQuantity;
        }
    }
}
