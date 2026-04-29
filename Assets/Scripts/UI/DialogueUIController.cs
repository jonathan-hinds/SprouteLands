using System;
using MyProject.NPC;
using MyProject.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MyProject.UI
{
    [DisallowMultipleComponent]
    public sealed class DialogueUIController : MonoBehaviour
    {
        [Header("Assets")]
        [SerializeField] private Sprite dialogWindowSprite;
        [SerializeField] private Font dialogFont;
        [SerializeField] private Sprite[] defaultPortraitFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] continueIndicatorFrames = Array.Empty<Sprite>();

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string playerActionMapName = "Player";
        [SerializeField] private string advanceActionName = "Interact";
        [SerializeField] private string uiActionMapName = "UI";
        [SerializeField] private string submitActionName = "Submit";

        [Header("Timing")]
        [SerializeField, Min(1f)] private float charactersPerSecond = 38f;
        [SerializeField, Min(0.01f)] private float portraitFramesPerSecond = 12f;
        [SerializeField, Min(0.01f)] private float continueIndicatorFramesPerSecond = 8f;
        [SerializeField, Min(0f)] private float initialInputDelay = 0.18f;
        [SerializeField, Min(0f)] private float inputDebounceTime = 0.08f;

        [Header("Window Animation")]
        [SerializeField, Min(0.01f)] private float openAnimationDuration = 0.38f;
        [SerializeField, Min(0.01f)] private float closeAnimationDuration = 0.32f;
        [SerializeField, Min(1f)] private float openOvershootScale = 1.16f;
        [SerializeField, Range(0.7f, 1f)] private float openCorrectionScale = 0.94f;
        [SerializeField, Min(1f)] private float closeOvershootScale = 1.08f;
        [SerializeField] private ParticleSystem closeDustParticles;
        [SerializeField, Min(1)] private int closeDustBurstCount = 18;

        [Header("Layout")]
        [SerializeField] private Vector2 dialogWindowSize = new(900f, 186f);
        [SerializeField] private Vector2 dialogWindowOffset = new(0f, 72f);
        [SerializeField] private Vector2 portraitSize = new(144f, 144f);
        [SerializeField] private Vector2 portraitOffset = new(48f, 20f);
        [SerializeField] private Vector2 continueIndicatorSize = new(48f, 48f);
        [SerializeField] private Vector2 continueIndicatorOffset = new(-44f, 18f);
        [SerializeField] private int dialogFontSize = 28;

        [Header("References")]
        [SerializeField] private TopDownPlayerController playerController;
        [SerializeField] private Canvas dialogCanvas;
        [SerializeField] private CanvasGroup dialogGroup;
        [SerializeField] private RectTransform dialogWindowRect;
        [SerializeField] private Image dialogWindowImage;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Text dialogText;
        [SerializeField] private Image continueIndicatorImage;

        private InputActionMap playerActionMap;
        private InputActionMap uiActionMap;
        private InputAction advanceAction;
        private InputAction submitAction;
        private bool enabledPlayerActionMap;
        private bool enabledUIActionMap;
        private bool isConversationActive;
        private bool portraitIdleLooping;
        private int portraitIdleStart;
        private int portraitIdleEnd;
        private int portraitFrameIndex;
        private int continueFrameIndex;
        private float portraitFrameTimer;
        private float continueFrameTimer;
        private float nextAllowedInputTime;
        private Sprite[] activePortraitFrames = Array.Empty<Sprite>();
        private Coroutine conversationRoutine;
        private Action<bool> conversationFinished;
        private Vector3 dialogWindowRestScale = Vector3.one;
        private Material runtimeDustMaterial;
        private bool createdCloseDustParticles;
        private bool dustParticlesConfigured;

        public static DialogueUIController Instance { get; private set; }
        public bool IsConversationActive => isConversationActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (playerController == null)
                playerController = FindFirstObjectByType<TopDownPlayerController>();

            ResolveInputActions();
            EnsureUI();
            CaptureDialogWindowRestScale();
            SetCanvasVisible(false);
        }

        private void OnDisable()
        {
            if (conversationRoutine != null)
            {
                StopCoroutine(conversationRoutine);
                conversationRoutine = null;
            }

            UnlockPlayer();
            RestoreInputMaps();
            isConversationActive = false;
            portraitIdleLooping = false;
            SetCanvasVisible(false);
        }

        private void Update()
        {
            UpdatePortraitIdleLoop();
            UpdateContinueIndicator();
        }

        public bool BeginConversation(NPCDialogue source, string[] lines, Action<bool> onFinished, bool completesInitialPass)
        {
            if (isConversationActive || lines == null || lines.Length == 0)
                return false;

            EnsureUI();
            ResolveInputActions();

            activePortraitFrames = source != null && source.PortraitFrames != null && source.PortraitFrames.Length > 0
                ? source.PortraitFrames
                : defaultPortraitFrames;

            conversationFinished = onFinished;
            isConversationActive = true;
            EnableInputMaps();
            LockPlayer();
            SetCanvasVisible(true);
            ResetConversationVisuals();
            nextAllowedInputTime = Time.unscaledTime + initialInputDelay;

            conversationRoutine = StartCoroutine(RunConversation(lines, completesInitialPass));
            return true;
        }

        private System.Collections.IEnumerator RunConversation(string[] lines, bool completesInitialPass)
        {
            yield return PlayWindowOpenAnimation();
            yield return PlayPortraitOnce(0, 8);
            BeginPortraitIdleLoop(8, 18);

            for (int i = 0; i < lines.Length; i++)
            {
                yield return TypeLine(lines[i]);
                ShowContinueIndicator(true);
                yield return WaitForAdvancePress();
                ShowContinueIndicator(false);
            }

            portraitIdleLooping = false;
            yield return PlayPortraitOnce(14, 20);
            yield return PlayWindowCloseAnimation();

            FinishConversation(completesInitialPass);
        }

        private System.Collections.IEnumerator TypeLine(string line)
        {
            string fullLine = line ?? string.Empty;
            dialogText.text = string.Empty;
            ShowContinueIndicator(false);

            float secondsPerCharacter = charactersPerSecond <= 0f ? 0f : 1f / charactersPerSecond;

            for (int i = 0; i < fullLine.Length; i++)
            {
                dialogText.text = fullLine.Substring(0, i + 1);

                float elapsed = 0f;
                while (elapsed < secondsPerCharacter)
                {
                    if (ConsumeAdvancePressed())
                    {
                        dialogText.text = fullLine;
                        yield break;
                    }

                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }

        private System.Collections.IEnumerator WaitForAdvancePress()
        {
            while (!ConsumeAdvancePressed())
                yield return null;
        }

        private System.Collections.IEnumerator PlayPortraitOnce(int startFrame, int endFrame)
        {
            if (activePortraitFrames == null || activePortraitFrames.Length == 0)
            {
                if (portraitImage != null)
                    portraitImage.enabled = false;

                yield break;
            }

            float frameDuration = 1f / Mathf.Max(0.01f, portraitFramesPerSecond);
            int start = Mathf.Clamp(startFrame, 0, activePortraitFrames.Length - 1);
            int end = Mathf.Clamp(endFrame, 0, activePortraitFrames.Length - 1);

            if (start > end)
            {
                int swap = start;
                start = end;
                end = swap;
            }

            for (int i = start; i <= end; i++)
            {
                SetPortraitFrame(i);

                float elapsed = 0f;
                while (elapsed < frameDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }

        private void FinishConversation(bool completedInitialPass)
        {
            conversationRoutine = null;
            isConversationActive = false;
            portraitIdleLooping = false;
            SetCanvasVisible(false);
            UnlockPlayer();
            RestoreInputMaps();

            Action<bool> callback = conversationFinished;
            conversationFinished = null;
            callback?.Invoke(completedInitialPass);
        }

        private void ResetConversationVisuals()
        {
            if (dialogText != null)
                dialogText.text = string.Empty;

            if (portraitImage != null)
                portraitImage.enabled = false;

            continueFrameIndex = 0;
            continueFrameTimer = 0f;
            ShowContinueIndicator(false);
            SetDialogWindowScale(Vector3.zero);
        }

        private System.Collections.IEnumerator PlayWindowOpenAnimation()
        {
            CaptureDialogWindowRestScale();
            SetDialogWindowScale(Vector3.zero);

            if (dialogGroup != null)
                dialogGroup.alpha = 1f;

            Vector3 overshoot = dialogWindowRestScale * openOvershootScale;
            Vector3 correction = dialogWindowRestScale * openCorrectionScale;
            float growDuration = openAnimationDuration * 0.58f;
            float correctionDuration = openAnimationDuration * 0.22f;
            float settleDuration = Mathf.Max(0.01f, openAnimationDuration - growDuration - correctionDuration);

            yield return AnimateDialogWindowScale(Vector3.zero, overshoot, growDuration, EaseOutBack);
            yield return AnimateDialogWindowScale(overshoot, correction, correctionDuration, EaseInOut);
            yield return AnimateDialogWindowScale(correction, dialogWindowRestScale, settleDuration, EaseOutBounceLight);
            SetDialogWindowScale(dialogWindowRestScale);
        }

        private System.Collections.IEnumerator PlayWindowCloseAnimation()
        {
            CaptureDialogWindowRestScale();

            Vector3 overshoot = dialogWindowRestScale * closeOvershootScale;
            float overshootDuration = closeAnimationDuration * 0.28f;
            float shrinkDuration = Mathf.Max(0.01f, closeAnimationDuration - overshootDuration);

            yield return AnimateDialogWindowScale(dialogWindowRestScale, overshoot, overshootDuration, EaseOutBack);
            yield return AnimateDialogWindowScale(overshoot, Vector3.zero, shrinkDuration, EaseInBack);
            SetDialogWindowScale(Vector3.zero);
            PlayCloseDustParticles();
        }

        private System.Collections.IEnumerator AnimateDialogWindowScale(Vector3 from, Vector3 to, float duration, Func<float, float> easing)
        {
            if (dialogWindowRect == null)
                yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float eased = easing != null ? easing(t) : t;
                SetDialogWindowScale(Vector3.LerpUnclamped(from, to, eased));
                yield return null;
            }

            SetDialogWindowScale(to);
        }

        private void CaptureDialogWindowRestScale()
        {
            if (dialogWindowRect == null && dialogWindowImage != null)
                dialogWindowRect = dialogWindowImage.rectTransform;

            if (dialogWindowRect == null)
                return;

            if (dialogWindowRect.localScale.sqrMagnitude > 0.0001f)
                dialogWindowRestScale = dialogWindowRect.localScale;

            if (dialogWindowRestScale.sqrMagnitude <= 0.0001f)
                dialogWindowRestScale = Vector3.one;
        }

        private void SetDialogWindowScale(Vector3 scale)
        {
            if (dialogWindowRect != null)
                dialogWindowRect.localScale = scale;
        }

        private void BeginPortraitIdleLoop(int startFrame, int endFrame)
        {
            if (activePortraitFrames == null || activePortraitFrames.Length == 0)
                return;

            portraitIdleStart = Mathf.Clamp(startFrame, 0, activePortraitFrames.Length - 1);
            portraitIdleEnd = Mathf.Clamp(endFrame, 0, activePortraitFrames.Length - 1);

            if (portraitIdleStart > portraitIdleEnd)
            {
                int swap = portraitIdleStart;
                portraitIdleStart = portraitIdleEnd;
                portraitIdleEnd = swap;
            }

            portraitFrameIndex = portraitIdleStart;
            portraitFrameTimer = 0f;
            portraitIdleLooping = true;
            SetPortraitFrame(portraitFrameIndex);
        }

        private void UpdatePortraitIdleLoop()
        {
            if (!portraitIdleLooping || activePortraitFrames == null || activePortraitFrames.Length == 0 || portraitImage == null)
                return;

            portraitFrameTimer += Time.unscaledDeltaTime;
            float frameDuration = 1f / Mathf.Max(0.01f, portraitFramesPerSecond);
            if (portraitFrameTimer < frameDuration)
                return;

            portraitFrameTimer -= frameDuration;
            portraitFrameIndex++;
            if (portraitFrameIndex > portraitIdleEnd)
                portraitFrameIndex = portraitIdleStart;

            SetPortraitFrame(portraitFrameIndex);
        }

        private void SetPortraitFrame(int frameIndex)
        {
            if (portraitImage == null)
                return;

            if (activePortraitFrames == null || activePortraitFrames.Length == 0)
            {
                portraitImage.enabled = false;
                portraitImage.sprite = null;
                return;
            }

            int index = Mathf.Clamp(frameIndex, 0, activePortraitFrames.Length - 1);
            portraitImage.sprite = activePortraitFrames[index];
            portraitImage.enabled = portraitImage.sprite != null;
        }

        private void ShowContinueIndicator(bool show)
        {
            if (continueIndicatorImage == null)
                return;

            bool hasFrames = continueIndicatorFrames != null && continueIndicatorFrames.Length > 0;
            continueIndicatorImage.enabled = show && hasFrames;
            continueIndicatorImage.gameObject.SetActive(show && hasFrames);

            if (show && hasFrames)
            {
                continueFrameIndex = 0;
                continueFrameTimer = 0f;
                continueIndicatorImage.sprite = continueIndicatorFrames[0];
            }
        }

        private void UpdateContinueIndicator()
        {
            if (continueIndicatorImage == null || !continueIndicatorImage.gameObject.activeSelf || continueIndicatorFrames == null || continueIndicatorFrames.Length == 0)
                return;

            continueFrameTimer += Time.unscaledDeltaTime;
            float frameDuration = 1f / Mathf.Max(0.01f, continueIndicatorFramesPerSecond);
            if (continueFrameTimer < frameDuration)
                return;

            continueFrameTimer -= frameDuration;
            continueFrameIndex = (continueFrameIndex + 1) % continueIndicatorFrames.Length;
            continueIndicatorImage.sprite = continueIndicatorFrames[continueFrameIndex];
        }

        private bool ConsumeAdvancePressed()
        {
            if (Time.unscaledTime < nextAllowedInputTime)
                return false;

            bool pressed =
                (advanceAction != null && advanceAction.WasPressedThisFrame()) ||
                (submitAction != null && submitAction.WasPressedThisFrame()) ||
                WasDirectAdvancePressed();

            if (!pressed)
                return false;

            nextAllowedInputTime = Time.unscaledTime + inputDebounceTime;
            return true;
        }

        private static bool WasDirectAdvancePressed()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.buttonNorth.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame);
        }

        private void LockPlayer()
        {
            if (playerController == null)
                playerController = FindFirstObjectByType<TopDownPlayerController>();

            if (playerController != null)
                playerController.SetMovementLocked(true);
        }

        private void UnlockPlayer()
        {
            if (playerController != null)
                playerController.SetMovementLocked(false);
        }

        private void ResolveInputActions()
        {
            if (inputActions == null)
                return;

            playerActionMap = inputActions.FindActionMap(playerActionMapName, false);
            uiActionMap = inputActions.FindActionMap(uiActionMapName, false);
            advanceAction = playerActionMap != null ? playerActionMap.FindAction(advanceActionName, false) : null;
            submitAction = uiActionMap != null ? uiActionMap.FindAction(submitActionName, false) : null;
        }

        private void EnableInputMaps()
        {
            if (playerActionMap != null && !playerActionMap.enabled)
            {
                playerActionMap.Enable();
                enabledPlayerActionMap = true;
            }

            if (uiActionMap != null && !uiActionMap.enabled)
            {
                uiActionMap.Enable();
                enabledUIActionMap = true;
            }
        }

        private void RestoreInputMaps()
        {
            if (enabledPlayerActionMap && playerActionMap != null)
                playerActionMap.Disable();

            if (enabledUIActionMap && uiActionMap != null)
                uiActionMap.Disable();

            enabledPlayerActionMap = false;
            enabledUIActionMap = false;
        }

        private void EnsureUI()
        {
            FindExistingUIReferences();
            EnsureCanvas();
            EnsureDialogWindow();
            EnsurePortraitImage();
            EnsureDialogText();
            EnsureContinueIndicator();
            ApplyAssetReferences();
        }

        private void FindExistingUIReferences()
        {
            if (dialogCanvas == null)
                dialogCanvas = GetComponentInChildren<Canvas>(true);

            Transform canvasTransform = dialogCanvas != null ? dialogCanvas.transform : transform.Find("NPC Dialogue Canvas");
            Transform windowTransform = canvasTransform != null ? canvasTransform.Find("Dialog Window") : transform.Find("Dialog Window");

            if (dialogWindowRect == null && windowTransform != null)
                dialogWindowRect = windowTransform.GetComponent<RectTransform>();

            if (dialogWindowImage == null && windowTransform != null)
                dialogWindowImage = windowTransform.GetComponent<Image>();

            if (dialogGroup == null && windowTransform != null)
                dialogGroup = windowTransform.GetComponent<CanvasGroup>();

            if (portraitImage == null && windowTransform != null)
            {
                Transform portraitTransform = windowTransform.Find("Portrait");
                if (portraitTransform != null)
                    portraitImage = portraitTransform.GetComponent<Image>();
            }

            if (dialogText == null && windowTransform != null)
            {
                Transform textTransform = windowTransform.Find("Text");
                if (textTransform != null)
                    dialogText = textTransform.GetComponent<Text>();
            }

            if (continueIndicatorImage == null && windowTransform != null)
            {
                Transform indicatorTransform = windowTransform.Find("Continue Indicator");
                if (indicatorTransform != null)
                    continueIndicatorImage = indicatorTransform.GetComponent<Image>();
            }

            if (closeDustParticles == null)
            {
                Transform dustTransform = transform.Find("Dialog Close Dust");
                if (dustTransform != null)
                    closeDustParticles = dustTransform.GetComponent<ParticleSystem>();
            }
        }

        private void EnsureCanvas()
        {
            if (dialogCanvas == null)
            {
                GameObject canvasObject = new("NPC Dialogue Canvas");
                canvasObject.transform.SetParent(transform, false);
                dialogCanvas = canvasObject.AddComponent<Canvas>();
                canvasObject.AddComponent<GraphicRaycaster>();
            }

            dialogCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            dialogCanvas.sortingOrder = 200;

            CanvasScaler scaler = dialogCanvas.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = dialogCanvas.gameObject.AddComponent<CanvasScaler>();

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 800f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void EnsureDialogWindow()
        {
            if (dialogGroup != null && dialogWindowImage != null)
                return;

            GameObject windowObject = new("Dialog Window");
            windowObject.transform.SetParent(dialogCanvas.transform, false);
            dialogGroup = windowObject.AddComponent<CanvasGroup>();
            dialogWindowImage = windowObject.AddComponent<Image>();

            RectTransform rect = windowObject.GetComponent<RectTransform>();
            dialogWindowRect = rect;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = dialogWindowOffset;
            rect.sizeDelta = dialogWindowSize;
        }

        private void EnsurePortraitImage()
        {
            if (portraitImage != null)
                return;

            GameObject portraitObject = new("Portrait");
            portraitObject.transform.SetParent(dialogWindowImage.transform, false);
            portraitImage = portraitObject.AddComponent<Image>();
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;

            RectTransform rect = portraitObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = portraitOffset;
            rect.sizeDelta = portraitSize;
        }

        private void EnsureDialogText()
        {
            if (dialogText != null)
                return;

            GameObject textObject = new("Text");
            textObject.transform.SetParent(dialogWindowImage.transform, false);
            dialogText = textObject.AddComponent<Text>();
            dialogText.raycastTarget = false;
            dialogText.alignment = TextAnchor.UpperLeft;
            dialogText.horizontalOverflow = HorizontalWrapMode.Wrap;
            dialogText.verticalOverflow = VerticalWrapMode.Truncate;
            dialogText.color = new Color(0.13f, 0.07f, 0.08f, 1f);
            dialogText.fontSize = dialogFontSize;
            dialogText.lineSpacing = 0.92f;

            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(210f, 30f);
            rect.offsetMax = new Vector2(-42f, -28f);
        }

        private void EnsureContinueIndicator()
        {
            if (continueIndicatorImage != null)
                return;

            GameObject indicatorObject = new("Continue Indicator");
            indicatorObject.transform.SetParent(dialogWindowImage.transform, false);
            continueIndicatorImage = indicatorObject.AddComponent<Image>();
            continueIndicatorImage.preserveAspect = true;
            continueIndicatorImage.raycastTarget = false;

            RectTransform rect = indicatorObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = continueIndicatorOffset;
            rect.sizeDelta = continueIndicatorSize;
        }

        private void ApplyAssetReferences()
        {
            EnsureCloseDustParticles();

            if (dialogWindowImage != null)
            {
                dialogWindowImage.sprite = dialogWindowSprite;
                dialogWindowImage.type = Image.Type.Simple;
                dialogWindowImage.preserveAspect = false;
                dialogWindowImage.raycastTarget = false;
            }

            if (dialogText != null && dialogFont != null)
                dialogText.font = dialogFont;

            if (continueIndicatorImage != null && continueIndicatorFrames != null && continueIndicatorFrames.Length > 0)
                continueIndicatorImage.sprite = continueIndicatorFrames[0];
        }

        private void EnsureCloseDustParticles()
        {
            if (closeDustParticles == null)
            {
                GameObject dustObject = new("Dialog Close Dust");
                dustObject.transform.SetParent(transform, false);
                closeDustParticles = dustObject.AddComponent<ParticleSystem>();
                createdCloseDustParticles = true;
            }

            if (dustParticlesConfigured)
                return;

            if (createdCloseDustParticles)
                ConfigureCloseDustParticles();

            dustParticlesConfigured = true;
        }

        private void ConfigureCloseDustParticles()
        {
            if (closeDustParticles == null)
                return;

            ParticleSystem.MainModule main = closeDustParticles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.45f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.62f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.48f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.85f, 0.78f, 0.64f, 0.72f),
                new Color(0.95f, 0.9f, 0.78f, 0.18f));
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;

            ParticleSystem.EmissionModule emission = closeDustParticles.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = closeDustParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.36f;

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = closeDustParticles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient colorGradient = new();
            colorGradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.86f, 0.79f, 0.65f), 0f),
                    new GradientColorKey(new Color(0.96f, 0.91f, 0.8f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.8f, 0f),
                    new GradientAlphaKey(0.35f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = colorGradient;

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = closeDustParticles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.25f));

            ParticleSystemRenderer particleRenderer = closeDustParticles.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.sortingLayerName = "Default";
            particleRenderer.sortingOrder = 20000;
            particleRenderer.sharedMaterial = GetRuntimeDustMaterial();

            closeDustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void PlayCloseDustParticles()
        {
            EnsureCloseDustParticles();

            if (closeDustParticles == null)
                return;

            closeDustParticles.transform.position = GetDialogWindowWorldCenter();
            closeDustParticles.Emit(Mathf.Max(1, closeDustBurstCount));
        }

        private Vector3 GetDialogWindowWorldCenter()
        {
            UnityEngine.Camera mainCamera = UnityEngine.Camera.main;
            if (dialogWindowRect == null || mainCamera == null)
                return transform.position;

            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, dialogWindowRect.position);
            float depth = Mathf.Abs(mainCamera.transform.position.z);
            Vector3 worldPoint = mainCamera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, depth));
            worldPoint.z = 0f;
            return worldPoint;
        }

        private Material GetRuntimeDustMaterial()
        {
            if (runtimeDustMaterial != null)
                return runtimeDustMaterial;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            if (shader == null)
                return null;

            runtimeDustMaterial = new Material(shader)
            {
                name = "Runtime Dialog Dust Particle Material",
                hideFlags = HideFlags.HideAndDontSave
            };

            if (runtimeDustMaterial.HasProperty("_BaseColor"))
                runtimeDustMaterial.SetColor("_BaseColor", Color.white);
            if (runtimeDustMaterial.HasProperty("_Color"))
                runtimeDustMaterial.SetColor("_Color", Color.white);

            ConfigureParticleMaterial(runtimeDustMaterial);
            return runtimeDustMaterial;
        }

        private static void ConfigureParticleMaterial(Material material)
        {
            if (material == null)
                return;

            material.SetOverrideTag("RenderType", "Transparent");

            if (material.HasProperty("_Surface"))
                material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend"))
                material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_SrcBlend"))
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend"))
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite"))
                material.SetFloat("_ZWrite", 0f);

            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        private static float EaseInOut(float t)
        {
            return t * t * (3f - 2f * t);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        private static float EaseInBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return c3 * t * t * t - c1 * t * t;
        }

        private static float EaseOutBounceLight(float t)
        {
            float eased = EaseInOut(t);
            float bounce = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * 0.08f;
            return eased + bounce;
        }

        private void SetCanvasVisible(bool visible)
        {
            if (dialogCanvas != null)
                dialogCanvas.gameObject.SetActive(visible);

            if (dialogGroup != null)
            {
                dialogGroup.alpha = visible ? 1f : 0f;
                dialogGroup.interactable = false;
                dialogGroup.blocksRaycasts = false;
            }

            if (!visible)
                SetDialogWindowScale(Vector3.zero);
        }
    }
}
