namespace _Main.PushTree.Development._1_Scripts
{
using System;
using System.Collections;
using Scripts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(DashForceT))]
    [RequireComponent(typeof(DashEnemyDetectorT))]
    public class PlayerDashT : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private Camera playerCamera;
        [FormerlySerializedAs("controlMaster")] [SerializeField] private ControlMasterT controlMasterT;
        [SerializeField] private Animator anim;

        [Header("Dirección con Gamepad")]
        [SerializeField, Range(0f, 1f)]
        private float rightStickDeadZone = 0.2f;

        [Header("Distancia")]
        [SerializeField, Min(0f)]
        private float minimumDashDistance = 1.5f;

        [SerializeField, Min(0f)]
        private float maximumDashDistance = 6f;

        [Header("Dash rápido")]
        [SerializeField, Min(0.01f)]
        private float dashSpeed = 30f;

        [SerializeField, Min(0.001f)]
        private float arrivalDistance = 0.02f;

        [Header("Cooldown")]
        [SerializeField, Min(0f)]
        private float failedDashCooldown = 2f;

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

        private DashForceT _dashForceT;
        private DashEnemyDetectorT _dashEnemyDetectorT;

        private InputAction _gamepadAimAction;

        private bool _isPreparingDash;
        private bool _isDashing;
        private bool _isOnCooldown;
        private bool _isUsingGamepad;

        private float _receivedChargeValue;

        private Vector3 _lastGamepadDirection;

        private Coroutine _dashCoroutine;
        private Coroutine _cooldownCoroutine;

        private void Awake()
        {
            _dashForceT = GetComponent<DashForceT>();

            _dashEnemyDetectorT =
                GetComponent<DashEnemyDetectorT>();

            if (playerCamera == null)
                playerCamera = Camera.main;

            if (controlMasterT == null)
            {
                controlMasterT =
                    FindFirstObjectByType<ControlMasterT>();
            }

            _gamepadAimAction = new InputAction(
                name: "Gamepad Dash Aim",
                type: InputActionType.Value,
                binding: "<Gamepad>/rightStick"
            );

            _lastGamepadDirection =
                Vector3.ProjectOnPlane(
                    transform.forward,
                    Vector3.up
                ).normalized;

            if (_lastGamepadDirection.sqrMagnitude <= 0.001f)
                _lastGamepadDirection = Vector3.forward;
        }

        private void OnEnable()
        {
            if (_dashForceT != null)
            {
                _dashForceT.ChargeStarted +=
                    OnDashPreparationStarted;

                _dashForceT.DashStarted +=
                    OnDashStarted;

                _dashForceT.DashCancelled +=
                    OnDashCancelled;
            }

            if (controlMasterT != null)
            {
                controlMasterT.InputDeviceChanged +=
                    OnInputDeviceChanged;

                ApplyInputDevice(
                    controlMasterT.CurrentInputDevice
                );
            }
            else
            {
                ApplyInputDevice(
                    ControlMasterT.InputDeviceType.KeyboardMouse
                );

                Debug.LogWarning(
                    "PlayerDash no encontró ControlMaster.",
                    gameObject
                );
            }

            _gamepadAimAction.Enable();
        }

        private void OnDisable()
        {
            if (_dashForceT != null)
            {
                _dashForceT.ChargeStarted -=
                    OnDashPreparationStarted;

                _dashForceT.DashStarted -=
                    OnDashStarted;

                _dashForceT.DashCancelled -=
                    OnDashCancelled;
            }

            if (controlMasterT != null)
            {
                controlMasterT.InputDeviceChanged -=
                    OnInputDeviceChanged;
            }

            _gamepadAimAction.Disable();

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

            Cursor.visible = true;
        }

        private void OnDestroy()
        {
            _gamepadAimAction?.Dispose();
        }

        private void Update()
        {
            if (!_isUsingGamepad)
                return;

            UpdateLastGamepadDirection();
        }

        private void OnInputDeviceChanged(
            ControlMasterT.InputDeviceType inputDevice)
        {
            ApplyInputDevice(inputDevice);
        }

        private void ApplyInputDevice(
            ControlMasterT.InputDeviceType inputDevice)
        {
            _isUsingGamepad =
                inputDevice ==
                ControlMasterT.InputDeviceType.Gamepad;

            /*
             * No bloqueamos el mouse. Solo ocultamos el cursor.
             * De esta forma, moverlo permite que ControlMaster
             * detecte nuevamente teclado/mouse.
             */
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = !_isUsingGamepad;

            if (_isUsingGamepad)
            {
                UpdateLastGamepadDirection();

                Debug.Log(
                    "PlayerDash utilizará el stick derecho.",
                    gameObject
                );
            }
            else
            {
                Debug.Log(
                    "PlayerDash utilizará la posición del mouse.",
                    gameObject
                );
            }
        }

        private void UpdateLastGamepadDirection()
        {
            Vector2 stickInput =
                _gamepadAimAction.ReadValue<Vector2>();

            if (stickInput.sqrMagnitude <
                rightStickDeadZone * rightStickDeadZone)
            {
                return;
            }

            Vector3 direction =
                ConvertStickToWorldDirection(
                    stickInput.normalized
                );

            if (direction.sqrMagnitude <= 0.001f)
                return;

            _lastGamepadDirection =
                direction.normalized;
        }

        private Vector3 ConvertStickToWorldDirection(
            Vector2 stickInput)
        {
            if (playerCamera == null)
            {
                return new Vector3(
                    stickInput.x,
                    0f,
                    stickInput.y
                ).normalized;
            }

            /*
             * La derecha de la cámara corresponde a derecha
             * en pantalla.
             */
            Vector3 cameraRight =
                Vector3.ProjectOnPlane(
                    playerCamera.transform.right,
                    Vector3.up
                ).normalized;

            /*
             * El eje vertical de la cámara corresponde a arriba
             * en pantalla, proyectado sobre el suelo XZ.
             */
            Vector3 cameraUp =
                Vector3.ProjectOnPlane(
                    playerCamera.transform.up,
                    Vector3.up
                ).normalized;

            if (cameraRight.sqrMagnitude <= 0.001f)
                cameraRight = Vector3.right;

            if (cameraUp.sqrMagnitude <= 0.001f)
                cameraUp = Vector3.forward;

            Vector3 direction =
                cameraRight * stickInput.x +
                cameraUp * stickInput.y;

            direction.y = 0f;

            return direction.normalized;
        }

        private void OnDashPreparationStarted()
        {
            if (_isDashing || _isOnCooldown)
            {
                Debug.Log(
                    "El dash no está disponible."
                );

                return;
            }

            _isPreparingDash = true;

            Debug.Log(
                "El jugador comenzó a preparar el dash."
            );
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

            anim.SetBool("Dash", true);

            Debug.Log(
            $"Dash iniciado con carga: " +
            $"{_receivedChargeValue:F2}"
            );

            PerformSmoothDash();
        }

        private void OnDashCancelled()
        {
            if (_isPreparingDash && !_isDashing)
            {
                _isPreparingDash = false;

                Debug.Log(
                    "Preparación del dash cancelada."
                );

                return;
            }
            
            

            if (!_isDashing)
                return;

            if (_dashCoroutine != null)
            {
                StopCoroutine(_dashCoroutine);
                _dashCoroutine = null;
            }
            
            anim.SetBool("Dash", false);

            FinishDash(DashResult.Cancelled);
        }

        public bool TryCalculateDashDestination(
            float chargeValue,
            out Vector3 destination)
        {
            destination = transform.position;

            Vector3 dashDirection;

            bool directionFound =
                _isUsingGamepad
                    ? TryGetGamepadDirection(out dashDirection)
                    : TryGetMouseDirection(out dashDirection);

            if (!directionFound)
                return false;

            float dashDistance = Mathf.Lerp(
            minimumDashDistance,
            maximumDashDistance,
            Mathf.Clamp01(chargeValue)
            );

            destination =
                transform.position +
                dashDirection * dashDistance;

            destination.y = transform.position.y;

            return true;
        }

        private bool TryGetGamepadDirection(
            out Vector3 dashDirection)
        {
            UpdateLastGamepadDirection();

            dashDirection =
                _lastGamepadDirection;

            dashDirection.y = 0f;

            if (dashDirection.sqrMagnitude <= 0.001f)
                return false;

            dashDirection.Normalize();

            return true;
        }

        private bool TryGetMouseDirection(
            out Vector3 dashDirection)
        {
            dashDirection = Vector3.zero;

            if (playerCamera == null ||
                Mouse.current == null)
            {
                return false;
            }

            Ray mouseRay =
                playerCamera.ScreenPointToRay(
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

            dashDirection = new Vector3(
                mouseWorldPosition.x -
                transform.position.x,

                0f,

                mouseWorldPosition.z -
                transform.position.z
            );

            if (dashDirection.sqrMagnitude <= 0.001f)
                return false;

            dashDirection.Normalize();

            return true;
        }

        private void PerformInstantDash()
        {
            if (!TryCalculateDashDestination(
                _receivedChargeValue,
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
                _receivedChargeValue,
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
                transform.position =
                    Vector3.MoveTowards(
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
            if (_dashEnemyDetectorT == null)
            {
                Debug.LogError(
                    "PlayerDash no encontró DashEnemyDetector."
                );

                FinishDash(DashResult.Cancelled);
                return;
            }

            bool enemyFound =
                _dashEnemyDetectorT.TryGetClosestEnemy(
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

            EnemyDashTargetT dashTargetT =
                enemy.GetComponentInParent<EnemyDashTargetT>();

            if (dashTargetT == null)
            {
                Debug.LogWarning(
                    $"Se detectó {enemy.name}, pero no contiene " +
                    $"{nameof(EnemyDashTargetT)}."
                );

                FinishDash(DashResult.Failed);
                return;
            }

            string enemyName = enemy.name;

            dashTargetT.ExecuteByDash(gameObject);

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
                $"Cooldown iniciado: " +
                $"{failedDashCooldown:F2} segundos."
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

            Debug.Log(
                "El dash vuelve a estar disponible."
            );
        }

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

            Debug.Log(
                "El dash fue recuperado anticipadamente."
            );
        }
    }
}