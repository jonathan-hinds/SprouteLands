using MyProject.Quests;
using UnityEngine;
using UnityEngine.Serialization;

namespace MyProject.NPC
{
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    public sealed class NPCQuestIndicator : MonoBehaviour
    {
        [SerializeField] private Sprite availableQuestSprite;
        [SerializeField] private Sprite turnInQuestSprite;
        [SerializeField] private Vector3 localOffset = new(-0.45f, 1.52f, 0f);
        [SerializeField, Min(0.01f)] private float targetWorldSize = 1f;
        [SerializeField, Min(0.01f), FormerlySerializedAs("iconScale")] private float sizeMultiplier = 1f;
        [SerializeField, Range(0f, 1f)] private float acceptedQuestAlpha = 0.5f;
        [SerializeField] private float swayAmplitude = 0.11f;
        [SerializeField] private float swayFrequency = 0.85f;
        [SerializeField] private float horizontalDriftAmplitude = 0.07f;
        [SerializeField] private float horizontalDriftFrequency = 0.5f;
        [SerializeField] private int sortingOrderOffset = 34;

        private SpriteRenderer ownerRenderer;
        private SpriteRenderer availableRenderer;
        private SpriteRenderer questionRenderer;
        private QuestIndicatorState state = QuestIndicatorState.None;
        private float hoverPhase;

        private void Reset()
        {
            ownerRenderer = GetComponent<SpriteRenderer>();
        }

        private void Awake()
        {
            hoverPhase = GetStableHoverPhase();
            EnsureRenderers();
            ApplyState();
        }

        private void LateUpdate()
        {
            EnsureRenderers();
            PositionIcons();
            UpdateSorting();
        }

        public void Configure(Sprite availableSprite, Sprite questionSprite, float inProgressQuestionAlpha)
        {
            availableQuestSprite = availableSprite;
            turnInQuestSprite = questionSprite;
            acceptedQuestAlpha = Mathf.Clamp01(inProgressQuestionAlpha);
            EnsureRenderers();
            ApplyState();
        }

        public void SetState(QuestIndicatorState newState)
        {
            state = newState;
            EnsureRenderers();
            ApplyState();
        }

        private void EnsureRenderers()
        {
            if (ownerRenderer == null)
                ownerRenderer = GetComponent<SpriteRenderer>();

            availableRenderer = EnsureRenderer(availableRenderer, "Quest Available Indicator");
            questionRenderer = EnsureRenderer(questionRenderer, "Quest Turn In Indicator");
        }

        private SpriteRenderer EnsureRenderer(SpriteRenderer renderer, string childName)
        {
            if (renderer != null)
                return renderer;

            Transform existing = transform.Find(childName);
            if (existing == null)
            {
                GameObject indicatorObject = new(childName);
                indicatorObject.transform.SetParent(transform, false);
                existing = indicatorObject.transform;
            }

            renderer = existing.GetComponent<SpriteRenderer>();
            if (renderer == null)
                renderer = existing.gameObject.AddComponent<SpriteRenderer>();

            ApplyRendererScale(renderer);
            return renderer;
        }

        private void ApplyState()
        {
            bool showReadyToTurnIn = state.QuestionState == QuestQuestionIndicatorState.ReadyToTurnIn;
            bool showAvailable = !showReadyToTurnIn && state.HasAvailableQuest;
            bool showQuestion = !showAvailable && state.QuestionState != QuestQuestionIndicatorState.Hidden;

            if (availableRenderer != null)
            {
                availableRenderer.sprite = availableQuestSprite;
                ApplyRendererScale(availableRenderer);
                availableRenderer.enabled = showAvailable && availableQuestSprite != null;
                availableRenderer.color = Color.white;
            }

            if (questionRenderer != null)
            {
                questionRenderer.sprite = turnInQuestSprite;
                ApplyRendererScale(questionRenderer);
                questionRenderer.enabled = showQuestion && turnInQuestSprite != null;

                float alpha = state.QuestionState == QuestQuestionIndicatorState.InProgress ? acceptedQuestAlpha : 1f;
                questionRenderer.color = new Color(1f, 1f, 1f, alpha);
            }

            PositionIcons();
            UpdateSorting();
        }

        private void PositionIcons()
        {
            float vertical = Mathf.Sin(Time.time * swayFrequency + hoverPhase) * swayAmplitude;
            float horizontal = Mathf.Sin(Time.time * horizontalDriftFrequency + hoverPhase * 1.41f) * horizontalDriftAmplitude;
            Vector3 basePosition = localOffset + new Vector3(horizontal, vertical, 0f);

            if (availableRenderer != null)
                PositionRendererAtCenter(availableRenderer, basePosition);

            if (questionRenderer != null)
                PositionRendererAtCenter(questionRenderer, basePosition);
        }

        private void ApplyRendererScale(SpriteRenderer renderer)
        {
            if (renderer == null || renderer.sprite == null)
                return;

            Vector3 spriteSize = renderer.sprite.bounds.size;
            float largestDimension = Mathf.Max(Mathf.Abs(spriteSize.x), Mathf.Abs(spriteSize.y));
            if (largestDimension <= 0.0001f)
                return;

            float parentScale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
            parentScale = Mathf.Max(parentScale, 0.0001f);
            float scale = Mathf.Max(0.01f, targetWorldSize * sizeMultiplier) / (largestDimension * parentScale);
            renderer.transform.localScale = Vector3.one * scale;
        }

        private static void PositionRendererAtCenter(SpriteRenderer renderer, Vector3 centerLocalPosition)
        {
            if (renderer == null)
                return;

            Vector3 pivotOffset = renderer.sprite != null ? Vector3.Scale(renderer.sprite.bounds.center, renderer.transform.localScale) : Vector3.zero;
            renderer.transform.localPosition = centerLocalPosition - pivotOffset;
        }

        private float GetStableHoverPhase()
        {
            return Mathf.Abs(GetInstanceID() % 997) * 0.017f;
        }

        private void UpdateSorting()
        {
            if (ownerRenderer == null)
                return;

            ApplySorting(availableRenderer, sortingOrderOffset);
            ApplySorting(questionRenderer, sortingOrderOffset + 1);
        }

        private void ApplySorting(SpriteRenderer renderer, int offset)
        {
            if (renderer == null)
                return;

            renderer.sortingLayerID = ownerRenderer.sortingLayerID;
            renderer.sortingOrder = ownerRenderer.sortingOrder + offset;
        }
    }
}
