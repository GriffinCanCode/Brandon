using UnityEngine;
using UnityEngine.AI;
using Brandon.Core;
using System.Collections;

namespace Brandon.Enemy
{
    /// <summary>
    /// Brandon - The antagonist AI with advanced hunting behaviors, 
    /// teleportation mechanics, and dynamic difficulty scaling.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class BrandonAI : MonoBehaviour
    {
        public enum BrandonState { Idle, Patrol, Investigate, Stalk, Chase, Teleport, Catch }

        [Header("References")]
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private Transform player;
        [SerializeField] private Animator animator;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Transform visualRoot;
        
        [Header("Patrol")]
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private float patrolWaitTime = 3f;
        [SerializeField] private bool randomizePatrol = true;
        
        [Header("Detection")]
        [SerializeField] private float detectionRange = 25f;
        [SerializeField] private float peripheralRange = 35f;
        [SerializeField] private float fieldOfView = 120f;
        [SerializeField] private float catchDistance = 2.2f;
        [SerializeField] private float hearingRange = 15f;
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField] private LayerMask playerMask;
        
        [Header("Behavior")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float stalkSpeed = 2f;
        [SerializeField] private float chaseSpeed = 6.5f;
        [SerializeField] private float lostPlayerTime = 10f;
        [SerializeField] private float investigateTime = 8f;
        
        [Header("Spawn Behavior")]
        [SerializeField] private bool spawnBehindPlayer = true;
        [SerializeField] private float spawnDistanceBehind = 8f;
        [SerializeField] private bool startStalking = true;
        
        [Header("Teleportation")]
        [SerializeField] private bool canTeleport = true;
        [SerializeField] private float teleportCooldown = 30f;
        [SerializeField] private float minTeleportDistance = 15f;
        [SerializeField] private float maxTeleportDistance = 40f;
        [SerializeField] private float teleportChance = 0.15f;
        
        [Header("Character Model")]
        [SerializeField] private GameObject characterModelPrefab;
        [SerializeField] private bool useExternalModel;
        [SerializeField] private float modelScale = 1.8f;
        
        [Header("Visual Feedback")]
        [SerializeField] private Renderer[] brandonRenderers;
        [SerializeField] private Light proximityLight;
        [SerializeField] private ParticleSystem auraParticles;
        [SerializeField] private Color normalAuraColor = new(0.1f, 0f, 0.15f);
        [SerializeField] private Color chaseAuraColor = new(0.4f, 0f, 0f);
        
        [Header("Audio")]
        [SerializeField] private AudioClip[] footstepSounds;
        [SerializeField] private AudioClip[] ambientSounds;
        [SerializeField] private AudioClip teleportSound;
        [SerializeField] private AudioClip catchSound;
        [SerializeField] private AudioClip spottedSound;
        [SerializeField] private float footstepInterval = 0.5f;

        // State
        private BrandonState currentState = BrandonState.Patrol;
        private int currentPatrolIndex;
        private float patrolWaitTimer;
        private float lostPlayerTimer;
        private float investigateTimer;
        private float teleportTimer;
        private float footstepTimer;
        private float ambientSoundTimer;
        private Vector3 lastKnownPosition;
        private Vector3 investigatePosition;
        private bool playerInSight;
        private bool playerInPeripheral;
        private bool playerHeard;
        
        // Difficulty scaling
        private float baseWalkSpeed;
        private float baseChaseSpeed;
        private float baseDetectionRange;
        private int pagesCollected;

        // Animation hashes
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int CatchHash = Animator.StringToHash("Catch");
        private static readonly int TeleportHash = Animator.StringToHash("Teleport");
        private static readonly int AlertHash = Animator.StringToHash("Alert");

        public BrandonState CurrentState => currentState;
        public bool IsChasing => currentState == BrandonState.Chase;
        public bool IsStalking => currentState == BrandonState.Stalk;
        public bool IsHunting => IsChasing || IsStalking || currentState == BrandonState.Investigate;
        public float DistanceToPlayer => player ? Vector3.Distance(transform.position, player.position) : float.MaxValue;
        
        public event System.Action OnChaseStarted;
        public event System.Action OnChaseLost;
        public event System.Action OnPlayerSpotted;
        public event System.Action OnPlayerCaught;
        public event System.Action OnTeleported;

        void Start()
        {
            agent ??= GetComponent<NavMeshAgent>();
            agent.enabled = false; // Disable until NavMesh ready
            
            if (!player)
            {
                var playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj) player = playerObj.transform;
                else Debug.LogError("[BrandonAI] No Player found! Make sure Player has 'Player' tag.");
            }

            ApplySettings();
            StoreBaseValues();
            SubscribeToEvents();
            InitializeVisuals();
            
            // Wait for NavMesh before spawning
            if (Environment.NavMeshBuilder.IsNavMeshReady)
                InitializeBrandon();
            else
                Environment.NavMeshBuilder.OnNavMeshBuilt += OnNavMeshReady;
        }
        
        void OnNavMeshReady()
        {
            Environment.NavMeshBuilder.OnNavMeshBuilt -= OnNavMeshReady;
            InitializeBrandon();
        }
        
        void InitializeBrandon()
        {
            agent.enabled = true;
            
            // Spawn behind player
            if (spawnBehindPlayer)
            {
                if (player) SpawnBehindPlayer();
                else Debug.LogError("[BrandonAI] Cannot spawn behind player - no player reference!");
            }
            
            SetState(startStalking ? BrandonState.Stalk : BrandonState.Patrol);
            teleportTimer = teleportCooldown * 0.5f;
            
            Debug.Log($"[BrandonAI] Started at {transform.position}, State: {currentState}");
        }
        
        /// <summary>
        /// Spawn Brandon directly behind the player - maximum creepiness.
        /// </summary>
        void SpawnBehindPlayer()
        {
            if (!player) return;
            
            Vector3 spawnPos = player.position - player.forward * spawnDistanceBehind;
            spawnPos.y = player.position.y; // Same height as player
            
            Debug.Log($"[BrandonAI] Attempting spawn behind player at {spawnPos}");
            
            // Try NavMesh first
            if (agent && NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 15f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
                Debug.Log($"[BrandonAI] Warped to NavMesh position: {hit.position}");
            }
            else
            {
                // Fallback: just teleport directly
                transform.position = spawnPos;
                Debug.LogWarning($"[BrandonAI] NavMesh not found, direct teleport to {spawnPos}");
            }
            
            transform.LookAt(new Vector3(player.position.x, transform.position.y, player.position.z));
            lastKnownPosition = player.position;
        }

        void ApplySettings()
        {
            if (GameManager.Instance?.Settings is not { } settings) return;
            
            walkSpeed = settings.brandonWalkSpeed;
            chaseSpeed = settings.brandonChaseSpeed;
            detectionRange = settings.brandonDetectionRange;
            catchDistance = settings.brandonCatchDistance;
            lostPlayerTime = settings.brandonLostPlayerTime;
        }

        void StoreBaseValues()
        {
            baseWalkSpeed = walkSpeed;
            baseChaseSpeed = chaseSpeed;
            baseDetectionRange = detectionRange;
        }

        void SubscribeToEvents()
        {
            if (PageManager.Instance)
                PageManager.Instance.OnPageCollected += OnPageCollected;
        }

        void InitializeVisuals()
        {
            if (proximityLight)
            {
                proximityLight.intensity = 0f;
                proximityLight.color = normalAuraColor;
            }
            
            if (auraParticles)
            {
                var main = auraParticles.main;
                main.startColor = normalAuraColor;
            }
            
            // Try external model first, fall back to procedural
            if (useExternalModel && characterModelPrefab)
            {
                Debug.Log("[BrandonAI] Instantiating external character model...");
                var model = Instantiate(characterModelPrefab, transform);
                model.transform.localPosition = Vector3.zero;
                model.transform.localScale = Vector3.one * modelScale;
                visualRoot = model.transform;
                animator = model.GetComponentInChildren<Animator>();
                brandonRenderers = model.GetComponentsInChildren<Renderer>();
            }
            else if (!visualRoot)
            {
                // Always create procedural model if no visual root assigned
                Debug.Log("[BrandonAI] Creating procedural fat scary humanoid...");
                CreateScaryFatHumanoid();
            }
        }

        void Update()
        {
            if (!agent.enabled || !Environment.NavMeshBuilder.IsNavMeshReady) return;
            
            if (GameManager.Instance?.IsPaused == true || GameManager.Instance?.IsGameOver == true)
            {
                agent.isStopped = true;
                return;
            }
            
            agent.isStopped = false;
            
            UpdateDetection();
            UpdateState();
            UpdateAnimator();
            UpdateVisualFeedback();
            UpdateTeleportCooldown();
            UpdateAmbientBehavior();
        }

        #region Detection

        void UpdateDetection()
        {
            if (!player) return;

            float distance = DistanceToPlayer;
            playerInSight = false;
            playerInPeripheral = false;
            playerHeard = false;

            // Hearing check (sprinting player, etc.)
            if (distance <= hearingRange)
            {
                var playerController = player.GetComponent<Player.PlayerController>();
                if (playerController?.IsRunning == true)
                    playerHeard = true;
            }

            // Primary vision cone
            if (distance <= detectionRange)
            {
                Vector3 dirToPlayer = (player.position - transform.position).normalized;
                float angle = Vector3.Angle(transform.forward, dirToPlayer);

                if (angle <= fieldOfView * 0.5f)
                {
                    if (HasLineOfSight(dirToPlayer, distance))
                    {
                        playerInSight = true;
                        lastKnownPosition = player.position;
                    }
                }
            }

            // Peripheral detection (wider angle, shorter range, slower response)
            if (!playerInSight && distance <= peripheralRange * 0.6f)
            {
                Vector3 dirToPlayer = (player.position - transform.position).normalized;
                float angle = Vector3.Angle(transform.forward, dirToPlayer);

                if (angle <= 160f && HasLineOfSight(dirToPlayer, distance))
                {
                    playerInPeripheral = true;
                    lastKnownPosition = player.position;
                }
            }
        }

        bool HasLineOfSight(Vector3 direction, float distance)
        {
            Vector3 eyePos = transform.position + Vector3.up * 1.6f;
            
            if (Physics.Raycast(eyePos, direction, out RaycastHit hit, distance, ~obstacleMask))
            {
                return hit.transform == player || hit.transform.IsChildOf(player);
            }
            return false;
        }

        #endregion

        #region State Machine

        void UpdateState()
        {
            switch (currentState)
            {
                case BrandonState.Patrol:
                    HandlePatrol();
                    break;
                case BrandonState.Investigate:
                    HandleInvestigate();
                    break;
                case BrandonState.Stalk:
                    HandleStalk();
                    break;
                case BrandonState.Chase:
                    HandleChase();
                    break;
                case BrandonState.Teleport:
                    // Handled by coroutine
                    break;
                case BrandonState.Catch:
                    // Final state
                    break;
            }

            // Global transitions
            CheckGlobalTransitions();
        }

        void CheckGlobalTransitions()
        {
            if (currentState == BrandonState.Catch || currentState == BrandonState.Teleport) return;

            // Direct sight = immediate chase
            if (playerInSight && currentState != BrandonState.Chase)
            {
                SetState(BrandonState.Chase);
                return;
            }

            // Peripheral = stalk (creepy approach)
            if (playerInPeripheral && currentState == BrandonState.Patrol)
            {
                SetState(BrandonState.Stalk);
                return;
            }

            // Sound = investigate
            if (playerHeard && (currentState == BrandonState.Patrol || currentState == BrandonState.Idle))
            {
                investigatePosition = lastKnownPosition;
                SetState(BrandonState.Investigate);
            }
        }

        void HandlePatrol()
        {
            if (patrolPoints == null || patrolPoints.Length == 0)
            {
                // Wander randomly if no patrol points
                if (agent.remainingDistance <= agent.stoppingDistance)
                {
                    Vector3 randomDir = Random.insideUnitSphere * 20f;
                    randomDir += transform.position;
                    if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, 20f, NavMesh.AllAreas))
                        agent.SetDestination(hit.position);
                }
                return;
            }

            if (agent.remainingDistance <= agent.stoppingDistance)
            {
                patrolWaitTimer -= Time.deltaTime;
                
                if (patrolWaitTimer <= 0f)
                {
                    if (randomizePatrol)
                        currentPatrolIndex = Random.Range(0, patrolPoints.Length);
                    else
                        currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
                    
                    agent.SetDestination(patrolPoints[currentPatrolIndex].position);
                    patrolWaitTimer = patrolWaitTime + Random.Range(-1f, 2f);
                }
            }

            // Consider teleportation during patrol
            TryTeleport();
        }

        void HandleInvestigate()
        {
            agent.SetDestination(investigatePosition);
            
            if (agent.remainingDistance <= agent.stoppingDistance + 1f)
            {
                investigateTimer -= Time.deltaTime;
                
                // Look around behavior
                float lookAngle = Mathf.Sin(Time.time * 2f) * 45f;
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.Euler(0, transform.eulerAngles.y + lookAngle, 0),
                    Time.deltaTime * 2f
                );
                
                if (investigateTimer <= 0f)
                    SetState(BrandonState.Patrol);
            }
        }

        void HandleStalk()
        {
            if (!player) return;

            // Move toward player but maintain distance
            float targetDistance = detectionRange * 0.7f;
            float currentDist = DistanceToPlayer;

            if (currentDist > targetDistance)
            {
                agent.SetDestination(player.position);
            }
            else
            {
                // Circle around player
                Vector3 offset = Quaternion.Euler(0, Time.time * 10f, 0) * Vector3.forward * targetDistance;
                agent.SetDestination(player.position + offset);
            }

            lostPlayerTimer -= Time.deltaTime;
            
            // Stalk -> Chase if player looks at us or gets too close
            if (playerInSight || currentDist < detectionRange * 0.4f)
                SetState(BrandonState.Chase);
            else if (lostPlayerTimer <= 0f)
                SetState(BrandonState.Patrol);
        }

        void HandleChase()
        {
            if (!player) return;

            // Check for catch
            if (DistanceToPlayer <= catchDistance)
            {
                SetState(BrandonState.Catch);
                return;
            }

            if (playerInSight)
            {
                agent.SetDestination(player.position);
                lostPlayerTimer = lostPlayerTime;
            }
            else
            {
                agent.SetDestination(lastKnownPosition);
                lostPlayerTimer -= Time.deltaTime;
                
                if (lostPlayerTimer <= 0f)
                {
                    SetState(BrandonState.Investigate);
                    investigatePosition = lastKnownPosition;
                    OnChaseLost?.Invoke();
                }
            }

            // Teleport during chase if player gets too far
            if (DistanceToPlayer > maxTeleportDistance * 0.8f)
                TryTeleport();
        }

        void SetState(BrandonState newState)
        {
            if (currentState == newState) return;
            
            BrandonState previousState = currentState;
            currentState = newState;

            switch (newState)
            {
                case BrandonState.Patrol:
                    agent.speed = walkSpeed;
                    if (patrolPoints?.Length > 0)
                        agent.SetDestination(patrolPoints[currentPatrolIndex].position);
                    break;

                case BrandonState.Investigate:
                    agent.speed = walkSpeed;
                    investigateTimer = investigateTime;
                    if (animator) animator.SetTrigger(AlertHash);
                    break;

                case BrandonState.Stalk:
                    agent.speed = stalkSpeed;
                    lostPlayerTimer = lostPlayerTime * 1.5f;
                    OnPlayerSpotted?.Invoke();
                    break;

                case BrandonState.Chase:
                    agent.speed = chaseSpeed;
                    lostPlayerTimer = lostPlayerTime;
                    if (previousState != BrandonState.Chase)
                    {
                        OnChaseStarted?.Invoke();
                        PlaySound(spottedSound);
                    }
                    break;

                case BrandonState.Catch:
                    agent.isStopped = true;
                    if (animator) animator.SetTrigger(CatchHash);
                    PlaySound(catchSound);
                    StartCoroutine(GrabSequence());
                    break;
            }
        }

        /// <summary>
        /// Terrifying grab sequence - Brandon lunges and grabs the player.
        /// </summary>
        IEnumerator GrabSequence()
        {
            // Face the player directly
            if (player)
            {
                Vector3 dir = (player.position - transform.position).normalized;
                dir.y = 0;
                transform.rotation = Quaternion.LookRotation(dir);
            }
            
            // Lunge forward slightly
            Vector3 startPos = transform.position;
            Vector3 lungeTarget = player ? player.position : transform.position + transform.forward * 1.5f;
            lungeTarget.y = startPos.y;
            
            float lungeTime = 0.15f;
            float elapsed = 0f;
            
            while (elapsed < lungeTime)
            {
                float t = elapsed / lungeTime;
                float curve = Mathf.Sin(t * Mathf.PI * 0.5f); // Ease out
                transform.position = Vector3.Lerp(startPos, lungeTarget, curve * 0.4f);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Fire events after the lunge
            OnPlayerCaught?.Invoke();
            GameManager.Instance?.TriggerPlayerCaught();
            
            // Hold position menacingly
            yield return new WaitForSeconds(0.5f);
        }

        #endregion

        #region Teleportation

        void UpdateTeleportCooldown()
        {
            if (teleportTimer > 0f)
                teleportTimer -= Time.deltaTime;
        }

        void TryTeleport()
        {
            if (!canTeleport || teleportTimer > 0f || !player) return;
            if (currentState == BrandonState.Teleport || currentState == BrandonState.Catch) return;
            
            float distance = DistanceToPlayer;
            if (distance < minTeleportDistance || distance > maxTeleportDistance) return;

            // Chance scales with difficulty
            float chance = teleportChance + (pagesCollected * 0.02f);
            if (Random.value > chance) return;

            StartCoroutine(TeleportSequence());
        }

        IEnumerator TeleportSequence()
        {
            BrandonState previousState = currentState;
            currentState = BrandonState.Teleport;
            
            if (animator) animator.SetTrigger(TeleportHash);
            PlaySound(teleportSound);
            
            // Fade out
            yield return StartCoroutine(FadeVisuals(false, 0.5f));
            
            // Find teleport position
            Vector3 teleportPos = FindTeleportPosition();
            if (teleportPos != Vector3.zero)
            {
                agent.Warp(teleportPos);
                OnTeleported?.Invoke();
            }
            
            yield return new WaitForSeconds(0.2f);
            
            // Fade in
            yield return StartCoroutine(FadeVisuals(true, 0.3f));
            
            teleportTimer = teleportCooldown;
            SetState(previousState == BrandonState.Chase ? BrandonState.Chase : BrandonState.Stalk);
        }

        Vector3 FindTeleportPosition()
        {
            if (!player) return Vector3.zero;

            // Try to teleport behind player or to their predicted path
            for (int i = 0; i < 10; i++)
            {
                Vector3 offset = Random.insideUnitSphere * Random.Range(8f, 15f);
                offset.y = 0;
                
                // Bias toward player's forward direction
                offset += player.forward * Random.Range(5f, 12f);
                
                Vector3 targetPos = player.position + offset;
                
                if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 10f, NavMesh.AllAreas))
                {
                    // Make sure not in player's direct view
                    Vector3 dirFromPlayer = (hit.position - player.position).normalized;
                    float angle = Vector3.Angle(player.forward, dirFromPlayer);
                    
                    if (angle > 90f) // Behind player
                        return hit.position;
                }
            }
            
            return Vector3.zero;
        }

        IEnumerator FadeVisuals(bool fadeIn, float duration)
        {
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float alpha = fadeIn ? t : (1f - t);
                
                foreach (var renderer in brandonRenderers)
                {
                    if (!renderer) continue;
                    foreach (var mat in renderer.materials)
                    {
                        var c = mat.color;
                        c.a = alpha;
                        mat.color = c;
                    }
                }
                
                if (visualRoot)
                    visualRoot.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, alpha);
                
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        #endregion

        #region Visual Feedback & Animation

        void UpdateAnimator()
        {
            if (!animator) return;
            
            float normalizedSpeed = agent.velocity.magnitude / chaseSpeed;
            animator.SetFloat(SpeedHash, normalizedSpeed);
        }

        void UpdateVisualFeedback()
        {
            if (!player) return;

            float distance = DistanceToPlayer;
            float proximityFactor = 1f - Mathf.Clamp01(distance / detectionRange);

            // Proximity light
            if (proximityLight)
            {
                float targetIntensity = IsChasing ? 2f : proximityFactor * 1.5f;
                proximityLight.intensity = Mathf.Lerp(proximityLight.intensity, targetIntensity, Time.deltaTime * 3f);
                
                Color targetColor = IsChasing ? chaseAuraColor : Color.Lerp(normalAuraColor, chaseAuraColor, proximityFactor);
                proximityLight.color = Color.Lerp(proximityLight.color, targetColor, Time.deltaTime * 2f);
            }

            // Aura particles
            if (auraParticles)
            {
                var emission = auraParticles.emission;
                emission.rateOverTime = IsChasing ? 30f : 10f * proximityFactor;
                
                var main = auraParticles.main;
                main.startColor = IsChasing ? chaseAuraColor : normalAuraColor;
            }
        }

        void UpdateAmbientBehavior()
        {
            // Footsteps
            if (agent.velocity.magnitude > 0.5f)
            {
                footstepTimer -= Time.deltaTime;
                if (footstepTimer <= 0f)
                {
                    PlayRandomSound(footstepSounds, 0.3f);
                    footstepTimer = footstepInterval / (agent.speed / walkSpeed);
                }
            }

            // Ambient sounds
            ambientSoundTimer -= Time.deltaTime;
            if (ambientSoundTimer <= 0f && DistanceToPlayer < detectionRange * 1.5f)
            {
                PlayRandomSound(ambientSounds, 0.2f);
                ambientSoundTimer = Random.Range(8f, 20f);
            }
        }

        void PlaySound(AudioClip clip, float volume = 1f)
        {
            if (audioSource && clip)
                audioSource.PlayOneShot(clip, volume);
        }

        void PlayRandomSound(AudioClip[] clips, float volume = 1f)
        {
            if (clips == null || clips.Length == 0) return;
            PlaySound(clips[Random.Range(0, clips.Length)], volume);
        }

        #endregion

        #region Difficulty Scaling

        void OnPageCollected(int collected, int total)
        {
            pagesCollected = collected;
            float progress = (float)collected / total;
            
            // Progressive difficulty increase
            float speedMult = 1f + progress * 0.4f;
            float detectMult = 1f + progress * 0.25f;
            
            walkSpeed = baseWalkSpeed * speedMult;
            chaseSpeed = baseChaseSpeed * speedMult;
            detectionRange = baseDetectionRange * detectMult;
            
            if (agent && currentState != BrandonState.Catch)
                agent.speed = currentState == BrandonState.Chase ? chaseSpeed : walkSpeed;
            
            // Reduce teleport cooldown as game progresses
            teleportCooldown = Mathf.Lerp(30f, 15f, progress);
            
            Debug.Log($"[BrandonAI] Difficulty scaled: speed={chaseSpeed:F1}, detection={detectionRange:F1}, teleportCD={teleportCooldown:F1}");
        }

        #endregion

        #region Procedural Model

        /// <summary>
        /// Creates a terrifying fat humanoid figure from primitives.
        /// </summary>
        void CreateScaryFatHumanoid()
        {
            var body = new GameObject("BrandonBody");
            body.transform.SetParent(transform);
            body.transform.localPosition = Vector3.zero;
            visualRoot = body.transform;

            var darkFlesh = new Color(0.15f, 0.08f, 0.08f);
            var paleSkin = new Color(0.4f, 0.35f, 0.32f);
            var darkCloth = new Color(0.05f, 0.03f, 0.03f);

            // Massive bloated torso
            var torso = CreatePrimitive(body, PrimitiveType.Sphere, Vector3.up * 1.2f, new Vector3(1.8f, 2.2f, 1.6f), darkCloth);
            
            // Distended belly bulge
            CreatePrimitive(body, PrimitiveType.Sphere, new Vector3(0, 0.8f, 0.3f), new Vector3(1.6f, 1.4f, 1.3f), darkCloth);
            
            // Hunched upper back/shoulders
            CreatePrimitive(body, PrimitiveType.Sphere, new Vector3(0, 1.8f, -0.2f), new Vector3(2f, 1.2f, 1.2f), darkCloth);
            
            // Head - unsettlingly small for the body
            var head = CreatePrimitive(body, PrimitiveType.Sphere, Vector3.up * 2.6f, new Vector3(0.6f, 0.7f, 0.65f), paleSkin);
            
            // Sunken dark eye sockets
            CreatePrimitive(body, PrimitiveType.Sphere, new Vector3(-0.12f, 2.65f, 0.25f), new Vector3(0.15f, 0.12f, 0.1f), Color.black);
            CreatePrimitive(body, PrimitiveType.Sphere, new Vector3(0.12f, 2.65f, 0.25f), new Vector3(0.15f, 0.12f, 0.1f), Color.black);
            
            // Gaping mouth
            CreatePrimitive(body, PrimitiveType.Cube, new Vector3(0, 2.45f, 0.28f), new Vector3(0.25f, 0.12f, 0.1f), new Color(0.1f, 0, 0));
            
            // Thick neck
            CreatePrimitive(body, PrimitiveType.Cylinder, new Vector3(0, 2.2f, 0), new Vector3(0.4f, 0.25f, 0.4f), paleSkin);
            
            // Left arm - thick and long
            CreatePrimitive(body, PrimitiveType.Capsule, new Vector3(-1.1f, 1.5f, 0), new Vector3(0.4f, 0.8f, 0.4f), paleSkin);
            CreatePrimitive(body, PrimitiveType.Capsule, new Vector3(-1.3f, 0.7f, 0.3f), new Vector3(0.35f, 0.7f, 0.35f), paleSkin);
            // Claw-like hand
            CreatePrimitive(body, PrimitiveType.Sphere, new Vector3(-1.4f, 0.1f, 0.5f), new Vector3(0.3f, 0.4f, 0.25f), paleSkin);
            
            // Right arm
            CreatePrimitive(body, PrimitiveType.Capsule, new Vector3(1.1f, 1.5f, 0), new Vector3(0.4f, 0.8f, 0.4f), paleSkin);
            CreatePrimitive(body, PrimitiveType.Capsule, new Vector3(1.3f, 0.7f, 0.3f), new Vector3(0.35f, 0.7f, 0.35f), paleSkin);
            CreatePrimitive(body, PrimitiveType.Sphere, new Vector3(1.4f, 0.1f, 0.5f), new Vector3(0.3f, 0.4f, 0.25f), paleSkin);
            
            // Thick stumpy legs
            CreatePrimitive(body, PrimitiveType.Capsule, new Vector3(-0.45f, 0.1f, 0), new Vector3(0.5f, 0.6f, 0.5f), darkCloth);
            CreatePrimitive(body, PrimitiveType.Capsule, new Vector3(0.45f, 0.1f, 0), new Vector3(0.5f, 0.6f, 0.5f), darkCloth);
            
            // Feet
            CreatePrimitive(body, PrimitiveType.Cube, new Vector3(-0.45f, -0.35f, 0.15f), new Vector3(0.35f, 0.15f, 0.5f), darkFlesh);
            CreatePrimitive(body, PrimitiveType.Cube, new Vector3(0.45f, -0.35f, 0.15f), new Vector3(0.35f, 0.15f, 0.5f), darkFlesh);

            // Store renderers for visual effects
            brandonRenderers = body.GetComponentsInChildren<Renderer>();
        }

        GameObject CreatePrimitive(GameObject parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Color color)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.transform.SetParent(parent.transform);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            obj.transform.localRotation = Quaternion.identity;
            
            // Disable collider - we use the main capsule collider
            if (obj.TryGetComponent<Collider>(out var col)) col.enabled = false;
            
            // Apply creepy material
            var rend = obj.GetComponent<Renderer>();
            rend.material = new Material(Shader.Find("Standard"));
            rend.material.color = color;
            rend.material.SetFloat("_Metallic", 0.1f);
            rend.material.SetFloat("_Glossiness", 0.2f);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            
            return obj;
        }

        #endregion

        #region Editor Visualization

        void OnDrawGizmosSelected()
        {
            // Detection range
            Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            
            // Peripheral range
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, peripheralRange * 0.6f);
            
            // Catch distance
            Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, catchDistance);
            
            // Hearing range
            Gizmos.color = new Color(0f, 1f, 0f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, hearingRange);

            // FOV visualization
            Vector3 fovLine1 = Quaternion.Euler(0, fieldOfView * 0.5f, 0) * transform.forward * detectionRange;
            Vector3 fovLine2 = Quaternion.Euler(0, -fieldOfView * 0.5f, 0) * transform.forward * detectionRange;
            
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position + Vector3.up, fovLine1);
            Gizmos.DrawRay(transform.position + Vector3.up, fovLine2);
            
            // Last known position
            if (lastKnownPosition != Vector3.zero)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawSphere(lastKnownPosition, 0.5f);
            }
        }

        #endregion

        void OnDestroy()
        {
            if (PageManager.Instance)
                PageManager.Instance.OnPageCollected -= OnPageCollected;
        }
    }
}
