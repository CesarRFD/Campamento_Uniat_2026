namespace _Main.PushTree.Development.Scripts
{
    using System;
    using System.Collections;
    using _1_Scripts;
    using UnityEngine;
    using UnityEngine.InputSystem;
    using UnityEngine.Serialization;

    public class DashForceT : MonoBehaviour
    {
        [Header("Configuración de carga")]
        [SerializeField, Min(0.01f)]
        private float chargeSpeed = 1f;

        [Header("Pérdida de poder")]
        [SerializeField, Min(0f)]
        private float powerLossDelay = 0.5f;

        [SerializeField, Min(0.01f)]
        private float powerLossSpeed = 0.5f;

        [FormerlySerializedAs("controlMaster")]
        [Header("Control")]
        [SerializeField] private ControlMasterT controlMasterT;

        [Header("Barra de fuerza")]
        [SerializeField] private Animator forceBarAnimator;
        [SerializeField] private string powerParameterName = "Power";

        [Header("Visibilidad de la barra")]
        [SerializeField] private SpriteRenderer forceBarSpriteRenderer;

        [SerializeField, Min(0f)]
        private float hideDelay = 0.5f;

        [SerializeField, Min(0.01f)]
        private float fadeInDuration = 0.15f;

        [SerializeField, Min(0.01f)]
        private float fadeOutDuration = 0.3f;

        [SerializeField] private bool startHidden = true;

        public event Action ChargeStarted;
        public event Action<float> DashStarted;

        /*
         * Se reserva para una cancelación real del dash.
         * No se utiliza cuando la carga simplemente llega a cero.
         */
        public event Action DashCancelled;

        /*
         * Se ejecuta cuando la carga se agota sin realizar el dash.
         * Sirve para ocultar la mirilla sin cancelar PlayerDash.
         */
        public event Action ChargeExpired;

        public float ChargeValue => _chargeValue;
        public bool IsCharging => _isCharging;
        public bool IsLosingPower => _isLosingPower;
        public bool HasCharge => _chargeValue > 0f;

        private InputAction _rightTriggerAction;
        private InputAction _leftTriggerAction;
        private InputAction _keyboardDashAction;

        private float _chargeValue;
        private float _powerLossTimer;

        private bool _isCharging;
        private bool _isLosingPower;
        private bool _gamepadDashConfirmed;

        private int _powerParameterHash;

        private Coroutine _visibilityCoroutine;

        private void Awake()
        {
            if (controlMasterT == null)
            {
                controlMasterT =
                    FindFirstObjectByType<ControlMasterT>();
            }

            _rightTriggerAction = new InputAction(
                name: "Execute Dash",
                type: InputActionType.Button,
                binding: "<Gamepad>/rightTrigger"
            );

            _leftTriggerAction = new InputAction(
                name: "Charge Dash",
                type: InputActionType.Button,
                binding: "<Gamepad>/leftTrigger"
            );

            _keyboardDashAction = new InputAction(
                name: "Keyboard Dash",
                type: InputActionType.Button,
                binding: "<Keyboard>/space"
            );

            _powerParameterHash = Animator.StringToHash(
                powerParameterName
            );

            UpdateForceBar(0f);

            SetForceBarAlpha(
                startHidden ? 0f : 1f
            );
        }

        private void OnEnable()
        {
            _rightTriggerAction.started +=
                OnRightTriggerPressed;

            _leftTriggerAction.started +=
                OnLeftTriggerPressed;

            _leftTriggerAction.canceled +=
                OnLeftTriggerReleased;

            _keyboardDashAction.started +=
                OnKeyboardDashPressed;

            _keyboardDashAction.canceled +=
                OnKeyboardDashReleased;

            _rightTriggerAction.Enable();
            _leftTriggerAction.Enable();
            _keyboardDashAction.Enable();
        }

        private void OnDisable()
        {
            _rightTriggerAction.started -=
                OnRightTriggerPressed;

            _leftTriggerAction.started -=
                OnLeftTriggerPressed;

            _leftTriggerAction.canceled -=
                OnLeftTriggerReleased;

            _keyboardDashAction.started -=
                OnKeyboardDashPressed;

            _keyboardDashAction.canceled -=
                OnKeyboardDashReleased;

            _rightTriggerAction.Disable();
            _leftTriggerAction.Disable();
            _keyboardDashAction.Disable();

            if (_visibilityCoroutine != null)
            {
                StopCoroutine(_visibilityCoroutine);
                _visibilityCoroutine = null;
            }

            ResetCharge();

            SetForceBarAlpha(
                startHidden ? 0f : 1f
            );
        }

        private void OnDestroy()
        {
            _rightTriggerAction?.Dispose();
            _leftTriggerAction?.Dispose();
            _keyboardDashAction?.Dispose();
        }

        private void Update()
        {
            if (_isCharging)
            {
                IncreaseCharge();
                return;
            }

            if (_isLosingPower)
                DecreaseCharge();
        }

        private void IncreaseCharge()
        {
            _chargeValue +=
                chargeSpeed * Time.deltaTime;

            _chargeValue =
                Mathf.Clamp01(_chargeValue);

            UpdateForceBar(_chargeValue);
        }

        private void DecreaseCharge()
        {
            if (_gamepadDashConfirmed)
            {
                _isLosingPower = false;
                _powerLossTimer = 0f;
                return;
            }

            if (_powerLossTimer > 0f)
            {
                _powerLossTimer -= Time.deltaTime;
                return;
            }

            _chargeValue -=
                powerLossSpeed * Time.deltaTime;

            _chargeValue =
                Mathf.Clamp01(_chargeValue);

            UpdateForceBar(_chargeValue);

            if (_chargeValue > 0f)
                return;

            FinishPowerLoss();
        }

        private void FinishPowerLoss()
        {
            /*
             * Si el dash ya fue confirmado con RT,
             * nunca debe enviarse un evento de expiración
             * ni uno de cancelación.
             */
            if (_gamepadDashConfirmed)
            {
                _isLosingPower = false;
                _powerLossTimer = 0f;
                return;
            }

            _chargeValue = 0f;
            _isCharging = false;
            _isLosingPower = false;
            _powerLossTimer = 0f;

            UpdateForceBar(0f);
            HideForceBar();

            ChargeExpired?.Invoke();

            Debug.Log(
                "La carga del dash llegó a cero.",
                gameObject
            );
        }

        private bool IsUsingGamepad()
        {
            return
                controlMasterT != null &&
                controlMasterT.CurrentInputDevice ==
                ControlMasterT.InputDeviceType.Gamepad;
        }

        private bool IsUsingKeyboardMouse()
        {
            return
                controlMasterT == null ||
                controlMasterT.CurrentInputDevice ==
                ControlMasterT.InputDeviceType.KeyboardMouse;
        }

        #region Keyboard

        private void OnKeyboardDashPressed(
            InputAction.CallbackContext context)
        {
            if (!IsUsingKeyboardMouse())
                return;

            StartKeyboardCharge();
        }

        private void OnKeyboardDashReleased(
            InputAction.CallbackContext context)
        {
            if (!IsUsingKeyboardMouse())
                return;

            ExecuteDash();
        }

        private void StartKeyboardCharge()
        {
            _chargeValue = 0f;
            _powerLossTimer = 0f;

            _isCharging = true;
            _isLosingPower = false;
            _gamepadDashConfirmed = false;

            ShowForceBar();
            UpdateForceBar(0f);

            ChargeStarted?.Invoke();

            Debug.Log(
                "Comenzó la carga del dash con Space.",
                gameObject
            );
        }

        #endregion

        #region Gamepad

        private void OnLeftTriggerPressed(
            InputAction.CallbackContext context)
        {
            if (!IsUsingGamepad())
                return;

            StartGamepadCharge();
        }

        private void OnLeftTriggerReleased(
            InputAction.CallbackContext context)
        {
            if (!IsUsingGamepad())
                return;

            /*
             * RT ya confirmó el dash.
             * Soltar LT no debe cancelar nada ni iniciar
             * nuevamente la pérdida de poder.
             */
            if (_gamepadDashConfirmed)
            {
                _gamepadDashConfirmed = false;

                _isCharging = false;
                _isLosingPower = false;
                _powerLossTimer = 0f;

                Debug.Log(
                    "LT liberado después de ejecutar el dash. " +
                    "El movimiento continúa sin cancelarse.",
                    gameObject
                );

                return;
            }

            StartPowerLoss();
        }

        private void OnRightTriggerPressed(
            InputAction.CallbackContext context)
        {
            if (!IsUsingGamepad())
                return;

            ExecuteDash();
        }

        private void StartGamepadCharge()
        {
            /*
             * Al comenzar una nueva carga se elimina el bloqueo
             * perteneciente al dash anterior.
             */
            _gamepadDashConfirmed = false;

            /*
             * No reinicia _chargeValue.
             * Si todavía quedaba poder, continúa desde ahí.
             */
            _isCharging = true;
            _isLosingPower = false;
            _powerLossTimer = 0f;

            ShowForceBar();
            UpdateForceBar(_chargeValue);

            ChargeStarted?.Invoke();

            Debug.Log(
                $"Comenzó o continuó la carga del dash: " +
                $"{_chargeValue:F2}",
                gameObject
            );
        }

        private void StartPowerLoss()
        {
            if (_gamepadDashConfirmed)
                return;

            if (!_isCharging)
                return;

            _isCharging = false;

            if (_chargeValue <= 0f)
            {
                FinishPowerLoss();
                return;
            }

            _isLosingPower = true;
            _powerLossTimer = powerLossDelay;

            Debug.Log(
                $"LT liberado. La carga comenzará a bajar " +
                $"en {powerLossDelay:F2} segundos.",
                gameObject
            );
        }

        #endregion

        private bool ExecuteDash()
        {
            if (_chargeValue <= 0f)
            {
                Debug.Log(
                    "No se puede ejecutar el dash: no queda poder.",
                    gameObject
                );

                return false;
            }

            float finalChargeValue =
                _chargeValue;

            /*
             * El bloqueo debe activarse antes de invocar
             * DashStarted, porque desde ese evento PlayerDash
             * comienza inmediatamente su movimiento.
             */
            _gamepadDashConfirmed =
                IsUsingGamepad();

            _isCharging = false;
            _isLosingPower = false;
            _powerLossTimer = 0f;
            _chargeValue = 0f;

            UpdateForceBar(0f);
            HideForceBar();

            DashStarted?.Invoke(
                finalChargeValue
            );

            Debug.Log(
                $"Dash iniciado con una carga de: " +
                $"{finalChargeValue:F2}",
                gameObject
            );

            return true;
        }

        /// <summary>
        /// Cancela una preparación de dash de forma explícita.
        /// No debe llamarse después de que DashStarted haya sido enviado.
        /// </summary>
        public void CancelCharge()
        {
            if (_gamepadDashConfirmed)
                return;

            if (!_isCharging && !_isLosingPower)
                return;

            ResetCharge();
            HideForceBar();

            DashCancelled?.Invoke();

            Debug.Log(
                "La preparación del dash fue cancelada.",
                gameObject
            );
        }

        private void ResetCharge()
        {
            _chargeValue = 0f;
            _powerLossTimer = 0f;

            _isCharging = false;
            _isLosingPower = false;
            _gamepadDashConfirmed = false;

            UpdateForceBar(0f);
        }

        private void UpdateForceBar(float power)
        {
            if (forceBarAnimator == null)
                return;

            forceBarAnimator.SetFloat(
                _powerParameterHash,
                Mathf.Clamp01(power)
            );
        }

        private void ShowForceBar()
        {
            StartForceBarTransition(
                targetAlpha: 1f,
                delay: 0f,
                duration: fadeInDuration
            );
        }

        private void HideForceBar()
        {
            StartForceBarTransition(
                targetAlpha: 0f,
                delay: hideDelay,
                duration: fadeOutDuration
            );
        }

        private void StartForceBarTransition(
            float targetAlpha,
            float delay,
            float duration)
        {
            if (forceBarSpriteRenderer == null)
                return;

            if (_visibilityCoroutine != null)
            {
                StopCoroutine(_visibilityCoroutine);
                _visibilityCoroutine = null;
            }

            _visibilityCoroutine = StartCoroutine(
                ForceBarTransitionRoutine(
                    targetAlpha,
                    delay,
                    duration
                )
            );
        }

        private IEnumerator ForceBarTransitionRoutine(
            float targetAlpha,
            float delay,
            float duration)
        {
            if (delay > 0f)
            {
                yield return new WaitForSeconds(
                    delay
                );
            }

            if (forceBarSpriteRenderer == null)
            {
                _visibilityCoroutine = null;
                yield break;
            }

            float initialAlpha =
                forceBarSpriteRenderer.color.a;

            float elapsedTime = 0f;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;

                float progress = Mathf.Clamp01(
                    elapsedTime / duration
                );

                float currentAlpha = Mathf.Lerp(
                    initialAlpha,
                    targetAlpha,
                    progress
                );

                SetForceBarAlpha(currentAlpha);

                yield return null;
            }

            SetForceBarAlpha(targetAlpha);

            _visibilityCoroutine = null;
        }

        private void SetForceBarAlpha(float alpha)
        {
            if (forceBarSpriteRenderer == null)
                return;

            Color currentColor =
                forceBarSpriteRenderer.color;

            currentColor.a =
                Mathf.Clamp01(alpha);

            forceBarSpriteRenderer.color =
                currentColor;
        }
    }
}