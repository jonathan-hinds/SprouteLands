using System;
using System.Collections.Generic;
using MyProject.Audio;
using MyProject.NPC;
using MyProject.Player;
using MyProject.Quests;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace MyProject.UI
{
    [DisallowMultipleComponent]
    public sealed class DialogueUIController : MonoBehaviour
    {
        [Header("Assets")]
        [SerializeField] private Sprite dialogWindowSprite;
        [SerializeField] private Sprite playerDialogWindowSprite;
        [SerializeField] private Sprite questDetailsPanelSprite;
        [SerializeField] private Sprite questRequirementSlotSprite;
        [SerializeField] private Font dialogFont;
        [SerializeField] private Sprite[] defaultPortraitFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] continueIndicatorFrames = Array.Empty<Sprite>();

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string playerActionMapName = "Player";
        [SerializeField] private string advanceActionName = "Interact";
        [SerializeField] private string uiActionMapName = "UI";
        [SerializeField] private string submitActionName = "Submit";
        [SerializeField] private string navigateActionName = "Navigate";
        [SerializeField] private string cancelActionName = "Cancel";

        [Header("Timing")]
        [SerializeField, Min(1f)] private float charactersPerSecond = 38f;
        [SerializeField, Min(0.01f)] private float portraitFramesPerSecond = 12f;
        [SerializeField, Min(0.01f)] private float continueIndicatorFramesPerSecond = 8f;
        [SerializeField, Min(0f)] private float initialInputDelay = 0.18f;
        [SerializeField, Min(0f)] private float inputDebounceTime = 0.08f;

        [Header("Portrait Idle")]
        [SerializeField, FormerlySerializedAs("portraitBlinkDelayRange")] private Vector2 portraitIdleVariationDelayRange = new(2.4f, 5.2f);
        [SerializeField, Range(0f, 1f)] private float portraitEarWiggleChance = 0.35f;

        [Header("Window Animation")]
        [SerializeField, Min(0.01f)] private float openAnimationDuration = 0.38f;
        [SerializeField, Min(0.01f)] private float closeAnimationDuration = 0.32f;
        [SerializeField, Min(1f)] private float openOvershootScale = 1.16f;
        [SerializeField, Range(0.7f, 1f)] private float openCorrectionScale = 0.94f;
        [SerializeField, Min(1f)] private float closeOvershootScale = 1.08f;
        [SerializeField] private ParticleSystem closeDustParticles;
        [SerializeField, Min(1)] private int closeDustBurstCount = 18;

        [Header("Layout")]
        [SerializeField] private Vector2 dialogWindowSize = new(800f, 186f);
        [SerializeField] private Vector2 dialogWindowOffset = new(32f, 72f);
        [SerializeField] private Vector2 portraitSize = new(144f, 144f);
        [SerializeField] private Vector2 portraitOffset = new(48f, 20f);
        [SerializeField] private Vector2 continueIndicatorSize = new(48f, 48f);
        [SerializeField] private Vector2 continueIndicatorOffset = new(-44f, 18f);
        [SerializeField] private int dialogFontSize = 28;

        [Header("Player Choices")]
        [SerializeField] private Vector2 dialogPromptLiftOffset = new(0f, 168f);
        [SerializeField] private Vector2 playerDialogWindowSize = new(800f, 178f);
        [SerializeField] private Vector2 playerDialogWindowOffset = new(32f, 38f);
        [SerializeField] private Vector2 choiceTextPadding = new(86f, 30f);
        [SerializeField] private int choiceFontSize = 24;
        [SerializeField, Min(20f)] private float minimumChoiceRowHeight = 30f;
        [SerializeField, Min(0.01f)] private float choiceNavigationDebounceTime = 0.16f;
        [SerializeField] private Color choiceNormalColor = new(0.13f, 0.07f, 0.08f, 1f);
        [SerializeField] private Color choiceSelectedColor = new(0.98f, 0.84f, 0.36f, 1f);
        [SerializeField] private Color choiceDisabledColor = new(0.35f, 0.31f, 0.29f, 0.65f);
        [SerializeField] private Color choiceHighlightColor = new(0.35f, 0.18f, 0.06f, 0.22f);

        [Header("Quest Details")]
        [SerializeField] private Vector2 questDetailsPanelSize = new(378f, 434f);
        [SerializeField] private Vector2 questDetailsPanelOffset = new(-42f, 48f);
        [SerializeField] private Vector2 questDetailsPadding = new(40f, 36f);
        [SerializeField] private Vector2 questRequirementSlotSize = new(44f, 44f);
        [SerializeField, Min(34f)] private float questRequirementRowHeight = 52f;
        [SerializeField, Min(0f)] private float questRequirementRowSpacing = 8f;
        [SerializeField] private int questTitleFontSize = 23;
        [SerializeField] private int questDescriptionFontSize = 15;
        [SerializeField] private int questRequirementFontSize = 16;
        [SerializeField] private Color questTitleColor = new(0.98f, 0.84f, 0.36f, 1f);
        [SerializeField] private Color questBodyColor = new(0.13f, 0.07f, 0.08f, 1f);
        [SerializeField] private Color questMutedColor = new(0.38f, 0.27f, 0.19f, 1f);

        [Header("References")]
        [SerializeField] private TopDownPlayerController playerController;
        [SerializeField] private Canvas dialogCanvas;
        [SerializeField] private CanvasGroup dialogGroup;
        [SerializeField] private RectTransform dialogWindowRect;
        [SerializeField] private Image dialogWindowImage;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Text dialogText;
        [SerializeField] private Image continueIndicatorImage;
        [SerializeField] private CanvasGroup playerDialogGroup;
        [SerializeField] private RectTransform playerDialogWindowRect;
        [SerializeField] private Image playerDialogWindowImage;
        [SerializeField] private RectTransform choiceContainer;
        [SerializeField] private CanvasGroup questDetailsGroup;
        [SerializeField] private RectTransform questDetailsPanelRect;
        [SerializeField] private Image questDetailsPanelImage;
        [SerializeField] private Text questDetailsTitleText;
        [SerializeField] private Text questDetailsDescriptionText;
        [SerializeField] private RectTransform questObjectiveContainer;

        private InputActionMap playerActionMap;
        private InputActionMap uiActionMap;
        private InputAction advanceAction;
        private InputAction submitAction;
        private InputAction navigateAction;
        private InputAction cancelAction;
        private bool enabledPlayerActionMap;
        private bool enabledUIActionMap;
        private bool isConversationActive;
        private bool portraitIdleLooping;
        private bool portraitIdleVariationPlaying;
        private int portraitIdleStart;
        private int portraitIdleVariationStart;
        private int portraitIdleVariationEnd;
        private int portraitFrameIndex;
        private int continueFrameIndex;
        private float portraitFrameTimer;
        private float portraitIdleDelayTimer;
        private float continueFrameTimer;
        private float nextAllowedInputTime;
        private float nextAllowedChoiceNavigationTime;
        private Sprite[] activePortraitFrames = Array.Empty<Sprite>();
        private Coroutine conversationRoutine;
        private Action<bool> conversationFinished;
        private Func<DialogueUIController, System.Collections.IEnumerator> postDialogueRoutine;
        private Vector3 dialogWindowRestScale = Vector3.one;
        private Vector2 dialogWindowRestAnchoredPosition;
        private Vector3 playerDialogWindowRestScale = Vector3.one;
        private Vector3 questDetailsPanelRestScale = Vector3.one;
        private bool capturedDialogWindowRestPosition;
        private int clickedChoiceIndex = -1;
        private int hoveredChoiceIndex = -1;
        private readonly List<Text> choiceTexts = new();
        private readonly List<Image> choiceHighlights = new();
        private readonly List<Button> choiceButtons = new();
        private readonly List<GameObject> questObjectiveRows = new();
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
            CaptureDialogWindowRestPosition();
            CapturePlayerDialogWindowRestScale();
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
            portraitIdleVariationPlaying = false;
            postDialogueRoutine = null;
            SetCanvasVisible(false);
        }

        private void Update()
        {
            UpdatePortraitIdleLoop();
            UpdateContinueIndicator();
        }

        public bool BeginConversation(NPCDialogue source, string[] lines, Action<bool> onFinished, bool completesInitialPass)
        {
            return BeginConversation(source, lines, null, onFinished, completesInitialPass);
        }

        public bool BeginConversation(
            NPCDialogue source,
            string[] lines,
            Func<DialogueUIController, System.Collections.IEnumerator> afterDialogueRoutine,
            Action<bool> onFinished,
            bool completesInitialPass)
        {
            bool hasLines = lines != null && lines.Length > 0;
            if (isConversationActive || (!hasLines && afterDialogueRoutine == null))
                return false;

            EnsureUI();
            ResolveInputActions();

            activePortraitFrames = source != null && source.PortraitFrames != null && source.PortraitFrames.Length > 0
                ? source.PortraitFrames
                : defaultPortraitFrames;

            conversationFinished = onFinished;
            postDialogueRoutine = afterDialogueRoutine;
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
            BeginPortraitIdleLoop(29);

            yield return ShowDialogueLines(lines);

            if (postDialogueRoutine != null)
                yield return postDialogueRoutine(this);

            portraitIdleLooping = false;
            portraitIdleVariationPlaying = false;
            yield return PlayPortraitOnce(12, 20);
            yield return PlayWindowCloseAnimation();

            FinishConversation(completesInitialPass);
        }

        public System.Collections.IEnumerator ShowDialogueLines(string[] lines)
        {
            if (lines == null || lines.Length == 0)
                yield break;

            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                    continue;

                yield return TypeLine(lines[i]);
                ShowContinueIndicator(true);
                yield return WaitForAdvancePress();
                ShowContinueIndicator(false);
            }
        }

        public System.Collections.IEnumerator ShowChoicePrompt(
            string prompt,
            IReadOnlyList<DialogueChoiceOption> choices,
            Action<int> onChoiceSelected,
            Func<System.Collections.IEnumerator> beforeCloseRoutine = null)
        {
            if (choices == null || choices.Count == 0)
            {
                onChoiceSelected?.Invoke(-1);
                yield break;
            }

            if (!string.IsNullOrWhiteSpace(prompt))
                yield return TypeLine(prompt);

            ShowContinueIndicator(false);
            yield return SlideDialogWindowForChoices(true);
            BuildChoiceRows(choices);
            yield return PlayPlayerChoiceOpenAnimation();

            int selectedChoice = GetFirstEnabledChoiceIndex(choices);
            if (selectedChoice < 0)
            {
                if (beforeCloseRoutine != null)
                    yield return beforeCloseRoutine();

                yield return PlayPlayerChoiceCloseAnimation();
                yield return SlideDialogWindowForChoices(false);
                onChoiceSelected?.Invoke(-1);
                yield break;
            }

            clickedChoiceIndex = -1;
            hoveredChoiceIndex = -1;
            nextAllowedChoiceNavigationTime = Time.unscaledTime + inputDebounceTime;
            RefreshChoiceSelection(selectedChoice, choices);

            while (true)
            {
                int directChoice = ConsumeDirectChoicePressed(choices);
                if (directChoice >= 0)
                {
                    selectedChoice = directChoice;
                    GameAudio.PlaySelection();
                    break;
                }

                if (clickedChoiceIndex >= 0 && clickedChoiceIndex < choices.Count && choices[clickedChoiceIndex].IsEnabled)
                {
                    selectedChoice = clickedChoiceIndex;
                    GameAudio.PlaySelection();
                    break;
                }

                int hoveredChoice = hoveredChoiceIndex;
                hoveredChoiceIndex = -1;
                if (hoveredChoice >= 0 && hoveredChoice < choices.Count && choices[hoveredChoice].IsEnabled && hoveredChoice != selectedChoice)
                {
                    selectedChoice = hoveredChoice;
                    RefreshChoiceSelection(selectedChoice, choices);
                    GameAudio.PlaySelection();
                }

                if (ConsumeCancelPressed())
                {
                    selectedChoice = -1;
                    break;
                }

                int navigationDelta = ConsumeChoiceNavigationDelta();
                if (navigationDelta != 0)
                {
                    int previousChoice = selectedChoice;
                    selectedChoice = MoveChoiceSelection(selectedChoice, navigationDelta, choices);
                    RefreshChoiceSelection(selectedChoice, choices);

                    if (selectedChoice != previousChoice)
                        GameAudio.PlaySelection();
                }

                if (ConsumeAdvancePressed())
                    break;

                yield return null;
            }

            if (beforeCloseRoutine != null)
                yield return beforeCloseRoutine();

            yield return PlayPlayerChoiceCloseAnimation();
            yield return SlideDialogWindowForChoices(false);
            onChoiceSelected?.Invoke(selectedChoice);
        }

        public System.Collections.IEnumerator ShowQuestDetailsPanel(QuestDefinition quest)
        {
            if (quest == null)
                yield break;

            EnsureUI();
            BuildQuestDetailsPanel(quest);
            yield return PlayQuestDetailsOpenAnimation();
        }

        public System.Collections.IEnumerator HideQuestDetailsPanel()
        {
            if (questDetailsGroup == null || questDetailsGroup.alpha <= 0f)
                yield break;

            yield return PlayQuestDetailsCloseAnimation();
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
            postDialogueRoutine = null;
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
            SetDialogWindowPosition(dialogWindowRestAnchoredPosition);
            SetDialogWindowScale(Vector3.zero);
            SetPlayerDialogWindowScale(Vector3.zero);
            SetQuestDetailsPanelScale(Vector3.zero);

            if (playerDialogGroup != null)
            {
                playerDialogGroup.alpha = 0f;
                playerDialogGroup.interactable = false;
                playerDialogGroup.blocksRaycasts = false;
            }

            if (questDetailsGroup != null)
            {
                questDetailsGroup.alpha = 0f;
                questDetailsGroup.interactable = false;
                questDetailsGroup.blocksRaycasts = false;
            }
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

            yield return AnimateRectScale(dialogWindowRect, SetDialogWindowScale, Vector3.zero, overshoot, growDuration, EaseOutBack);
            yield return AnimateRectScale(dialogWindowRect, SetDialogWindowScale, overshoot, correction, correctionDuration, EaseInOut);
            yield return AnimateRectScale(dialogWindowRect, SetDialogWindowScale, correction, dialogWindowRestScale, settleDuration, EaseOutBounceLight);
            SetDialogWindowScale(dialogWindowRestScale);
        }

        private System.Collections.IEnumerator PlayWindowCloseAnimation()
        {
            CaptureDialogWindowRestScale();

            Vector3 overshoot = dialogWindowRestScale * closeOvershootScale;
            float overshootDuration = closeAnimationDuration * 0.28f;
            float shrinkDuration = Mathf.Max(0.01f, closeAnimationDuration - overshootDuration);

            yield return AnimateRectScale(dialogWindowRect, SetDialogWindowScale, dialogWindowRestScale, overshoot, overshootDuration, EaseOutBack);
            yield return AnimateRectScale(dialogWindowRect, SetDialogWindowScale, overshoot, Vector3.zero, shrinkDuration, EaseInBack);
            SetDialogWindowScale(Vector3.zero);
            PlayCloseDustParticles();
        }

        private System.Collections.IEnumerator PlayPlayerChoiceOpenAnimation()
        {
            CapturePlayerDialogWindowRestScale();
            SetPlayerDialogWindowScale(Vector3.zero);

            if (playerDialogGroup != null)
            {
                playerDialogGroup.alpha = 1f;
                playerDialogGroup.interactable = true;
                playerDialogGroup.blocksRaycasts = true;
            }

            Vector3 overshoot = playerDialogWindowRestScale * openOvershootScale;
            Vector3 correction = playerDialogWindowRestScale * openCorrectionScale;
            float growDuration = openAnimationDuration * 0.58f;
            float correctionDuration = openAnimationDuration * 0.22f;
            float settleDuration = Mathf.Max(0.01f, openAnimationDuration - growDuration - correctionDuration);

            yield return AnimateRectScale(playerDialogWindowRect, SetPlayerDialogWindowScale, Vector3.zero, overshoot, growDuration, EaseOutBack);
            yield return AnimateRectScale(playerDialogWindowRect, SetPlayerDialogWindowScale, overshoot, correction, correctionDuration, EaseInOut);
            yield return AnimateRectScale(playerDialogWindowRect, SetPlayerDialogWindowScale, correction, playerDialogWindowRestScale, settleDuration, EaseOutBounceLight);
            SetPlayerDialogWindowScale(playerDialogWindowRestScale);
        }

        private System.Collections.IEnumerator PlayPlayerChoiceCloseAnimation()
        {
            CapturePlayerDialogWindowRestScale();

            if (playerDialogGroup != null)
            {
                playerDialogGroup.interactable = false;
                playerDialogGroup.blocksRaycasts = false;
            }

            Vector3 overshoot = playerDialogWindowRestScale * closeOvershootScale;
            float overshootDuration = closeAnimationDuration * 0.28f;
            float shrinkDuration = Mathf.Max(0.01f, closeAnimationDuration - overshootDuration);

            yield return AnimateRectScale(playerDialogWindowRect, SetPlayerDialogWindowScale, playerDialogWindowRestScale, overshoot, overshootDuration, EaseOutBack);
            yield return AnimateRectScale(playerDialogWindowRect, SetPlayerDialogWindowScale, overshoot, Vector3.zero, shrinkDuration, EaseInBack);
            SetPlayerDialogWindowScale(Vector3.zero);

            if (playerDialogGroup != null)
                playerDialogGroup.alpha = 0f;
        }

        private System.Collections.IEnumerator PlayQuestDetailsOpenAnimation()
        {
            CaptureQuestDetailsPanelRestScale();
            SetQuestDetailsPanelScale(Vector3.zero);

            if (questDetailsGroup != null)
            {
                questDetailsGroup.alpha = 1f;
                questDetailsGroup.interactable = false;
                questDetailsGroup.blocksRaycasts = false;
            }

            if (questDetailsPanelRect != null)
                questDetailsPanelRect.SetAsLastSibling();

            Vector3 overshoot = questDetailsPanelRestScale * openOvershootScale;
            Vector3 correction = questDetailsPanelRestScale * openCorrectionScale;
            float growDuration = openAnimationDuration * 0.58f;
            float correctionDuration = openAnimationDuration * 0.22f;
            float settleDuration = Mathf.Max(0.01f, openAnimationDuration - growDuration - correctionDuration);

            yield return AnimateRectScale(questDetailsPanelRect, SetQuestDetailsPanelScale, Vector3.zero, overshoot, growDuration, EaseOutBack);
            yield return AnimateRectScale(questDetailsPanelRect, SetQuestDetailsPanelScale, overshoot, correction, correctionDuration, EaseInOut);
            yield return AnimateRectScale(questDetailsPanelRect, SetQuestDetailsPanelScale, correction, questDetailsPanelRestScale, settleDuration, EaseOutBounceLight);
            SetQuestDetailsPanelScale(questDetailsPanelRestScale);
        }

        private System.Collections.IEnumerator PlayQuestDetailsCloseAnimation()
        {
            CaptureQuestDetailsPanelRestScale();

            Vector3 overshoot = questDetailsPanelRestScale * closeOvershootScale;
            float overshootDuration = closeAnimationDuration * 0.28f;
            float shrinkDuration = Mathf.Max(0.01f, closeAnimationDuration - overshootDuration);

            yield return AnimateRectScale(questDetailsPanelRect, SetQuestDetailsPanelScale, questDetailsPanelRestScale, overshoot, overshootDuration, EaseOutBack);
            yield return AnimateRectScale(questDetailsPanelRect, SetQuestDetailsPanelScale, overshoot, Vector3.zero, shrinkDuration, EaseInBack);
            SetQuestDetailsPanelScale(Vector3.zero);

            if (questDetailsGroup != null)
                questDetailsGroup.alpha = 0f;
        }

        private System.Collections.IEnumerator SlideDialogWindowForChoices(bool showChoices)
        {
            if (dialogWindowRect == null)
                yield break;

            CaptureDialogWindowRestPosition();
            Vector2 from = dialogWindowRect.anchoredPosition;
            Vector2 to = dialogWindowRestAnchoredPosition + (showChoices ? dialogPromptLiftOffset : Vector2.zero);
            float duration = showChoices ? openAnimationDuration * 0.46f : closeAnimationDuration * 0.46f;
            yield return AnimateDialogWindowPosition(from, to, duration, EaseInOut);
        }

        private System.Collections.IEnumerator AnimateRectScale(RectTransform rect, Action<Vector3> setter, Vector3 from, Vector3 to, float duration, Func<float, float> easing)
        {
            if (rect == null || setter == null)
                yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float eased = easing != null ? easing(t) : t;
                setter(Vector3.LerpUnclamped(from, to, eased));
                yield return null;
            }

            setter(to);
        }

        private System.Collections.IEnumerator AnimateDialogWindowPosition(Vector2 from, Vector2 to, float duration, Func<float, float> easing)
        {
            if (dialogWindowRect == null)
                yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float eased = easing != null ? easing(t) : t;
                SetDialogWindowPosition(Vector2.LerpUnclamped(from, to, eased));
                yield return null;
            }

            SetDialogWindowPosition(to);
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

        private void CapturePlayerDialogWindowRestScale()
        {
            if (playerDialogWindowRect == null && playerDialogWindowImage != null)
                playerDialogWindowRect = playerDialogWindowImage.rectTransform.parent as RectTransform;

            if (playerDialogWindowRect == null)
                return;

            if (playerDialogWindowRect.localScale.sqrMagnitude > 0.0001f)
                playerDialogWindowRestScale = playerDialogWindowRect.localScale;

            if (playerDialogWindowRestScale.sqrMagnitude <= 0.0001f)
                playerDialogWindowRestScale = Vector3.one;
        }

        private void CaptureQuestDetailsPanelRestScale()
        {
            if (questDetailsPanelRect == null && questDetailsPanelImage != null)
                questDetailsPanelRect = questDetailsPanelImage.rectTransform;

            if (questDetailsPanelRect == null)
                return;

            if (questDetailsPanelRect.localScale.sqrMagnitude > 0.0001f)
                questDetailsPanelRestScale = questDetailsPanelRect.localScale;

            if (questDetailsPanelRestScale.sqrMagnitude <= 0.0001f)
                questDetailsPanelRestScale = Vector3.one;
        }

        private void CaptureDialogWindowRestPosition()
        {
            if (dialogWindowRect == null && dialogWindowImage != null)
                dialogWindowRect = dialogWindowImage.rectTransform;

            if (dialogWindowRect == null || capturedDialogWindowRestPosition)
                return;

            dialogWindowRestAnchoredPosition = dialogWindowRect.anchoredPosition;
            capturedDialogWindowRestPosition = true;
        }

        private void SetDialogWindowScale(Vector3 scale)
        {
            if (dialogWindowRect != null)
                dialogWindowRect.localScale = scale;
        }

        private void SetPlayerDialogWindowScale(Vector3 scale)
        {
            if (playerDialogWindowRect != null)
                playerDialogWindowRect.localScale = scale;
        }

        private void SetQuestDetailsPanelScale(Vector3 scale)
        {
            if (questDetailsPanelRect != null)
                questDetailsPanelRect.localScale = scale;
        }

        private void SetDialogWindowPosition(Vector2 anchoredPosition)
        {
            if (dialogWindowRect != null)
                dialogWindowRect.anchoredPosition = anchoredPosition;
        }

        private void BeginPortraitIdleLoop(int holdFrame)
        {
            if (activePortraitFrames == null || activePortraitFrames.Length == 0)
                return;

            portraitIdleStart = Mathf.Clamp(holdFrame, 0, activePortraitFrames.Length - 1);
            portraitFrameIndex = portraitIdleStart;
            portraitFrameTimer = 0f;
            portraitIdleDelayTimer = GetRandomPortraitIdleDelay();
            portraitIdleVariationPlaying = false;
            portraitIdleLooping = true;
            SetPortraitFrame(portraitFrameIndex);
        }

        private void UpdatePortraitIdleLoop()
        {
            if (!portraitIdleLooping || activePortraitFrames == null || activePortraitFrames.Length == 0 || portraitImage == null)
                return;

            float frameDuration = 1f / Mathf.Max(0.01f, portraitFramesPerSecond);

            if (!portraitIdleVariationPlaying)
            {
                portraitIdleDelayTimer -= Time.unscaledDeltaTime;
                if (portraitIdleDelayTimer > 0f)
                    return;

                if (!TryChoosePortraitIdleVariation())
                {
                    portraitIdleDelayTimer = GetRandomPortraitIdleDelay();
                    return;
                }

                portraitFrameTimer = 0f;
                portraitFrameIndex = portraitIdleVariationStart;
                SetPortraitFrame(portraitFrameIndex);
                return;
            }

            portraitFrameTimer += Time.unscaledDeltaTime;
            if (portraitFrameTimer < frameDuration)
                return;

            portraitFrameTimer -= frameDuration;
            portraitFrameIndex++;

            if (portraitFrameIndex > portraitIdleVariationEnd)
            {
                portraitIdleVariationPlaying = false;
                portraitFrameIndex = portraitIdleStart;
                portraitIdleDelayTimer = GetRandomPortraitIdleDelay();
            }

            SetPortraitFrame(portraitFrameIndex);
        }

        private bool TryChoosePortraitIdleVariation()
        {
            bool playEarWiggle = UnityEngine.Random.value < portraitEarWiggleChance;

            if (playEarWiggle && TryBeginPortraitIdleVariation(23, 28))
                return true;

            if (TryBeginPortraitIdleVariation(30, 36))
                return true;

            return !playEarWiggle && TryBeginPortraitIdleVariation(23, 28);
        }

        private bool TryBeginPortraitIdleVariation(int startFrame, int endFrame)
        {
            if (activePortraitFrames == null || activePortraitFrames.Length == 0)
                return false;

            int start = Mathf.Clamp(startFrame, 0, activePortraitFrames.Length - 1);
            int end = Mathf.Clamp(endFrame, 0, activePortraitFrames.Length - 1);
            if (start > end)
                return false;

            portraitIdleVariationStart = start;
            portraitIdleVariationEnd = end;
            portraitIdleVariationPlaying = true;
            return true;
        }

        private float GetRandomPortraitIdleDelay()
        {
            float minimumDelay = Mathf.Max(0.1f, Mathf.Min(portraitIdleVariationDelayRange.x, portraitIdleVariationDelayRange.y));
            float maximumDelay = Mathf.Max(minimumDelay, Mathf.Max(portraitIdleVariationDelayRange.x, portraitIdleVariationDelayRange.y));
            return UnityEngine.Random.Range(minimumDelay, maximumDelay);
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
            GameAudio.PlaySelection();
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

        private int ConsumeChoiceNavigationDelta()
        {
            if (Time.unscaledTime < nextAllowedChoiceNavigationTime)
                return 0;

            int delta = 0;

            if (navigateAction != null)
            {
                Vector2 navigation = navigateAction.ReadValue<Vector2>();
                if (navigation.y > 0.5f)
                    delta = -1;
                else if (navigation.y < -0.5f)
                    delta = 1;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
                    delta = -1;
                else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
                    delta = 1;
            }

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                if (gamepad.dpad.up.wasPressedThisFrame)
                    delta = -1;
                else if (gamepad.dpad.down.wasPressedThisFrame)
                    delta = 1;
            }

            if (delta == 0)
                return 0;

            nextAllowedChoiceNavigationTime = Time.unscaledTime + choiceNavigationDebounceTime;
            return delta;
        }

        private bool ConsumeCancelPressed()
        {
            bool pressed = cancelAction != null && cancelAction.WasPressedThisFrame();

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                pressed = true;

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.buttonEast.wasPressedThisFrame)
                pressed = true;

            return pressed;
        }

        private int ConsumeDirectChoicePressed(IReadOnlyList<DialogueChoiceOption> choices)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || choices == null)
                return -1;

            KeyControl[] numberKeys =
            {
                keyboard.digit1Key,
                keyboard.digit2Key,
                keyboard.digit3Key,
                keyboard.digit4Key,
                keyboard.digit5Key,
                keyboard.digit6Key,
                keyboard.digit7Key,
                keyboard.digit8Key,
                keyboard.digit9Key
            };

            int count = Mathf.Min(choices.Count, numberKeys.Length);
            for (int i = 0; i < count; i++)
            {
                if (numberKeys[i].wasPressedThisFrame && choices[i].IsEnabled)
                    return i;
            }

            return -1;
        }

        private static int GetFirstEnabledChoiceIndex(IReadOnlyList<DialogueChoiceOption> choices)
        {
            if (choices == null)
                return -1;

            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i].IsEnabled)
                    return i;
            }

            return -1;
        }

        private static int MoveChoiceSelection(int currentIndex, int delta, IReadOnlyList<DialogueChoiceOption> choices)
        {
            if (choices == null || choices.Count == 0)
                return -1;

            int index = currentIndex;
            for (int i = 0; i < choices.Count; i++)
            {
                index = (index + delta + choices.Count) % choices.Count;
                if (choices[index].IsEnabled)
                    return index;
            }

            return currentIndex;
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
            navigateAction = uiActionMap != null ? uiActionMap.FindAction(navigateActionName, false) : null;
            cancelAction = uiActionMap != null ? uiActionMap.FindAction(cancelActionName, false) : null;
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
            EnsureEventSystem();
            EnsureDialogWindow();
            EnsurePortraitImage();
            EnsureDialogText();
            EnsureContinueIndicator();
            EnsurePlayerChoicePanel();
            EnsureQuestDetailsPanel();
            ApplyAssetReferences();
        }

        private void FindExistingUIReferences()
        {
            if (dialogCanvas == null)
                dialogCanvas = GetComponentInChildren<Canvas>(true);

            Transform canvasTransform = dialogCanvas != null ? dialogCanvas.transform : transform.Find("NPC Dialogue Canvas");
            Transform windowTransform = canvasTransform != null ? canvasTransform.Find("Dialog Window") : transform.Find("Dialog Window");
            Transform playerWindowTransform = canvasTransform != null ? canvasTransform.Find("Player Dialog Window") : transform.Find("Player Dialog Window");
            Transform questDetailsTransform = canvasTransform != null ? canvasTransform.Find("Quest Details Panel") : transform.Find("Quest Details Panel");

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

            if (playerDialogWindowRect == null && playerWindowTransform != null)
                playerDialogWindowRect = playerWindowTransform.GetComponent<RectTransform>();

            if (playerDialogGroup == null && playerWindowTransform != null)
                playerDialogGroup = playerWindowTransform.GetComponent<CanvasGroup>();

            if (playerDialogWindowImage == null && playerWindowTransform != null)
            {
                Transform backgroundTransform = playerWindowTransform.Find("Flipped Background");
                if (backgroundTransform != null)
                    playerDialogWindowImage = backgroundTransform.GetComponent<Image>();
            }

            if (choiceContainer == null && playerWindowTransform != null)
            {
                Transform choicesTransform = playerWindowTransform.Find("Choices");
                if (choicesTransform != null)
                    choiceContainer = choicesTransform.GetComponent<RectTransform>();
            }

            if (questDetailsPanelRect == null && questDetailsTransform != null)
                questDetailsPanelRect = questDetailsTransform.GetComponent<RectTransform>();

            if (questDetailsGroup == null && questDetailsTransform != null)
                questDetailsGroup = questDetailsTransform.GetComponent<CanvasGroup>();

            if (questDetailsPanelImage == null && questDetailsTransform != null)
                questDetailsPanelImage = questDetailsTransform.GetComponent<Image>();

            if (questDetailsTitleText == null && questDetailsTransform != null)
            {
                Transform titleTransform = questDetailsTransform.Find("Title");
                if (titleTransform != null)
                    questDetailsTitleText = titleTransform.GetComponent<Text>();
            }

            if (questDetailsDescriptionText == null && questDetailsTransform != null)
            {
                Transform descriptionTransform = questDetailsTransform.Find("Description");
                if (descriptionTransform != null)
                    questDetailsDescriptionText = descriptionTransform.GetComponent<Text>();
            }

            if (questObjectiveContainer == null && questDetailsTransform != null)
            {
                Transform objectiveTransform = questDetailsTransform.Find("Objectives");
                if (objectiveTransform != null)
                    questObjectiveContainer = objectiveTransform.GetComponent<RectTransform>();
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
            dialogCanvas.transform.localScale = Vector3.one;

            CanvasScaler scaler = dialogCanvas.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = dialogCanvas.gameObject.AddComponent<CanvasScaler>();

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 800f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
                return;

            GameObject eventSystemObject = new("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();

            if (inputActions != null)
                inputModule.actionsAsset = inputActions;
        }

        private void EnsureDialogWindow()
        {
            if (dialogWindowRect == null && dialogWindowImage != null)
                dialogWindowRect = dialogWindowImage.rectTransform;

            if (dialogWindowRect == null)
            {
                GameObject windowObject = new("Dialog Window", typeof(RectTransform));
                windowObject.transform.SetParent(dialogCanvas.transform, false);
                dialogWindowRect = windowObject.GetComponent<RectTransform>();
            }

            if (dialogGroup == null)
                dialogGroup = dialogWindowRect.gameObject.GetComponent<CanvasGroup>() ?? dialogWindowRect.gameObject.AddComponent<CanvasGroup>();

            if (dialogWindowImage == null)
                dialogWindowImage = dialogWindowRect.gameObject.GetComponent<Image>() ?? dialogWindowRect.gameObject.AddComponent<Image>();

            if (!isConversationActive)
                ApplyDialogWindowLayout();
        }

        private void ApplyDialogWindowLayout()
        {
            if (dialogWindowRect == null)
                return;

            dialogWindowRect.anchorMin = new Vector2(0f, 0f);
            dialogWindowRect.anchorMax = new Vector2(0f, 0f);
            dialogWindowRect.pivot = new Vector2(0f, 0f);
            dialogWindowRect.anchoredPosition = dialogWindowOffset;
            dialogWindowRect.sizeDelta = dialogWindowSize;
            dialogWindowRestAnchoredPosition = dialogWindowOffset;
            capturedDialogWindowRestPosition = true;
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

        private void EnsurePlayerChoicePanel()
        {
            if (playerDialogWindowRect == null)
            {
                GameObject windowObject = new("Player Dialog Window", typeof(RectTransform));
                windowObject.transform.SetParent(dialogCanvas.transform, false);
                playerDialogWindowRect = windowObject.GetComponent<RectTransform>();
                playerDialogGroup = windowObject.AddComponent<CanvasGroup>();
            }

            if (playerDialogGroup == null)
                playerDialogGroup = playerDialogWindowRect.gameObject.AddComponent<CanvasGroup>();

            if (playerDialogWindowImage == null)
            {
                GameObject backgroundObject = new("Flipped Background", typeof(RectTransform));
                backgroundObject.transform.SetParent(playerDialogWindowRect, false);
                backgroundObject.transform.SetAsFirstSibling();
                playerDialogWindowImage = backgroundObject.AddComponent<Image>();

                RectTransform rect = backgroundObject.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            if (playerDialogWindowImage != null)
                playerDialogWindowImage.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            if (choiceContainer == null)
            {
                GameObject choicesObject = new("Choices", typeof(RectTransform));
                choicesObject.transform.SetParent(playerDialogWindowRect, false);
                choiceContainer = choicesObject.GetComponent<RectTransform>();
            }

            choiceContainer.anchorMin = Vector2.zero;
            choiceContainer.anchorMax = Vector2.one;
            choiceContainer.offsetMin = new Vector2(choiceTextPadding.x, choiceTextPadding.y);
            choiceContainer.offsetMax = new Vector2(-choiceTextPadding.x, -choiceTextPadding.y);

            playerDialogWindowRect.anchorMin = new Vector2(0f, 0f);
            playerDialogWindowRect.anchorMax = new Vector2(0f, 0f);
            playerDialogWindowRect.pivot = new Vector2(0f, 0f);
            playerDialogWindowRect.anchoredPosition = playerDialogWindowOffset;
            playerDialogWindowRect.sizeDelta = playerDialogWindowSize;
            CapturePlayerDialogWindowRestScale();
            SetPlayerDialogWindowScale(Vector3.zero);

            if (playerDialogGroup != null)
            {
                playerDialogGroup.alpha = 0f;
                playerDialogGroup.interactable = false;
                playerDialogGroup.blocksRaycasts = false;
            }
        }

        private void EnsureQuestDetailsPanel()
        {
            if (questDetailsPanelRect == null)
            {
                GameObject panelObject = new("Quest Details Panel", typeof(RectTransform));
                panelObject.transform.SetParent(dialogCanvas.transform, false);
                questDetailsPanelRect = panelObject.GetComponent<RectTransform>();
            }

            if (questDetailsGroup == null)
                questDetailsGroup = questDetailsPanelRect.gameObject.GetComponent<CanvasGroup>() ?? questDetailsPanelRect.gameObject.AddComponent<CanvasGroup>();

            if (questDetailsPanelImage == null)
                questDetailsPanelImage = questDetailsPanelRect.gameObject.GetComponent<Image>() ?? questDetailsPanelRect.gameObject.AddComponent<Image>();

            questDetailsPanelRect.anchorMin = new Vector2(1f, 0.5f);
            questDetailsPanelRect.anchorMax = new Vector2(1f, 0.5f);
            questDetailsPanelRect.pivot = new Vector2(1f, 0.5f);
            questDetailsPanelRect.anchoredPosition = questDetailsPanelOffset;
            questDetailsPanelRect.sizeDelta = questDetailsPanelSize;

            if (questDetailsTitleText == null)
                questDetailsTitleText = CreateQuestDetailsText("Title", questDetailsPanelRect, TextAnchor.MiddleCenter, questTitleFontSize, questTitleColor);

            RectTransform titleRect = questDetailsTitleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -24f);
            titleRect.sizeDelta = new Vector2(-questDetailsPadding.x * 2f, 34f);

            if (questDetailsDescriptionText == null)
                questDetailsDescriptionText = CreateQuestDetailsText("Description", questDetailsPanelRect, TextAnchor.UpperCenter, questDescriptionFontSize, questBodyColor);

            RectTransform descriptionRect = questDetailsDescriptionText.rectTransform;
            descriptionRect.anchorMin = new Vector2(0f, 1f);
            descriptionRect.anchorMax = new Vector2(1f, 1f);
            descriptionRect.pivot = new Vector2(0.5f, 1f);
            descriptionRect.anchoredPosition = new Vector2(0f, -70f);
            descriptionRect.sizeDelta = new Vector2(-questDetailsPadding.x * 2f, 88f);

            if (questObjectiveContainer == null)
            {
                GameObject objectiveObject = new("Objectives", typeof(RectTransform));
                objectiveObject.transform.SetParent(questDetailsPanelRect, false);
                questObjectiveContainer = objectiveObject.GetComponent<RectTransform>();
            }

            questObjectiveContainer.anchorMin = Vector2.zero;
            questObjectiveContainer.anchorMax = Vector2.one;
            questObjectiveContainer.offsetMin = new Vector2(questDetailsPadding.x, questDetailsPadding.y);
            questObjectiveContainer.offsetMax = new Vector2(-questDetailsPadding.x, -188f);

            CaptureQuestDetailsPanelRestScale();
            SetQuestDetailsPanelScale(Vector3.zero);

            if (questDetailsGroup != null)
            {
                questDetailsGroup.alpha = 0f;
                questDetailsGroup.interactable = false;
                questDetailsGroup.blocksRaycasts = false;
            }
        }

        private void BuildQuestDetailsPanel(QuestDefinition quest)
        {
            if (questDetailsTitleText != null)
                questDetailsTitleText.text = quest != null ? quest.Title : "Quest";

            if (questDetailsDescriptionText != null)
                questDetailsDescriptionText.text = quest != null ? quest.Description : string.Empty;

            ClearQuestObjectiveRows();

            IReadOnlyList<QuestObjectiveDefinition> objectives = quest != null ? quest.Objectives : null;
            float nextRowY = 0f;
            int requirementIndex = 0;
            nextRowY = CreateQuestSectionHeaderRow("Requirements", nextRowY);

            if (objectives == null || objectives.Count == 0)
            {
                nextRowY = CreateQuestObjectiveRow(nextRowY, requirementIndex, new QuestObjectiveDisplayInfo("No listed requirements.", null, 0, 1, false));
                requirementIndex++;
            }
            else
            {
                for (int i = 0; i < objectives.Count; i++)
                {
                    QuestObjectiveDefinition objective = objectives[i];
                    if (objective == null)
                        continue;

                    nextRowY = CreateQuestObjectiveRow(nextRowY, requirementIndex, objective.GetDisplayInfo());
                    requirementIndex++;
                }
            }

            if (requirementIndex == 0)
                nextRowY = CreateQuestObjectiveRow(nextRowY, requirementIndex, new QuestObjectiveDisplayInfo("No listed requirements.", null, 0, 1, false));

            nextRowY += GetQuestDetailRowSpacing() * 0.5f;
            nextRowY = CreateQuestSectionHeaderRow("Rewards", nextRowY);

            IReadOnlyList<QuestReward> rewards = quest != null ? quest.Rewards : null;
            int rewardIndex = 0;
            if (rewards != null)
            {
                for (int i = 0; i < rewards.Count; i++)
                {
                    QuestReward reward = rewards[i];
                    if (reward == null || !reward.IsValid)
                        continue;

                    nextRowY = CreateQuestRewardRow(nextRowY, rewardIndex, reward.GetDisplayInfo());
                    rewardIndex++;
                }
            }

            if (rewardIndex == 0)
                CreateQuestPlaceholderRow("No listed rewards.", nextRowY);
        }

        private float CreateQuestSectionHeaderRow(string label, float yOffset)
        {
            float headerHeight = Mathf.Max(18f, GetQuestDetailRowHeight() * 0.42f);
            int fontSize = Mathf.Max(12, questRequirementFontSize - 1);
            return CreateQuestDetailRow($"{label} Header", yOffset, headerHeight, label, null, questTitleColor, fontSize);
        }

        private float CreateQuestObjectiveRow(float yOffset, int index, QuestObjectiveDisplayInfo info)
        {
            Color labelColor = info.ShowAmount ? questBodyColor : questMutedColor;
            return CreateQuestDetailRow($"Requirement {index + 1}", yOffset, GetQuestDetailRowHeight(), info.RequirementText, info.Icon, labelColor, questRequirementFontSize);
        }

        private float CreateQuestRewardRow(float yOffset, int index, QuestRewardDisplayInfo info)
        {
            return CreateQuestDetailRow($"Reward {index + 1}", yOffset, GetQuestDetailRowHeight(), info.RewardText, info.Icon, questBodyColor, questRequirementFontSize);
        }

        private float CreateQuestPlaceholderRow(string label, float yOffset)
        {
            return CreateQuestDetailRow(label, yOffset, GetQuestDetailRowHeight(), label, null, questMutedColor, questRequirementFontSize);
        }

        private float GetQuestDetailRowHeight()
        {
            return Mathf.Max(questRequirementSlotSize.y, questRequirementRowHeight - 8f);
        }

        private float GetQuestDetailRowSpacing()
        {
            return Mathf.Min(questRequirementRowSpacing, 4f);
        }

        private float CreateQuestDetailRow(string rowName, float yOffset, float rowHeight, string labelText, Sprite icon, Color labelColor, int fontSize)
        {
            if (questObjectiveContainer == null)
                return yOffset;

            GameObject rowObject = new(rowName, typeof(RectTransform));
            rowObject.transform.SetParent(questObjectiveContainer, false);
            questObjectiveRows.Add(rowObject);

            RectTransform rowRect = rowObject.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.sizeDelta = new Vector2(0f, rowHeight);
            rowRect.anchoredPosition = new Vector2(0f, -yOffset);

            float labelLeft = 0f;
            if (icon != null)
            {
                GameObject slotObject = new("Slot", typeof(RectTransform));
                slotObject.transform.SetParent(rowObject.transform, false);
                Image slotImage = slotObject.AddComponent<Image>();
                slotImage.sprite = questRequirementSlotSprite;
                slotImage.type = Image.Type.Simple;
                slotImage.raycastTarget = false;

                RectTransform slotRect = slotObject.GetComponent<RectTransform>();
                slotRect.anchorMin = new Vector2(0f, 0.5f);
                slotRect.anchorMax = new Vector2(0f, 0.5f);
                slotRect.pivot = new Vector2(0f, 0.5f);
                slotRect.anchoredPosition = Vector2.zero;
                slotRect.sizeDelta = questRequirementSlotSize;

                GameObject iconObject = new("Icon", typeof(RectTransform));
                iconObject.transform.SetParent(slotObject.transform, false);
                Image iconImage = iconObject.AddComponent<Image>();
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;

                RectTransform iconRect = iconObject.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = Vector2.zero;
                iconRect.sizeDelta = questRequirementSlotSize * 0.62f;

                labelLeft = questRequirementSlotSize.x + 16f;
            }

            Text label = CreateQuestDetailsText("Label", rowRect, TextAnchor.MiddleLeft, fontSize, labelColor);
            label.text = string.IsNullOrWhiteSpace(labelText) ? "Quest detail" : labelText.Trim();
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.lineSpacing = 0.9f;

            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(labelLeft, 0f);
            labelRect.offsetMax = Vector2.zero;

            return yOffset + rowHeight + GetQuestDetailRowSpacing();
        }

        private Text CreateQuestDetailsText(string name, Transform parent, TextAnchor alignment, int size, Color color)
        {
            GameObject textObject = new(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.AddComponent<Text>();
            text.raycastTarget = false;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.fontSize = size;
            text.color = color;
            text.font = dialogFont != null ? dialogFont : GetFallbackFont();
            return text;
        }

        private void ClearQuestObjectiveRows()
        {
            for (int i = 0; i < questObjectiveRows.Count; i++)
            {
                if (questObjectiveRows[i] == null)
                    continue;

                if (Application.isPlaying)
                    Destroy(questObjectiveRows[i]);
                else
                    DestroyImmediate(questObjectiveRows[i]);
            }

            questObjectiveRows.Clear();
        }

        private void BuildChoiceRows(IReadOnlyList<DialogueChoiceOption> choices)
        {
            EnsureChoiceRowCapacity(choices.Count);

            float containerHeight = choiceContainer.rect.height > 1f
                ? choiceContainer.rect.height
                : Mathf.Max(minimumChoiceRowHeight, playerDialogWindowSize.y - choiceTextPadding.y * 2f);
            float availableHeight = Mathf.Max(minimumChoiceRowHeight, containerHeight);
            float rowHeight = Mathf.Max(minimumChoiceRowHeight, availableHeight / Mathf.Max(1, choices.Count));
            float fontSize = Mathf.Min(choiceFontSize, Mathf.Max(14f, rowHeight - 8f));

            for (int i = 0; i < choiceTexts.Count; i++)
            {
                bool active = i < choices.Count;
                choiceTexts[i].transform.parent.gameObject.SetActive(active);

                if (!active)
                    continue;

                RectTransform rowRect = choiceTexts[i].transform.parent.GetComponent<RectTransform>();
                rowRect.anchorMin = new Vector2(0f, 1f);
                rowRect.anchorMax = new Vector2(1f, 1f);
                rowRect.pivot = new Vector2(0.5f, 1f);
                rowRect.sizeDelta = new Vector2(0f, rowHeight);
                rowRect.anchoredPosition = new Vector2(0f, -rowHeight * i);

                choiceTexts[i].text = choices[i].Text;
                choiceTexts[i].fontSize = Mathf.RoundToInt(fontSize);
                choiceTexts[i].color = choices[i].IsEnabled ? choiceNormalColor : choiceDisabledColor;

                if (choiceButtons[i] != null)
                    choiceButtons[i].interactable = choices[i].IsEnabled;

                if (choiceHighlights[i] != null)
                    choiceHighlights[i].color = Color.clear;
            }
        }

        private void EnsureChoiceRowCapacity(int count)
        {
            while (choiceTexts.Count < count)
                CreateChoiceRow(choiceTexts.Count);
        }

        private void CreateChoiceRow(int index)
        {
            GameObject rowObject = new($"Choice {index + 1}", typeof(RectTransform));
            rowObject.transform.SetParent(choiceContainer, false);
            RectTransform rowRect = rowObject.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);

            Image highlight = rowObject.AddComponent<Image>();
            highlight.color = Color.clear;

            Button button = rowObject.AddComponent<Button>();
            button.targetGraphic = highlight;
            button.transition = Selectable.Transition.None;
            int capturedIndex = index;
            button.onClick.AddListener(() => clickedChoiceIndex = capturedIndex);

            EventTrigger pointerEvents = rowObject.AddComponent<EventTrigger>();
            EventTrigger.Entry pointerEnter = new()
            {
                eventID = EventTriggerType.PointerEnter
            };
            pointerEnter.callback.AddListener(_ => hoveredChoiceIndex = capturedIndex);
            pointerEvents.triggers.Add(pointerEnter);

            GameObject labelObject = new("Label", typeof(RectTransform));
            labelObject.transform.SetParent(rowObject.transform, false);
            Text label = labelObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.color = choiceNormalColor;
            label.fontSize = choiceFontSize;
            label.lineSpacing = 0.9f;
            if (dialogFont != null)
                label.font = dialogFont;

            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(12f, 0f);
            labelRect.offsetMax = new Vector2(-12f, 0f);

            choiceTexts.Add(label);
            choiceHighlights.Add(highlight);
            choiceButtons.Add(button);
        }

        private void RefreshChoiceSelection(int selectedChoice, IReadOnlyList<DialogueChoiceOption> choices)
        {
            for (int i = 0; i < choiceTexts.Count; i++)
            {
                bool hasChoice = choices != null && i < choices.Count;
                if (!hasChoice)
                    continue;

                bool selected = i == selectedChoice;
                bool enabledChoice = choices[i].IsEnabled;

                if (choiceHighlights[i] != null)
                    choiceHighlights[i].color = selected && enabledChoice ? choiceHighlightColor : Color.clear;

                if (choiceTexts[i] != null)
                    choiceTexts[i].color = !enabledChoice ? choiceDisabledColor : selected ? choiceSelectedColor : choiceNormalColor;
            }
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

            if (playerDialogWindowImage != null)
            {
                playerDialogWindowImage.sprite = playerDialogWindowSprite != null ? playerDialogWindowSprite : dialogWindowSprite;
                playerDialogWindowImage.type = Image.Type.Simple;
                playerDialogWindowImage.preserveAspect = false;
                playerDialogWindowImage.raycastTarget = false;
            }

            if (questDetailsPanelImage != null)
            {
                questDetailsPanelImage.sprite = questDetailsPanelSprite != null ? questDetailsPanelSprite : dialogWindowSprite;
                questDetailsPanelImage.type = Image.Type.Simple;
                questDetailsPanelImage.preserveAspect = true;
                questDetailsPanelImage.raycastTarget = false;
            }

            if (dialogFont != null)
            {
                for (int i = 0; i < choiceTexts.Count; i++)
                    choiceTexts[i].font = dialogFont;

                if (questDetailsTitleText != null)
                    questDetailsTitleText.font = dialogFont;

                if (questDetailsDescriptionText != null)
                    questDetailsDescriptionText.font = dialogFont;
            }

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

            if (playerDialogGroup != null)
            {
                playerDialogGroup.alpha = 0f;
                playerDialogGroup.interactable = false;
                playerDialogGroup.blocksRaycasts = false;
            }

            if (questDetailsGroup != null)
            {
                questDetailsGroup.alpha = 0f;
                questDetailsGroup.interactable = false;
                questDetailsGroup.blocksRaycasts = false;
            }

            if (!visible)
            {
                SetDialogWindowScale(Vector3.zero);
                SetPlayerDialogWindowScale(Vector3.zero);
                SetQuestDetailsPanelScale(Vector3.zero);
                SetDialogWindowPosition(dialogWindowRestAnchoredPosition);
            }
        }

        private static Font GetFallbackFont()
        {
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fallback != null ? fallback : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
