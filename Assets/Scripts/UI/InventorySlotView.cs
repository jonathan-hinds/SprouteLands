using MyProject.Items;
using MyProject.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MyProject.UI
{
    public sealed class InventorySlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private Text countText;

        private InventoryUIController controller;
        private ItemStack stack;

        public void Configure(InventoryUIController owner, Image background, Image icon, Text count)
        {
            controller = owner;
            backgroundImage = background;
            iconImage = icon;
            countText = count;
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
                countText.enabled = !isEmpty;
                countText.text = !isEmpty ? stack.Amount.ToString() : string.Empty;
            }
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
