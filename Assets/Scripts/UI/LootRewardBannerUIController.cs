using System.Collections;
using System.Collections.Generic;
using MyProject.Items;
using MyProject.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    [DisallowMultipleComponent]
    public sealed class LootRewardBannerUIController : MonoBehaviour
    {
        [SerializeField] private Sprite slotSprite;
        [SerializeField] private Font font;
        [SerializeField, Min(0.5f)] private float visibleDuration = 2.4f;
        [SerializeField, Min(0f)] private float fadeStagger = 0.28f;

        private readonly List<BannerView> activeBanners = new();
        private Canvas canvas;
        private RectTransform stackRect;
        private QuestManager subscribedManager;
        private float nextFadeOutTime;

        private const int CanvasSortingOrder = 130;
        private const float BannerWidth = 366f;
        private const float BannerHeight = 58f;
        private const float BannerSpacing = 7f;

        private void Awake()
        {
            EnsureBuilt();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            float speed = Time.unscaledDeltaTime * 14f;
            for (int i = 0; i < activeBanners.Count; i++)
            {
                BannerView banner = activeBanners[i];
                if (banner == null || banner.Rect == null)
                    continue;

                Vector2 position = banner.Rect.anchoredPosition;
                position.y = Mathf.Lerp(position.y, banner.TargetY, speed);
                banner.Rect.anchoredPosition = position;
            }
        }

        public void Configure(Sprite rewardSlotSprite, Font uiFont)
        {
            Unsubscribe();
            slotSprite = rewardSlotSprite;
            font = uiFont;
            EnsureBuilt();
            Subscribe();
        }

        public void ShowReward(ItemDefinition item, int amount)
        {
            if (item == null || amount <= 0)
                return;

            EnsureBuilt();
            BannerView banner = CreateBanner(item, amount);
            activeBanners.Add(banner);
            ReflowBanners();

            float retireAt = Mathf.Max(Time.unscaledTime + visibleDuration, nextFadeOutTime + fadeStagger);
            nextFadeOutTime = retireAt;
            StartCoroutine(AnimateBanner(banner, retireAt));
        }

        private IEnumerator AnimateBanner(BannerView banner, float retireAt)
        {
            float introDuration = 0.42f;
            for (float elapsed = 0f; elapsed < introDuration; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.Clamp01(elapsed / introDuration);
                banner.Group.alpha = EaseOutCubic(t);
                banner.Rect.localScale = GetPopScale(t);
                banner.Shine.anchoredPosition = new Vector2(Mathf.Lerp(-BannerWidth * 0.55f, BannerWidth * 0.55f, EaseOutCubic(t)), 0f);
                yield return null;
            }

            banner.Group.alpha = 1f;
            banner.Rect.localScale = Vector3.one;

            while (Time.unscaledTime < retireAt)
                yield return null;

            float fadeDuration = 0.36f;
            for (float elapsed = 0f; elapsed < fadeDuration; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.Clamp01(elapsed / fadeDuration);
                banner.Group.alpha = 1f - EaseInCubic(t);
                banner.Rect.localScale = Vector3.Lerp(Vector3.one, new Vector3(0.96f, 1.08f, 1f), t);
                yield return null;
            }

            activeBanners.Remove(banner);
            if (banner.Rect != null)
                Destroy(banner.Rect.gameObject);

            ReflowBanners();
        }

        private BannerView CreateBanner(ItemDefinition item, int amount)
        {
            GameObject bannerObject = new($"Reward Banner - {item.DisplayName}", typeof(RectTransform));
            bannerObject.transform.SetParent(stackRect, false);
            RectTransform rect = bannerObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(BannerWidth, BannerHeight);
            rect.anchoredPosition = new Vector2(0f, BannerHeight);
            rect.localScale = new Vector3(0.58f, 1.28f, 1f);

            Image background = bannerObject.AddComponent<Image>();
            background.color = new Color(0.035f, 0.026f, 0.045f, 0.94f);
            bannerObject.AddComponent<RectMask2D>();

            Outline outline = bannerObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.96f, 0.74f, 0.2f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            CanvasGroup group = bannerObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            GameObject shineObject = new GameObject("Shine", typeof(RectTransform));
            shineObject.transform.SetParent(rect, false);
            Image shineImage = shineObject.AddComponent<Image>();
            shineImage.raycastTarget = false;
            shineImage.color = new Color(1f, 0.96f, 0.66f, 0.28f);
            RectTransform shineRect = shineImage.rectTransform;
            shineRect.anchorMin = new Vector2(0.5f, 0.5f);
            shineRect.anchorMax = new Vector2(0.5f, 0.5f);
            shineRect.pivot = new Vector2(0.5f, 0.5f);
            shineRect.sizeDelta = new Vector2(38f, BannerHeight * 2.1f);
            shineRect.localEulerAngles = new Vector3(0f, 0f, -18f);
            shineRect.anchoredPosition = new Vector2(-BannerWidth * 0.55f, 0f);

            GameObject slotObject = new GameObject("Reward Slot", typeof(RectTransform));
            slotObject.transform.SetParent(rect, false);
            Image slotBackground = slotObject.AddComponent<Image>();
            slotBackground.sprite = slotSprite;
            slotBackground.preserveAspect = true;
            RectTransform slotRect = slotBackground.rectTransform;
            slotRect.anchorMin = new Vector2(0f, 0.5f);
            slotRect.anchorMax = new Vector2(0f, 0.5f);
            slotRect.pivot = new Vector2(0.5f, 0.5f);
            slotRect.anchoredPosition = new Vector2(34f, 0f);
            slotRect.sizeDelta = new Vector2(44f, 44f);

            GameObject iconObject = new GameObject("Reward Icon", typeof(RectTransform));
            iconObject.transform.SetParent(slotRect, false);
            Image icon = iconObject.AddComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            icon.sprite = item.Icon;
            icon.enabled = item.Icon != null;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(29f, 29f);

            Text receivedText = CreateText("Received", rect, 12, new Color(0.88f, 0.78f, 0.55f, 1f), TextAnchor.LowerLeft);
            RectTransform receivedRect = receivedText.rectTransform;
            receivedRect.anchorMin = new Vector2(0f, 0f);
            receivedRect.anchorMax = new Vector2(1f, 0f);
            receivedRect.pivot = new Vector2(0f, 0f);
            receivedRect.offsetMin = new Vector2(74f, 30f);
            receivedRect.offsetMax = new Vector2(-18f, 52f);
            receivedText.text = "Received";

            Text itemText = CreateText("Reward Name", rect, 21, new Color(1f, 0.86f, 0.28f, 1f), TextAnchor.UpperLeft);
            RectTransform itemRect = itemText.rectTransform;
            itemRect.anchorMin = new Vector2(0f, 0f);
            itemRect.anchorMax = new Vector2(1f, 1f);
            itemRect.offsetMin = new Vector2(74f, 8f);
            itemRect.offsetMax = new Vector2(-18f, -18f);
            itemText.text = amount > 1 ? $"{item.DisplayName} x{amount}" : item.DisplayName;

            return new BannerView(rect, group, shineRect);
        }

        private Text CreateText(string name, RectTransform parent, int size, Color color, TextAnchor alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.AddComponent<Text>();
            text.raycastTarget = false;
            text.font = font != null ? font : GetFallbackFont();
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            Outline outline = textObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            return text;
        }

        private void ReflowBanners()
        {
            for (int i = 0; i < activeBanners.Count; i++)
                activeBanners[i].TargetY = -i * (BannerHeight + BannerSpacing);
        }

        private void EnsureBuilt()
        {
            EnsureCanvas();
            EnsureStack();
        }

        private void EnsureCanvas()
        {
            if (canvas != null)
                return;

            GameObject canvasObject = new GameObject("Loot Reward Banner Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void EnsureStack()
        {
            if (stackRect != null)
                return;

            GameObject stackObject = new GameObject("Reward Banner Stack", typeof(RectTransform));
            stackObject.transform.SetParent(canvas.transform, false);
            stackRect = stackObject.GetComponent<RectTransform>();
            stackRect.anchorMin = new Vector2(0.5f, 1f);
            stackRect.anchorMax = new Vector2(0.5f, 1f);
            stackRect.pivot = new Vector2(0.5f, 1f);
            stackRect.anchoredPosition = new Vector2(0f, -82f);
            stackRect.sizeDelta = new Vector2(BannerWidth, BannerHeight);
        }

        private void Subscribe()
        {
            if (subscribedManager != null)
                return;

            subscribedManager = QuestManager.Instance;
            subscribedManager.RewardGranted += ShowReward;
        }

        private void Unsubscribe()
        {
            if (subscribedManager == null)
                return;

            subscribedManager.RewardGranted -= ShowReward;
            subscribedManager = null;
        }

        private static Vector3 GetPopScale(float t)
        {
            if (t < 0.45f)
            {
                float local = EaseOutCubic(t / 0.45f);
                return Vector3.Lerp(new Vector3(0.58f, 1.28f, 1f), new Vector3(1.18f, 0.86f, 1f), local);
            }

            if (t < 0.72f)
            {
                float local = EaseOutCubic((t - 0.45f) / 0.27f);
                return Vector3.Lerp(new Vector3(1.18f, 0.86f, 1f), new Vector3(0.94f, 1.08f, 1f), local);
            }

            return Vector3.Lerp(new Vector3(0.94f, 1.08f, 1f), Vector3.one, EaseOutCubic((t - 0.72f) / 0.28f));
        }

        private static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - Mathf.Pow(1f - t, 3f);
        }

        private static float EaseInCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }

        private static Font GetFallbackFont()
        {
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fallback != null ? fallback : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private sealed class BannerView
        {
            public BannerView(RectTransform rect, CanvasGroup group, RectTransform shine)
            {
                Rect = rect;
                Group = group;
                Shine = shine;
            }

            public RectTransform Rect { get; }
            public CanvasGroup Group { get; }
            public RectTransform Shine { get; }
            public float TargetY { get; set; }
        }
    }
}
