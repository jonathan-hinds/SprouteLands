using UnityEngine;
using UnityEngine.InputSystem;

namespace MyProject.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Animator))]
    public class TopDownPlayerController : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string moveActionName = "Move";
        [SerializeField] private string sprintActionName = "Sprint";

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 3.6f;
        [SerializeField] private float sprintMultiplier = 1.25f;
        [SerializeField] private float acceleration = 22f;
        [SerializeField] private float deceleration = 30f;

        [Header("References")]
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private Animator animator;

        private InputActionMap actionMap;
        private InputAction moveAction;
        private InputAction sprintAction;
        private Vector2 moveInput;
        private Vector2 currentVelocity;
        private Vector2 facing = Vector2.down;

        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        private void Reset()
        {
            body = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
        }

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (animator == null) animator = GetComponent<Animator>();
        }

        private void OnEnable()
        {
            if (inputActions == null) return;

            actionMap = inputActions.FindActionMap(actionMapName, true);
            moveAction = actionMap.FindAction(moveActionName, true);
            sprintAction = actionMap.FindAction(sprintActionName, false);
            actionMap.Enable();
        }

        private void OnDisable()
        {
            if (actionMap != null) actionMap.Disable();
        }

        private void Update()
        {
            moveInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;

            if (moveInput.sqrMagnitude > 0.0001f)
                facing = moveInput.normalized;

            Vector2 animationDirection = body.linearVelocity.sqrMagnitude > 0.0001f ? body.linearVelocity.normalized : facing;
            animator.SetFloat(MoveXHash, animationDirection.x);
            animator.SetFloat(MoveYHash, animationDirection.y);
            animator.SetFloat(SpeedHash, body.linearVelocity.magnitude);
        }

        private void FixedUpdate()
        {
            float magnitude = Mathf.Clamp01(moveInput.magnitude);
            Vector2 desiredDirection = magnitude > 0f ? moveInput.normalized : Vector2.zero;
            float targetSpeed = moveSpeed * magnitude;

            if (sprintAction != null && sprintAction.IsPressed())
                targetSpeed *= sprintMultiplier;

            Vector2 desiredVelocity = desiredDirection * targetSpeed;
            float rate = desiredVelocity.sqrMagnitude > currentVelocity.sqrMagnitude ? acceleration : deceleration;
            currentVelocity = Vector2.MoveTowards(currentVelocity, desiredVelocity, rate * Time.fixedDeltaTime);
            body.linearVelocity = currentVelocity;
        }
    }
}
