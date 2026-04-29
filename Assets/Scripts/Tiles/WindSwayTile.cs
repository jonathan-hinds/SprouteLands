using UnityEngine;
using UnityEngine.Tilemaps;

namespace MyProject.Tiles
{
    [CreateAssetMenu(fileName = "WindSwayTile", menuName = "Tiles/Wind Sway Tile")]
    public sealed class WindSwayTile : TileBase
    {
        [SerializeField] private Sprite sprite;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private float skewAmplitude = 0.045f;
        [SerializeField] private float scaleAmplitude = 0.012f;
        [SerializeField] private float frequency = 0.35f;
        [SerializeField] private float phaseOffset;

        public Sprite Sprite => sprite;

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            tileData.sprite = sprite;
            tileData.color = color;
            tileData.gameObject = null;
            tileData.colliderType = Tile.ColliderType.None;
            tileData.flags = TileFlags.None;

            float phase = (CurrentTime * frequency + phaseOffset + position.x * 0.173f + position.y * 0.291f) * Mathf.PI * 2f;
            float sway = Mathf.Sin(phase);
            float breathe = Mathf.Cos(phase * 0.73f);

            Matrix4x4 matrix = Matrix4x4.identity;
            matrix.m00 = 1f + breathe * scaleAmplitude;
            matrix.m01 = sway * skewAmplitude;
            tileData.transform = matrix;
        }

        private static float CurrentTime
        {
            get
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    return (float)UnityEditor.EditorApplication.timeSinceStartup;
#endif
                return Time.time;
            }
        }

#if UNITY_EDITOR
        public void Configure(Sprite tileSprite, float skew, float scale, float windFrequency, float phase)
        {
            sprite = tileSprite;
            color = Color.white;
            skewAmplitude = skew;
            scaleAmplitude = scale;
            frequency = windFrequency;
            phaseOffset = phase;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
