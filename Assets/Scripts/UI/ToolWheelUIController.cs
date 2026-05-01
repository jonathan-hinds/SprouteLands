using System.Collections.Generic;
using MyProject.Items;
using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    [DisallowMultipleComponent]
    public sealed class ToolWheelUIController : MonoBehaviour
    {
        [SerializeField] private Inventory inventory;
        [SerializeField] private PlayerToolLoadout toolLoadout;
        [SerializeField] private Sprite slotSprite;
        [SerializeField] private Font font;

        private readonly List<WheelSlotView> slotViews = new();
        private Canvas canvas;
        private CanvasGroup canvasGroup;
        private RectTransform wheelRect;
        private bool subscribed;
        private bool visible;
        private float animatedAlpha;
        private float animatedScale;

        private const int CanvasSortingOrder = 110;
        private const float WheelSize = 286f;
        private const float WheelRadius = 96f;
        private const float SlotSize = 56f;
        private const float IconSize = 32f;

        private void Awake()
        {
            ResolveReferences();
            EnsureBuilt();
            Refresh();
            ApplyVisibilityImmediate(false);
        }

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            float targetAlpha = visible ? 1f : 0f;
            float targetScale = visible ? 1f : 0.72f;
            animatedAlpha = Mathf.MoveTowards(animatedAlpha, targetAlpha, Time.unscaledDeltaTime * 9f);
            animatedScale = Mathf.Lerp(animatedScale, targetScale, Time.unscaledDeltaTime * 14f);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = animatedAlpha;
                canvasGroup.blocksRaycasts = visible;
                canvasGroup.interactable = visible;
            }

            if (wheelRect != null)
                wheelRect.localScale = new Vector3(animatedScale, animatedScale, 1f);
        }

        public void Configure(Inventory targetInventory, PlayerToolLoadout targetLoadout, Sprite backgroundSprite, Font uiFont)
        {
            Unsubscribe();

            inventory = targetInventory;
            toolLoadout = targetLoadout;
            slotSprite = backgroundSprite;
            font = uiFont;

            EnsureBuilt();
            Subscribe();
            Refresh();
            ApplyVisibilityImmediate(false);
        }

        private void Refresh()
        {
            EnsureBuilt();

            int slotCount = toolLoadout != null ? toolLoadout.ToolSlotCount : PlayerToolLoadout.DefaultToolSlotCount;
            EnsureSlotViews(slotCount);
            PositionSlots(slotCount);

            int selectedIndex = toolLoadout != null ? toolLoadout.SelectedSlotIndex : -1;
            int previewIndex = toolLoadout != null ? toolLoadout.WheelPreviewSlotIndex : -1;

            for (int i = 0; i < slotViews.Count; i++)
            {
                ItemStack stack = GetStack(i);
                bool isPreviewed = i == previewIndex;
                bool isSelected = previewIndex < 0 && i == selectedIndex;
                slotViews[i].Set(stack, slotSprite, isSelected, isPreviewed);
                slotViews[i].Root.gameObject.SetActive(i < slotCount);
            }
        }

        private ItemStack GetStack(int slotIndex)
        {
            if (toolLoadout != null)
                return toolLoadout.GetStackAt(slotIndex);

            return inventory != null && slotIndex >= 0 && slotIndex < inventory.Slots.Count ? inventory.Slots[slotIndex] : null;
        }

        private void EnsureBuilt()
        {
            EnsureCanvas();
            EnsureWheel();
        }

        private void EnsureCanvas()
        {
            if (canvas != null)
                return;

            GameObject canvasObject = new GameObject("Tool Wheel Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void EnsureWheel()
        {
            if (wheelRect != null)
                return;

            GameObject wheelObject = new GameObject("Tool Wheel", typeof(RectTransform));
            wheelObject.transform.SetParent(canvas.transform, false);
            wheelRect = wheelObject.GetComponent<RectTransform>();
            wheelRect.anchorMin = new Vector2(0.5f, 0.5f);
            wheelRect.anchorMax = new Vector2(0.5f, 0.5f);
            wheelRect.pivot = new Vector2(0.5f, 0.5f);
            wheelRect.sizeDelta = new Vector2(WheelSize, WheelSize);

            canvasGroup = wheelObject.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            GameObject backgroundObject = new GameObject("Wheel Backdrop", typeof(RectTransform));
            backgroundObject.transform.SetParent(wheelRect, false);
            Image background = backgroundObject.AddComponent<Image>();
            background.sprite = CreateWheelBackgroundSprite();
            background.raycastTarget = false;
            background.color = new Color(0.035f, 0.028f, 0.044f, 0.86f);
            RectTransform backgroundRect = background.rectTransform;
            backgroundRect.anchorMin = new Vector2(0.5f, 0.5f);
            backgroundRect.anchorMax = new Vector2(0.5f, 0.5f);
            backgroundRect.pivot = new Vector2(0.5f, 0.5f);
            backgroundRect.sizeDelta = new Vector2(WheelSize, WheelSize);
        }

        private void EnsureSlotViews(int count)
        {
            while (slotViews.Count < count)
                slotViews.Add(CreateSlot(slotViews.Count));
        }

        private WheelSlotView CreateSlot(int index)
        {
            GameObject slotObject = new GameObject($"Wheel Slot {index:00}", typeof(RectTransform));
            slotObject.transform.SetParent(wheelRect, false);
            RectTransform slotRect = slotObject.GetComponent<RectTransform>();
            slotRect.anchorMin = new Vector2(0.5f, 0.5f);
            slotRect.anchorMax = new Vector2(0.5f, 0.5f);
            slotRect.pivot = new Vector2(0.5f, 0.5f);
            slotRect.sizeDelta = new Vector2(SlotSize, SlotSize);

            Image background = slotObject.AddComponent<Image>();
            background.sprite = slotSprite;
            background.type = Image.Type.Simple;
            background.preserveAspect = true;

            Outline outline = slotObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, -3f);
            outline.enabled = false;

            GameObject iconObject = new GameObject("Icon", typeof(RectTransform));
            iconObject.transform.SetParent(slotObject.transform, false);
            Image icon = iconObject.AddComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(IconSize, IconSize);

            GameObject countObject = new GameObject("Count", typeof(RectTransform));
            countObject.transform.SetParent(slotObject.transform, false);
            Text count = countObject.AddComponent<Text>();
            count.raycastTarget = false;
            count.alignment = TextAnchor.LowerRight;
            count.color = Color.white;
            count.fontSize = 12;
            count.font = font != null ? font : GetFallbackFont();
            Outline countOutline = countObject.AddComponent<Outline>();
            countOutline.effectColor = Color.black;
            countOutline.effectDistance = new Vector2(1.5f, -1.5f);
            RectTransform countRect = count.rectTransform;
            countRect.anchorMin = new Vector2(1f, 0f);
            countRect.anchorMax = new Vector2(1f, 0f);
            countRect.pivot = new Vector2(1f, 0f);
            countRect.anchoredPosition = new Vector2(-5f, 4f);
            countRect.sizeDelta = new Vector2(28f, 18f);

            return new WheelSlotView(slotRect, background, icon, count, outline);
        }

        private void PositionSlots(int slotCount)
        {
            if (slotCount <= 0)
                return;

            float segmentSize = 360f / slotCount;
            for (int i = 0; i < slotViews.Count; i++)
            {
                float angle = (90f - i * segmentSize) * Mathf.Deg2Rad;
                slotViews[i].Root.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * WheelRadius;
            }
        }

        private void ApplyVisibilityImmediate(bool show)
        {
            visible = show;
            animatedAlpha = show ? 1f : 0f;
            animatedScale = show ? 1f : 0.72f;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = animatedAlpha;
                canvasGroup.blocksRaycasts = show;
                canvasGroup.interactable = show;
            }

            if (wheelRect != null)
                wheelRect.localScale = new Vector3(animatedScale, animatedScale, 1f);
        }

        private void Subscribe()
        {
            if (subscribed)
                return;

            if (inventory != null)
                inventory.Changed += Refresh;

            if (toolLoadout != null)
            {
                toolLoadout.SelectionChanged += OnSelectionChanged;
                toolLoadout.WheelVisibilityChanged += OnWheelVisibilityChanged;
                toolLoadout.WheelPreviewChanged += OnWheelPreviewChanged;
            }

            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
                return;

            if (inventory != null)
                inventory.Changed -= Refresh;

            if (toolLoadout != null)
            {
                toolLoadout.SelectionChanged -= OnSelectionChanged;
                toolLoadout.WheelVisibilityChanged -= OnWheelVisibilityChanged;
                toolLoadout.WheelPreviewChanged -= OnWheelPreviewChanged;
            }

            subscribed = false;
        }

        private void OnSelectionChanged(int slotIndex)
        {
            Refresh();
        }

        private void OnWheelPreviewChanged(int slotIndex)
        {
            Refresh();
        }

        private void OnWheelVisibilityChanged(bool isVisible)
        {
            visible = isVisible;
            Refresh();
        }

        private void ResolveReferences()
        {
            if (inventory == null)
                inventory = Inventory.PlayerInventoryOrNull;

            if (toolLoadout == null)
                toolLoadout = PlayerToolLoadout.PlayerLoadoutOrNull;
        }

        private static Sprite CreateWheelBackgroundSprite()
        {
            const int size = 128;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color clear = new(1f, 1f, 1f, 0f);
            Color solid = Color.white;
            Vector2 center = new((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.48f;
            float softEdge = size * 0.08f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01((radius - distance) / softEdge);
                    texture.SetPixel(x, y, alpha > 0f ? new Color(solid.r, solid.g, solid.b, alpha) : clear);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Font GetFallbackFont()
        {
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fallback != null ? fallback : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private sealed class WheelSlotView
        {
            private readonly Image background;
            private readonly Image icon;
            private readonly Text count;
            private readonly Outline outline;

            public WheelSlotView(RectTransform root, Image background, Image icon, Text count, Outline outline)
            {
                Root = root;
                this.background = background;
                this.icon = icon;
                this.count = count;
                this.outline = outline;
            }

            public RectTransform Root { get; }

            public void Set(ItemStack stack, Sprite slotSprite, bool isSelected, bool isPreviewed)
            {
                bool isEmpty = stack == null || stack.IsEmpty;

                if (background != null)
                {
                    background.sprite = slotSprite;
                    background.color = isEmpty ? new Color(1f, 1f, 1f, 0.48f) : Color.white;
                }

                if (icon != null)
                {
                    icon.enabled = !isEmpty && stack.Item.Icon != null;
                    icon.sprite = !isEmpty ? stack.Item.Icon : null;
                    icon.color = Color.white;
                }

                if (count != null)
                {
                    bool showCount = !isEmpty && stack.Amount > 1;
                    count.enabled = showCount;
                    count.text = showCount ? stack.Amount.ToString() : string.Empty;
                }

                if (outline != null)
                {
                    outline.enabled = isSelected || isPreviewed;
                    outline.effectColor = isPreviewed
                        ? new Color(1f, 0.9f, 0.22f, 1f)
                        : new Color(0.48f, 0.82f, 1f, 0.8f);
                }

                if (Root != null)
                    Root.localScale = isPreviewed ? new Vector3(1.22f, 1.22f, 1f) : isSelected ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one;
            }
        }
    }
}
