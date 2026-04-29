using UnityEngine;

namespace MyProject.NPC
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Animator))]
    public sealed class NPCRoamer : MonoBehaviour
    {
        [Header("Roaming")]
        [SerializeField, Min(0f)] private float leashSize = 1.5f;
        [SerializeField, Min(0f)] private float moveSpeed = 0.75f;
        [SerializeField] private Vector2 idleTimeRange = new(1.2f, 3.5f);
        [SerializeField] private Vector2 wanderTimeRange = new(1.5f, 4f);
        [SerializeField, Min(0.01f)] private float targetArrivalDistance = 0.08f;

        [Header("References")]
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private Animator animator;

        private Vector2 homePosition;
        private Vector2 targetPosition;
        private Vector2 facing = Vector2.down;
        private float nextDecisionTime;
        private bool roamingPaused;
        private bool hasTarget;

        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        public float LeashSize
        {
            get => leashSize;
            set => leashSize = Mathf.Max(0f, value);
        }

        private void Reset()
        {
            body = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
        }

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (animator == null) animator = GetComponent<Animator>();

            homePosition = body != null ? body.position : (Vector2)transform.position;
            targetPosition = homePosition;
            ConfigureBody();
            ScheduleIdle();
        }

        private void Update()
        {
            Vector2 velocity = body != null ? body.linearVelocity : Vector2.zero;
            Vector2 animationDirection = velocity.sqrMagnitude > 0.0001f ? velocity.normalized : facing;

            animator.SetFloat(MoveXHash, animationDirection.x);
            animator.SetFloat(MoveYHash, animationDirection.y);
            animator.SetFloat(SpeedHash, velocity.magnitude);
        }

        private void FixedUpdate()
        {
            if (body == null)
                return;

            if (roamingPaused || leashSize <= 0f)
            {
                StopMoving();
                return;
            }

            float distanceFromHome = Vector2.Distance(body.position, homePosition);
            if (distanceFromHome > leashSize)
            {
                targetPosition = homePosition + (body.position - homePosition).normalized * Mathf.Max(0f, leashSize - targetArrivalDistance);
                hasTarget = true;
            }
            else if (!hasTarget && Time.time >= nextDecisionTime)
            {
                PickNewTarget();
            }

            if (!hasTarget)
            {
                StopMoving();
                return;
            }

            Vector2 toTarget = targetPosition - body.position;
            if (toTarget.magnitude <= targetArrivalDistance)
            {
                hasTarget = false;
                ScheduleIdle();
                StopMoving();
                return;
            }

            Vector2 direction = toTarget.normalized;
            facing = direction;
            body.linearVelocity = direction * moveSpeed;
        }

        public void SetRoamingPaused(bool paused)
        {
            roamingPaused = paused;

            if (roamingPaused)
                StopMoving();
        }

        public void FaceToward(Vector2 worldPosition)
        {
            Vector2 direction = worldPosition - (Vector2)transform.position;
            if (direction.sqrMagnitude <= 0.0001f)
                return;

            facing = direction.normalized;
            animator.SetFloat(MoveXHash, facing.x);
            animator.SetFloat(MoveYHash, facing.y);
            animator.SetFloat(SpeedHash, 0f);
        }

        private void PickNewTarget()
        {
            Vector2 offset = Random.insideUnitCircle * leashSize;
            targetPosition = homePosition + offset;
            hasTarget = true;
            nextDecisionTime = Time.time + Random.Range(MinRangeValue(wanderTimeRange), MaxRangeValue(wanderTimeRange));
        }

        private void ScheduleIdle()
        {
            nextDecisionTime = Time.time + Random.Range(MinRangeValue(idleTimeRange), MaxRangeValue(idleTimeRange));
        }

        private void StopMoving()
        {
            body.linearVelocity = Vector2.zero;
        }

        private void ConfigureBody()
        {
            if (body == null)
                return;

            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private static float MinRangeValue(Vector2 range)
        {
            return Mathf.Max(0f, Mathf.Min(range.x, range.y));
        }

        private static float MaxRangeValue(Vector2 range)
        {
            return Mathf.Max(MinRangeValue(range), Mathf.Max(range.x, range.y));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.35f, 0.85f, 1f, 0.35f);
            Vector3 center = Application.isPlaying ? (Vector3)homePosition : transform.position;
            Gizmos.DrawWireSphere(center, leashSize);
        }
    }
}
