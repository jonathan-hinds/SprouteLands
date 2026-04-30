using UnityEngine;

namespace MyProject.Audio
{
    [CreateAssetMenu(menuName = "Audio/Game Audio Config", fileName = "GameAudioConfig")]
    public sealed class GameAudioConfig : ScriptableObject
    {
        [Header("Music")]
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.45f;

        [Header("Selection")]
        [SerializeField] private AudioClip selectionClip;
        [SerializeField, Range(0f, 1f)] private float selectionVolume = 0.75f;
        [SerializeField, Min(0f)] private float selectionMinimumInterval = 0.04f;

        [Header("Items")]
        [SerializeField] private AudioClip itemPickupClip;
        [SerializeField, Range(0f, 1f)] private float itemPickupVolume = 0.8f;

        public AudioClip BackgroundMusic => backgroundMusic;
        public float MusicVolume => musicVolume;
        public AudioClip SelectionClip => selectionClip;
        public float SelectionVolume => selectionVolume;
        public float SelectionMinimumInterval => selectionMinimumInterval;
        public AudioClip ItemPickupClip => itemPickupClip;
        public float ItemPickupVolume => itemPickupVolume;
    }
}
