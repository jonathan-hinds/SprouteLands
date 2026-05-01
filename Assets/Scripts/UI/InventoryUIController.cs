using System.Collections.Generic;
using MyProject.Items;
using MyProject.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MyProject.UI
{
    [DisallowMultipleComponent]
    public sealed class InventoryUIController : MonoBehaviour
    {
        [Header("Inventory")]
        [SerializeField] private Inventory inventory;
        [SerializeField] private TopDownPlayerController playerController;

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string toggleActionName = "Inventory";

        [Header("Sprites")]
        [SerializeField] private Sprite panelBackgroundSprite;
        [SerializeField] private Sprite emptySlotSprite;
        [SerializeField] private Sprite filledSlotSprite;
        [SerializeField] private Font font;

        [Header("Layout")]
        [SerializeField, Min(1)] private int columns = 8;
        [SerializeField, Min(1)] private int visibleRows = 4;
        [SerializeField, Min(0)] private int toolSlotCount = 8;
        [SerializeField, Min(26f)] private float slotSize = 52f;
        [SerializeField, Min(0f)] private float slotSpacing = 6f;
        [SerializeField] private Vector2 panelPadding = new(28f, 28f);

        private readonly List<InventorySlotView> slotViews = new();

        private InputActionMap actionMap;
        private InputAction toggleAction;
        private bool enabledActionMap;
        private bool isOpen;
        private bool lockedPlayerForInventory;
        private bool wasPlayerLockedBeforeOpen;
        private int selectedMoveSlotIndex = -1;

        private Canvas canvas;
        private CanvasGroup panelGroup;
        private RectTransform panelRect;
        private RectTransform contentRect;
        private RectTransform tooltipRect;
        private CanvasGroup tooltipGroup;
        private Text tooltipNameText;
        private Text tooltipDescriptionText;
        private Vector2 lastTooltipScreenPosition;

        private const int CanvasSortingOrder = 80;

        private void Awake()
        {
            ResolveReferences();
            ResolveInputAction();
            EnsureBuilt();
            Refresh();
            SetOpen(false);
        }

        private void OnEnable()
        {
            if (inventory != null)
                inventory.Changed += Refresh;

            ResolveInputAction();
            if (actionMap != null && !actionMap.enabled)
            {
                actionMap.Enable();
                enabledActionMap = true;
            }
        }

        private void OnDisable()
        {
            if (inventory != null)
                inventory.Changed -= Refresh;

            if (enabledActionMap && actionMap != null)
                actionMap.Disable();

            enabledActionMap = false;
        }

        private void Update()
        {
            if (WasTogglePressedThisFrame())
                Toggle();

            if (tooltipGroup != null && tooltipGroup.alpha > 0f)
                PositionTooltip(lastTooltipScreenPosition);
        }

        public void Configure(
            Inventory targetInventory,
            TopDownPlayerController targetPlayer,
            InputActionAsset actions,
            string mapName,
            string actionName,
            Sprite panelSprite,
            Sprite emptySprite,
            Sprite filledSprite,
            Font uiFont,
            int columnCount,
            int rowCount,
            int loadoutSlotCount)
        {
            if (inventory != null)
                inventory.Changed -= Refresh;

            inventory = targetInventory;
            playerController = targetPlayer;
            inputActions = actions;
            actionMapName = string.IsNullOrWhiteSpace(mapName) ? "Player" : mapName.Trim();
            toggleActionName = string.IsNullOrWhiteSpace(actionName) ? "Inventory" : actionName.Trim();
            panelBackgroundSprite = panelSprite;
            emptySlotSprite = emptySprite;
            filledSlotSprite = filledSprite;
            font = uiFont;
            columns = Mathf.Max(1, columnCount);
            visibleRows = Mathf.Max(1, rowCount);
            toolSlotCount = Mathf.Max(0, loadoutSlotCount);

            ResolveInputAction();
            EnsureBuilt();

            if (inventory != null)
                inventory.Changed += Refresh;

            Refresh();
            SetOpen(false);
        }

        public void ShowTooltip(ItemDefinition item, Vector2 screenPosition)
        {
            if (item == null || tooltipGroup == null)
                return;

            lastTooltipScreenPosition = screenPosition;
            tooltipNameText.text = item.DisplayName;
            tooltipDescriptionText.text = item.Description;
            tooltipGroup.alpha = 1f;
            PositionTooltip(screenPosition);
        }

        public void HideTooltip()
        {
            if (tooltipGroup != null)
                tooltipGroup.alpha = 0f;
        }

        public void HandleSlotActivated(int slotIndex)
        {
            if (inventory == null || slotIndex < 0 || slotIndex >= inventory.Capacity)
                return;

            if (selectedMoveSlotIndex < 0)
            {
                if (inventory.IsSlotEmpty(slotIndex))
                    return;

                selectedMoveSlotIndex = slotIndex;
                RefreshSlotStates();
                return;
            }

            int sourceSlotIndex = selectedMoveSlotIndex;
            selectedMoveSlotIndex = -1;

            if (sourceSlotIndex != slotIndex)
                inventory.SwapSlots(sourceSlotIndex, slotIndex);

            Refresh();
        }

        private void Toggle()
        {
            DialogueUIController dialogueUi = DialogueUIController.Instance;
            if (!isOpen && dialogueUi != null && dialogueUi.IsConversationActive)
                return;

            SetOpen(!isOpen);
        }

        private void SetOpen(bool open)
        {
            isOpen = open;

            if (panelGroup != null)
            {
                panelGroup.alpha = isOpen ? 1f : 0f;
                panelGroup.interactable = isOpen;
                panelGroup.blocksRaycasts = isOpen;
            }

            if (!isOpen)
            {
                HideTooltip();
                ClearSlotFocus();
                selectedMoveSlotIndex = -1;
            }
            else
            {
                FocusFirstSlot();
            }

            UpdatePlayerLock();
        }

        private void UpdatePlayerLock()
        {
            if (playerController == null)
                return;

            if (isOpen)
            {
                wasPlayerLockedBeforeOpen = playerController.IsMovementLocked;
                if (!wasPlayerLockedBeforeOpen)
                {
                    playerController.SetMovementLocked(true);
                    lockedPlayerForInventory = true;
                }

                return;
            }

            if (lockedPlayerForInventory)
            {
                playerController.SetMovementLocked(false);
                lockedPlayerForInventory = false;
            }
        }

        private void Refresh()
        {
            if (inventory == null || contentRect == null)
                return;

            EnsureSlotViews(inventory.Capacity);
            IReadOnlyList<ItemStack> slots = inventory.Slots;

            for (int i = 0; i < slotViews.Count; i++)
            {
                ItemStack stack = i < slots.Count ? slots[i] : null;
                slotViews[i].SetStack(stack, emptySlotSprite, filledSlotSprite);
            }

            RefreshSlotStates();
        }

        private void EnsureBuilt()
        {
            EnsureEventSystem();
            EnsureCanvas();
            EnsurePanel();
            EnsureTooltip();
            ApplySprites();
        }

        private void EnsureCanvas()
        {
            if (canvas != null)
                return;

            GameObject canvasObject = new GameObject("Inventory Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();
        }

        private void EnsurePanel()
        {
            if (panelRect != null)
                return;

            GameObject panelObject = new GameObject("Inventory Panel", typeof(RectTransform));
            panelObject.transform.SetParent(canvas.transform, false);
            panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelGroup = panelObject.AddComponent<CanvasGroup>();

            Image panelImage = panelObject.AddComponent<Image>();
            panelImage.sprite = panelBackgroundSprite;
            panelImage.type = Image.Type.Simple;
            panelImage.preserveAspect = false;

            Text title = CreateText("Title", panelRect, TextAnchor.MiddleCenter, 22, new Color(0.98f, 0.92f, 0.68f, 1f));
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -12f);
            titleRect.sizeDelta = new Vector2(0f, 28f);
            title.text = "Inventory";

            GameObject scrollObject = new GameObject("Slot Scroll", typeof(RectTransform));
            scrollObject.transform.SetParent(panelRect, false);
            RectTransform scrollRectTransform = scrollObject.GetComponent<RectTransform>();
            scrollRectTransform.anchorMin = Vector2.zero;
            scrollRectTransform.anchorMax = Vector2.one;
            scrollRectTransform.offsetMin = new Vector2(panelPadding.x, panelPadding.y);
            scrollRectTransform.offsetMax = new Vector2(-panelPadding.x, -52f);

            ScrollRect scrollRect = scrollObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 18f;

            GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform));
            viewportObject.transform.SetParent(scrollObject.transform, false);
            RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportObject.AddComponent<RectMask2D>();
            scrollRect.viewport = viewportRect;

            GameObject contentObject = new GameObject("Slots", typeof(RectTransform));
            contentObject.transform.SetParent(viewportObject.transform, false);
            contentRect = contentObject.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);

            GridLayoutGroup grid = contentObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(slotSize, slotSize);
            grid.spacing = new Vector2(slotSpacing, slotSpacing);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = contentRect;
            ResizePanel();
        }

        private void EnsureTooltip()
        {
            if (tooltipRect != null)
                return;

            GameObject tooltipObject = new GameObject("Item Tooltip", typeof(RectTransform));
            tooltipObject.transform.SetParent(canvas.transform, false);
            tooltipRect = tooltipObject.GetComponent<RectTransform>();
            tooltipRect.pivot = new Vector2(0f, 1f);
            tooltipRect.sizeDelta = new Vector2(260f, 96f);

            Image tooltipImage = tooltipObject.AddComponent<Image>();
            tooltipImage.color = new Color(0.025f, 0.02f, 0.045f, 0.96f);

            Outline border = tooltipObject.AddComponent<Outline>();
            border.effectColor = new Color(0.88f, 0.68f, 0.28f, 1f);
            border.effectDistance = new Vector2(2f, -2f);

            tooltipGroup = tooltipObject.AddComponent<CanvasGroup>();
            tooltipGroup.alpha = 0f;
            tooltipGroup.interactable = false;
            tooltipGroup.blocksRaycasts = false;

            tooltipNameText = CreateText("Name", tooltipRect, TextAnchor.UpperLeft, 18, new Color(1f, 0.82f, 0.28f, 1f));
            RectTransform nameRect = tooltipNameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0.5f, 1f);
            nameRect.offsetMin = new Vector2(14f, -36f);
            nameRect.offsetMax = new Vector2(-14f, -10f);

            tooltipDescriptionText = CreateText("Description", tooltipRect, TextAnchor.UpperLeft, 13, Color.white);
            RectTransform descriptionRect = tooltipDescriptionText.rectTransform;
            descriptionRect.anchorMin = Vector2.zero;
            descriptionRect.anchorMax = Vector2.one;
            descriptionRect.offsetMin = new Vector2(14f, 12f);
            descriptionRect.offsetMax = new Vector2(-14f, -40f);
            tooltipDescriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tooltipDescriptionText.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private void EnsureSlotViews(int count)
        {
            while (slotViews.Count < count)
                CreateSlot(slotViews.Count);

            for (int i = 0; i < slotViews.Count; i++)
                slotViews[i].gameObject.SetActive(i < count);

            ResizePanel();
        }

        private void CreateSlot(int index)
        {
            GameObject slotObject = new GameObject($"Slot {index:00}", typeof(RectTransform));
            slotObject.transform.SetParent(contentRect, false);
            Image background = slotObject.AddComponent<Image>();
            background.sprite = emptySlotSprite;
            background.type = Image.Type.Simple;

            Button button = slotObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;

            GameObject iconObject = new GameObject("Icon", typeof(RectTransform));
            iconObject.transform.SetParent(slotObject.transform, false);
            Image icon = iconObject.AddComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(slotSize * 0.62f, slotSize * 0.62f);

            GameObject countObject = new GameObject("Count", typeof(RectTransform));
            countObject.transform.SetParent(slotObject.transform, false);
            Text count = countObject.AddComponent<Text>();
            count.raycastTarget = false;
            count.alignment = TextAnchor.LowerRight;
            count.color = Color.white;
            count.fontSize = 13;
            count.font = font != null ? font : GetFallbackFont();
            Outline countOutline = countObject.AddComponent<Outline>();
            countOutline.effectColor = Color.black;
            countOutline.effectDistance = new Vector2(1.5f, -1.5f);

            RectTransform countRect = count.rectTransform;
            countRect.anchorMin = new Vector2(1f, 0f);
            countRect.anchorMax = new Vector2(1f, 0f);
            countRect.pivot = new Vector2(1f, 0f);
            countRect.anchoredPosition = new Vector2(-5f, 4f);
            countRect.sizeDelta = new Vector2(32f, 20f);

            Outline outline = slotObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(2f, -2f);

            InventorySlotView view = slotObject.AddComponent<InventorySlotView>();
            view.Configure(this, index, background, icon, count, outline);
            slotViews.Add(view);
        }

        private void RefreshSlotStates()
        {
            for (int i = 0; i < slotViews.Count; i++)
                slotViews[i].SetSlotState(i < toolSlotCount, i == selectedMoveSlotIndex);
        }

        private void FocusFirstSlot()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return;

            for (int i = 0; i < slotViews.Count; i++)
            {
                if (slotViews[i] == null || !slotViews[i].gameObject.activeInHierarchy)
                    continue;

                eventSystem.SetSelectedGameObject(slotViews[i].gameObject);
                return;
            }
        }

        private void ClearSlotFocus()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null || eventSystem.currentSelectedGameObject == null)
                return;

            if (eventSystem.currentSelectedGameObject.GetComponent<InventorySlotView>() != null)
                eventSystem.SetSelectedGameObject(null);
        }

        private Text CreateText(string name, RectTransform parent, TextAnchor alignment, int size, Color color)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.AddComponent<Text>();
            text.raycastTarget = false;
            text.alignment = alignment;
            text.fontSize = size;
            text.color = color;
            text.font = font != null ? font : GetFallbackFont();
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private void ResizePanel()
        {
            if (panelRect == null)
                return;

            float width = panelPadding.x * 2f + columns * slotSize + Mathf.Max(0, columns - 1) * slotSpacing;
            float visibleHeight = visibleRows * slotSize + Mathf.Max(0, visibleRows - 1) * slotSpacing;
            float height = panelPadding.y * 2f + visibleHeight + 56f;
            panelRect.sizeDelta = new Vector2(width, height);
        }

        private void PositionTooltip(Vector2 screenPosition)
        {
            if (tooltipRect == null || canvas == null)
                return;

            Vector2 offset = new Vector2(18f, -18f);
            Vector2 target = screenPosition + offset;
            Vector2 size = tooltipRect.sizeDelta;

            target.x = Mathf.Clamp(target.x, 8f, Screen.width - size.x - 8f);
            target.y = Mathf.Clamp(target.y, size.y + 8f, Screen.height - 8f);
            tooltipRect.position = target;
        }

        private void ApplySprites()
        {
            if (panelRect != null && panelRect.TryGetComponent(out Image panelImage))
                panelImage.sprite = panelBackgroundSprite;

            for (int i = 0; i < slotViews.Count; i++)
            {
                IReadOnlyList<ItemStack> slots = inventory != null ? inventory.Slots : null;
                ItemStack stack = slots != null && i < slots.Count ? slots[i] : null;
                slotViews[i].SetStack(stack, emptySlotSprite, filledSlotSprite);
            }
        }

        private void ResolveReferences()
        {
            if (inventory == null)
                inventory = Inventory.PlayerInventoryOrNull;

            if (playerController == null)
                playerController = FindFirstObjectByType<TopDownPlayerController>();
        }

        private void ResolveInputAction()
        {
            if (inputActions == null)
                return;

            actionMap = inputActions.FindActionMap(actionMapName, false);
            toggleAction = actionMap != null ? actionMap.FindAction(toggleActionName, false) : null;
        }

        private bool WasTogglePressedThisFrame()
        {
            if (toggleAction != null && toggleAction.WasPressedThisFrame())
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.tabKey.wasPressedThisFrame || keyboard.iKey.wasPressedThisFrame))
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && (gamepad.startButton.wasPressedThisFrame || gamepad.selectButton.wasPressedThisFrame);
        }

        private static Font GetFallbackFont()
        {
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fallback != null ? fallback : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
                return;

            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }
    }
}
