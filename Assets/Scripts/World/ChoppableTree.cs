using System.Collections;
using System.Collections.Generic;
using MyProject.Items;
using MyProject.Rendering;
using UnityEngine;

namespace MyProject.World
{
    [DefaultExecutionOrder(60)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class ChoppableTree : MonoBehaviour
    {
        private static readonly List<ChoppableTree> ActiveTrees = new();
        private static Sprite whitePixelSprite;

        [SerializeField] private TreeDefinition definition;
        [SerializeField] private bool applyDefinitionAuthoringSettings;
        [SerializeField] private Transform chopTarget;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private BoxCollider2D trunkCollider;
        [SerializeField] private YSortRenderer ySortRenderer;
        [SerializeField] private Material whiteFlashMaterial;

        private readonly List<ItemDrop> dropBuffer = new();
        private float health;
        private float idleTimeOffset;
        private bool isFelled;
        private bool isReacting;
        private Color baseColor = Color.white;
        private Vector3 baseVisualScale = Vector3.one;
        private Material baseSharedMaterial;
        private Transform healthBarRoot;
        private SpriteRenderer healthBarBackground;
        private SpriteRenderer healthBarFill;
        private Coroutine reactRoutine;
        private Coroutine fallRoutine;

        public bool CanChop => definition != null && !isFelled && fallRoutine == null;
        public Vector2 TargetPosition
        {
            get
            {
                if (chopTarget != null)
                    return chopTarget.position;

                if (trunkCollider != null)
                    return trunkCollider.bounds.center;

                return (Vector2)transform.position + (definition != null ? definition.ChopTargetOffset : Vector2.zero);
            }
        }

        private float TargetRadius
        {
            get
            {
                float definitionRadius = definition != null ? definition.ChopTargetRadius : 0f;
                if (trunkCollider == null)
                    return definitionRadius;

                Vector2 size = trunkCollider.bounds.size;
                float colliderRadius = Mathf.Max(size.x, size.y) * 0.5f;
                return Mathf.Max(definitionRadius, colliderRadius);
            }
        }

        private void Reset()
        {
            EnsureComponents();
        }

        private void Awake()
        {
            EnsureComponents();
            ApplyDefinitionState(true);
        }

        private void OnEnable()
        {
            if (!ActiveTrees.Contains(this))
                ActiveTrees.Add(this);
        }

        private void OnDisable()
        {
            ActiveTrees.Remove(this);
        }

        private void Update()
        {
            if (!CanChop || isReacting || definition == null)
                return;

            Sprite[] frames = definition.IdleFrames;
            if (frames.Length == 0 || spriteRenderer == null)
                return;

            int frameIndex = Mathf.FloorToInt((Time.time + idleTimeOffset) * definition.IdleFramesPerSecond) % frames.Length;
            spriteRenderer.sprite = frames[frameIndex];
        }

        private void LateUpdate()
        {
            UpdateHealthBarSorting();
        }

        public static ChoppableTree Spawn(TreeDefinition treeDefinition, Vector2 position, Transform parent)
        {
            GameObject treeObject = new("Tree");
            treeObject.transform.SetParent(parent, false);
            treeObject.transform.position = position;

            ChoppableTree tree = treeObject.AddComponent<ChoppableTree>();
            tree.applyDefinitionAuthoringSettings = true;
            tree.Configure(treeDefinition);
            return tree;
        }

        public static bool TryFindClosest(Vector2 targetPosition, float searchRadius, out ChoppableTree tree)
        {
            tree = null;
            float bestDistanceSquared = float.PositiveInfinity;
            float searchRadiusSquared = searchRadius * searchRadius;

            for (int i = ActiveTrees.Count - 1; i >= 0; i--)
            {
                ChoppableTree candidate = ActiveTrees[i];
                if (candidate == null)
                {
                    ActiveTrees.RemoveAt(i);
                    continue;
                }

                if (!candidate.CanChop)
                    continue;

                float targetRadius = candidate.TargetRadius;
                float allowedDistance = searchRadius + targetRadius;
                float allowedDistanceSquared = Mathf.Max(searchRadiusSquared, allowedDistance * allowedDistance);
                float distanceSquared = (candidate.TargetPosition - targetPosition).sqrMagnitude;
                if (distanceSquared > allowedDistanceSquared || distanceSquared >= bestDistanceSquared)
                    continue;

                tree = candidate;
                bestDistanceSquared = distanceSquared;
            }

            return tree != null;
        }

        public static bool AnyOverlapsBuildBounds(Bounds bounds)
        {
            for (int i = ActiveTrees.Count - 1; i >= 0; i--)
            {
                ChoppableTree candidate = ActiveTrees[i];
                if (candidate == null)
                {
                    ActiveTrees.RemoveAt(i);
                    continue;
                }

                if (candidate.OverlapsBuildBounds(bounds))
                    return true;
            }

            return false;
        }

        public void Configure(TreeDefinition treeDefinition)
        {
            definition = treeDefinition;
            EnsureComponents();
            ApplyDefinitionState(true);
        }

        public void ApplyAxeHit(float damage, float quality)
        {
            if (!CanChop)
                return;

            float appliedDamage = Mathf.Max(0f, damage);
            health = Mathf.Max(0f, health - appliedDamage);
            UpdateHealthBar();

            SpawnDrops(definition.HitDropTable, definition.HitDropSpreadRadius);

            if (health <= 0f)
            {
                if (reactRoutine != null)
                    StopCoroutine(reactRoutine);

                reactRoutine = StartCoroutine(HitReactRoutine(Mathf.Max(0.75f, quality), true));
                fallRoutine = StartCoroutine(FallRoutine());
                return;
            }

            if (reactRoutine != null)
                StopCoroutine(reactRoutine);

            reactRoutine = StartCoroutine(HitReactRoutine(Mathf.Max(0.35f, quality), false));
        }

        private void ApplyDefinitionState(bool resetHealth)
        {
            if (definition == null)
                return;

            if (resetHealth)
            {
                health = definition.MaxHealth;
                isFelled = false;
            }

            idleTimeOffset = Random.Range(0f, 10f);

            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = definition.FirstIdleFrame;
                spriteRenderer.sortingLayerName = "Default";
                spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
                if (applyDefinitionAuthoringSettings)
                    spriteRenderer.transform.localPosition = definition.VisualOffset;

                baseColor = spriteRenderer.color;
                baseVisualScale = spriteRenderer.transform.localScale;
                baseSharedMaterial = spriteRenderer.sharedMaterial;
            }

            if (trunkCollider != null)
            {
                trunkCollider.isTrigger = false;
                if (applyDefinitionAuthoringSettings)
                {
                    trunkCollider.offset = definition.TrunkColliderOffset;
                    trunkCollider.size = definition.TrunkColliderSize;
                }

                trunkCollider.enabled = true;
            }

            if (ySortRenderer != null)
                ySortRenderer.Configure("Default", 10000, 100, 0f);

            ConfigureHealthBar();
            UpdateHealthBar();
        }

        private IEnumerator HitReactRoutine(float quality, bool finalHit)
        {
            isReacting = true;

            Transform visual = spriteRenderer != null ? spriteRenderer.transform : transform;
            Vector3 originalScale = baseVisualScale;
            float strength = Mathf.Lerp(0.08f, 0.18f, Mathf.Clamp01(quality));

            SetFlash(true);
            visual.localScale = new Vector3(originalScale.x * (1f + strength), originalScale.y * (1f - strength * 0.65f), originalScale.z);
            yield return new WaitForSeconds(0.055f);

            SetFlash(false);
            visual.localScale = new Vector3(originalScale.x * (1f - strength * 0.55f), originalScale.y * (1f + strength), originalScale.z);
            yield return new WaitForSeconds(0.07f);

            if (finalHit)
                SetFlash(false);

            visual.localScale = originalScale;
            isReacting = false;
            reactRoutine = null;
        }

        private IEnumerator FallRoutine()
        {
            isFelled = true;
            SetHealthBarVisible(false);
            SpawnDrops(definition.FelledDropTable, definition.FelledDropSpreadRadius);

            Sprite[] frames = definition.FallFrames;
            if (frames.Length == 0)
            {
                SetFinalFelledState();
                yield break;
            }

            float secondsPerFrame = 1f / definition.FallFramesPerSecond;
            for (int i = 0; i < frames.Length; i++)
            {
                if (spriteRenderer != null && frames[i] != null)
                    spriteRenderer.sprite = frames[i];

                if (i == 1)
                    SetFlash(false);

                yield return new WaitForSeconds(secondsPerFrame);
            }

            SetFinalFelledState();
        }

        private void SetFinalFelledState()
        {
            SetFlash(false);
            SetHealthBarVisible(false);

            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = definition.FinalFallFrame;
                spriteRenderer.color = baseColor;
                spriteRenderer.transform.localScale = baseVisualScale;
            }

            if (trunkCollider != null)
            {
                trunkCollider.enabled = definition.KeepColliderAsStump;
                if (definition.KeepColliderAsStump)
                {
                    trunkCollider.offset = definition.StumpColliderOffset;
                    trunkCollider.size = definition.StumpColliderSize;
                }
            }

            fallRoutine = null;
        }

        private void ConfigureHealthBar()
        {
            if (definition == null || !definition.ShowHealthBar)
            {
                SetHealthBarVisible(false);
                return;
            }

            EnsureHealthBar();
            if (healthBarRoot == null || healthBarBackground == null || healthBarFill == null)
                return;

            healthBarRoot.localPosition = definition.HealthBarOffset;

            Vector2 size = definition.HealthBarSize;
            float border = Mathf.Min(definition.HealthBarBorder, Mathf.Min(size.x, size.y) * 0.4f);
            Vector2 fillSize = new(Mathf.Max(0.01f, size.x - border * 2f), Mathf.Max(0.01f, size.y - border * 2f));

            healthBarBackground.sprite = GetWhitePixelSprite();
            healthBarBackground.color = definition.HealthBarBackgroundColor;
            healthBarBackground.transform.localPosition = Vector3.zero;
            healthBarBackground.transform.localScale = new Vector3(size.x, size.y, 1f);

            healthBarFill.sprite = GetWhitePixelSprite();
            healthBarFill.color = definition.HealthBarFillColor;
            healthBarFill.transform.localScale = new Vector3(fillSize.x, fillSize.y, 1f);

            UpdateHealthBarSorting();
        }

        private void UpdateHealthBar()
        {
            if (definition == null || !definition.ShowHealthBar || healthBarFill == null)
                return;

            float normalizedHealth = definition.MaxHealth <= 0f ? 0f : Mathf.Clamp01(health / definition.MaxHealth);
            Vector2 size = definition.HealthBarSize;
            float border = Mathf.Min(definition.HealthBarBorder, Mathf.Min(size.x, size.y) * 0.4f);
            Vector2 fillSize = new(Mathf.Max(0.01f, size.x - border * 2f), Mathf.Max(0.01f, size.y - border * 2f));
            float fillWidth = fillSize.x * normalizedHealth;

            healthBarFill.transform.localScale = new Vector3(Mathf.Max(0.001f, fillWidth), fillSize.y, 1f);
            healthBarFill.transform.localPosition = new Vector3(-fillSize.x * 0.5f + fillWidth * 0.5f, 0f, 0f);

            bool shouldShow = !isFelled && (definition.ShowHealthBarWhenFull || normalizedHealth < 0.999f);
            SetHealthBarVisible(shouldShow);
        }

        private void UpdateHealthBarSorting()
        {
            if (definition == null || healthBarBackground == null || healthBarFill == null)
                return;

            int baseOrder = spriteRenderer != null
                ? spriteRenderer.sortingOrder
                : 10000 - Mathf.RoundToInt(transform.position.y * 100f);
            int healthOrder = baseOrder + definition.HealthBarSortingOffset;
            string sortingLayer = spriteRenderer != null ? spriteRenderer.sortingLayerName : "Default";

            healthBarBackground.sortingLayerName = sortingLayer;
            healthBarBackground.sortingOrder = healthOrder;
            healthBarFill.sortingLayerName = sortingLayer;
            healthBarFill.sortingOrder = healthOrder + 1;
        }

        private void SetHealthBarVisible(bool visible)
        {
            if (healthBarRoot != null)
                healthBarRoot.gameObject.SetActive(visible);
        }

        private void EnsureHealthBar()
        {
            if (healthBarRoot != null)
                return;

            GameObject rootObject = new("Health Bar");
            rootObject.transform.SetParent(transform, false);
            healthBarRoot = rootObject.transform;

            GameObject backgroundObject = new("Background");
            backgroundObject.transform.SetParent(healthBarRoot, false);
            healthBarBackground = backgroundObject.AddComponent<SpriteRenderer>();

            GameObject fillObject = new("Fill");
            fillObject.transform.SetParent(healthBarRoot, false);
            healthBarFill = fillObject.AddComponent<SpriteRenderer>();
        }

        private static Sprite GetWhitePixelSprite()
        {
            if (whitePixelSprite != null)
                return whitePixelSprite;

            Texture2D texture = new(1, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply(false, false);

            whitePixelSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            whitePixelSprite.hideFlags = HideFlags.HideAndDontSave;
            return whitePixelSprite;
        }

        private void SpawnDrops(ItemDropTable dropTable, float spreadRadius)
        {
            if (dropTable == null)
                return;

            dropTable.Roll(dropBuffer);
            float angleOffset = Random.Range(0f, 360f);
            int validDropIndex = 0;

            for (int i = 0; i < dropBuffer.Count; i++)
            {
                ItemDrop drop = dropBuffer[i];
                if (!drop.IsValid)
                    continue;

                float angle = angleOffset + validDropIndex * (360f / Mathf.Max(1, dropBuffer.Count)) + Random.Range(-24f, 24f);
                float distance = Random.Range(spreadRadius * 0.45f, spreadRadius);
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
                Vector2 offset = direction * distance;
                offset.y = Mathf.Max(offset.y, -0.2f);
                ItemPickupWorld.Spawn(drop.Item, drop.Amount, TargetPosition + Vector2.up * 0.1f, offset);
                validDropIndex++;
            }
        }

        private bool OverlapsBuildBounds(Bounds bounds)
        {
            if (trunkCollider != null && trunkCollider.enabled && trunkCollider.bounds.Intersects(bounds))
                return true;

            if (spriteRenderer != null && spriteRenderer.enabled && spriteRenderer.bounds.Intersects(bounds))
                return true;

            return false;
        }

        private void SetFlash(bool enabled)
        {
            if (spriteRenderer == null)
                return;

            if (enabled)
            {
                if (whiteFlashMaterial != null)
                    spriteRenderer.sharedMaterial = whiteFlashMaterial;
                else
                    spriteRenderer.color = Color.white;
            }
            else
            {
                spriteRenderer.sharedMaterial = baseSharedMaterial;
                spriteRenderer.color = baseColor;
            }
        }

        private void EnsureComponents()
        {
            if (trunkCollider == null)
                trunkCollider = GetComponent<BoxCollider2D>();

            if (ySortRenderer == null)
                ySortRenderer = GetComponent<YSortRenderer>();

            if (ySortRenderer == null)
                ySortRenderer = gameObject.AddComponent<YSortRenderer>();

            if (spriteRenderer == null)
            {
                Transform visual = transform.Find("Visual");
                if (visual == null)
                {
                    GameObject visualObject = new("Visual");
                    visualObject.transform.SetParent(transform, false);
                    visual = visualObject.transform;
                }

                spriteRenderer = visual.GetComponent<SpriteRenderer>();
                if (spriteRenderer == null)
                    spriteRenderer = visual.gameObject.AddComponent<SpriteRenderer>();
            }

            if (whiteFlashMaterial == null)
            {
                whiteFlashMaterial = Resources.Load<Material>("Trees/Sprite White Flash Material");
            }

            if (whiteFlashMaterial == null)
            {
                Shader flashShader = Shader.Find("MyProject/Sprite White Flash");
                if (flashShader != null)
                    whiteFlashMaterial = new Material(flashShader) { hideFlags = HideFlags.HideAndDontSave };
            }
        }
    }
}
