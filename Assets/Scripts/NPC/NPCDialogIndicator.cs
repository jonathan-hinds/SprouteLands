using UnityEngine;

namespace MyProject.NPC
{
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    public sealed class NPCDialogIndicator : MonoBehaviour
    {
        [SerializeField] private Sprite indicatorSprite;
        [SerializeField] private SpriteRenderer indicatorRenderer;
        [SerializeField] private bool useRendererPositionAsBase;
        [SerializeField] private Vector3 localOffset = new(0.62f, 1.48f, 0f);
        [SerializeField, Min(0.01f)] private float targetWorldSize = 1f;
        [SerializeField, Min(0.01f)] private float sizeMultiplier = 1f;
        [SerializeField] private float swayAmplitude = 0.1f;
        [SerializeField] private float swayFrequency = 0.9f;
        [SerializeField] private float horizontalDriftAmplitude = 0.06f;
        [SerializeField] private float horizontalDriftFrequency = 0.55f;
        [SerializeField] private int sortingOrderOffset = 30;

        private SpriteRenderer ownerRenderer;
        private Vector3 baseLocalPosition;
        private float hoverPhase;
        private bool visible;

        private void Reset()
        {
            ownerRenderer = GetComponent<SpriteRenderer>();
        }

        private void Awake()
        {
            hoverPhase = GetStableHoverPhase();
            EnsureRenderer();
            SetVisible(visible);
        }

        private void LateUpdate()
        {
            if (indicatorRenderer == null)
                return;

            ApplyRendererScale(indicatorRenderer);
            PositionRendererAtCenter(indicatorRenderer, GetHoveredCenterPosition());
            UpdateSorting();
        }

        public void SetVisible(bool isVisible)
        {
            visible = isVisible;
            EnsureRenderer();

            if (indicatorRenderer != null)
                indicatorRenderer.enabled = visible && indicatorSprite != null;
        }

        public void SetSprite(Sprite sprite)
        {
            indicatorSprite = sprite;
            EnsureRenderer();

            if (indicatorRenderer != null)
                indicatorRenderer.sprite = indicatorSprite;

            SetVisible(visible);
        }

        private void EnsureRenderer()
        {
            if (ownerRenderer == null)
                ownerRenderer = GetComponent<SpriteRenderer>();

            bool createdRenderer = false;
            if (indicatorRenderer == null)
            {
                Transform existing = transform.Find("Dialog Indicator");
                if (existing != null)
                {
                    indicatorRenderer = existing.GetComponent<SpriteRenderer>();
                    if (indicatorRenderer == null)
                        indicatorRenderer = existing.gameObject.AddComponent<SpriteRenderer>();
                }

                if (indicatorRenderer == null)
                {
                    GameObject indicatorObject = new("Dialog Indicator");
                    indicatorObject.transform.SetParent(transform, false);
                    indicatorRenderer = indicatorObject.AddComponent<SpriteRenderer>();
                    createdRenderer = true;
                }
            }

            indicatorRenderer.sprite = indicatorSprite;
            ApplyRendererScale(indicatorRenderer);
            baseLocalPosition = useRendererPositionAsBase && !createdRenderer ? GetRendererCenterLocalPosition(indicatorRenderer) : localOffset;
            PositionRendererAtCenter(indicatorRenderer, baseLocalPosition);
            UpdateSorting();
        }

        private Vector3 GetHoveredCenterPosition()
        {
            float vertical = Mathf.Sin(Time.time * swayFrequency + hoverPhase) * swayAmplitude;
            float horizontal = Mathf.Sin(Time.time * horizontalDriftFrequency + hoverPhase * 1.37f) * horizontalDriftAmplitude;
            return baseLocalPosition + new Vector3(horizontal, vertical, 0f);
        }

        private void ApplyRendererScale(SpriteRenderer renderer)
        {
            if (renderer == null || renderer.sprite == null)
                return;

            Vector3 spriteSize = renderer.sprite.bounds.size;
            float largestDimension = Mathf.Max(Mathf.Abs(spriteSize.x), Mathf.Abs(spriteSize.y));
            if (largestDimension <= 0.0001f)
                return;

            float parentScale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
            parentScale = Mathf.Max(parentScale, 0.0001f);
            float scale = Mathf.Max(0.01f, targetWorldSize * sizeMultiplier) / (largestDimension * parentScale);
            renderer.transform.localScale = Vector3.one * scale;
        }

        private static Vector3 GetRendererCenterLocalPosition(SpriteRenderer renderer)
        {
            if (renderer == null || renderer.sprite == null)
                return renderer != null ? renderer.transform.localPosition : Vector3.zero;

            return renderer.transform.localPosition + Vector3.Scale(renderer.sprite.bounds.center, renderer.transform.localScale);
        }

        private static void PositionRendererAtCenter(SpriteRenderer renderer, Vector3 centerLocalPosition)
        {
            if (renderer == null)
                return;

            Vector3 pivotOffset = renderer.sprite != null ? Vector3.Scale(renderer.sprite.bounds.center, renderer.transform.localScale) : Vector3.zero;
            renderer.transform.localPosition = centerLocalPosition - pivotOffset;
        }

        private float GetStableHoverPhase()
        {
            return Mathf.Abs(GetInstanceID() % 997) * 0.017f;
        }

        private void UpdateSorting()
        {
            if (indicatorRenderer == null || ownerRenderer == null)
                return;

            indicatorRenderer.sortingLayerID = ownerRenderer.sortingLayerID;
            indicatorRenderer.sortingOrder = ownerRenderer.sortingOrder + sortingOrderOffset;
        }
    }
}
