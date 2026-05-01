using System;
using MyProject.Items;
using UnityEngine;

namespace MyProject.World
{
    [CreateAssetMenu(menuName = "World/Trees/Tree Definition", fileName = "Tree Definition")]
    public sealed class TreeDefinition : ScriptableObject
    {
        [Header("Health")]
        [SerializeField, Min(1f)] private float maxHealth = 30f;

        [Header("Animation")]
        [SerializeField, Min(1f)] private float idleFramesPerSecond = 8f;
        [SerializeField, Min(1f)] private float fallFramesPerSecond = 12f;
        [SerializeField] private Sprite[] idleFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] fallFrames = Array.Empty<Sprite>();

        [Header("Placement")]
        [SerializeField] private Vector2 visualOffset = new(-3f, 0f);
        [SerializeField] private Vector2 chopTargetOffset = new(0f, 0.56f);
        [SerializeField, Min(0.05f)] private float chopTargetRadius = 0.82f;
        [SerializeField] private Vector2 trunkColliderOffset = new(0f, 0.4f);
        [SerializeField] private Vector2 trunkColliderSize = new(0.72f, 0.78f);
        [SerializeField] private bool keepColliderAsStump = true;
        [SerializeField] private Vector2 stumpColliderOffset = new(0f, 0.22f);
        [SerializeField] private Vector2 stumpColliderSize = new(0.62f, 0.42f);

        [Header("Loot")]
        [SerializeField] private ItemDropTable hitDropTable;
        [SerializeField] private ItemDropTable felledDropTable;
        [SerializeField, Min(0f)] private float hitDropSpreadRadius = 1.0f;
        [SerializeField, Min(0f)] private float felledDropSpreadRadius = 1.35f;

        [Header("Health Bar")]
        [SerializeField] private bool showHealthBar = true;
        [SerializeField] private bool showHealthBarWhenFull;
        [SerializeField] private Vector2 healthBarOffset = new(0f, 1.35f);
        [SerializeField] private Vector2 healthBarSize = new(0.74f, 0.075f);
        [SerializeField] private Color healthBarFillColor = Color.white;
        [SerializeField] private Color healthBarBackgroundColor = new(0.05f, 0.04f, 0.04f, 0.72f);
        [SerializeField, Min(0f)] private float healthBarBorder = 0.018f;
        [SerializeField] private int healthBarSortingOffset = 20;

        public float MaxHealth => Mathf.Max(1f, maxHealth);
        public float IdleFramesPerSecond => Mathf.Max(1f, idleFramesPerSecond);
        public float FallFramesPerSecond => Mathf.Max(1f, fallFramesPerSecond);
        public Sprite[] IdleFrames => idleFrames ?? Array.Empty<Sprite>();
        public Sprite[] FallFrames => fallFrames ?? Array.Empty<Sprite>();
        public Vector2 VisualOffset => visualOffset;
        public Vector2 ChopTargetOffset => chopTargetOffset;
        public float ChopTargetRadius => Mathf.Max(0.05f, chopTargetRadius);
        public Vector2 TrunkColliderOffset => trunkColliderOffset;
        public Vector2 TrunkColliderSize => ClampSize(trunkColliderSize);
        public bool KeepColliderAsStump => keepColliderAsStump;
        public Vector2 StumpColliderOffset => stumpColliderOffset;
        public Vector2 StumpColliderSize => ClampSize(stumpColliderSize);
        public ItemDropTable HitDropTable => hitDropTable;
        public ItemDropTable FelledDropTable => felledDropTable;
        public float HitDropSpreadRadius => Mathf.Max(0f, hitDropSpreadRadius);
        public float FelledDropSpreadRadius => Mathf.Max(0f, felledDropSpreadRadius);
        public bool ShowHealthBar => showHealthBar;
        public bool ShowHealthBarWhenFull => showHealthBarWhenFull;
        public Vector2 HealthBarOffset => healthBarOffset;
        public Vector2 HealthBarSize => ClampSize(healthBarSize);
        public Color HealthBarFillColor => healthBarFillColor;
        public Color HealthBarBackgroundColor => healthBarBackgroundColor;
        public float HealthBarBorder => Mathf.Max(0f, healthBarBorder);
        public int HealthBarSortingOffset => healthBarSortingOffset;

        public Sprite FirstIdleFrame => IdleFrames.Length > 0 ? IdleFrames[0] : null;
        public Sprite FinalFallFrame => FallFrames.Length > 0 ? FallFrames[^1] : FirstIdleFrame;

        private static Vector2 ClampSize(Vector2 size)
        {
            return new Vector2(Mathf.Max(0.05f, size.x), Mathf.Max(0.05f, size.y));
        }
    }
}
