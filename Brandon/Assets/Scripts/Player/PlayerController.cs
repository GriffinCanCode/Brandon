using UnityEngine;
using Brandon.Core;

namespace Brandon.Player
{
    /// <summary>
    /// First-person player controller with stamina-based sprinting.
    /// Designed for horror game tension mechanics.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraHolder;
        [SerializeField] private CharacterController controller;
        
        [Header("Movement (Override in GameSettings)")]
        [SerializeField] private float walkSpeed = 4f;
        [SerializeField] private float runSpeed = 7f;
        [SerializeField] private float gravity = -15f;
        
        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaDrainRate = 15f;
        [SerializeField] private float staminaRegenRate = 10f;
        [SerializeField] private float staminaRegenDelay = 1.5f;
        
        [Header("Camera")]
        [SerializeField] private float mouseSensitivity = 2f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        // State
        private float currentStamina;
        private float staminaRegenTimer;
        private float cameraPitch;
        private Vector3 velocity;
        private bool isRunning;

        public float CurrentStamina => currentStamina;
        public float MaxStamina => maxStamina;
        public float StaminaPercent => currentStamina / maxStamina;
        public bool IsRunning => isRunning && controller.velocity.magnitude > 0.1f;
        public bool CanRun => currentStamina > 0f;

        public event System.Action<float> OnStaminaChanged;
        public event System.Action OnStaminaDepleted;

        void Start()
        {
            controller ??= GetComponent<CharacterController>();
            currentStamina = maxStamina;
            Cursor.lockState = CursorLockMode.Locked;
            
            // Apply settings if available
            if (GameManager.Instance?.Settings is { } settings)
            {
                walkSpeed = settings.playerWalkSpeed;
                runSpeed = settings.playerRunSpeed;
                maxStamina = settings.maxStamina;
                staminaDrainRate = settings.staminaDrainRate;
                staminaRegenRate = settings.staminaRegenRate;
                mouseSensitivity = settings.mouseSensitivity;
                minPitch = settings.minVerticalAngle;
                maxPitch = settings.maxVerticalAngle;
            }
        }

        void Update()
        {
            if (GameManager.Instance?.IsPaused == true) return;
            
            HandleLook();
            HandleMovement();
            HandleStamina();
        }

        void HandleLook()
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            cameraPitch = Mathf.Clamp(cameraPitch - mouseY, minPitch, maxPitch);
            
            if (cameraHolder) cameraHolder.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
            transform.Rotate(Vector3.up * mouseX);
        }

        void HandleMovement()
        {
            // Ground check
            if (controller.isGrounded && velocity.y < 0)
                velocity.y = -2f;

            // Input
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");
            Vector3 move = transform.right * horizontal + transform.forward * vertical;

            // Sprint handling
            isRunning = Input.GetKey(KeyCode.LeftShift) && CanRun && move.magnitude > 0.1f;
            float speed = isRunning ? runSpeed : walkSpeed;

            // Apply movement
            controller.Move(move.normalized * (speed * Time.deltaTime));

            // Gravity
            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
        }

        void HandleStamina()
        {
            float previousStamina = currentStamina;

            if (IsRunning)
            {
                currentStamina = Mathf.Max(0f, currentStamina - staminaDrainRate * Time.deltaTime);
                staminaRegenTimer = staminaRegenDelay;
                
                if (currentStamina <= 0f && previousStamina > 0f)
                    OnStaminaDepleted?.Invoke();
            }
            else
            {
                staminaRegenTimer -= Time.deltaTime;
                if (staminaRegenTimer <= 0f)
                    currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenRate * Time.deltaTime);
            }

            if (!Mathf.Approximately(currentStamina, previousStamina))
                OnStaminaChanged?.Invoke(StaminaPercent);
        }

        public void SetPosition(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
        }
    }
}
