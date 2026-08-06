namespace _Main.PushTree.Development._1_Scripts
{
    using UnityEngine;
    using UnityEngine.AI;

    // Controla la patrulla, detección, combate y búsqueda del guardia.
    [RequireComponent(typeof(NavMeshAgent))]
    public class GuardAIT : MonoBehaviour
    {
        #region Enums

        // Estados posibles del guardia.
        private enum GuardState
        {
            Wandering,
            Suspicion,
            Combat,
            Search
        }

        #endregion

        #region Inspector

        [Header("Referencias principales")]
        [Tooltip("Objetivo que el guardia intenta detectar.")]
        [SerializeField] private Transform player;

        [Tooltip("Punto desde el que se realizan las comprobaciones de visión.")]
        [SerializeField] private Transform visionOrigin;

        [Tooltip("Puntos que forman la ruta de patrulla.")]
        [SerializeField] private Transform[] patrolPoints;

        [Header("Detección visual")]
        [Tooltip("Capas que pueden ser detectadas o bloquear la visión.")]
        [SerializeField] private LayerMask visionMask;

        [Tooltip("Distancia máxima de visión.")]
        [SerializeField, Min(0f)] private float viewDistance = 10f;

        [Tooltip("Ángulo total del campo de visión.")]
        [SerializeField, Range(0f, 360f)] private float viewAngle = 90f;

        [Tooltip("Distancia a la que el jugador se detecta inmediatamente.")]
        [SerializeField, Min(0f)] private float instantDetectionDistance = 2f;

        [Header("Patrulla")]
        [Tooltip("Velocidad durante la patrulla.")]
        [SerializeField, Min(0f)] private float wanderingSpeed = 2.5f;

        [Tooltip("Tiempo de espera en cada punto de patrulla.")]
        [SerializeField, Min(0f)] private float patrolWaitTime = 2f;

        [Tooltip("Margen para considerar alcanzado un destino.")]
        [SerializeField, Min(0.01f)] private float destinationTolerance = 0.2f;

        [Header("Sospecha")]
        [Tooltip("Velocidad con la que aumenta la sospecha.")]
        [SerializeField, Min(0f)] private float suspicionSpeed = 0.5f;

        [Tooltip("Velocidad con la que disminuye la sospecha.")]
        [SerializeField, Min(0f)] private float suspicionLossSpeed = 0.35f;

        [Tooltip("Velocidad de movimiento durante la sospecha.")]
        [SerializeField, Min(0f)] private float suspicionMovementSpeed = 1.8f;

        [Tooltip("Tiempo que espera en la posición sospechosa.")]
        [SerializeField, Min(0f)] private float suspicionDurationAtPosition = 2f;

        [Header("Combate")]
        [Tooltip("Velocidad al perseguir al jugador.")]
        [SerializeField, Min(0f)] private float combatMovementSpeed = 4f;

        [Tooltip("Distancia necesaria para atacar.")]
        [SerializeField, Min(0f)] private float attackDistance = 1.5f;

        [Tooltip("Tiempo mínimo entre ataques.")]
        [SerializeField, Min(0.01f)] private float attackCooldown = 1f;

        [Tooltip("Tiempo antes de buscar al jugador perdido.")]
        [SerializeField, Min(0f)] private float lostPlayerDelay = 1.5f;

        [Tooltip("Punto desde el que aparece el proyectil.")]
        [SerializeField] private Transform gunPosition;

        [Tooltip("Proyectil utilizado por el guardia.")]
        [SerializeField] private GameObject bulletPrefab;

        [Header("Búsqueda")]
        [Tooltip("Velocidad durante la búsqueda.")]
        [SerializeField, Min(0f)] private float searchMovementSpeed = 2.5f;

        [Tooltip("Duración máxima del estado de búsqueda.")]
        [SerializeField, Min(0f)] private float searchDuration = 6f;

        [Tooltip("Radio utilizado para generar puntos de búsqueda.")]
        [SerializeField, Min(0f)] private float searchRadius = 4f;

        [Tooltip("Intentos para encontrar un punto válido del NavMesh.")]
        [SerializeField, Min(1)] private int searchPointAttempts = 10;

        [Header("Diálogo")]
        [SerializeField] private Transform dialogueCanvas;
        [Tooltip("Tiempo entre diálogos durante la patrulla.")] [SerializeField, Min(0f)] private float patrolDialogueCooldown = 8f;
        // Rotación global que debe conservar el Canvas.
        private Quaternion _dialogueCanvasRotation;

        [Header("Depuración")]
        [Tooltip("Muestra las áreas de visión y búsqueda.")]
        [SerializeField] private bool drawDebugGizmos = true;

        #endregion
        
        #region Components

        // Componente utilizado para navegar por el escenario.
        private NavMeshAgent _agent;

        // Contiene las líneas de diálogo disponibles.
        private EnemyDialogue _dialogue;

        // Muestra los diálogos sobre el guardia.
        private FloatingText _floatingText;

        #endregion

        #region State

        // Estado actual del guardia.
        private GuardState _currentState;

        // Indica si ya se asignó un estado inicial.
        private bool _hasCurrentState;

        // Indica si existe un destino de patrulla.
        private bool _hasPatrolDestination;

        // Indica si existe un destino de búsqueda.
        private bool _hasSearchDestination;

        #endregion

        #region Positions

        // Última posición conocida del jugador.
        private Vector3 _lastKnownPlayerPosition;

        // Posición que provocó la sospecha.
        private Vector3 _suspiciousPosition;

        // Punto actual de búsqueda.
        private Vector3 _currentSearchPosition;

        #endregion

        #region Timers

        // Tiempo esperando en un punto de patrulla.
        private float _patrolWaitTimer;

        // Tiempo desde el último diálogo de patrulla.
        private float _patrolDialogueTimer;

        // Nivel actual de sospecha.
        private float _suspicionValue;

        // Tiempo esperando en la posición sospechosa.
        private float _suspicionPositionTimer;

        // Tiempo desde que perdió de vista al jugador.
        private float _lostPlayerTimer;

        // Tiempo transcurrido durante la búsqueda.
        private float _searchTimer;

        // Momento en el que puede volver a atacar.
        private float _nextAttackTime;

        #endregion

        #region Runtime

        // Índice del punto actual de patrulla.
        private int _currentPatrolPoint;

        #endregion

        #region Unity

        // Obtiene las referencias necesarias.
        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _dialogue = GetComponent<EnemyDialogue>();
            _floatingText = GetComponentInChildren<FloatingText>();

            if (visionOrigin == null)
                visionOrigin = transform;
            
            _dialogueCanvasRotation = dialogueCanvas.rotation;
        }

        // Comprueba el NavMesh e inicia la patrulla.
        private void Start()
        {
            if (!_agent.isOnNavMesh)
            {
                Debug.LogError(
                    $"{name} no está sobre un NavMesh válido.",
                    gameObject
                );

                enabled = false;
                return;
            }

            ChangeState(GuardState.Wandering);
        }

        // Actualiza la lógica del estado actual.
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
        // Compensa la rotación del guardia para mantener recto el Canvas.
        private void LateUpdate()
        {
            FixDialogueRotation();
        }

        private void FixDialogueRotation()
        {
            dialogueCanvas.rotation = _dialogueCanvasRotation;
        }

        #endregion

        #region States

        // Cambia de estado y ejecuta su entrada y salida.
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

        // Ejecuta la inicialización del nuevo estado.
        private void EnterCurrentState()
        {
            switch (_currentState)
            {
                case GuardState.Wandering:
                    EnterWandering();
                    break;

                case GuardState.Suspicion:
                    EnterSuspicion();
                    ShowDialogue(DialogueType.Suspicious);
                    break;

                case GuardState.Combat:
                    EnterCombat();
                    ShowDialogue(DialogueType.Combat);
                    break;

                case GuardState.Search:
                    EnterSearch();
                    ShowDialogue(DialogueType.Search);
                    break;
            }
        }

        // Limpia las variables temporales del estado anterior.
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

        #endregion

        #region Wandering

        // Inicializa el estado de patrulla.
        private void EnterWandering()
        {
            SetAgent(wanderingSpeed);

            _suspicionValue = 0f;
            _patrolWaitTimer = 0f;
            _patrolDialogueTimer = 0f;
            _hasPatrolDestination = false;

            SetNextPatrolDestination();
        }

        // Patrulla entre puntos y comprueba al jugador.
        private void UpdateWandering()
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

            UpdatePatrolDialogue();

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

        // Selecciona el siguiente punto válido de patrulla.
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
                Transform point = patrolPoints[_currentPatrolPoint];

                if (point != null)
                {
                    SetDestination(point.position, wanderingSpeed);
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

        // Se dirige hacia la posición sospechosa.
        private void EnterSuspicion()
        {
            SetDestination(
                _suspiciousPosition,
                suspicionMovementSpeed
            );

            _suspicionPositionTimer = 0f;
        }

        // Aumenta o reduce el nivel de sospecha.
        private void UpdateSuspicion()
        {
            if (CanSeePlayer(out float visibility))
            {
                _suspiciousPosition = player.position;
                _lastKnownPlayerPosition = player.position;

                SetDestination(
                    _suspiciousPosition,
                    suspicionMovementSpeed
                );

                _suspicionValue +=
                    suspicionSpeed *
                    Mathf.Max(visibility, 0.1f) *
                    Time.deltaTime;

                if (visibility >= 1f || _suspicionValue >= 1f)
                {
                    _suspicionValue = 1f;
                    ChangeState(GuardState.Combat);
                }

                return;
            }

            _suspicionValue = Mathf.Clamp01(
                _suspicionValue -
                suspicionLossSpeed * Time.deltaTime
            );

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

        // Inicializa la persecución del jugador.
        private void EnterCombat()
        {
            SetAgent(combatMovementSpeed);
            _lostPlayerTimer = 0f;

            if (player != null)
                _lastKnownPlayerPosition = player.position;
        }

        // Persigue, observa y ataca al jugador.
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

            if (GetFlatDistance(
                    transform.position,
                    player.position) > attackDistance)
            {
                SetDestination(
                    canSeePlayer
                        ? player.position
                        : _lastKnownPlayerPosition,
                    combatMovementSpeed
                );

                return;
            }

            _agent.isStopped = true;

            FacePosition(player.position);
            TryAttack();
        }

        // Inicia un ataque cuando termina el cooldown.
        private void TryAttack()
        {
            if (Time.time < _nextAttackTime)
                return;

            _nextAttackTime = Time.time + attackCooldown;

            Debug.Log($"{name} atacó a {player.name}");

            Invoke(nameof(Attack), 0.5f);
        }

        // Crea y elimina el proyectil.
        private void Attack()
        {
            GameObject bullet = Instantiate(
                bulletPrefab,
                gunPosition.position,
                transform.rotation *
                Quaternion.Euler(0f, -90f, 0f)
            );

            Destroy(bullet, 1f);
        }

        #endregion

        #region Search

        // Inicia la búsqueda en la última posición conocida.
        private void EnterSearch()
        {
            SetAgent(searchMovementSpeed);

            _searchTimer = 0f;
            _hasSearchDestination = false;

            SetSearchDestination(_lastKnownPlayerPosition);
        }

        // Recorre puntos aleatorios hasta encontrar al jugador.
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

        // Intenta establecer un punto de búsqueda válido.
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
            SetDestination(validPosition, searchMovementSpeed);
            _hasSearchDestination = true;
        }

        // Genera un punto aleatorio alrededor del jugador.
        private void GenerateNextSearchPoint()
        {
            for (int i = 0; i < searchPointAttempts; i++)
            {
                Vector2 random = Random.insideUnitCircle * searchRadius;

                Vector3 position =
                    _lastKnownPlayerPosition +
                    new Vector3(random.x, 0f, random.y);

                if (!TryGetNavMeshPosition(
                        position,
                        searchRadius,
                        out Vector3 validPosition))
                {
                    continue;
                }

                _currentSearchPosition = validPosition;
                SetDestination(validPosition, searchMovementSpeed);
                _hasSearchDestination = true;
                return;
            }

            _hasSearchDestination = false;
        }

        #endregion

        #region Dialogue

        // Muestra diálogos periódicos durante la patrulla.
        private void UpdatePatrolDialogue()
        {
            _patrolDialogueTimer += Time.deltaTime;

            if (_patrolDialogueTimer < patrolDialogueCooldown)
                return;

            _patrolDialogueTimer = 0f;
            ShowDialogue(DialogueType.Patrol);
        }

        // Obtiene y muestra una línea del tipo indicado.
        private void ShowDialogue(DialogueType type)
        {
            string line = _dialogue.GetRandomLine(type);

            if (!string.IsNullOrEmpty(line))
                _floatingText.Show(line);
        }

        #endregion

        #region Detection

        // Comprueba distancia, ángulo y obstáculos hacia el jugador.
        private bool CanSeePlayer(out float visibility)
        {
            visibility = 0f;

            if (player == null || visionOrigin == null)
                return false;

            Vector3 direction =
                player.position - visionOrigin.position;

            float distance = direction.magnitude;

            if (distance > viewDistance)
                return false;

            if (distance <= instantDetectionDistance)
            {
                visibility = 1f;
            }
            else
            {
                Vector3 forward = transform.forward;
                Vector3 flatDirection = direction;

                forward.y = 0f;
                flatDirection.y = 0f;

                forward.Normalize();
                flatDirection.Normalize();

                float halfAngle = viewAngle * 0.5f;
                float angle = Vector3.Angle(
                    forward,
                    flatDirection
                );

                if (angle > halfAngle)
                    return false;

                visibility = Mathf.Clamp01(
                    (1f - angle / Mathf.Max(halfAngle, 0.01f)) * 0.6f +
                    (1f - distance / Mathf.Max(viewDistance, 0.01f)) * 0.4f
                );
            }

            if (!Physics.Raycast(
                    visionOrigin.position,
                    direction.normalized,
                    out RaycastHit hit,
                    distance,
                    visionMask,
                    QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            return
                hit.transform == player ||
                hit.transform.IsChildOf(player);
        }

        // Permite informar al guardia sobre un ruido externo.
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

        // Configura la velocidad y activa el movimiento.
        private void SetAgent(float speed)
        {
            _agent.speed = speed;
            _agent.isStopped = false;
        }

        // Configura el agente y asigna un destino.
        private void SetDestination(Vector3 position, float speed)
        {
            SetAgent(speed);
            _agent.SetDestination(position);
        }

        // Comprueba si el agente alcanzó su destino.
        private bool ReachedDestination()
        {
            if (_agent.pathPending)
                return false;

            if (_agent.remainingDistance >
                _agent.stoppingDistance + destinationTolerance)
            {
                return false;
            }

            return
                !_agent.hasPath ||
                _agent.velocity.sqrMagnitude <= 0.01f;
        }

        // Busca una posición válida dentro del NavMesh.
        private bool TryGetNavMeshPosition(
            Vector3 position,
            float distance,
            out Vector3 validPosition)
        {
            if (NavMesh.SamplePosition(
                    position,
                    out NavMeshHit hit,
                    distance,
                    NavMesh.AllAreas))
            {
                validPosition = hit.position;
                return true;
            }

            validPosition = transform.position;
            return false;
        }

        // Orienta al guardia hacia una posición.
        private void FacePosition(Vector3 position)
        {
            Vector3 direction = position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction);
        }

        // Calcula una distancia ignorando el eje vertical.
        private float GetFlatDistance(Vector3 first, Vector3 second)
        {
            first.y = 0f;
            second.y = 0f;

            return Vector3.Distance(first, second);
        }

        #endregion

        #region Gizmos

        // Dibuja las áreas de visión y búsqueda en el editor.
        private void OnDrawGizmosSelected()
        {
            if (!drawDebugGizmos)
                return;

            Transform origin =
                visionOrigin != null
                    ? visionOrigin
                    : transform;

            // Distancia máxima de visión.
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(origin.position, viewDistance);

            // Límites laterales del campo de visión.
            Gizmos.DrawRay(
                origin.position,
                Quaternion.Euler(
                    0f,
                    -viewAngle * 0.5f,
                    0f
                ) * transform.forward * viewDistance
            );

            Gizmos.DrawRay(
                origin.position,
                Quaternion.Euler(
                    0f,
                    viewAngle * 0.5f,
                    0f
                ) * transform.forward * viewDistance
            );

            // Zona de detección inmediata.
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(
                origin.position,
                instantDetectionDistance
            );

            // Última posición conocida del jugador.
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(
                _lastKnownPlayerPosition,
                0.3f
            );

            // Destino actual de búsqueda.
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(
                _currentSearchPosition,
                0.3f
            );
        }

        #endregion
    }
}