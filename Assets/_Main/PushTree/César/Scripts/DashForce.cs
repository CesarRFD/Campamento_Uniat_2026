namespace PushTree.César.Scripts
{
    using System;
    using UnityEngine;
    using UnityEngine.InputSystem;

    public class DashForce : MonoBehaviour
    {
        [Header("Modo de pruebas")]
        [SerializeField] private bool testingMode;

        [Header("Configuración de carga")]
        [SerializeField, Min(0.01f)] private float chargeSpeed = 1f;

        public event Action ChargeStarted;
        public event Action<float> DashStarted;
        public event Action DashCancelled;

        public float ChargeValue => _chargeValue;
        public bool IsCharging => _isCharging;

        private InputAction _rightTriggerAction;
        private InputAction _leftTriggerAction;

        private float _chargeValue;
        private bool _isCharging;
        private bool _testingDashStarted;

        private void Awake()
        {
            _rightTriggerAction = new InputAction(
                name: "Right Trigger",
                type: InputActionType.Button,
                binding: "<Gamepad>/rightTrigger"
            );

            _leftTriggerAction = new InputAction(
                name: "Left Trigger",
                type: InputActionType.Button,
                binding: "<Gamepad>/leftTrigger"
            );
        }

        private void OnEnable()
        {
            _rightTriggerAction.started += OnRightTriggerPressed;
            _rightTriggerAction.canceled += OnRightTriggerReleased;

            _leftTriggerAction.started += OnLeftTriggerPressed;
            _leftTriggerAction.canceled += OnLeftTriggerReleased;

            _rightTriggerAction.Enable();
            _leftTriggerAction.Enable();

            if (testingMode)
            {
                Debug.LogWarning(
                    "DASH FORCE: EL MODO DE TESTING ESTÁ ACTIVADO.\n" +
                    "LT carga, RT ejecuta y soltar LT cancela el dash.",
                    gameObject
                );
            }
        }

        private void OnDisable()
        {
            _rightTriggerAction.started -= OnRightTriggerPressed;
            _rightTriggerAction.canceled -= OnRightTriggerReleased;

            _leftTriggerAction.started -= OnLeftTriggerPressed;
            _leftTriggerAction.canceled -= OnLeftTriggerReleased;

            _rightTriggerAction.Disable();
            _leftTriggerAction.Disable();

            ResetCharge();
        }

        private void OnDestroy()
        {
            _rightTriggerAction?.Dispose();
            _leftTriggerAction?.Dispose();
        }

        private void Update()
        {
            if (!_isCharging)
                return;

            _chargeValue += chargeSpeed * Time.deltaTime;
            _chargeValue = Mathf.Clamp01(_chargeValue);
        }

        private void OnRightTriggerPressed(
            InputAction.CallbackContext context)
        {
            if (testingMode)
            {
                StartTestingDash();
                return;
            }

            StartCharge();
        }

        private void OnRightTriggerReleased(
            InputAction.CallbackContext context)
        {
            // El modo normal queda completamente deshabilitado
            // mientras testingMode esté activado.
            if (testingMode)
                return;

            StartDash();
        }

        private void OnLeftTriggerPressed(
            InputAction.CallbackContext context)
        {
            // El gatillo izquierdo solamente funciona en testing.
            if (!testingMode)
                return;

            StartCharge();
        }

        private void OnLeftTriggerReleased(
            InputAction.CallbackContext context)
        {
            if (!testingMode)
                return;

            /*
             * Si RT ya confirmó el dash, solo liberamos el bloqueo.
             * No se invoca DashCancelled.
             */
            if (_testingDashStarted)
            {
                _testingDashStarted = false;

                Debug.Log(
                "LT liberado después de confirmar el dash. " +
                "El dash continúa.",
                gameObject
                );

                return;
            }

            CancelDash();
        }

        private void StartCharge()
        {
            // Evita volver a iniciar la carga después de confirmar el dash.
            if (_isCharging || _testingDashStarted)
                return;

            _chargeValue = 0f;
            _isCharging = true;

            ChargeStarted?.Invoke();

            Debug.Log("Comenzó la preparación del dash.", gameObject);
        }

        private void StartDash()
        {
            if (!_isCharging)
                return;

            _isCharging = false;

            float finalChargeValue = _chargeValue;

            DashStarted?.Invoke(finalChargeValue);

            Debug.Log(
                $"Dash iniciado con una carga de: {finalChargeValue:F2}",
                gameObject
            );

            _chargeValue = 0f;
        }

        private void StartTestingDash()
        {
            if (!_isCharging)
            {
                Debug.LogWarning(
                "No se puede ejecutar el dash de testing: " +
                "primero debes mantener presionado el gatillo izquierdo.",
                gameObject
                );

                return;
            }

            float finalChargeValue = _chargeValue;

            _isCharging = false;
            _testingDashStarted = true;
            _chargeValue = 0f;

            DashStarted?.Invoke(finalChargeValue);

            Debug.LogWarning(
            $"DASH DE TESTING CONFIRMADO. Carga: {finalChargeValue:F2}. " +
            "Soltar LT ya no cancelará el dash.",
            gameObject
            );
        }
        

        private void CancelDash()
        {
            // Solamente cancela la preparación previa a pulsar RT.
            if (!_isCharging)
                return;

            ResetCharge();

            Debug.LogWarning(
            "PREPARACIÓN DEL DASH CANCELADA AL SOLTAR LT.",
            gameObject
            );

            DashCancelled?.Invoke();
        }

        private void ResetCharge()
        {
            _chargeValue = 0f;
            _isCharging = false;
            _testingDashStarted = false;
        }
    }
}