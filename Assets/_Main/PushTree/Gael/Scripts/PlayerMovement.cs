using UnityEngine;
using UnityEngine.InputSystem;


namespace _Main.PushTree.Gael.Scripts {


[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 5f;

    private Rigidbody _rigidbody;
    private InputAction _moveAction;
    private Vector2 _movementInput;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        _rigidbody.isKinematic = true;
        _rigidbody.useGravity = false;
        _rigidbody.freezeRotation = true;
        _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;

        CreateMoveAction();
    }

    private void OnEnable()
    {
        _moveAction.Enable();
    }

    private void OnDisable()
    {
        _moveAction.Disable();
        _movementInput = Vector2.zero;
    }

    private void OnDestroy()
    {
        _moveAction?.Dispose();
    }

    private void Update()
    {
        _movementInput = _moveAction.ReadValue<Vector2>();

        if (_movementInput.sqrMagnitude > 1f)
            _movementInput.Normalize();
    }

    private void FixedUpdate()
    {
        Vector3 movementDirection = new Vector3(
        _movementInput.x,
        0f,
        _movementInput.y
        );

        Vector3 nextPosition =
            _rigidbody.position +
            movementDirection * moveSpeed * Time.fixedDeltaTime;

        _rigidbody.MovePosition(nextPosition);
    }

    private void CreateMoveAction()
    {
        _moveAction = new InputAction(
        name: "Move",
        type: InputActionType.Value
        );

        _moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        _moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");

        _moveAction.AddBinding("<Gamepad>/leftStick");
    }
}
}