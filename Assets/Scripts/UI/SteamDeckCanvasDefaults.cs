using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasScaler))]
public sealed class SteamDeckCanvasDefaults : MonoBehaviour
{
    private static readonly Vector2 DeckReferenceResolution = new(1280f, 800f);

    [SerializeField] private float matchWidthOrHeight = 0.5f;

    private void Reset()
    {
        ApplyDefaults();
    }

    private void OnValidate()
    {
        ApplyDefaults();
    }

    private void ApplyDefaults()
    {
        var canvasScaler = GetComponent<CanvasScaler>();
        if (canvasScaler == null)
        {
            return;
        }

        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = DeckReferenceResolution;
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = Mathf.Clamp01(matchWidthOrHeight);
    }
}
