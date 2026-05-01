using UnityEngine;

namespace MyProject.Crafting
{
    [CreateAssetMenu(menuName = "Crafting/World Buildable", fileName = "World Buildable")]
    public sealed class WorldBuildableDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string buildableId = "buildable_id";
        [SerializeField] private string displayName = "Buildable";
        [SerializeField, TextArea(2, 4)] private string description = "A structure that can be placed in the world.";

        [Header("Presentation")]
        [SerializeField] private Sprite icon;
        [SerializeField] private Sprite horizontalSprite;
        [SerializeField] private Sprite verticalSprite;

        [Header("Placement")]
        [SerializeField, Min(1)] private int minSegments = 1;
        [SerializeField, Min(1)] private int maxSegments = 12;
        [SerializeField] private Color validPreviewColor = new(0.8f, 1f, 0.8f, 0.58f);
        [SerializeField] private Color invalidPreviewColor = new(1f, 0.45f, 0.45f, 0.55f);
        [SerializeField] private string placedRootName = "World Builds";
        [SerializeField] private int sortingOrderOffset = 1;

        public string BuildableId => MyProject.Items.ItemDefinition.NormalizeId(string.IsNullOrWhiteSpace(buildableId) ? name : buildableId);
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? BuildableId : displayName.Trim();
        public string Description => string.IsNullOrWhiteSpace(description) ? string.Empty : description.Trim();
        public Sprite Icon => icon != null ? icon : horizontalSprite != null ? horizontalSprite : verticalSprite;
        public int MinSegments => Mathf.Max(1, minSegments);
        public int MaxSegments => Mathf.Max(MinSegments, maxSegments);
        public Color ValidPreviewColor => validPreviewColor;
        public Color InvalidPreviewColor => invalidPreviewColor;
        public string PlacedRootName => string.IsNullOrWhiteSpace(placedRootName) ? "World Builds" : placedRootName.Trim();
        public int SortingOrderOffset => sortingOrderOffset;

        public Sprite GetSprite(Vector2Int direction)
        {
            bool horizontal = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y);
            Sprite preferred = horizontal ? horizontalSprite : verticalSprite;
            if (preferred != null)
                return preferred;

            return horizontal ? verticalSprite : horizontalSprite;
        }
    }
}
