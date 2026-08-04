namespace PushTree.César.Scripts
{
    using System;
    using System.Collections;
    using _Main.PushTree.César.Scripts;
    using UnityEngine;
    using UnityEngine.InputSystem;

    [RequireComponent(typeof(DashForce))]
    [RequireComponent(typeof(DashEnemyDetector))]
    public class PlayerDash : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private Camera playerCamera;

        [Header("Distancia")]
        [SerializeField, Min(0f)] private float minimumDashDistance = 1.5f;
        [SerializeField, Min(0f)] private float maximumDashDistance = 6f;

        [Header("Dash rápido")]
        [SerializeField, Min(0.01f)] private float dashSpeed = 30f;
        [SerializeField, Min(0.001f)] private float arrivalDistance = 0.02f;

        [Header("Cooldown")]
        [SerializeField, Min(0f)] private float failedDashCooldown = 2f;

        public event Action<DashResult> DashFinished;
        public event Action CooldownStarted;
        public event Action CooldownFinished;

        public bool IsOnCooldown => _isOnCooldown;

        public enum DashResult
        {
            Success,
            Failed,
            Cancelled
        }

        private DashForce _dashForce;
        private DashEnemyDetector _dashEnemyDetector;

        private bool _isPreparingDash;
        private bool _isDashing;
        private bool _isOnCooldown;

        private float _receivedChargeValue;

        private Coroutine _dashCoroutine;
        private Coroutine _cooldownCoroutine;

        private void Awake()
        {
            _dashForce = GetComponent<DashForce>();
            _dashEnemyDetector = GetComponent<DashEnemyDetector>();

            if (playerCamera == null)
                playerCamera = Camera.main;
        }

        private void OnEnable()
        {
            if (_dashForce == null)
                return;

            _dashForce.ChargeStarted += OnDashPreparationStarted;
            _dashForce.DashStarted += OnDashStarted;
        }

        private void OnDisable()
        {
            if (_dashForce != null)
            {
                _dashForce.ChargeStarted -= OnDashPreparationStarted;
                _dashForce.DashStarted -= OnDashStarted;
            }

            if (_dashCoroutine != null)
            {
                StopCoroutine(_dashCoroutine);
                _dashCoroutine = null;
            }

            if (_cooldownCoroutine != null)
            {
                StopCoroutine(_cooldownCoroutine);
                _cooldownCoroutine = null;
            }

            _isPreparingDash = false;
            _isDashing = false;
            _isOnCooldown = false;
        }

        private void OnDashPreparationStarted()
        {
            if (_isDashing || _isOnCooldown)
            {
                Debug.Log("El dash no está disponible.");
                return;
            }

            _isPreparingDash = true;

            Debug.Log("El jugador comenzó a preparar el dash.");
        }

        private void OnDashStarted(float chargeValue)
        {
            if (_isDashing || _isOnCooldown)
            {
                _isPreparingDash = false;
                return;
            }

            _isPreparingDash = false;
            _isDashing = true;

            _receivedChargeValue = Mathf.Clamp01(chargeValue);

            Debug.Log(
                $"Dash iniciado con carga: {_receivedChargeValue:F2}"
            );

            PerformSmoothDash();

            // Para utilizar el dash instantáneo:
            // PerformInstantDash();
        }

        private bool TryCalculateDashDestination(
            out Vector3 destination)
        {
            destination = transform.position;

            if (playerCamera == null || Mouse.current == null)
                return false;

            Ray mouseRay = playerCamera.ScreenPointToRay(
                Mouse.current.position.ReadValue()
            );

            Plane groundPlane = new Plane(
                Vector3.up,
                transform.position
            );

            if (!groundPlane.Raycast(
                    mouseRay,
                    out float rayDistance))
            {
                return false;
            }

            Vector3 mouseWorldPosition =
                mouseRay.GetPoint(rayDistance);

            Vector3 dashDirection = new Vector3(
                mouseWorldPosition.x - transform.position.x,
                0f,
                mouseWorldPosition.z - transform.position.z
            );

            if (dashDirection.sqrMagnitude <= 0.001f)
                return false;

            dashDirection.Normalize();

            float dashDistance = Mathf.Lerp(
                minimumDashDistance,
                maximumDashDistance,
                _receivedChargeValue
            );

            destination =
                transform.position +
                dashDirection * dashDistance;

            destination.y = transform.position.y;

            return true;
        }

        private void PerformInstantDash()
        {
            if (!TryCalculateDashDestination(
                    out Vector3 destination))
            {
                FinishDash(DashResult.Cancelled);
                return;
            }

            transform.position = destination;

            CheckDashResult();
        }

        private void PerformSmoothDash()
        {
            if (_dashCoroutine != null)
            {
                StopCoroutine(_dashCoroutine);
                _dashCoroutine = null;
            }

            if (!TryCalculateDashDestination(
                    out Vector3 destination))
            {
                FinishDash(DashResult.Cancelled);
                return;
            }

            if (Vector3.Distance(
                    transform.position,
                    destination) <= arrivalDistance)
            {
                FinishDash(DashResult.Cancelled);
                return;
            }

            _dashCoroutine = StartCoroutine(
                MoveToDestination(destination)
            );
        }

        private IEnumerator MoveToDestination(
            Vector3 destination)
        {
            while (Vector3.Distance(
                       transform.position,
                       destination) > arrivalDistance)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    destination,
                    dashSpeed * Time.deltaTime
                );

                yield return null;
            }

            transform.position = destination;
            _dashCoroutine = null;

            CheckDashResult();
        }

        private void CheckDashResult()
        {
            if (_dashEnemyDetector == null)
            {
                Debug.LogError(
                    "PlayerDash no encontró DashEnemyDetector."
                );

                FinishDash(DashResult.Cancelled);
                return;
            }

            bool enemyFound =
                _dashEnemyDetector.TryGetClosestEnemy(
                    out GameObject enemy
                );

            if (!enemyFound)
            {
                Debug.Log(
                    "Dash fallido. No se detectó ningún enemigo."
                );

                FinishDash(DashResult.Failed);
                return;
            }

            EnemyDashTarget dashTarget =
                enemy.GetComponentInParent<EnemyDashTarget>();

            if (dashTarget == null)
            {
                Debug.LogWarning(
                    $"Se detectó {enemy.name}, pero no contiene " +
                    $"{nameof(EnemyDashTarget)}."
                );

                FinishDash(DashResult.Failed);
                return;
            }

            string enemyName = enemy.name;

            dashTarget.ExecuteByDash(gameObject);

            Debug.Log(
                $"Dash exitoso. Enemigo ejecutado: {enemyName}"
            );

            FinishDash(DashResult.Success);
        }

        private void FinishDash(DashResult result)
        {
            _isDashing = false;
            _isPreparingDash = false;

            if (result == DashResult.Failed)
                StartCooldown();

            DashFinished?.Invoke(result);

            Debug.Log($"Dash terminado: {result}");
        }

        private void StartCooldown()
        {
            if (_cooldownCoroutine != null)
                StopCoroutine(_cooldownCoroutine);

            if (failedDashCooldown <= 0f)
                return;

            _isOnCooldown = true;

            _cooldownCoroutine = StartCoroutine(
                CooldownRoutine()
            );

            CooldownStarted?.Invoke();

            Debug.Log(
                $"Cooldown iniciado: {failedDashCooldown:F2} segundos."
            );
        }

        private IEnumerator CooldownRoutine()
        {
            yield return new WaitForSeconds(
                failedDashCooldown
            );

            _isOnCooldown = false;
            _cooldownCoroutine = null;

            CooldownFinished?.Invoke();

            Debug.Log("El dash vuelve a estar disponible.");
        }

        /// <summary>
        /// Recupera inmediatamente el dash, aunque siga en cooldown.
        /// Puede llamarse cuando el jugador mate a un enemigo por otro medio.
        /// </summary>
        public void RecoverDash()
        {
            if (!_isOnCooldown)
                return;

            if (_cooldownCoroutine != null)
            {
                StopCoroutine(_cooldownCoroutine);
                _cooldownCoroutine = null;
            }

            _isOnCooldown = false;

            CooldownFinished?.Invoke();

            Debug.Log("El dash fue recuperado anticipadamente.");
        }
    }
}