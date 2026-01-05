using UnityEngine;
using UnityEngine.AI;

namespace Brandon.Enemy
{
    /// <summary>
    /// Random wandering mob AI that creates ambient horror through movement and presence.
    /// Uses available models from OpenKCC/Kenney assets.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class WanderingMob : MonoBehaviour
    {
        public enum MobType { Crawler, Lurker, Shambler, Shadow }
        public enum MobState { Idle, Wander, Flee, Alert }

        [Header("Mob Configuration")]
        [SerializeField] private MobType mobType = MobType.Shambler;
        [SerializeField] private MobState state = MobState.Wander;
        
        [Header("Movement")]
        [SerializeField] private float wanderSpeed = 1.5f;
        [SerializeField] private float fleeSpeed = 4f;
        [SerializeField] private float wanderRadius = 25f;
        [SerializeField] private float idleTime = 3f;
        [SerializeField] private float minWanderTime = 5f;
        [SerializeField] private float maxWanderTime = 15f;
        
        [Header("Behavior")]
        [SerializeField] private float playerDetectionRange = 15f;
        [SerializeField] private float fleeDistance = 8f;
        [SerializeField] private bool fleesFromPlayer = true;
        [SerializeField] private bool fleesFromLight = true;
        [SerializeField] private float despawnDistance = 100f;
        
        [Header("Visual")]
        [SerializeField] private Renderer[] renderers;
        [SerializeField] private ParticleSystem auraEffect;
        [SerializeField] private float fadeSpeed = 2f;
        
        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip[] ambientSounds;
        [SerializeField] private float ambientSoundChance = 0.02f;

        private NavMeshAgent agent;
        private Transform player;
        private float stateTimer;
        private float currentAlpha = 1f;
        private Vector3 spawnPosition;
        private bool isDespawning;

        public MobType Type => mobType;
        public bool IsActive => !isDespawning && gameObject.activeInHierarchy;
        
        public event System.Action<WanderingMob> OnReturnToPool;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            spawnPosition = transform.position;
        }

        void Start()
        {
            FindPlayer();
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>();
        }

        void FindPlayer()
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj) player = playerObj.transform;
        }

        void ConfigureByType()
        {
            switch (mobType)
            {
                case MobType.Crawler:
                    wanderSpeed = 2f;
                    fleeSpeed = 5f;
                    playerDetectionRange = 12f;
                    fleesFromPlayer = true;
                    break;
                case MobType.Lurker:
                    wanderSpeed = 0.8f;
                    fleeSpeed = 3f;
                    playerDetectionRange = 20f;
                    fleesFromPlayer = false; // Watches player
                    break;
                case MobType.Shambler:
                    wanderSpeed = 1.2f;
                    fleeSpeed = 2f;
                    playerDetectionRange = 10f;
                    fleesFromPlayer = true;
                    break;
                case MobType.Shadow:
                    wanderSpeed = 3f;
                    fleeSpeed = 6f;
                    playerDetectionRange = 25f;
                    fleesFromLight = true;
                    break;
            }
            
            agent.speed = wanderSpeed;
        }

        void Update()
        {
            if (isDespawning) return;
            
            UpdateState();
            CheckPlayerProximity();
            CheckDespawn();
            UpdateAmbientSound();
        }

        void UpdateState()
        {
            stateTimer -= Time.deltaTime;

            switch (state)
            {
                case MobState.Idle:
                    if (stateTimer <= 0f) SetState(MobState.Wander);
                    break;
                    
                case MobState.Wander:
                    if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
                    {
                        if (Random.value > 0.7f)
                            SetState(MobState.Idle);
                        else
                            SetNewWanderDestination();
                    }
                    if (stateTimer <= 0f) SetState(MobState.Idle);
                    break;
                    
                case MobState.Flee:
                    if (stateTimer <= 0f || !IsPlayerNearby())
                        SetState(MobState.Wander);
                    else
                        UpdateFleeDirection();
                    break;
                    
                case MobState.Alert:
                    if (player) transform.LookAt(new Vector3(player.position.x, transform.position.y, player.position.z));
                    if (stateTimer <= 0f) SetState(MobState.Wander);
                    break;
            }
        }

        void SetState(MobState newState)
        {
            state = newState;

            switch (newState)
            {
                case MobState.Idle:
                    agent.isStopped = true;
                    stateTimer = idleTime + Random.Range(-1f, 2f);
                    break;
                    
                case MobState.Wander:
                    agent.isStopped = false;
                    agent.speed = wanderSpeed;
                    stateTimer = Random.Range(minWanderTime, maxWanderTime);
                    SetNewWanderDestination();
                    break;
                    
                case MobState.Flee:
                    agent.isStopped = false;
                    agent.speed = fleeSpeed;
                    stateTimer = 5f;
                    UpdateFleeDirection();
                    break;
                    
                case MobState.Alert:
                    agent.isStopped = true;
                    stateTimer = Random.Range(2f, 5f);
                    break;
            }
        }

        void SetNewWanderDestination()
        {
            Vector3 randomDir = Random.insideUnitSphere * wanderRadius;
            randomDir += spawnPosition;
            randomDir.y = transform.position.y;

            if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
                agent.SetDestination(hit.position);
        }

        void UpdateFleeDirection()
        {
            if (!player) return;
            
            Vector3 fleeDir = (transform.position - player.position).normalized;
            Vector3 fleeTarget = transform.position + fleeDir * fleeDistance;
            
            if (NavMesh.SamplePosition(fleeTarget, out NavMeshHit hit, fleeDistance, NavMesh.AllAreas))
                agent.SetDestination(hit.position);
        }

        void CheckPlayerProximity()
        {
            if (!player || !fleesFromPlayer) return;
            
            float dist = Vector3.Distance(transform.position, player.position);
            
            if (dist <= playerDetectionRange && state != MobState.Flee)
            {
                // Check if player has flashlight on
                var flashlight = player.GetComponentInChildren<Player.PlayerFlashlight>();
                bool lightOn = flashlight && flashlight.IsOn;
                
                if (fleesFromLight && lightOn && dist <= playerDetectionRange * 0.5f)
                {
                    SetState(MobState.Flee);
                }
                else if (dist <= playerDetectionRange * 0.3f)
                {
                    SetState(fleesFromPlayer ? MobState.Flee : MobState.Alert);
                }
            }
        }

        bool IsPlayerNearby() => player && Vector3.Distance(transform.position, player.position) <= playerDetectionRange;

        void CheckDespawn()
        {
            if (!player) return;
            
            float dist = Vector3.Distance(transform.position, player.position);
            if (dist >= despawnDistance && !isDespawning)
                StartCoroutine(DespawnSequence());
        }

        void UpdateAmbientSound()
        {
            if (!audioSource || ambientSounds == null || ambientSounds.Length == 0) return;
            if (audioSource.isPlaying) return;
            
            if (Random.value < ambientSoundChance * Time.deltaTime)
            {
                audioSource.clip = ambientSounds[Random.Range(0, ambientSounds.Length)];
                audioSource.pitch = Random.Range(0.8f, 1.2f);
                audioSource.Play();
            }
        }

        System.Collections.IEnumerator DespawnSequence()
        {
            isDespawning = true;
            agent.isStopped = true;
            
            float elapsed = 0f;
            while (elapsed < 1f)
            {
                currentAlpha = 1f - elapsed;
                SetAlpha(currentAlpha);
                elapsed += Time.deltaTime * fadeSpeed;
                yield return null;
            }
            
            OnReturnToPool?.Invoke(this);
        }

        void SetAlpha(float alpha)
        {
            if (renderers == null) return;
            
            foreach (var rend in renderers)
            {
                if (!rend) continue;
                foreach (var mat in rend.materials)
                {
                    var c = mat.color;
                    c.a = alpha;
                    mat.color = c;
                }
            }
        }

        /// <summary>
        /// Activate mob from pool with type and spawn position. Resets all state.
        /// </summary>
        public void Activate(MobType type, Vector3 position)
        {
            StopAllCoroutines();
            
            mobType = type;
            spawnPosition = position;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            
            isDespawning = false;
            currentAlpha = 1f;
            SetAlpha(1f);
            
            if (agent)
            {
                agent.Warp(position);
                agent.isStopped = false;
            }
            
            if (!player) FindPlayer();
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>();
            
            ConfigureByType();
            SetState(MobState.Wander);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, wanderRadius);
            
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, playerDetectionRange);
        }
    }
}
