using MyProject.Items;
using MyProject.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MyProject.UI
{
    public sealed class InventorySlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private Text countText;
        [SerializeField] private Outline outline;

        private InventoryUIController controller;
        private ItemStack stack;
        private int slotIndex;

        public void Configure(InventoryUIController owner, int index, Image background, Image icon, Text count, Outline slotOutline)
        {
            controller = owner;
            slotIndex = index;
            backgroundImage = background;
            iconImage = icon;
            countText = count;
            outline = slotOutline;
        }

        public void SetStack(ItemStack newStack, Sprite emptySprite, Sprite filledSprite)
        {
            stack = newStack;
            bool isEmpty = stack == null || stack.IsEmpty;

            if (backgroundImage != null)
                backgroundImage.sprite = isEmpty ? emptySprite : filledSprite;

            if (iconImage != null)
            {
                iconImage.enabled = !isEmpty && stack.Item.Icon != null;
                iconImage.sprite = !isEmpty ? stack.Item.Icon : null;
            }

            if (countText != null)
            {
                bool showCount = !isEmpty && stack.Amount > 1;
                countText.enabled = showCount;
                countText.text = showCount ? stack.Amount.ToString() : string.Empty;
            }
        }

        public void SetSlotState(bool isToolSlot, bool isMoveSelected)
        {
            if (outline == null)
                return;

            outline.enabled = isToolSlot || isMoveSelected;
            outline.effectColor = isMoveSelected
                ? new Color(1f, 0.94f, 0.42f, 1f)
                : new Color(0.42f, 0.78f, 1f, 0.55f);
            outline.effectDistance = isMoveSelected ? new Vector2(3f, -3f) : new Vector2(1.5f, -1.5f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            GameAudio.PlaySelection();
            ShowTooltip(eventData.position);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (controller != null)
                controller.HideTooltip();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (controller != null)
                controller.HandleSlotActivated(slotIndex);
        }

        public void OnSelect(BaseEventData eventData)
        {
            GameAudio.PlaySelection();
            ShowTooltip(GetScreenCenter());
        }

        public void OnDeselect(BaseEventData eventData)
        {
            if (controller != null)
                controller.HideTooltip();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (controller != null)
                controller.HandleSlotActivated(slotIndex);
        }

        private void ShowTooltip(Vector2 screenPosition)
        {
            if (controller != null && stack != null && !stack.IsEmpty)
            {
                controller.ShowTooltip(stack.Item, screenPosition);
                return;
            }

            if (controller != null)
                controller.HideTooltip();
        }

        private Vector2 GetScreenCenter()
        {
            RectTransform rectTransform = transform as RectTransform;
            if (rectTransform == null)
                return Vector2.zero;

            return RectTransformUtility.WorldToScreenPoint(null, rectTransform.position);
        }
    }
}
