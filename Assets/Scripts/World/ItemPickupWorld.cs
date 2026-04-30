using MyProject.Audio;
using MyProject.Items;
using UnityEngine;

namespace MyProject.World
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class ItemPickupWorld : MonoBehaviour
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField, Min(0.05f)] private float pickupRadius = 0.22f;
        [SerializeField, Min(0.1f)] private float magnetRadius = 1.2f;
        [SerializeField, Min(0.1f)] private float magnetSpeed = 4.8f;
        [SerializeField, Min(0f)] private float hoverAmplitude = 0.055f;
        [SerializeField, Min(0f)] private float hoverFrequency = 2.2f;
        [SerializeField, Min(0.01f)] private float popDuration = 0.48f;
        [SerializeField, Min(0f)] private float popHeight = 0.86f;
        [SerializeField, Min(0f)] private float landBounceHeight = 0.16f;
        [SerializeField, Min(0f)] private float landBounceDuration = 0.16f;

        private SpriteRenderer spriteRenderer;
        private CircleCollider2D trigger;
        private Transform player;
        private Inventory inventory;
        private Vector3 basePosition;
        private Vector3 popStart;
        private Vector3 popEnd;
        private float popElapsed;
        private bool popping = true;
        private bool bouncing;
        private bool magnetizing;
        private float hoverPhase;

        public static ItemPickupWorld Spawn(ItemDefinition item, int amount, Vector3 origin, Vector2 tossOffset)
        {
            GameObject pickupObject = new GameObject(item != null ? $"Pickup {item.DisplayName}" : "Pickup");
            pickupObject.transform.position = origin;

            ItemPickupWorld pickup = pickupObject.AddComponent<ItemPickupWorld>();
            pickup.Configure(item, amount, origin, tossOffset);
            return pickup;
        }

        private void Awake()
        {
            EnsureComponents();
            hoverPhase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            if (item == null)
                return;

            if (popping)
            {
                UpdatePop();
                return;
            }

            ResolvePlayerReferences();
            if (player == null || inventory == null)
            {
                ApplyHover();
                return;
            }

            Vector3 playerTarget = player.position + Vector3.up * 0.18f;
            float distanceSquared = ((Vector2)(playerTarget - transform.position)).sqrMagnitude;
            if (!magnetizing && distanceSquared <= magnetRadius * magnetRadius && inventory.HasSpaceFor(item, amount))
                magnetizing = true;

            if (!magnetizing)
            {
                ApplyHover();
                return;
            }

            transform.position = Vector3.MoveTowards(transform.position, playerTarget, magnetSpeed * Time.deltaTime);
            UpdateSorting();

            if (((Vector2)(playerTarget - transform.position)).sqrMagnitude <= pickupRadius * pickupRadius)
                TryCollect();
        }

        public void Configure(ItemDefinition definition, int stackAmount, Vector3 origin, Vector2 tossOffset)
        {
            item = definition;
            amount = Mathf.Max(1, stackAmount);
            EnsureComponents();
            ApplyItemVisuals();

            popStart = origin;
            popEnd = origin + (Vector3)tossOffset;
            basePosition = popEnd;
            popElapsed = 0f;
            popping = true;
            bouncing = false;
            magnetizing = false;
        }

        private void UpdatePop()
        {
            popElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(popElapsed / popDuration);
            float eased = EaseOutBack(t);
            float arc = Mathf.Sin(t * Mathf.PI) * popHeight;
            transform.position = Vector3.Lerp(popStart, popEnd, eased) + Vector3.up * arc;
            transform.localScale = Vector3.one * Mathf.Lerp(0.72f, 1.12f, Mathf.Sin(t * Mathf.PI));
            UpdateSorting();

            if (t >= 1f)
            {
                popping = false;
                bouncing = true;
                popElapsed = 0f;
                transform.localScale = Vector3.one;
            }
        }

        private void ApplyHover()
        {
            if (bouncing)
            {
                popElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(popElapsed / landBounceDuration);
                float bounce = Mathf.Sin(t * Mathf.PI) * landBounceHeight * (1f - t);
                transform.position = basePosition + Vector3.up * bounce;
                transform.localScale = new Vector3(1f + 0.12f * (1f - t), 1f - 0.08f * (1f - t), 1f);
                UpdateSorting();

                if (t >= 1f)
                {
                    bouncing = false;
                    transform.localScale = Vector3.one;
                }

                return;
            }

            float hover = Mathf.Sin(Time.time * hoverFrequency + hoverPhase) * hoverAmplitude;
            transform.position = basePosition + Vector3.up * hover;
            UpdateSorting();
        }

        private void TryCollect()
        {
            int accepted = inventory.AddItem(item, amount);
            if (accepted <= 0)
            {
                magnetizing = false;
                basePosition = transform.position;
                return;
            }

            amount -= accepted;
            GameAudio.PlayItemPickup();
            EmitPickupSparkles(transform.position);

            if (amount <= 0)
                Destroy(gameObject);
        }

        private void ResolvePlayerReferences()
        {
            if (inventory == null)
                inventory = Inventory.PlayerInventoryOrNull;

            if (inventory != null && player == null)
                player = inventory.transform;
        }

        private void EnsureComponents()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            if (trigger == null)
                trigger = GetComponent<CircleCollider2D>();

            if (trigger != null)
            {
                trigger.isTrigger = true;
                trigger.radius = pickupRadius;
            }
        }

        private void ApplyItemVisuals()
        {
            if (spriteRenderer == null || item == null)
                return;

            spriteRenderer.sprite = item.Icon;
            spriteRenderer.sortingLayerName = "Default";
            spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
            UpdateSorting();
        }

        private void UpdateSorting()
        {
            if (spriteRenderer == null)
                return;

            spriteRenderer.sortingOrder = 10000 - Mathf.RoundToInt(transform.position.y * 100f) + 2;
        }

        private void EmitPickupSparkles(Vector3 position)
        {
            GameObject particleObject = new GameObject("Pickup Sparkles");
            particleObject.transform.position = position;

            ParticleSystem particles = particleObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.42f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.62f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.75f, 2.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 1f), new Color(0.45f, 0.82f, 1f, 0.95f));
            main.gravityModifier = -0.18f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.24f;

            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = ParticleMaterialUtility.GetParticleMaterial();
            renderer.sortingLayerName = "Default";
            renderer.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder + 3 : 10003;

            particles.Emit(24);
            Destroy(particleObject, 1.1f);
        }

        private static float EaseOutBack(float t)
        {
            const float overshoot = 1.28f;
            float shifted = t - 1f;
            return 1f + shifted * shifted * ((overshoot + 1f) * shifted + overshoot);
        }
    }
}
