using System.Collections.Generic;
using MyProject.Rendering;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MyProject.Tiles
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tilemap))]
    public sealed class YSortedDecorationTilemapRenderer : MonoBehaviour
    {
        [SerializeField] private bool animateWind;
        [SerializeField] private string sortingLayerName = "Default";
        [SerializeField] private int baseSortingOrder = 10000;
        [SerializeField] private int sortingOrderPerUnit = 100;
        [SerializeField, Min(0.02f)] private float refreshInterval = 0.08f;

        [Header("Wind")]
        [SerializeField] private float windFrequency = 0.28f;
        [SerializeField] private float windSkewAmplitude = 0.1f;
        [SerializeField] private float windHorizontalAmplitude = 0.035f;
        [SerializeField] private float windScaleAmplitude = 0.018f;

        private const string RenderRootName = "Y Sorted Decoration Sprites";

        private readonly List<RenderedTile> renderedTiles = new List<RenderedTile>();
        private Tilemap tilemap;
        private TilemapRenderer tilemapRenderer;
        private Transform renderRoot;
        private int lastHash;
        private float nextRefreshTime;

        private void OnEnable()
        {
            tilemap = GetComponent<Tilemap>();
            tilemapRenderer = GetComponent<TilemapRenderer>();
            Rebuild();
        }

        private void OnDisable()
        {
            if (tilemapRenderer != null)
                tilemapRenderer.enabled = true;
        }

        private void LateUpdate()
        {
            float now = CurrentTime;
            if (now >= nextRefreshTime)
            {
                int currentHash = CalculateTileHash();
                if (currentHash != lastHash)
                    Rebuild();

                nextRefreshTime = now + refreshInterval;
            }

            for (int i = 0; i < renderedTiles.Count; i++)
            {
                if (animateWind)
                    ApplyWind(renderedTiles[i], now);
            }
        }

        public void Configure(bool wind, string layerName, int baseOrder, int orderPerUnit)
        {
            animateWind = wind;
            sortingLayerName = layerName;
            baseSortingOrder = baseOrder;
            sortingOrderPerUnit = orderPerUnit;
            Rebuild();
        }

        [ContextMenu("Rebuild Y Sorted Decorations")]
        public void Rebuild()
        {
            if (tilemap == null)
                tilemap = GetComponent<Tilemap>();

            if (tilemapRenderer == null)
                tilemapRenderer = GetComponent<TilemapRenderer>();

            if (tilemapRenderer != null)
                tilemapRenderer.enabled = false;

            renderRoot = GetOrCreateRenderRoot();
            ClearRenderRoot();
            renderedTiles.Clear();

            foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
            {
                Sprite sprite = tilemap.GetSprite(cell);
                if (sprite == null)
                    continue;

                Vector3 baseWorldPosition = tilemap.CellToWorld(cell) + new Vector3(tilemap.tileAnchor.x, tilemap.tileAnchor.y, 0f);
            GameObject spriteObject = new GameObject($"Decoration {cell.x},{cell.y}");
            spriteObject.layer = gameObject.layer;
            spriteObject.transform.SetParent(renderRoot, false);
            spriteObject.transform.position = baseWorldPosition;

                SpriteRenderer spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
                spriteRenderer.sprite = sprite;
                spriteRenderer.color = tilemap.GetColor(cell);
                spriteRenderer.sortingLayerName = sortingLayerName;
                spriteRenderer.sortingOrder = CalculateOrder(baseWorldPosition.y);
                spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;

                renderedTiles.Add(new RenderedTile(spriteObject.transform, baseWorldPosition, cell));
            }

            lastHash = CalculateTileHash();
        }

        private int CalculateOrder(float feetY)
        {
            return baseSortingOrder - Mathf.RoundToInt(feetY * sortingOrderPerUnit);
        }

        private void ApplyWind(RenderedTile renderedTile, float now)
        {
            if (renderedTile.Transform == null)
                return;

            float phase = (now * windFrequency + renderedTile.Cell.x * 0.173f + renderedTile.Cell.y * 0.291f) * Mathf.PI * 2f;
            float sway = Mathf.Sin(phase);
            float breathe = Mathf.Cos(phase * 0.73f);

            Matrix4x4 matrix = Matrix4x4.identity;
            matrix.m00 = 1f + breathe * windScaleAmplitude;
            matrix.m01 = sway * windSkewAmplitude;
            matrix.m03 = sway * windHorizontalAmplitude;
            renderedTile.Transform.localPosition = renderRoot.InverseTransformPoint(renderedTile.BaseWorldPosition);
            renderedTile.Transform.localPosition += new Vector3(matrix.m03, 0f, 0f);
            renderedTile.Transform.localScale = new Vector3(matrix.m00, 1f, 1f);
            renderedTile.Transform.localRotation = Quaternion.Euler(0f, 0f, sway * windSkewAmplitude * 20f);
        }

        private Transform GetOrCreateRenderRoot()
        {
            Transform existing = transform.Find(RenderRootName);
            if (existing != null)
            {
                existing.gameObject.layer = gameObject.layer;
                return existing;
            }

            GameObject root = new GameObject(RenderRootName);
            root.layer = gameObject.layer;
            Transform rootTransform = root.transform;
            rootTransform.SetParent(transform, false);
            rootTransform.localPosition = Vector3.zero;
            rootTransform.localRotation = Quaternion.identity;
            rootTransform.localScale = Vector3.one;
            return rootTransform;
        }

        private void ClearRenderRoot()
        {
            for (int i = renderRoot.childCount - 1; i >= 0; i--)
                DestroyInEditMode(renderRoot.GetChild(i).gameObject);
        }

        private int CalculateTileHash()
        {
            if (tilemap == null)
                return 0;

            unchecked
            {
                int hash = 17;
                foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
                {
                    TileBase tile = tilemap.GetTile(cell);
                    if (tile == null)
                        continue;

                    hash = hash * 31 + cell.x;
                    hash = hash * 31 + cell.y;
                    hash = hash * 31 + tile.GetInstanceID();
                }

                return hash;
            }
        }

        private static void DestroyInEditMode(Object target)
        {
            if (target == null)
                return;

            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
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

        private readonly struct RenderedTile
        {
            public readonly Transform Transform;
            public readonly Vector3 BaseWorldPosition;
            public readonly Vector3Int Cell;

            public RenderedTile(Transform transform, Vector3 baseWorldPosition, Vector3Int cell)
            {
                Transform = transform;
                BaseWorldPosition = baseWorldPosition;
                Cell = cell;
            }
        }
    }
}
