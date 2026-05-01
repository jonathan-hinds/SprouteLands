using System;
using System.Collections.Generic;
using MyProject.Audio;
using MyProject.Crafting;
using MyProject.Items;
using MyProject.Player;
using MyProject.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MyProject.UI
{
    [DisallowMultipleComponent]
    public sealed class CraftingUIController : MonoBehaviour
    {
        [Header("Crafting")]
        [SerializeField] private Inventory inventory;
        [SerializeField] private TopDownPlayerController playerController;
        [SerializeField] private WorldBuildPlacementController worldPlacementController;
        [SerializeField] private CraftingRecipeDefinition[] recipes = Array.Empty<CraftingRecipeDefinition>();

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string toggleActionName = "Crafting";

        [Header("Sprites")]
        [SerializeField] private Sprite panelBackgroundSprite;
        [SerializeField] private Sprite outputSlotSprite;
        [SerializeField] private Sprite availableRequirementSlotSprite;
        [SerializeField] private Sprite missingRequirementSlotSprite;
        [SerializeField] private Font font;

        [Header("Layout")]
        [SerializeField, Min(26f)] private float requirementSlotSize = 36f;

        private readonly List<CraftingRecipeRowView> rowViews = new();

        private InputActionMap actionMap;
        private InputAction toggleAction;
        private bool enabledActionMap;
        private bool isOpen;
        private bool lockedPlayerForCrafting;
        private CraftingRecipeType selectedType = CraftingRecipeType.Item;

        private Canvas canvas;
        private CanvasGroup panelGroup;
        private RectTransform panelRect;
        private RectTransform contentRect;
        private Text itemTabText;
        private Text worldTabText;
        private Image itemTabImage;
        private Image worldTabImage;
        private Text emptyText;

        private const int CanvasSortingOrder = 90;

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
            SetOpen(false);
        }

        private void Update()
        {
            if (WasTogglePressedThisFrame())
                Toggle();
        }

        public void Configure(
            Inventory targetInventory,
            TopDownPlayerController targetPlayer,
            WorldBuildPlacementController targetPlacementController,
            InputActionAsset actions,
            string mapName,
            string actionName,
            Sprite panelSprite,
            Sprite outputSlot,
            Sprite availableRequirementSlot,
            Sprite missingRequirementSlot,
            Font uiFont,
            CraftingRecipeDefinition[] craftingRecipes)
        {
            if (inventory != null)
                inventory.Changed -= Refresh;

            inventory = targetInventory;
            playerController = targetPlayer;
            worldPlacementController = targetPlacementController;
            inputActions = actions;
            actionMapName = string.IsNullOrWhiteSpace(mapName) ? "Player" : mapName.Trim();
            toggleActionName = string.IsNullOrWhiteSpace(actionName) ? "Crafting" : actionName.Trim();
            panelBackgroundSprite = panelSprite;
            outputSlotSprite = outputSlot;
            availableRequirementSlotSprite = availableRequirementSlot;
            missingRequirementSlotSprite = missingRequirementSlot;
            font = uiFont;
            recipes = craftingRecipes ?? Array.Empty<CraftingRecipeDefinition>();

            ResolveInputAction();
            EnsureBuilt();

            if (inventory != null)
                inventory.Changed += Refresh;

            Refresh();
            SetOpen(false);
        }

        public void HandleRecipeActivated(CraftingRecipeDefinition recipe)
        {
            if (recipe == null || inventory == null)
                return;

            if (recipe.RecipeType == CraftingRecipeType.Item)
            {
                if (recipe.TryCraftItem(inventory))
                    GameAudio.PlaySelection();

                Refresh();
                return;
            }

            if (worldPlacementController == null || !recipe.CanCraft(inventory, 1))
                return;

            SetOpen(false);
            worldPlacementController.BeginPlacement(recipe);
        }

        public void PlaySelectionFeedback()
        {
            GameAudio.PlaySelection();
        }

        private void Toggle()
        {
            if (!isOpen)
            {
                DialogueUIController dialogueUi = DialogueUIController.Instance;
                if (dialogueUi != null && dialogueUi.IsConversationActive)
                    return;

                if (worldPlacementController != null && worldPlacementController.IsPlacing)
                    return;
            }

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

            if (isOpen)
            {
                Refresh();
                FocusFirstRecipe();
            }
            else
            {
                ClearRecipeFocus();
            }

            UpdatePlayerLock();
        }

        private void SetSelectedType(CraftingRecipeType type)
        {
            if (selectedType == type)
                return;

            selectedType = type;
            Refresh();
            FocusFirstRecipe();
        }

        private void UpdatePlayerLock()
        {
            if (playerController == null)
                return;

            if (isOpen)
            {
                if (!playerController.IsMovementLocked)
                {
                    playerController.SetMovementLocked(true);
                    lockedPlayerForCrafting = true;
                }

                return;
            }

            if (lockedPlayerForCrafting)
            {
                playerController.SetMovementLocked(false);
                lockedPlayerForCrafting = false;
            }
        }

        private void Refresh()
        {
            if (contentRect == null)
                return;

            ApplyTabState();

            int visibleIndex = 0;
            for (int i = 0; i < recipes.Length; i++)
            {
                CraftingRecipeDefinition recipe = recipes[i];
                if (recipe == null || recipe.RecipeType != selectedType)
                    continue;

                CraftingRecipeRowView row = GetOrCreateRow(visibleIndex);
                row.gameObject.SetActive(true);
                row.Configure(
                    this,
                    recipe,
                    inventory,
                    outputSlotSprite,
                    availableRequirementSlotSprite,
                    missingRequirementSlotSprite,
                    font,
                    requirementSlotSize);
                visibleIndex++;
            }

            for (int i = visibleIndex; i < rowViews.Count; i++)
                rowViews[i].gameObject.SetActive(false);

            if (emptyText != null)
                emptyText.gameObject.SetActive(visibleIndex == 0);
        }

        private CraftingRecipeRowView GetOrCreateRow(int index)
        {
            while (rowViews.Count <= index)
            {
                GameObject rowObject = new($"Recipe {rowViews.Count:00}", typeof(RectTransform));
                rowObject.transform.SetParent(contentRect, false);
                rowViews.Add(rowObject.AddComponent<CraftingRecipeRowView>());
            }

            return rowViews[index];
        }

        private void EnsureBuilt()
        {
            EnsureEventSystem();
            EnsureCanvas();
            EnsurePanel();
            ApplySprites();
        }

        private void EnsureCanvas()
        {
            if (canvas != null)
                return;

            GameObject canvasObject = new("Crafting Canvas", typeof(RectTransform));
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

            GameObject panelObject = new("Crafting Panel", typeof(RectTransform));
            panelObject.transform.SetParent(canvas.transform, false);
            panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(680f, 430f);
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
            title.text = "Crafting";

            CreateTabs(panelRect);
            CreateRecipeList(panelRect);
        }

        private void CreateTabs(RectTransform parent)
        {
            GameObject tabsObject = new("Tabs", typeof(RectTransform));
            tabsObject.transform.SetParent(parent, false);
            RectTransform tabsRect = tabsObject.GetComponent<RectTransform>();
            tabsRect.anchorMin = new Vector2(0f, 1f);
            tabsRect.anchorMax = new Vector2(1f, 1f);
            tabsRect.pivot = new Vector2(0.5f, 1f);
            tabsRect.anchoredPosition = new Vector2(0f, -50f);
            tabsRect.sizeDelta = new Vector2(-52f, 36f);

            HorizontalLayoutGroup tabsGroup = tabsObject.AddComponent<HorizontalLayoutGroup>();
            tabsGroup.spacing = 8f;
            tabsGroup.childControlWidth = false;
            tabsGroup.childControlHeight = true;
            tabsGroup.childForceExpandWidth = false;
            tabsGroup.childForceExpandHeight = true;
            tabsGroup.childAlignment = TextAnchor.MiddleLeft;

            CreateTabButton(tabsRect, "Items", CraftingRecipeType.Item, out itemTabImage, out itemTabText);
            CreateTabButton(tabsRect, "World", CraftingRecipeType.World, out worldTabImage, out worldTabText);
        }

        private void CreateTabButton(RectTransform parent, string label, CraftingRecipeType type, out Image image, out Text text)
        {
            GameObject tabObject = new($"{label} Tab", typeof(RectTransform));
            tabObject.transform.SetParent(parent, false);

            LayoutElement layout = tabObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 112f;
            layout.preferredHeight = 34f;

            image = tabObject.AddComponent<Image>();
            image.color = new Color(0.08f, 0.06f, 0.04f, 0.78f);

            Button button = tabObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(() => SetSelectedType(type));

            text = CreateText("Label", tabObject.transform as RectTransform, TextAnchor.MiddleCenter, 16, Color.white);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            text.text = label;
        }

        private void CreateRecipeList(RectTransform parent)
        {
            GameObject scrollObject = new("Recipe Scroll", typeof(RectTransform));
            scrollObject.transform.SetParent(parent, false);
            RectTransform scrollRectTransform = scrollObject.GetComponent<RectTransform>();
            scrollRectTransform.anchorMin = Vector2.zero;
            scrollRectTransform.anchorMax = Vector2.one;
            scrollRectTransform.offsetMin = new Vector2(54f, 34f);
            scrollRectTransform.offsetMax = new Vector2(-54f, -96f);

            ScrollRect scrollRect = scrollObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 18f;

            GameObject viewportObject = new("Viewport", typeof(RectTransform));
            viewportObject.transform.SetParent(scrollObject.transform, false);
            RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportObject.AddComponent<RectMask2D>();
            scrollRect.viewport = viewportRect;

            GameObject contentObject = new("Recipes", typeof(RectTransform));
            contentObject.transform.SetParent(viewportObject.transform, false);
            contentRect = contentObject.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            VerticalLayoutGroup listGroup = contentObject.AddComponent<VerticalLayoutGroup>();
            listGroup.spacing = 8f;
            listGroup.padding = new RectOffset(0, 0, 0, 0);
            listGroup.childControlWidth = true;
            listGroup.childControlHeight = false;
            listGroup.childForceExpandWidth = true;
            listGroup.childForceExpandHeight = false;

            ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = contentRect;

            emptyText = CreateText("Empty", contentRect, TextAnchor.MiddleCenter, 17, new Color(1f, 0.9f, 0.62f, 0.7f));
            emptyText.text = "No recipes";
            LayoutElement emptyLayout = emptyText.gameObject.AddComponent<LayoutElement>();
            emptyLayout.preferredHeight = 80f;
        }

        private void ApplyTabState()
        {
            ApplyTab(itemTabImage, itemTabText, selectedType == CraftingRecipeType.Item);
            ApplyTab(worldTabImage, worldTabText, selectedType == CraftingRecipeType.World);
        }

        private void ApplyTab(Image image, Text text, bool selected)
        {
            if (image != null)
                image.color = selected ? new Color(0.48f, 0.28f, 0.12f, 0.92f) : new Color(0.08f, 0.06f, 0.04f, 0.78f);

            if (text != null)
                text.color = selected ? new Color(1f, 0.92f, 0.58f, 1f) : new Color(0.82f, 0.78f, 0.7f, 1f);
        }

        private Text CreateText(string name, RectTransform parent, TextAnchor alignment, int size, Color color)
        {
            GameObject textObject = new(name, typeof(RectTransform));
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

        private void FocusFirstRecipe()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return;

            for (int i = 0; i < rowViews.Count; i++)
            {
                if (rowViews[i] == null || !rowViews[i].gameObject.activeInHierarchy)
                    continue;

                eventSystem.SetSelectedGameObject(rowViews[i].gameObject);
                return;
            }
        }

        private void ClearRecipeFocus()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null || eventSystem.currentSelectedGameObject == null)
                return;

            if (eventSystem.currentSelectedGameObject.GetComponent<CraftingRecipeRowView>() != null)
                eventSystem.SetSelectedGameObject(null);
        }

        private void ApplySprites()
        {
            if (panelRect != null && panelRect.TryGetComponent(out Image panelImage))
                panelImage.sprite = panelBackgroundSprite;
        }

        private void ResolveReferences()
        {
            if (inventory == null)
                inventory = Inventory.PlayerInventoryOrNull;

            if (playerController == null)
                playerController = FindFirstObjectByType<TopDownPlayerController>();

            if (worldPlacementController == null)
                worldPlacementController = FindFirstObjectByType<WorldBuildPlacementController>();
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
            if (keyboard != null && keyboard.cKey.wasPressedThisFrame)
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.selectButton.wasPressedThisFrame;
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

            GameObject eventSystemObject = new("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }
    }
}
