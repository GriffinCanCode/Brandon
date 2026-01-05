using UnityEngine;
using Brandon.Core;

namespace Brandon.Core
{
    /// <summary>
    /// Collectible page that the player must find to win.
    /// Attach to paper/note objects scattered through the forest.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CollectiblePage : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private int pageNumber = 1;
        [SerializeField] private string pageText = "You found a page...";
        [SerializeField] private AudioClip pickupSound;
        [SerializeField] private float bobSpeed = 2f;
        [SerializeField] private float bobHeight = 0.2f;
        [SerializeField] private float rotateSpeed = 30f;
        
        private Vector3 startPosition;
        private bool collected;
        
        public int PageNumber => pageNumber;
        public string PageText => pageText;

        void Start()
        {
            startPosition = transform.position;
            GetComponent<Collider>().isTrigger = true;
        }

        void Update()
        {
            if (collected) return;
            
            // Floating/bobbing animation
            float yOffset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = startPosition + Vector3.up * yOffset;
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
        }

        void OnTriggerEnter(Collider other)
        {
            if (collected || !other.CompareTag("Player")) return;
            
            collected = true;
            
            if (pickupSound && PageManager.Instance)
                AudioSource.PlayClipAtPoint(pickupSound, transform.position);
            
            PageManager.Instance?.CollectPage(this);
            gameObject.SetActive(false);
        }
    }
}
