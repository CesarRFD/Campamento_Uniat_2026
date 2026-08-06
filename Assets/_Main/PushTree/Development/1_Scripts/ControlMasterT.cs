namespace _Main.PushTree.Development._1_Scripts
{
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class ControlMasterT : MonoBehaviour
    {
        public enum InputDeviceType
        {
            KeyboardMouse,
            Gamepad
        }

        [Header("Configuración inicial")]
        [SerializeField] private InputDeviceType initialInputDevice =
            InputDeviceType.KeyboardMouse;

        [Header("Sensibilidad de detección")]
        [SerializeField, Min(0f)] private float mouseMovementThreshold = 0.5f;

        [SerializeField, Range(0f, 1f)]
        private float stickDeadZone = 0.2f;

        [SerializeField, Range(0f, 1f)]
        private float analogChangeThreshold = 0.05f;

        [SerializeField, Range(0f, 1f)]
        private float triggerDeadZone = 0.1f;

        public event Action<InputDeviceType> InputDeviceChanged;
        public event Action GamepadActivated;
        public event Action KeyboardMouseActivated;

        public InputDeviceType CurrentInputDevice =>
            _currentInputDevice;

        public bool IsUsingGamepad =>
            _currentInputDevice == InputDeviceType.Gamepad;

        private InputDeviceType _currentInputDevice;

        private Gamepad _trackedGamepad;

        private Vector2 _previousLeftStick;
        private Vector2 _previousRightStick;
        private float _previousLeftTrigger;
        private float _previousRightTrigger;

        private void Awake()
        {
            _currentInputDevice = initialInputDevice;

            if (Gamepad.current != null)
                SaveGamepadState(Gamepad.current);
        }

        private void Start()
        {
            // Informa a los suscriptores cuál es el modo inicial.
            NotifyInputDevice();
        }

        private void Update()
        {
            bool keyboardMouseActivity =
                HasKeyboardMouseActivity();

            bool gamepadActivity =
                HasGamepadActivity();

            /*
             * En caso de que ambos dispositivos registren entrada
             * en el mismo frame, teclado/mouse tiene prioridad.
             */
            if (keyboardMouseActivity)
            {
                SetInputDevice(
                    InputDeviceType.KeyboardMouse
                );

                return;
            }

            if (gamepadActivity)
            {
                SetInputDevice(
                    InputDeviceType.Gamepad
                );
            }
        }

        public bool HasKeyboardMouseActivity()
        {
            if (Keyboard.current != null &&
                Keyboard.current.anyKey.wasPressedThisFrame)
            {
                return true;
            }

            if (Mouse.current == null)
                return false;

            float mouseThresholdSquared =
                mouseMovementThreshold *
                mouseMovementThreshold;

            if (Mouse.current.delta.ReadValue().sqrMagnitude >
                mouseThresholdSquared)
            {
                return true;
            }

            if (Mouse.current.scroll.ReadValue().sqrMagnitude >
                mouseThresholdSquared)
            {
                return true;
            }

            return
                Mouse.current.leftButton.wasPressedThisFrame ||
                Mouse.current.rightButton.wasPressedThisFrame ||
                Mouse.current.middleButton.wasPressedThisFrame ||
                Mouse.current.forwardButton.wasPressedThisFrame ||
                Mouse.current.backButton.wasPressedThisFrame;
        }

        public bool HasGamepadActivity()
        {
            Gamepad gamepad = Gamepad.current;

            if (gamepad == null)
                return false;

            if (_trackedGamepad != gamepad)
            {
                bool initialActivity =
                    HasPressedGamepadButton(gamepad) ||
                    HasActiveAnalogControl(gamepad);

                SaveGamepadState(gamepad);

                return initialActivity;
            }

            bool buttonActivity =
                HasPressedGamepadButton(gamepad);

            Vector2 currentLeftStick =
                gamepad.leftStick.ReadValue();

            Vector2 currentRightStick =
                gamepad.rightStick.ReadValue();

            float currentLeftTrigger =
                gamepad.leftTrigger.ReadValue();

            float currentRightTrigger =
                gamepad.rightTrigger.ReadValue();

            bool leftStickActivity = HasStickChanged(
                currentLeftStick,
                _previousLeftStick
            );

            bool rightStickActivity = HasStickChanged(
                currentRightStick,
                _previousRightStick
            );

            bool leftTriggerActivity = HasTriggerChanged(
                currentLeftTrigger,
                _previousLeftTrigger
            );

            bool rightTriggerActivity = HasTriggerChanged(
                currentRightTrigger,
                _previousRightTrigger
            );

            _previousLeftStick = currentLeftStick;
            _previousRightStick = currentRightStick;
            _previousLeftTrigger = currentLeftTrigger;
            _previousRightTrigger = currentRightTrigger;

            return
                buttonActivity ||
                leftStickActivity ||
                rightStickActivity ||
                leftTriggerActivity ||
                rightTriggerActivity;
        }

        private bool HasPressedGamepadButton(Gamepad gamepad)
        {
            return
                gamepad.buttonSouth.wasPressedThisFrame ||
                gamepad.buttonNorth.wasPressedThisFrame ||
                gamepad.buttonEast.wasPressedThisFrame ||
                gamepad.buttonWest.wasPressedThisFrame ||

                gamepad.leftShoulder.wasPressedThisFrame ||
                gamepad.rightShoulder.wasPressedThisFrame ||

                gamepad.leftStickButton.wasPressedThisFrame ||
                gamepad.rightStickButton.wasPressedThisFrame ||

                gamepad.startButton.wasPressedThisFrame ||
                gamepad.selectButton.wasPressedThisFrame ||

                gamepad.dpad.up.wasPressedThisFrame ||
                gamepad.dpad.down.wasPressedThisFrame ||
                gamepad.dpad.left.wasPressedThisFrame ||
                gamepad.dpad.right.wasPressedThisFrame;
        }

        private bool HasActiveAnalogControl(Gamepad gamepad)
        {
            float stickDeadZoneSquared =
                stickDeadZone * stickDeadZone;

            return
                gamepad.leftStick.ReadValue().sqrMagnitude >
                stickDeadZoneSquared ||

                gamepad.rightStick.ReadValue().sqrMagnitude >
                stickDeadZoneSquared ||

                gamepad.leftTrigger.ReadValue() >
                triggerDeadZone ||

                gamepad.rightTrigger.ReadValue() >
                triggerDeadZone;
        }

        private bool HasStickChanged(
            Vector2 currentValue,
            Vector2 previousValue)
        {
            float changeThresholdSquared =
                analogChangeThreshold *
                analogChangeThreshold;

            float stickDeadZoneSquared =
                stickDeadZone *
                stickDeadZone;

            bool changed =
                (currentValue - previousValue).sqrMagnitude >
                changeThresholdSquared;

            bool wasOrIsOutsideDeadZone =
                currentValue.sqrMagnitude >
                stickDeadZoneSquared ||
                previousValue.sqrMagnitude >
                stickDeadZoneSquared;

            return changed && wasOrIsOutsideDeadZone;
        }

        private bool HasTriggerChanged(
            float currentValue,
            float previousValue)
        {
            bool changed =
                Mathf.Abs(currentValue - previousValue) >
                analogChangeThreshold;

            bool wasOrIsPressed =
                currentValue > triggerDeadZone ||
                previousValue > triggerDeadZone;

            return changed && wasOrIsPressed;
        }

        private void SaveGamepadState(Gamepad gamepad)
        {
            _trackedGamepad = gamepad;

            _previousLeftStick =
                gamepad.leftStick.ReadValue();

            _previousRightStick =
                gamepad.rightStick.ReadValue();

            _previousLeftTrigger =
                gamepad.leftTrigger.ReadValue();

            _previousRightTrigger =
                gamepad.rightTrigger.ReadValue();
        }

        private void SetInputDevice(
            InputDeviceType inputDevice)
        {
            if (_currentInputDevice == inputDevice)
                return;

            _currentInputDevice = inputDevice;

            NotifyInputDevice();
        }

        private void NotifyInputDevice()
        {
            InputDeviceChanged?.Invoke(
                _currentInputDevice
            );

            switch (_currentInputDevice)
            {
                case InputDeviceType.Gamepad:
                    GamepadActivated?.Invoke();

                    Debug.Log(
                        "ControlMaster: entrada cambiada a Gamepad.",
                        gameObject
                    );
                    break;

                case InputDeviceType.KeyboardMouse:
                    KeyboardMouseActivated?.Invoke();

                    Debug.Log(
                        "ControlMaster: entrada cambiada a teclado y mouse.",
                        gameObject
                    );
                    break;
            }
        }
    }
}