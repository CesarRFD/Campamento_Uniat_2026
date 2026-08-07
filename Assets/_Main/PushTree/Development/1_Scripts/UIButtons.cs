namespace _Main.PushTree.Development._1_Scripts
{
using UnityEngine;

public class UIButtons : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameObject controlUi;
    [SerializeField] private GameObject keyboardUi;
    [SerializeField] private ControlMasterT controlMaster;

    private void OnEnable()
    {
        controlMaster.GamepadActivated += Control;
        controlMaster.KeyboardMouseActivated += Keyboard;
    }

    private void Start()
    {
        if (controlMaster.CurrentInputDevice == ControlMasterT.InputDeviceType.Gamepad)
            Control();
        else
            Keyboard();
    }

    private void OnDisable()
    {
        controlMaster.GamepadActivated -= Control;
        controlMaster.KeyboardMouseActivated -= Keyboard;
    }

    private void Keyboard()
    {
        controlUi.SetActive(false);
        keyboardUi.SetActive(true);
    }

    private void Control()
    {
        controlUi.SetActive(true);
        keyboardUi.SetActive(false);
    }
}
}
