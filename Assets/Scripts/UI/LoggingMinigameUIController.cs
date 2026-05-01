using System;
using MyProject.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MyProject.UI
{
    [DisallowMultipleComponent]
    public sealed class LoggingMinigameUIController : MonoBehaviour
    {
        private const float ConfirmInputGracePeriod = 0.08f;

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string confirmActionName = "Attack";

        private Canvas canvas;
        private RectTransform root;
        private Image barImage;
        private Image markerImage;
        private Texture2D barTexture;
        private Sprite barSprite;
        private InputActionMap actionMap;
        private InputAction confirmAction;
        private bool enabledActionMap;
        private bool running;
        private bool barOnLeft;
        private float elapsed;
        private float distance;
        private float speed;
        private float currentQuality;
        private float inputGraceTimer;
        private LoggingMinigameSettings settings;
        private Action<LoggingMinigameResult> completed;

        public bool IsRunning => running;

        private void Awake()
        {
            EnsureUi();
            ResolveInputAction();
            SetVisible(false);
        }

        private void OnEnable()
        {
            ResolveInputAction();

            if (actionMap != null && !actionMap.enabled)
            {
                actionMap.Enable();
                enabledActionMap = true;
            }
        }

        private void OnDisable()
        {
            if (enabledActionMap && actionMap != null)
                actionMap.Disable();

            enabledActionMap = false;
            running = false;
            SetVisible(false);
        }

        private void Update()
        {
            if (!running || settings == null)
                return;

            elapsed += Time.unscaledDeltaTime;
            inputGraceTimer -= Time.unscaledDeltaTime;
            speed = Mathf.Min(settings.MaxSpeed, speed + settings.Acceleration * Time.unscaledDeltaTime);
            distance += speed * Time.unscaledDeltaTime;
            currentQuality = Mathf.PingPong(distance, 1f);

            SetMarkerPositionForQuality(currentQuality);

            if (inputGraceTimer <= 0f && WasConfirmPressedThisFrame())
            {
                Finish(CalculateQuality(currentQuality));
            }
        }

        public void Configure(InputActionAsset actions, string mapName, string actionName)
        {
            inputActions = actions;
            actionMapName = string.IsNullOrWhiteSpace(mapName) ? "Player" : mapName.Trim();
            confirmActionName = string.IsNullOrWhiteSpace(actionName) ? "Attack" : actionName.Trim();
            ResolveInputAction();
        }

        public bool Begin(LoggingMinigameSettings minigameSettings, Action<LoggingMinigameResult> onCompleted)
        {
            if (running)
                return false;

            settings = minigameSettings ?? new LoggingMinigameSettings();
            completed = onCompleted;
            barOnLeft = UnityEngine.Random.value < 0.5f;
            elapsed = 0f;
            distance = 0f;
            speed = settings.StartSpeed;
            currentQuality = 0f;
            inputGraceTimer = ConfirmInputGracePeriod;

            EnsureUi();
            ResizeUi();
            UpdateSegments();
            SetMarkerPositionForQuality(currentQuality);
            SetVisible(true);
            running = true;
            return true;
        }

        private void Finish(float quality)
        {
            if (!running)
                return;

            running = false;
            SetVisible(false);

            Action<LoggingMinigameResult> callback = completed;
            completed = null;
            callback?.Invoke(new LoggingMinigameResult(Mathf.Clamp01(quality), barOnLeft));
        }

        private float CalculateQuality(float rawQuality)
        {
            return Mathf.Pow(Mathf.Clamp01(rawQuality), settings.QualityExponent);
        }

        private void EnsureUi()
        {
            if (canvas != null)
                return;

            GameObject canvasObject = new("Logging Minigame Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 180;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();

            GameObject rootObject = new("Logging Minigame", typeof(RectTransform));
            rootObject.transform.SetParent(canvasObject.transform, false);
            root = rootObject.GetComponent<RectTransform>();
            root.anchorMin = new Vector2(0.5f, 0f);
            root.anchorMax = new Vector2(0.5f, 0f);
            root.pivot = new Vector2(0.5f, 0.5f);

            GameObject barObject = new("Timing Bar", typeof(RectTransform));
            barObject.transform.SetParent(root, false);
            barImage = barObject.AddComponent<Image>();
            barImage.type = Image.Type.Simple;
            RectTransform barRect = barObject.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 0.5f);
            barRect.anchorMax = new Vector2(0.5f, 0.5f);
            barRect.pivot = new Vector2(0.5f, 0.5f);
            barRect.anchoredPosition = Vector2.zero;
            Outline outline = barObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.72f);
            outline.effectDistance = new Vector2(2f, -2f);

            GameObject markerObject = new("Timing Marker", typeof(RectTransform));
            markerObject.transform.SetParent(barObject.transform, false);
            markerImage = markerObject.AddComponent<Image>();
            markerImage.color = new Color(1f, 0.96f, 0.86f, 1f);
            Outline markerOutline = markerObject.AddComponent<Outline>();
            markerOutline.effectColor = new Color(0f, 0f, 0f, 0.82f);
            markerOutline.effectDistance = new Vector2(1f, -1f);
        }

        private void ResizeUi()
        {
            Vector2 barSize = new(settings.BarWidth, settings.BarHeight);
            root.sizeDelta = barSize;
            root.anchoredPosition = new Vector2(
                barOnLeft ? -settings.HorizontalOffset : settings.HorizontalOffset,
                settings.VerticalOffset);

            RectTransform barRect = (RectTransform)barImage.transform;
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = barSize;

            RectTransform markerRect = (RectTransform)markerImage.transform;
            markerRect.sizeDelta = new Vector2(5f, Mathf.Max(6f, settings.BarHeight - 4f));
            markerRect.anchorMin = new Vector2(0.5f, 0.5f);
            markerRect.anchorMax = new Vector2(0.5f, 0.5f);
            markerRect.pivot = new Vector2(0.5f, 0.5f);
        }

        private void UpdateSegments()
        {
            int width = Mathf.Max(8, Mathf.RoundToInt(settings.BarWidth));
            int height = Mathf.Max(2, Mathf.RoundToInt(settings.BarHeight));

            if (barTexture == null || barTexture.width != width || barTexture.height != height)
            {
                if (barSprite != null)
                    Destroy(barSprite);

                if (barTexture != null)
                    Destroy(barTexture);

                barTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                barSprite = Sprite.Create(barTexture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
                barImage.sprite = barSprite;
            }

            Color gapColor = new(0.08f, 0.06f, 0.05f, 0.95f);
            int segmentCount = settings.SegmentCount;
            int gap = Mathf.RoundToInt(settings.SegmentGap);
            float segmentWidth = width / (float)segmentCount;

            for (int x = 0; x < width; x++)
            {
                int segmentIndex = Mathf.Clamp(Mathf.FloorToInt(x / segmentWidth), 0, segmentCount - 1);
                float segmentStart = segmentIndex * segmentWidth;
                float segmentEnd = (segmentIndex + 1) * segmentWidth;
                bool isGap = gap > 0 && x > segmentStart && x < segmentEnd && (x - segmentStart < gap || segmentEnd - x <= gap);
                int qualityIndex = barOnLeft ? segmentIndex : segmentCount - 1 - segmentIndex;
                Color color = isGap ? gapColor : settings.GetSegmentColor(qualityIndex);

                for (int y = 0; y < height; y++)
                    barTexture.SetPixel(x, y, color);
            }

            barTexture.Apply(false, false);
        }

        private void SetMarkerPositionForQuality(float quality)
        {
            float normalizedPosition = barOnLeft ? quality : 1f - quality;
            SetMarkerPosition(normalizedPosition);
        }

        private void SetMarkerPosition(float normalizedPosition)
        {
            if (markerImage == null || settings == null)
                return;

            RectTransform markerRect = (RectTransform)markerImage.transform;
            float markerHalfWidth = markerRect.sizeDelta.x * 0.5f;
            float halfWidth = settings.BarWidth * 0.5f;
            float minX = -halfWidth + markerHalfWidth;
            float maxX = halfWidth - markerHalfWidth;
            float x = Mathf.Lerp(minX, maxX, Mathf.Clamp01(normalizedPosition));
            markerRect.anchoredPosition = new Vector2(x, 0f);
        }

        private void SetVisible(bool visible)
        {
            if (canvas != null)
                canvas.enabled = visible;
        }

        private bool WasConfirmPressedThisFrame()
        {
            if (confirmAction != null && confirmAction.WasPressedThisFrame())
                return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.fKey.wasPressedThisFrame)
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonWest.wasPressedThisFrame;
        }

        private void ResolveInputAction()
        {
            if (inputActions == null)
                return;

            actionMap = inputActions.FindActionMap(actionMapName, false);
            confirmAction = actionMap != null ? actionMap.FindAction(confirmActionName, false) : null;
        }
    }

    public readonly struct LoggingMinigameResult
    {
        public LoggingMinigameResult(float quality, bool barOnLeft)
        {
            Quality = quality;
            BarOnLeft = barOnLeft;
        }

        public float Quality { get; }
        public bool BarOnLeft { get; }
    }
}
