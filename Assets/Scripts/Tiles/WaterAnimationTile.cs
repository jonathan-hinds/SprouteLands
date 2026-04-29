using UnityEngine;
using UnityEngine.Tilemaps;

namespace MyProject.Tiles
{
    [CreateAssetMenu(fileName = "WaterAnimationTile", menuName = "Tiles/Water Animation Tile")]
    public sealed class WaterAnimationTile : TileBase
    {
        [SerializeField] private Sprite[] animationFrames = System.Array.Empty<Sprite>();
        [SerializeField] private float animationSpeed = 1f;
        [SerializeField] private float noiseScale = 0.35f;
        [SerializeField, Range(0f, 1f)] private float phaseSpread = 0.85f;
        [SerializeField] private float seed = 13.37f;
        [SerializeField] private Color color = Color.white;

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            tileData.sprite = animationFrames != null && animationFrames.Length > 0 ? animationFrames[0] : null;
            tileData.color = color;
            tileData.transform = Matrix4x4.identity;
            tileData.gameObject = null;
            tileData.flags = TileFlags.LockColor | TileFlags.LockTransform;
            tileData.colliderType = Tile.ColliderType.None;
        }

        public override bool GetTileAnimationData(
            Vector3Int position,
            ITilemap tilemap,
            ref TileAnimationData tileAnimationData)
        {
            if (animationFrames == null || animationFrames.Length <= 1)
                return false;

            tileAnimationData.animatedSprites = animationFrames;
            tileAnimationData.animationSpeed = animationSpeed;
            tileAnimationData.animationStartTime = GetStartOffset(position);
            return true;
        }

        private float GetStartOffset(Vector3Int position)
        {
            float scale = Mathf.Max(0.0001f, noiseScale);
            float noise = Mathf.PerlinNoise(position.x * scale + seed, position.y * scale - seed);
            float cycleDuration = animationFrames.Length / Mathf.Max(0.0001f, animationSpeed);
            return noise * cycleDuration * phaseSpread;
        }

#if UNITY_EDITOR
        public void Configure(Sprite[] frames, float speed, float scale, float spread, float noiseSeed)
        {
            animationFrames = frames ?? System.Array.Empty<Sprite>();
            animationSpeed = speed;
            noiseScale = scale;
            phaseSpread = Mathf.Clamp01(spread);
            seed = noiseSeed;
            color = Color.white;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
