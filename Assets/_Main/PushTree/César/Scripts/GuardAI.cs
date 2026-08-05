namespace _Main.PushTree.César.Scripts.Test
{
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
    public class GuardAI : MonoBehaviour
    {
        private enum GuardState
        {
            Wandering,
            Suspicion,
            Combat,
            Search
        }

        [Header("Referencias")]
        [SerializeField] private Transform player;
        [SerializeField] private Transform visionOrigin;
        [SerializeField] private Transform[] patrolPoints;

        [Header("Capas")]
        [SerializeField] private LayerMask visionMask;

        [Header("Visión")]
        [SerializeField, Min(0f)] private float viewDistance = 10f;
        [SerializeField, Range(0f, 360f)] private float viewAngle = 90f;
        [SerializeField, Min(0f)] private float instantDetectionDistance = 2f;

        [Header("Patrulla")]
        [SerializeField, Min(0f)] private float wanderingSpeed = 2.5f;
        [SerializeField, Min(0f)] private float patrolWaitTime = 2f;
        [SerializeField, Min(0.01f)] private float destinationTolerance = 0.2f;

        [Header("Sospecha")]
        [SerializeField, Min(0f)] private float suspicionSpeed = 0.5f;
        [SerializeField, Min(0f)] private float suspicionLossSpeed = 0.35f;
        [SerializeField, Min(0f)] private float suspicionMovementSpeed = 1.8f;
        [SerializeField, Min(0f)] private float suspicionDurationAtPosition = 2f;

        [Header("Combate")]
        [SerializeField, Min(0f)] private float combatMovementSpeed = 4f;
        [SerializeField, Min(0f)] private float attackDistance = 1.5f;
        [SerializeField, Min(0.01f)] private float attackCooldown = 1f;
        [SerializeField, Min(0f)] private float lostPlayerDelay = 1.5f;

        [Header("Búsqueda")]
        [SerializeField, Min(0f)] private float searchMovementSpeed = 2.5f;
        [SerializeField, Min(0f)] private float searchDuration = 6f;
        [SerializeField, Min(0f)] private float searchRadius = 4f;
        [SerializeField, Min(1)] private int searchPointAttempts = 10;

        [Header("Depuración")]
        [SerializeField] private bool drawDebugGizmos = true;
        
        [Header("Prefabs")]
        [SerializeField] private GameObject bulletPrefab;

        [Header("Combat")]
        [SerializeField] private Transform gunPosition;

        [Header("Dialogue")]
        [SerializeField] private float patrolDialogueCooldown = 8f;
        private float _patrolDialogueTimer;
        private EnemyDialogue _dialogue;
        private FloatingText _floatingText;


        private NavMeshAgent _agent;
        private Rigidbody _rigidbody;
        private GuardState _currentState;

        private Vector3 _lastKnownPlayerPosition;
        private Vector3 _suspiciousPosition;
        private Vector3 _currentSearchPosition;

        private int _currentPatrolPoint;

        private float _patrolWaitTimer;
        private float _suspicionValue;
        private float _suspicionPositionTimer;
        private float _lostPlayerTimer;
        private float _searchTimer;
        private float _nextAttackTime;

        private bool _hasPatrolDestination;
        private bool _hasSearchDestination;
        private bool _hasCurrentState;


        private void Awake()
        {
            _dialogue = GetComponent<EnemyDialogue>();
            _floatingText = GetComponentInChildren<FloatingText>();
            
            Debug.Log("Dialogue: " + _dialogue);
            Debug.Log("FloatingText: " + _floatingText);

            _agent = GetComponent<NavMeshAgent>();
            _rigidbody = GetComponent<Rigidbody>();

            _rigidbody.isKinematic = true;
            _rigidbody.useGravity = false;
            _rigidbody.detectCollisions = true;

            _rigidbody.constraints =
                RigidbodyConstraints.FreezeRotationX |
                RigidbodyConstraints.FreezeRotationZ;

            if (visionOrigin == null)
                visionOrigin = transform;
        }

        private void Start()
        {
            if (!_agent.isOnNavMesh)
            {
                Debug.LogError(
                $"{name} no está colocado sobre un NavMesh válido.",
                gameObject
                );

                enabled = false;
                return;
            }

            ChangeState(GuardState.Wandering);
        }

        private void Update()
        {
            switch (_currentState)
            {
                case GuardState.Wandering:
                    UpdateWandering();
                    break;

                case GuardState.Suspicion:
                    UpdateSuspicion();
                    break;

                case GuardState.Combat:
                    UpdateCombat();
                    break;

                case GuardState.Search:
                    UpdateSearch();
                    break;
            }
        }

        private void ChangeState(GuardState newState)
        {
            if (_hasCurrentState && _currentState == newState)
                return;

            if (_hasCurrentState)
                ExitCurrentState();

            _currentState = newState;
            _hasCurrentState = true;

            EnterCurrentState();

            Debug.Log($"{name} cambió al estado: {_currentState}");
        }

        private void EnterCurrentState()
        {
            switch (_currentState)
            {
                case GuardState.Wandering:
                    EnterWandering();
                    break;

                case GuardState.Suspicion:
                    EnterSuspicion();
                    _floatingText.Show(_dialogue.GetRandomLine(DialogueType.Suspicious));
                    break;

                case GuardState.Combat:
                    EnterCombat();
                    _floatingText.Show(_dialogue.GetRandomLine(DialogueType.Combat));
                    break;

                case GuardState.Search:
                    EnterSearch();
                    _floatingText.Show(_dialogue.GetRandomLine(DialogueType.Search));
                    break;
            }
        }

        private void ExitCurrentState()
        {
            switch (_currentState)
            {
                case GuardState.Wandering:
                    _hasPatrolDestination = false;
                    break;

                case GuardState.Suspicion:
                    _suspicionPositionTimer = 0f;
                    break;

                case GuardState.Combat:
                    _lostPlayerTimer = 0f;
                    break;

                case GuardState.Search:
                    _hasSearchDestination = false;
                    break;
            }
        }

        #region Wandering

        private void EnterWandering()
        {
            _agent.speed = wanderingSpeed;
            _agent.isStopped = false;

            _suspicionValue = 0f;
            _patrolWaitTimer = 0f;
            _hasPatrolDestination = false;

            SetNextPatrolDestination();
        }

        private void UpdateWandering()
        {
            _patrolDialogueTimer += Time.deltaTime;

            if (_patrolDialogueTimer >= patrolDialogueCooldown)
            {
                _patrolDialogueTimer = 0f;

                string line = _dialogue.GetRandomLine(DialogueType.Patrol);

                if (!string.IsNullOrEmpty(line))
                {
                    _floatingText.Show(line);   
                }
            }

            if (CanSeePlayer(out float visibility))
            {
                _lastKnownPlayerPosition = player.position;

                if (visibility >= 1f)
                {
                    ChangeState(GuardState.Combat);
                    return;
                }

                _suspiciousPosition = player.position;
                _suspicionValue = visibility;

                ChangeState(GuardState.Suspicion);
                return;
            }

            if (patrolPoints == null || patrolPoints.Length == 0)
            {
                _agent.isStopped = true;
                return;
            }

            if (!_hasPatrolDestination)
            {
                SetNextPatrolDestination();
                return;
            }

            if (!ReachedDestination())
                return;

            _agent.isStopped = true;
            _patrolWaitTimer += Time.deltaTime;

            if (_patrolWaitTimer < patrolWaitTime)
                return;

            _patrolWaitTimer = 0f;
            _currentPatrolPoint =
                (_currentPatrolPoint + 1) % patrolPoints.Length;

            SetNextPatrolDestination();
        }

        private void SetNextPatrolDestination()
        {
            if (patrolPoints == null || patrolPoints.Length == 0)
            {
                _hasPatrolDestination = false;
                _agent.isStopped = true;
                return;
            }

            for (int i = 0; i < patrolPoints.Length; i++)
            {
                Transform patrolPoint = patrolPoints[_currentPatrolPoint];

                if (patrolPoint != null)
                {
                    _agent.speed = wanderingSpeed;
                    _agent.isStopped = false;
                    _agent.SetDestination(patrolPoint.position);

                    _hasPatrolDestination = true;
                    return;
                }

                _currentPatrolPoint =
                    (_currentPatrolPoint + 1) % patrolPoints.Length;
            }

            _hasPatrolDestination = false;
            _agent.isStopped = true;

            Debug.LogWarning(
            $"{name} no tiene puntos de patrulla válidos.",
            gameObject
            );
        }

        #endregion

        #region Suspicion

        private void EnterSuspicion()
        {
            _agent.speed = suspicionMovementSpeed;
            _agent.isStopped = false;
            _agent.SetDestination(_suspiciousPosition);

            _suspicionPositionTimer = 0f;
        }

        private void UpdateSuspicion()
        {
            if (CanSeePlayer(out float visibility))
            {
                _suspiciousPosition = player.position;
                _lastKnownPlayerPosition = player.position;

                _agent.isStopped = false;
                _agent.SetDestination(_suspiciousPosition);

                _suspicionValue += suspicionSpeed
                                   * Mathf.Max(visibility, 0.1f)
                                   * Time.deltaTime;

                if (visibility >= 1f || _suspicionValue >= 1f)
                {
                    _suspicionValue = 1f;
                    ChangeState(GuardState.Combat);
                }

                return;
            }

            _suspicionValue -= suspicionLossSpeed * Time.deltaTime;
            _suspicionValue = Mathf.Clamp01(_suspicionValue);

            if (!ReachedDestination())
                return;

            _agent.isStopped = true;
            _suspicionPositionTimer += Time.deltaTime;

            if (_suspicionPositionTimer < suspicionDurationAtPosition)
                return;

            if (_suspicionValue <= 0f)
            {
                ChangeState(GuardState.Wandering);
                return;
            }

            _lastKnownPlayerPosition = _suspiciousPosition;
            ChangeState(GuardState.Search);
        }

        #endregion

        #region Combat

        private void EnterCombat()
        {
            _agent.speed = combatMovementSpeed;
            _agent.isStopped = false;

            _lostPlayerTimer = 0f;

            if (player != null)
                _lastKnownPlayerPosition = player.position;
        }

        private void UpdateCombat()
        {
            if (player == null)
            {
                ChangeState(GuardState.Search);
                return;
            }

            bool canSeePlayer = CanSeePlayer(out _);

            if (canSeePlayer)
            {
                _lostPlayerTimer = 0f;
                _lastKnownPlayerPosition = player.position;
            }
            else
            {
                _lostPlayerTimer += Time.deltaTime;

                if (_lostPlayerTimer >= lostPlayerDelay)
                {
                    ChangeState(GuardState.Search);
                    return;
                }
            }

            float distanceToPlayer = GetFlatDistance(
                transform.position,
                player.position
            );

            if (distanceToPlayer > attackDistance)
            {
                _agent.isStopped = false;
                _agent.SetDestination(
                    canSeePlayer
                        ? player.position
                        : _lastKnownPlayerPosition
                );

                return;
            }

            _agent.isStopped = true;

            FacePosition(player.position);
            TryAttack();
        }

        private void TryAttack()
        {
            if (Time.time < _nextAttackTime)
                return;

            _nextAttackTime = Time.time + attackCooldown;

            Debug.Log($"{name} atacó a {player.name}");

            Attack();
        }

        private void Attack() {
            var bullet = Instantiate(bulletPrefab, gunPosition.position, transform.rotation * Quaternion.Euler(0, -90f, 0));
            Destroy(bullet, 1f);
        }

        #endregion

        #region Search

        private void EnterSearch()
        {
            _agent.speed = searchMovementSpeed;
            _agent.isStopped = false;

            _searchTimer = 0f;
            _hasSearchDestination = false;

            SetSearchDestination(_lastKnownPlayerPosition);
        }

        private void UpdateSearch()
        {
            if (CanSeePlayer(out float visibility))
            {
                _lastKnownPlayerPosition = player.position;

                if (visibility >= 1f)
                {
                    ChangeState(GuardState.Combat);
                    return;
                }

                _suspiciousPosition = player.position;
                _suspicionValue = visibility;

                ChangeState(GuardState.Suspicion);
                return;
            }

            _searchTimer += Time.deltaTime;

            if (_searchTimer >= searchDuration)
            {
                ChangeState(GuardState.Wandering);
                return;
            }

            if (!_hasSearchDestination || ReachedDestination())
                GenerateNextSearchPoint();
        }

        private void SetSearchDestination(Vector3 destination)
        {
            if (!TryGetNavMeshPosition(
                    destination,
                    searchRadius,
                    out Vector3 validPosition))
            {
                GenerateNextSearchPoint();
                return;
            }

            _currentSearchPosition = validPosition;
            _agent.isStopped = false;
            _agent.SetDestination(validPosition);

            _hasSearchDestination = true;
        }

        private void GenerateNextSearchPoint()
        {
            for (int i = 0; i < searchPointAttempts; i++)
            {
                Vector2 randomCircle =
                    Random.insideUnitCircle * searchRadius;

                Vector3 randomPosition =
                    _lastKnownPlayerPosition +
                    new Vector3(randomCircle.x, 0f, randomCircle.y);

                if (!TryGetNavMeshPosition(
                        randomPosition,
                        searchRadius,
                        out Vector3 validPosition))
                {
                    continue;
                }

                _currentSearchPosition = validPosition;
                _agent.isStopped = false;
                _agent.SetDestination(validPosition);

                _hasSearchDestination = true;
                return;
            }

            _hasSearchDestination = false;
        }

        #endregion

        #region Detection

        private bool CanSeePlayer(out float visibility)
        {
            visibility = 0f;

            if (player == null || visionOrigin == null)
                return false;

            Vector3 directionToPlayer =
                player.position - visionOrigin.position;

            float distanceToPlayer = directionToPlayer.magnitude;

            if (distanceToPlayer > viewDistance)
                return false;

            if (distanceToPlayer <= instantDetectionDistance)
                visibility = 1f;
            else
            {
                Vector3 flatForward = transform.forward;
                flatForward.y = 0f;
                flatForward.Normalize();

                Vector3 flatDirection = directionToPlayer;
                flatDirection.y = 0f;
                flatDirection.Normalize();

                float angle = Vector3.Angle(
                    flatForward,
                    flatDirection
                );

                float halfViewAngle = viewAngle * 0.5f;

                if (angle > halfViewAngle)
                    return false;

                float angleVisibility =
                    1f - angle / Mathf.Max(halfViewAngle, 0.01f);

                float distanceVisibility =
                    1f - distanceToPlayer
                    / Mathf.Max(viewDistance, 0.01f);

                visibility = Mathf.Clamp01(
                    angleVisibility * 0.6f +
                    distanceVisibility * 0.4f
                );
            }

            Vector3 rayDirection =
                directionToPlayer.normalized;

            if (!Physics.Raycast(
                    visionOrigin.position,
                    rayDirection,
                    out RaycastHit hit,
                    distanceToPlayer,
                    visionMask,
                    QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            Transform hitTransform = hit.transform;

            return hitTransform == player ||
                   hitTransform.IsChildOf(player);
        }

        /// <summary>
        /// Puede llamarse desde otro script cuando el guardia escucha un ruido.
        /// </summary>
        public void ReportSuspiciousPosition(Vector3 position)
        {
            if (_currentState == GuardState.Combat)
                return;

            _suspiciousPosition = position;
            _suspicionValue = Mathf.Max(_suspicionValue, 0.25f);

            ChangeState(GuardState.Suspicion);
        }

        #endregion

        #region Utilities

        private bool ReachedDestination()
        {
            if (_agent.pathPending)
                return false;

            if (_agent.remainingDistance >
                _agent.stoppingDistance + destinationTolerance)
            {
                return false;
            }

            return !_agent.hasPath ||
                   _agent.velocity.sqrMagnitude <= 0.01f;
        }

        private bool TryGetNavMeshPosition(
            Vector3 desiredPosition,
            float sampleDistance,
            out Vector3 validPosition)
        {
            if (NavMesh.SamplePosition(
                    desiredPosition,
                    out NavMeshHit hit,
                    sampleDistance,
                    NavMesh.AllAreas))
            {
                validPosition = hit.position;
                return true;
            }

            validPosition = transform.position;
            return false;
        }

        private void FacePosition(Vector3 targetPosition)
        {
            Vector3 direction =
                targetPosition - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude <= 0.001f)
                return;

            transform.rotation = Quaternion.LookRotation(direction);
        }

        private float GetFlatDistance(
            Vector3 firstPosition,
            Vector3 secondPosition)
        {
            firstPosition.y = 0f;
            secondPosition.y = 0f;

            return Vector3.Distance(
                firstPosition,
                secondPosition
            );
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            if (!drawDebugGizmos)
                return;

            Transform origin =
                visionOrigin != null
                    ? visionOrigin
                    : transform;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(
                origin.position,
                viewDistance
            );

            Vector3 leftDirection = Quaternion.Euler(
                0f,
                -viewAngle * 0.5f,
                0f
            ) * transform.forward;

            Vector3 rightDirection = Quaternion.Euler(
                0f,
                viewAngle * 0.5f,
                0f
            ) * transform.forward;

            Gizmos.DrawRay(
                origin.position,
                leftDirection * viewDistance
            );

            Gizmos.DrawRay(
                origin.position,
                rightDirection * viewDistance
            );

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(
                origin.position,
                instantDetectionDistance
            );

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(
                _lastKnownPlayerPosition,
                0.3f
            );

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(
                _currentSearchPosition,
                0.3f
            );
        }

        #endregion
    }
}