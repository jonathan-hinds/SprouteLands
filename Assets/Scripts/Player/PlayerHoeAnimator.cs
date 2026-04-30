using System;
using System.Collections;
using UnityEngine;

namespace MyProject.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerHoeAnimator : MonoBehaviour
    {
        [SerializeField] private HoeAnimationSet animationSet;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private TopDownPlayerController playerController;

        private Coroutine playRoutine;
        private bool lockedMovementForAnimation;

        public bool IsPlaying => playRoutine != null;
        public float Duration
        {
            get
            {
                if (animationSet == null)
                    return 0f;

                int frameCount = Mathf.Max(
                    animationSet.LeftFrames.Length,
                    animationSet.RightFrames.Length,
                    animationSet.UpFrames.Length,
                    animationSet.DownFrames.Length);

                return frameCount / animationSet.FramesPerSecond;
            }
        }

        private void Reset()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            playerController = GetComponent<TopDownPlayerController>();
        }

        private void Awake()
        {
            ResolveReferences();
        }

        public void Configure(HoeAnimationSet set)
        {
            animationSet = set;
            ResolveReferences();
        }

        public bool Play(Vector2 facing, Action onImpact)
        {
            if (animationSet == null)
            {
                onImpact?.Invoke();
                return false;
            }

            Sprite[] frames = animationSet.GetFrames(facing);
            if (frames.Length == 0)
            {
                onImpact?.Invoke();
                return false;
            }

            if (playRoutine != null)
                StopCoroutine(playRoutine);

            playRoutine = StartCoroutine(PlayRoutine(frames, onImpact));
            return true;
        }

        private IEnumerator PlayRoutine(Sprite[] frames, Action onImpact)
        {
            ResolveReferences();

            bool wasAnimatorEnabled = animator != null && animator.enabled;
            bool wasMovementLocked = playerController != null && playerController.IsMovementLocked;
            lockedMovementForAnimation = playerController != null && !wasMovementLocked;

            if (playerController != null && lockedMovementForAnimation)
                playerController.SetMovementLocked(true);

            if (animator != null)
                animator.enabled = false;

            float secondsPerFrame = 1f / animationSet.FramesPerSecond;
            int impactFrame = Mathf.Clamp(animationSet.ImpactFrame, 0, frames.Length - 1);
            bool impactSent = false;

            for (int i = 0; i < frames.Length; i++)
            {
                if (spriteRenderer != null && frames[i] != null)
                    spriteRenderer.sprite = frames[i];

                if (!impactSent && i >= impactFrame)
                {
                    impactSent = true;
                    onImpact?.Invoke();
                }

                yield return new WaitForSeconds(secondsPerFrame);
            }

            if (!impactSent)
                onImpact?.Invoke();

            if (animator != null)
                animator.enabled = wasAnimatorEnabled;

            if (playerController != null && lockedMovementForAnimation)
                playerController.SetMovementLocked(false);

            lockedMovementForAnimation = false;
            playRoutine = null;
        }

        private void OnDisable()
        {
            if (playRoutine != null)
            {
                StopCoroutine(playRoutine);
                playRoutine = null;
            }

            if (animator != null)
                animator.enabled = true;

            if (playerController != null && lockedMovementForAnimation)
                playerController.SetMovementLocked(false);

            lockedMovementForAnimation = false;
        }

        private void ResolveReferences()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            if (animator == null)
                animator = GetComponent<Animator>();

            if (playerController == null)
                playerController = GetComponent<TopDownPlayerController>();
        }
    }
}
