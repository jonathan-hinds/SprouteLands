using UnityEngine;
using UnityEngine.Tilemaps;

namespace MyProject.Tiles
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tilemap))]
    public sealed class FoliageWindAnimator : MonoBehaviour
    {
        [SerializeField, Min(0.02f)] private float refreshInterval = 0.05f;
        [SerializeField] private float skewAmplitude = 0.1f;
        [SerializeField] private float horizontalAmplitude = 0.035f;
        [SerializeField] private float scaleAmplitude = 0.018f;
        [SerializeField] private float frequency = 0.28f;

        private Tilemap tilemap;
        private float nextRefreshTime;

        private void OnEnable()
        {
            tilemap = GetComponent<Tilemap>();
            RefreshNow();
        }

        private void LateUpdate()
        {
            float now = CurrentTime;
            if (now < nextRefreshTime)
                return;

            RefreshNow();
            nextRefreshTime = now + refreshInterval;
        }

        private void RefreshNow()
        {
            if (tilemap == null)
                tilemap = GetComponent<Tilemap>();

            BoundsInt bounds = tilemap.cellBounds;
            foreach (Vector3Int cell in bounds.allPositionsWithin)
            {
                if (!tilemap.HasTile(cell))
                    continue;

                tilemap.SetTileFlags(cell, TileFlags.None);
                tilemap.SetTransformMatrix(cell, CreateWindMatrix(cell));
            }
        }

        private Matrix4x4 CreateWindMatrix(Vector3Int cell)
        {
            float phase = (CurrentTime * frequency + cell.x * 0.173f + cell.y * 0.291f) * Mathf.PI * 2f;
            float sway = Mathf.Sin(phase);
            float breathe = Mathf.Cos(phase * 0.73f);

            Matrix4x4 matrix = Matrix4x4.identity;
            matrix.m00 = 1f + breathe * scaleAmplitude;
            matrix.m01 = sway * skewAmplitude;
            matrix.m03 = sway * horizontalAmplitude;
            return matrix;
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
    }
}
