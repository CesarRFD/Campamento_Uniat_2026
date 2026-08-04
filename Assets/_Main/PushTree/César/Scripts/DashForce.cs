namespace PushTree.César.Scripts
{
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class DashForce : MonoBehaviour
    {
        [Header("Configuración de carga")]
        [SerializeField, Min(0.01f)]
        private float chargeSpeed = 1f;

        public event Action ChargeStarted;
        public event Action<float> DashStarted;

        public float ChargeValue => _chargeValue;
        public bool IsCharging => _isCharging;

        private InputAction _dashAction;

        private float _chargeValue;
        private bool _isCharging;

        private void Awake()
        {
            _dashAction = new InputAction(
                name: "Dash",
                type: InputActionType.Button,
                binding: "<Keyboard>/space"
            );
        }

        private void OnEnable()
        {
            _dashAction.started += StartCharge;
            _dashAction.canceled += FinishCharge;

            _dashAction.Enable();
        }

        private void OnDisable()
        {
            _dashAction.started -= StartCharge;
            _dashAction.canceled -= FinishCharge;

            _dashAction.Disable();
        }

        private void Update()
        {
            if (!_isCharging)
                return;

            _chargeValue += chargeSpeed * Time.deltaTime;
            _chargeValue = Mathf.Clamp01(_chargeValue);
        }

        private void StartCharge(InputAction.CallbackContext context)
        {
            _chargeValue = 0f;
            _isCharging = true;

            ChargeStarted?.Invoke();

            Debug.Log("Comenzó la preparación del dash");
        }

        private void FinishCharge(InputAction.CallbackContext context)
        {
            if (!_isCharging)
                return;

            _isCharging = false;

            float finalChargeValue = _chargeValue;

            DashStarted?.Invoke(finalChargeValue);

            Debug.Log($"Comenzó el dash con una carga de: {finalChargeValue:F2}");

            _chargeValue = 0f;
        }
    }
}