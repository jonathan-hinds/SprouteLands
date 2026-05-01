using System;
using UnityEngine;

namespace MyProject.Player
{
    [CreateAssetMenu(menuName = "Player/Directional Sprite Animation Set", fileName = "Directional Sprite Animation Set")]
    public sealed class DirectionalSpriteAnimationSet : ScriptableObject
    {
        [SerializeField, Min(1f)] private float framesPerSecond = 12f;
        [SerializeField, Min(0)] private int impactFrame = 4;
        [SerializeField] private Sprite[] leftFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] rightFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] upFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] downFrames = Array.Empty<Sprite>();

        public float FramesPerSecond => Mathf.Max(1f, framesPerSecond);
        public int ImpactFrame => Mathf.Max(0, impactFrame);
        public Sprite[] LeftFrames => leftFrames ?? Array.Empty<Sprite>();
        public Sprite[] RightFrames => rightFrames ?? Array.Empty<Sprite>();
        public Sprite[] UpFrames => upFrames ?? Array.Empty<Sprite>();
        public Sprite[] DownFrames => downFrames ?? Array.Empty<Sprite>();

        public float GetDuration(Vector2 facing)
        {
            Sprite[] frames = GetFrames(facing);
            return frames.Length / FramesPerSecond;
        }

        public Sprite[] GetFrames(Vector2 facing)
        {
            Sprite[] preferredFrames;

            if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
                preferredFrames = facing.x < 0f ? LeftFrames : RightFrames;
            else if (facing.y > 0f)
                preferredFrames = UpFrames;
            else
                preferredFrames = DownFrames;

            if (preferredFrames.Length > 0)
                return preferredFrames;

            if (facing.x < 0f && LeftFrames.Length > 0)
                return LeftFrames;

            if (RightFrames.Length > 0)
                return RightFrames;

            if (LeftFrames.Length > 0)
                return LeftFrames;

            return UpFrames;
        }
    }
}
