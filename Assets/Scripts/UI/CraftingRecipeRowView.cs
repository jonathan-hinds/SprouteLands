using System.Collections.Generic;
using MyProject.Crafting;
using MyProject.Items;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MyProject.UI
{
    public sealed class CraftingRecipeRowView : MonoBehaviour, IPointerEnterHandler, ISelectHandler, ISubmitHandler
    {
        private sealed class RequirementSlot
        {
            public GameObject Root;
            public Image Background;
            public Image Icon;
            public Text Count;
            public Text Plus;
        }

        private readonly List<RequirementSlot> requirementSlots = new();

        private CraftingUIController controller;
        private CraftingRecipeDefinition recipe;
        private Button button;
        private CanvasGroup canvasGroup;
        private Image rowBackground;
        private Image outputBackground;
        private Image outputIcon;
        private Text outputCount;
        private Text nameText;
        private RectTransform requirementsRoot;
        private Font font;
        private float slotSize = 48f;

        public void Configure(
            CraftingUIController owner,
            CraftingRecipeDefinition definition,
            Inventory inventory,
            Sprite outputSlotSprite,
            Sprite availableRequirementSprite,
            Sprite missingRequirementSprite,
            Font uiFont,
            float requirementSlotSize)
        {
            controller = owner;
            recipe = definition;
            font = uiFont;
            slotSize = Mathf.Max(26f, requirementSlotSize);
            EnsureBuilt();

            bool canCraft = recipe != null && recipe.CanCraft(inventory, 1);
            button.interactable = canCraft;
            canvasGroup.alpha = canCraft ? 1f : 0.66f;
            rowBackground.color = canCraft ? new Color(0.08f, 0.06f, 0.04f, 0.72f) : new Color(0.04f, 0.035f, 0.032f, 0.62f);

            ApplyOutput(outputSlotSprite);
            ApplyRequirements(inventory, availableRequirementSprite, missingRequirementSprite);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            controller?.PlaySelectionFeedback();
        }

        public void OnSelect(BaseEventData eventData)
        {
            controller?.PlaySelectionFeedback();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            Activate();
        }

        private void Activate()
        {
            if (recipe != null && button != null && button.interactable)
                controller?.HandleRecipeActivated(recipe);
        }

        private void EnsureBuilt()
        {
            if (button != null)
                return;

            RectTransform rect = GetComponent<RectTransform>();
            if (rect == null)
                rect = gameObject.AddComponent<RectTransform>();

            LayoutElement layout = gameObject.GetComponent<LayoutElement>();
            if (layout == null)
                layout = gameObject.AddComponent<LayoutElement>();

            layout.minHeight = 82f;
            layout.preferredHeight = 82f;

            rowBackground = gameObject.GetComponent<Image>();
            if (rowBackground == null)
                rowBackground = gameObject.AddComponent<Image>();

            rowBackground.color = new Color(0.08f, 0.06f, 0.04f, 0.72f);

            button = gameObject.GetComponent<Button>();
            if (button == null)
                button = gameObject.AddComponent<Button>();

            button.targetGraphic = rowBackground;
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Activate);

            canvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();

            HorizontalLayoutGroup rowLayout = gameObject.GetComponent<HorizontalLayoutGroup>();
            if (rowLayout != null)
                rowLayout.enabled = false;

            CreateOutputSlot(rect);
            CreateDetails(rect);
        }

        private void CreateOutputSlot(RectTransform parent)
        {
            GameObject outputObject = new("Output", typeof(RectTransform));
            outputObject.transform.SetParent(parent, false);
            RectTransform outputRect = outputObject.GetComponent<RectTransform>();
            outputRect.anchorMin = new Vector2(0f, 0.5f);
            outputRect.anchorMax = new Vector2(0f, 0.5f);
            outputRect.pivot = new Vector2(0f, 0.5f);
            outputRect.anchoredPosition = new Vector2(10f, 0f);
            outputRect.sizeDelta = new Vector2(54f, 54f);

            LayoutElement layout = outputObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 54f;
            layout.preferredHeight = 54f;

            outputBackground = outputObject.AddComponent<Image>();
            outputBackground.type = Image.Type.Simple;

            GameObject iconObject = new("Icon", typeof(RectTransform));
            iconObject.transform.SetParent(outputObject.transform, false);
            outputIcon = iconObject.AddComponent<Image>();
            outputIcon.raycastTarget = false;
            outputIcon.preserveAspect = true;

            RectTransform iconRect = outputIcon.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(34f, 34f);

            outputCount = CreateText("Count", outputObject.transform, TextAnchor.LowerRight, 13, Color.white);
            outputCount.raycastTarget = false;
            RectTransform countRect = outputCount.rectTransform;
            countRect.anchorMin = new Vector2(1f, 0f);
            countRect.anchorMax = new Vector2(1f, 0f);
            countRect.pivot = new Vector2(1f, 0f);
            countRect.anchoredPosition = new Vector2(-5f, 4f);
            countRect.sizeDelta = new Vector2(36f, 20f);

            Outline outline = outputCount.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private void CreateDetails(RectTransform parent)
        {
            GameObject detailsObject = new("Details", typeof(RectTransform));
            detailsObject.transform.SetParent(parent, false);
            RectTransform detailsRect = detailsObject.GetComponent<RectTransform>();
            detailsRect.anchorMin = new Vector2(0f, 0f);
            detailsRect.anchorMax = new Vector2(1f, 1f);
            detailsRect.offsetMin = new Vector2(74f, 7f);
            detailsRect.offsetMax = new Vector2(-10f, -7f);

            LayoutElement detailsLayout = detailsObject.AddComponent<LayoutElement>();
            detailsLayout.flexibleWidth = 1f;
            detailsLayout.preferredHeight = 72f;

            VerticalLayoutGroup detailsGroup = detailsObject.GetComponent<VerticalLayoutGroup>();
            if (detailsGroup != null)
                detailsGroup.enabled = false;

            nameText = CreateText("Name", detailsObject.transform, TextAnchor.MiddleLeft, 15, new Color(1f, 0.9f, 0.62f, 1f));
            RectTransform nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0f, 1f);
            nameRect.anchoredPosition = Vector2.zero;
            nameRect.sizeDelta = new Vector2(0f, 20f);
            LayoutElement nameLayout = nameText.gameObject.AddComponent<LayoutElement>();
            nameLayout.preferredHeight = 22f;

            GameObject requirementsObject = new("Requirements", typeof(RectTransform));
            requirementsObject.transform.SetParent(detailsObject.transform, false);
            requirementsRoot = requirementsObject.GetComponent<RectTransform>();
            requirementsRoot.anchorMin = new Vector2(0f, 0f);
            requirementsRoot.anchorMax = new Vector2(1f, 0f);
            requirementsRoot.pivot = new Vector2(0f, 0f);
            requirementsRoot.anchoredPosition = Vector2.zero;
            requirementsRoot.sizeDelta = new Vector2(0f, slotSize);

            HorizontalLayoutGroup requirementsGroup = requirementsObject.AddComponent<HorizontalLayoutGroup>();
            requirementsGroup.spacing = 4f;
            requirementsGroup.childAlignment = TextAnchor.MiddleLeft;
            requirementsGroup.childControlWidth = true;
            requirementsGroup.childControlHeight = true;
            requirementsGroup.childForceExpandWidth = false;
            requirementsGroup.childForceExpandHeight = false;

            LayoutElement requirementLayout = requirementsObject.AddComponent<LayoutElement>();
            requirementLayout.preferredHeight = slotSize;
        }

        private void ApplyOutput(Sprite outputSlotSprite)
        {
            if (recipe == null)
                return;

            if (outputBackground != null)
                outputBackground.sprite = outputSlotSprite;

            if (outputIcon != null)
            {
                outputIcon.sprite = recipe.OutputIcon;
                outputIcon.enabled = recipe.OutputIcon != null;
                outputIcon.color = Color.white;
            }

            if (outputCount != null)
            {
                bool showAmount = recipe.RecipeType == CraftingRecipeType.Item && recipe.ItemOutputAmount > 1;
                outputCount.enabled = showAmount;
                outputCount.text = showAmount ? recipe.ItemOutputAmount.ToString() : string.Empty;
            }

            if (nameText != null)
                nameText.text = recipe.DisplayName;
        }

        private void ApplyRequirements(
            Inventory inventory,
            Sprite availableRequirementSprite,
            Sprite missingRequirementSprite)
        {
            if (recipe == null)
                return;

            int requirementCount = recipe.Requirements.Count;
            EnsureRequirementSlots(requirementCount);

            for (int i = 0; i < requirementSlots.Count; i++)
            {
                RequirementSlot slot = requirementSlots[i];
                bool active = i < requirementCount;
                slot.Root.SetActive(active);
                if (!active)
                    continue;

                CraftingIngredient ingredient = recipe.Requirements[i];
                bool hasIngredient = ingredient != null && ingredient.IsSatisfiedBy(inventory, 1);
                Sprite backgroundSprite = hasIngredient ? availableRequirementSprite : missingRequirementSprite;
                Color iconColor = hasIngredient ? Color.white : new Color(1f, 1f, 1f, 0.42f);

                slot.Background.sprite = backgroundSprite;
                slot.Icon.sprite = ingredient != null && ingredient.Item != null ? ingredient.Item.Icon : null;
                slot.Icon.enabled = slot.Icon.sprite != null;
                slot.Icon.color = iconColor;
                slot.Count.text = ingredient != null && ingredient.IsValid ? ingredient.Amount.ToString() : string.Empty;
                slot.Plus.enabled = i < requirementCount - 1;
            }
        }

        private void EnsureRequirementSlots(int count)
        {
            while (requirementSlots.Count < count)
                requirementSlots.Add(CreateRequirementSlot(requirementSlots.Count));
        }

        private RequirementSlot CreateRequirementSlot(int index)
        {
            GameObject root = new($"Requirement {index:00}", typeof(RectTransform));
            root.transform.SetParent(requirementsRoot, false);

            LayoutElement layout = root.AddComponent<LayoutElement>();
            layout.preferredWidth = slotSize + 14f;
            layout.preferredHeight = slotSize;

            GameObject slotObject = new("Slot", typeof(RectTransform));
            slotObject.transform.SetParent(root.transform, false);

            Image background = slotObject.AddComponent<Image>();
            background.type = Image.Type.Simple;
            RectTransform backgroundRect = background.rectTransform;
            backgroundRect.anchorMin = new Vector2(0f, 0.5f);
            backgroundRect.anchorMax = new Vector2(0f, 0.5f);
            backgroundRect.pivot = new Vector2(0f, 0.5f);
            backgroundRect.sizeDelta = new Vector2(slotSize, slotSize);

            GameObject iconObject = new("Icon", typeof(RectTransform));
            iconObject.transform.SetParent(slotObject.transform, false);
            Image icon = iconObject.AddComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(slotSize * 0.62f, slotSize * 0.62f);

            Text count = CreateText("Count", slotObject.transform, TextAnchor.LowerRight, 13, Color.white);
            RectTransform countRect = count.rectTransform;
            countRect.anchorMin = new Vector2(1f, 0f);
            countRect.anchorMax = new Vector2(1f, 0f);
            countRect.pivot = new Vector2(1f, 0f);
            countRect.anchoredPosition = new Vector2(-5f, 4f);
            countRect.sizeDelta = new Vector2(36f, 20f);

            Outline countOutline = count.gameObject.AddComponent<Outline>();
            countOutline.effectColor = Color.black;
            countOutline.effectDistance = new Vector2(1.5f, -1.5f);

            Text plus = CreateText("Plus", root.transform, TextAnchor.MiddleCenter, 16, new Color(1f, 0.9f, 0.62f, 1f));
            plus.text = "+";
            RectTransform plusRect = plus.rectTransform;
            plusRect.anchorMin = new Vector2(1f, 0.5f);
            plusRect.anchorMax = new Vector2(1f, 0.5f);
            plusRect.pivot = new Vector2(1f, 0.5f);
            plusRect.anchoredPosition = new Vector2(0f, 0f);
            plusRect.sizeDelta = new Vector2(14f, slotSize);

            return new RequirementSlot
            {
                Root = root,
                Background = background,
                Icon = icon,
                Count = count,
                Plus = plus
            };
        }

        private Text CreateText(string name, Transform parent, TextAnchor alignment, int size, Color color)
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

        private static Font GetFallbackFont()
        {
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fallback != null ? fallback : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
