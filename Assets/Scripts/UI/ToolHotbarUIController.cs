using System.Collections.Generic;
using MyProject.Items;
using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    [DisallowMultipleComponent]
    public sealed class ToolHotbarUIController : MonoBehaviour
    {
        [SerializeField] private Inventory inventory;
        [SerializeField] private PlayerToolLoadout toolLoadout;
        [SerializeField] private Sprite slotSprite;
        [SerializeField] private Font font;

        private readonly List<SlotView> slotViews = new();
        private Canvas canvas;
        private RectTransform barRect;
        private bool subscribed;

        private const int CanvasSortingOrder = 70;
        private const float SlotSize = 48f;
        private const float IconSize = 29f;
        private const float SlotSpacing = 4f;

        private void Awake()
        {
            ResolveReferences();
            EnsureBuilt();
            Refresh();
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
        }

        private void Refresh()
        {
            EnsureBuilt();

            int slotCount = toolLoadout != null ? toolLoadout.ToolSlotCount : PlayerToolLoadout.DefaultToolSlotCount;
            EnsureSlotViews(slotCount);

            for (int i = 0; i < slotViews.Count; i++)
            {
                ItemStack stack = GetStack(i);
                bool isSelected = toolLoadout != null && i == toolLoadout.SelectedSlotIndex;
                slotViews[i].Set(stack, slotSprite, isSelected);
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
            EnsureBar();
        }

        private void EnsureCanvas()
        {
            if (canvas != null)
                return;

            GameObject canvasObject = new GameObject("Tool Hotbar Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void EnsureBar()
        {
            if (barRect != null)
                return;

            GameObject barObject = new GameObject("Tool Hotbar", typeof(RectTransform));
            barObject.transform.SetParent(canvas.transform, false);
            barRect = barObject.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 0f);
            barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = new Vector2(0f, 16f);
            barRect.sizeDelta = new Vector2(PlayerToolLoadout.DefaultToolSlotCount * SlotSize + (PlayerToolLoadout.DefaultToolSlotCount - 1) * SlotSpacing, SlotSize);

            HorizontalLayoutGroup layout = barObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.spacing = SlotSpacing;
        }

        private void EnsureSlotViews(int count)
        {
            while (slotViews.Count < count)
                slotViews.Add(CreateSlot(slotViews.Count));
        }

        private SlotView CreateSlot(int index)
        {
            GameObject slotObject = new GameObject($"Tool Slot {index:00}", typeof(RectTransform));
            slotObject.transform.SetParent(barRect, false);
            RectTransform slotRect = slotObject.GetComponent<RectTransform>();
            slotRect.sizeDelta = new Vector2(SlotSize, SlotSize);

            Image background = slotObject.AddComponent<Image>();
            background.sprite = slotSprite;
            background.type = Image.Type.Simple;
            background.preserveAspect = true;

            Outline selectedOutline = slotObject.AddComponent<Outline>();
            selectedOutline.effectColor = new Color(1f, 0.88f, 0.24f, 1f);
            selectedOutline.effectDistance = new Vector2(3f, -3f);
            selectedOutline.enabled = false;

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

            return new SlotView(slotRect, background, icon, count, selectedOutline);
        }

        private void Subscribe()
        {
            if (subscribed)
                return;

            if (inventory != null)
                inventory.Changed += Refresh;

            if (toolLoadout != null)
                toolLoadout.SelectionChanged += OnSelectionChanged;

            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
                return;

            if (inventory != null)
                inventory.Changed -= Refresh;

            if (toolLoadout != null)
                toolLoadout.SelectionChanged -= OnSelectionChanged;

            subscribed = false;
        }

        private void OnSelectionChanged(int slotIndex)
        {
            Refresh();
        }

        private void ResolveReferences()
        {
            if (inventory == null)
                inventory = Inventory.PlayerInventoryOrNull;

            if (toolLoadout == null)
                toolLoadout = PlayerToolLoadout.PlayerLoadoutOrNull;
        }

        private static Font GetFallbackFont()
        {
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fallback != null ? fallback : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private sealed class SlotView
        {
            private readonly Image background;
            private readonly Image icon;
            private readonly Text count;
            private readonly Outline selectedOutline;

            public SlotView(RectTransform root, Image background, Image icon, Text count, Outline selectedOutline)
            {
                Root = root;
                this.background = background;
                this.icon = icon;
                this.count = count;
                this.selectedOutline = selectedOutline;
            }

            public RectTransform Root { get; }

            public void Set(ItemStack stack, Sprite slotSprite, bool isSelected)
            {
                bool isEmpty = stack == null || stack.IsEmpty;

                if (background != null)
                    background.sprite = slotSprite;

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

                if (selectedOutline != null)
                    selectedOutline.enabled = isSelected;

                if (Root != null)
                    Root.localScale = isSelected ? new Vector3(1.12f, 1.12f, 1f) : Vector3.one;
            }
        }
    }
}
