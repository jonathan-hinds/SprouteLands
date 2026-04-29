using UnityEngine;

namespace MyProject.Rendering
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class YSortRenderer : MonoBehaviour
    {
        [SerializeField] private string sortingLayerName = "Default";
        [SerializeField] private int baseSortingOrder = 10000;
        [SerializeField] private int sortingOrderPerUnit = 100;
        [SerializeField] private float feetYOffset;

        private Renderer[] renderers;

        private void OnEnable()
        {
            CacheRenderers();
            UpdateSorting();
        }

        private void LateUpdate()
        {
            UpdateSorting();
        }

        public void Configure(string layerName, int baseOrder, int orderPerUnit, float yOffset)
        {
            sortingLayerName = layerName;
            baseSortingOrder = baseOrder;
            sortingOrderPerUnit = orderPerUnit;
            feetYOffset = yOffset;
            UpdateSorting();
        }

        private void UpdateSorting()
        {
            if (renderers == null || renderers.Length == 0)
                CacheRenderers();

            int order = CalculateOrder(transform.position.y + feetYOffset);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                    continue;

                renderers[i].sortingLayerName = sortingLayerName;
                renderers[i].sortingOrder = order;
            }
        }

        public int CalculateOrder(float feetY)
        {
            return baseSortingOrder - Mathf.RoundToInt(feetY * sortingOrderPerUnit);
        }

        private void CacheRenderers()
        {
            renderers = GetComponentsInChildren<Renderer>();
        }
    }
}
