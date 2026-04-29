using UnityEngine;

namespace MyProject.NPC
{
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    public sealed class NPCDialogIndicator : MonoBehaviour
    {
        [SerializeField] private Sprite indicatorSprite;
        [SerializeField] private SpriteRenderer indicatorRenderer;
        [SerializeField] private bool useRendererPositionAsBase = true;
        [SerializeField] private Vector3 localOffset = new(0.42f, 0.88f, 0f);
        [SerializeField] private float swayAmplitude = 0.06f;
        [SerializeField] private float swayFrequency = 1.25f;
        [SerializeField] private int sortingOrderOffset = 30;

        private SpriteRenderer ownerRenderer;
        private Vector3 baseLocalPosition;
        private bool visible;

        private void Reset()
        {
            ownerRenderer = GetComponent<SpriteRenderer>();
        }

        private void Awake()
        {
            EnsureRenderer();
            SetVisible(visible);
        }

        private void LateUpdate()
        {
            if (indicatorRenderer == null)
                return;

            indicatorRenderer.transform.localPosition = baseLocalPosition + Vector3.up * (Mathf.Sin(Time.time * swayFrequency) * swayAmplitude);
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
            baseLocalPosition = useRendererPositionAsBase && !createdRenderer ? indicatorRenderer.transform.localPosition : localOffset;
            indicatorRenderer.transform.localPosition = baseLocalPosition;
            UpdateSorting();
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
