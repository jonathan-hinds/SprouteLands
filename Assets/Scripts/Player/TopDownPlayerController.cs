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

        [Header("Footsteps")]
        [SerializeField] private AudioSource footstepAudioSource;
        [SerializeField] private AudioClip walk1Clip = null;
        [SerializeField] private AudioClip walk2Clip = null;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.8f;
        [SerializeField] private float minimumFootstepSpeed = 0.05f;

        [Header("Movement Dust")]
        [SerializeField] private ParticleSystem dustParticles;
        [SerializeField] private Material dustMaterial = null;
        [SerializeField] private Vector2 dustLocalOffset = new Vector2(0f, -0.18f);
        [SerializeField] private int dustBurstCount = 10;
        [SerializeField] private Vector2 dustStartSize = new Vector2(0.12f, 0.24f);
        [SerializeField] private Vector2 dustStartLifetime = new Vector2(0.25f, 0.5f);
        [SerializeField] private Vector2 dustStartSpeed = new Vector2(0.35f, 0.85f);
        [SerializeField] private float dustEmissionRadius = 0.14f;
        [SerializeField] private float dustStepBackDistance = 0.12f;
        [SerializeField] private Color dustColorA = new Color(0.86f, 0.82f, 0.72f, 0.5f);
        [SerializeField] private Color dustColorB = new Color(1f, 0.96f, 0.86f, 0.22f);

        private InputActionMap actionMap;
        private InputAction moveAction;
        private InputAction sprintAction;
        private Vector2 moveInput;
        private Vector2 currentVelocity;
        private Vector2 facing = Vector2.down;
        private bool movementLocked;
        private bool dustParticlesConfigured;
        private float lastWalk1FootstepTime = float.NegativeInfinity;
        private float lastWalk2FootstepTime = float.NegativeInfinity;
        private Material runtimeDustMaterial;

        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private const float DuplicateFootstepEventWindow = 0.05f;

        public Vector2 FacingDirection => facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector2.down;
        public bool IsMovementLocked => movementLocked;

        private void Reset()
        {
            body = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
            footstepAudioSource = GetComponent<AudioSource>();
            dustParticles = GetComponentInChildren<ParticleSystem>();
        }

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (animator == null) animator = GetComponent<Animator>();

            EnsureFootstepAudioSource();
            EnsureDustParticles();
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
            if (movementLocked)
            {
                moveInput = Vector2.zero;
                animator.SetFloat(MoveXHash, facing.x);
                animator.SetFloat(MoveYHash, facing.y);
                animator.SetFloat(SpeedHash, 0f);
                return;
            }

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
            if (movementLocked)
            {
                currentVelocity = Vector2.zero;
                body.linearVelocity = Vector2.zero;
                return;
            }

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

        public void SetMovementLocked(bool locked)
        {
            movementLocked = locked;

            if (!movementLocked)
                return;

            moveInput = Vector2.zero;
            currentVelocity = Vector2.zero;

            if (body != null)
                body.linearVelocity = Vector2.zero;

            if (animator != null)
            {
                animator.SetFloat(MoveXHash, facing.x);
                animator.SetFloat(MoveYHash, facing.y);
                animator.SetFloat(SpeedHash, 0f);
            }
        }

        public void PlayWalk1Footstep()
        {
            PlayFootstep(walk1Clip, ref lastWalk1FootstepTime);
        }

        public void PlayWalk2Footstep()
        {
            PlayFootstep(walk2Clip, ref lastWalk2FootstepTime);
        }

        private void PlayFootstep(AudioClip clip, ref float lastFootstepTime)
        {
            if (!IsMovingForFootsteps())
                return;

            if (Time.time - lastFootstepTime < DuplicateFootstepEventWindow)
                return;

            lastFootstepTime = Time.time;

            if (clip != null)
            {
                EnsureFootstepAudioSource();
                footstepAudioSource.PlayOneShot(clip, footstepVolume);
            }

            EmitDustBurst();
        }

        private bool IsMovingForFootsteps()
        {
            float minimumSpeedSquared = minimumFootstepSpeed * minimumFootstepSpeed;

            if (body != null)
                return body.linearVelocity.sqrMagnitude > minimumSpeedSquared;

            return moveInput.sqrMagnitude > minimumSpeedSquared;
        }

        private void EnsureFootstepAudioSource()
        {
            if (footstepAudioSource != null)
                return;

            footstepAudioSource = GetComponent<AudioSource>();

            if (footstepAudioSource == null)
                footstepAudioSource = gameObject.AddComponent<AudioSource>();

            footstepAudioSource.playOnAwake = false;
            footstepAudioSource.spatialBlend = 0f;
        }

        private void EnsureDustParticles()
        {
            if (dustParticles == null)
                dustParticles = GetComponentInChildren<ParticleSystem>();

            if (dustParticles == null)
                dustParticles = CreateDustParticleSystem();

            if (dustParticlesConfigured)
                return;

            ConfigureDustParticles(dustParticles);
            dustParticlesConfigured = true;
        }

        private ParticleSystem CreateDustParticleSystem()
        {
            GameObject dustObject = new GameObject("Movement Dust");
            dustObject.transform.SetParent(transform, false);
            dustObject.transform.localPosition = dustLocalOffset;
            return dustObject.AddComponent<ParticleSystem>();
        }

        private void ConfigureDustParticles(ParticleSystem particles)
        {
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(
                Mathf.Min(dustStartLifetime.x, dustStartLifetime.y),
                Mathf.Max(dustStartLifetime.x, dustStartLifetime.y));
            main.startSpeed = new ParticleSystem.MinMaxCurve(
                Mathf.Min(dustStartSpeed.x, dustStartSpeed.y),
                Mathf.Max(dustStartSpeed.x, dustStartSpeed.y));
            main.startSize = new ParticleSystem.MinMaxCurve(
                Mathf.Min(dustStartSize.x, dustStartSize.y),
                Mathf.Max(dustStartSize.x, dustStartSize.y));
            main.startColor = new ParticleSystem.MinMaxGradient(dustColorA, dustColorB);
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = dustEmissionRadius;

            ParticleSystemRenderer particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            UpdateDustMaterial(particleRenderer);
            UpdateDustSorting(particleRenderer);

            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void EmitDustBurst()
        {
            EnsureDustParticles();

            Vector2 movementDirection = body != null && body.linearVelocity.sqrMagnitude > 0.0001f
                ? body.linearVelocity.normalized
                : facing;
            dustParticles.transform.localPosition = dustLocalOffset - movementDirection * dustStepBackDistance;

            ParticleSystemRenderer particleRenderer = dustParticles.GetComponent<ParticleSystemRenderer>();
            UpdateDustMaterial(particleRenderer);
            UpdateDustSorting(particleRenderer);
            dustParticles.Emit(Mathf.Max(1, dustBurstCount));
        }

        private void UpdateDustMaterial(ParticleSystemRenderer particleRenderer)
        {
            if (particleRenderer == null)
                return;

            if (dustMaterial != null)
            {
                particleRenderer.sharedMaterial = dustMaterial;
                return;
            }

            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && spriteRenderer.sharedMaterial != null)
            {
                particleRenderer.sharedMaterial = spriteRenderer.sharedMaterial;
                return;
            }

            particleRenderer.sharedMaterial = GetRuntimeDustMaterial();
        }

        private Material GetRuntimeDustMaterial()
        {
            if (runtimeDustMaterial != null)
                return runtimeDustMaterial;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            if (shader == null)
                return null;

            runtimeDustMaterial = new Material(shader)
            {
                name = "Runtime Dust Particle Material",
                hideFlags = HideFlags.HideAndDontSave
            };

            if (runtimeDustMaterial.HasProperty("_BaseColor"))
                runtimeDustMaterial.SetColor("_BaseColor", Color.white);
            if (runtimeDustMaterial.HasProperty("_Color"))
                runtimeDustMaterial.SetColor("_Color", Color.white);

            return runtimeDustMaterial;
        }

        private void UpdateDustSorting(ParticleSystemRenderer particleRenderer)
        {
            if (particleRenderer == null)
                return;

            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
                return;

            particleRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            particleRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
        }
    }
}
