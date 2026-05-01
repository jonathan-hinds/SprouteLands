using MyProject.Items;
using MyProject.Player;
using UnityEngine;

namespace MyProject.World
{
    [CreateAssetMenu(menuName = "Tools/Axe Tool Profile", fileName = "Axe Tool Profile")]
    public sealed class AxeToolProfile : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private ItemDefinition toolItem;

        [Header("Use")]
        [SerializeField] private DirectionalSpriteAnimationSet animationSet;
        [SerializeField, Min(0.1f)] private float reach = 1.05f;
        [SerializeField, Min(0.05f)] private float searchRadius = 0.7f;
        [SerializeField, Min(0.01f)] private float useCooldown = 0.2f;

        [Header("Damage")]
        [SerializeField, Min(0f)] private float minimumDamage;
        [SerializeField, Min(0f)] private float perfectDamage = 10f;

        [Header("Minigame")]
        [SerializeField] private LoggingMinigameSettings minigame = new();

        public ItemDefinition ToolItem => toolItem;
        public DirectionalSpriteAnimationSet AnimationSet => animationSet;
        public float Reach => Mathf.Max(0.1f, reach);
        public float SearchRadius => Mathf.Max(0.05f, searchRadius);
        public float UseCooldown => Mathf.Max(0.01f, useCooldown);
        public LoggingMinigameSettings Minigame => minigame ?? new LoggingMinigameSettings();

        public bool Matches(ItemDefinition item)
        {
            if (item == null || item.ToolKind != ToolKind.Axe)
                return false;

            return toolItem == null || toolItem.MatchesId(item.ItemId);
        }

        public float CalculateDamage(float quality)
        {
            float min = Mathf.Max(0f, minimumDamage);
            float max = Mathf.Max(min, perfectDamage);
            return Mathf.Lerp(min, max, Mathf.Clamp01(quality));
        }
    }

    [System.Serializable]
    public sealed class LoggingMinigameSettings
    {
        [SerializeField, Min(96f)] private float barWidth = 220f;
        [SerializeField, Min(10f)] private float barHeight = 18f;
        [SerializeField, Min(0f)] private float horizontalOffset = 110f;
        [SerializeField] private float verticalOffset = 118f;
        [SerializeField, Range(2, 12)] private int segmentCount = 6;
        [SerializeField, Min(0f)] private float segmentGap = 2f;
        [SerializeField, Min(0.05f)] private float startSpeed = 0.28f;
        [SerializeField, Min(0f)] private float acceleration = 1.25f;
        [SerializeField, Min(0.05f)] private float maxSpeed = 2.4f;
        [SerializeField, Min(0.2f)] private float maxDuration = 2.4f;
        [SerializeField, Range(0.2f, 4f)] private float qualityExponent = 1.6f;
        [SerializeField] private Color[] segmentColors =
        {
            new(0.82f, 0.12f, 0.08f, 1f),
            new(0.95f, 0.28f, 0.10f, 1f),
            new(1f, 0.58f, 0.14f, 1f),
            new(0.96f, 0.82f, 0.20f, 1f),
            new(0.48f, 0.86f, 0.26f, 1f),
            new(0.14f, 0.86f, 0.32f, 1f)
        };

        public float BarWidth => Mathf.Max(96f, barWidth);
        public float BarHeight => Mathf.Max(10f, barHeight);
        public float HorizontalOffset => Mathf.Max(0f, horizontalOffset);
        public float VerticalOffset => verticalOffset;
        public int SegmentCount => Mathf.Clamp(segmentCount, 2, 12);
        public float SegmentGap => Mathf.Max(0f, segmentGap);
        public float StartSpeed => Mathf.Max(0.05f, startSpeed);
        public float Acceleration => Mathf.Max(0f, acceleration);
        public float MaxSpeed => Mathf.Max(StartSpeed, maxSpeed);
        public float MaxDuration => Mathf.Max(0.2f, maxDuration);
        public float QualityExponent => Mathf.Clamp(qualityExponent, 0.2f, 4f);
        public Color GetSegmentColor(int index)
        {
            int count = SegmentCount;
            if (segmentColors == null || segmentColors.Length == 0)
                return Color.Lerp(Color.red, Color.green, count <= 1 ? 1f : index / (float)(count - 1));

            int colorIndex = Mathf.Clamp(index, 0, segmentColors.Length - 1);
            return segmentColors[colorIndex];
        }
    }
}
