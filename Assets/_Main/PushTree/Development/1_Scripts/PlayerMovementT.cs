using UnityEngine;
using UnityEngine.InputSystem;

namespace _Main.PushTree.Development.Scripts {
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovementT : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 5f;

    [SerializeField] private Animator anim;

    private Rigidbody _rigidbody;
    private InputAction _moveAction;
    private Vector2 _movementInput;
    private Vector3 _collisionNormal;
    private bool _isTouchingWall;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        _rigidbody.isKinematic = false;
        _rigidbody.useGravity = false;
        _rigidbody.freezeRotation = true;
        _rigidbody.interpolation =
            RigidbodyInterpolation.Interpolate;

        _rigidbody.collisionDetectionMode =
            CollisionDetectionMode.Continuous;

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

        if (_rigidbody != null)
            _rigidbody.linearVelocity = Vector3.zero;
    }

    private void OnDestroy()
    {
        _moveAction?.Dispose();
    }

    private void Update()
    {
        _movementInput = _moveAction.ReadValue<Vector2>();
        
        if (_movementInput.sqrMagnitude >= 1f){
            _movementInput.Normalize();
            anim.SetBool("Walking", true);
        }
        if (_movementInput.sqrMagnitude == 0f){
            anim.SetBool("Walking", false);
        }
    }

    private void FixedUpdate()
    {
        Vector3 movement = new Vector3(
        _movementInput.x,
        0f,
        _movementInput.y
        );

        Vector3 desiredVelocity =
            movement * moveSpeed;

        if (_isTouchingWall)
        {
            /*
             * Elimina solamente la parte del movimiento
             * que empuja hacia la pared.
             *
             * El movimiento paralelo permanece, permitiendo
             * que el jugador se deslice por la pared.
             */
            float velocityIntoWall = Vector3.Dot(
            desiredVelocity,
            -_collisionNormal
            );

            if (velocityIntoWall > 0f)
            {
                desiredVelocity +=
                    _collisionNormal * velocityIntoWall;
            }
        }

        _rigidbody.linearVelocity = new Vector3(
        desiredVelocity.x,
        _rigidbody.linearVelocity.y,
        desiredVelocity.z
        );

        _isTouchingWall = false;
        _collisionNormal = Vector3.zero;
    }
    private void OnCollisionStay(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact =
                collision.GetContact(i);

            Vector3 normal = contact.normal;

            /*
             * Ignora suelo y techo.
             * Solo toma superficies principalmente verticales.
             */
            if (Mathf.Abs(normal.y) > 0.5f)
                continue;

            _collisionNormal += normal;
            _isTouchingWall = true;
        }

        if (_collisionNormal.sqrMagnitude > 0.001f)
            _collisionNormal.Normalize();
    }

    private void OnCollisionExit(Collision collision)
    {
        _isTouchingWall = false;
        _collisionNormal = Vector3.zero;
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