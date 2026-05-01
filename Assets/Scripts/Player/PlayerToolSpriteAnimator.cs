using System;
using System.Collections;
using UnityEngine;

namespace MyProject.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerToolSpriteAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private TopDownPlayerController playerController;

        private Coroutine playRoutine;
        private bool lockedMovementForAnimation;
        private bool hasSpriteBeforeAnimation;
        private Sprite spriteBeforeAnimation;

        public bool IsPlaying => playRoutine != null;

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

        public float GetDuration(DirectionalSpriteAnimationSet animationSet, Vector2 facing)
        {
            return animationSet != null ? animationSet.GetDuration(facing) : 0f;
        }

        public bool Play(DirectionalSpriteAnimationSet animationSet, Vector2 facing, Action onImpact)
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
            {
                StopCoroutine(playRoutine);
                RestoreCapturedSprite();
            }

            playRoutine = StartCoroutine(PlayRoutine(animationSet, frames, onImpact));
            return true;
        }

        private IEnumerator PlayRoutine(DirectionalSpriteAnimationSet animationSet, Sprite[] frames, Action onImpact)
        {
            ResolveReferences();

            bool wasAnimatorEnabled = animator != null && animator.enabled;
            bool wasMovementLocked = playerController != null && playerController.IsMovementLocked;
            lockedMovementForAnimation = playerController != null && !wasMovementLocked;
            hasSpriteBeforeAnimation = spriteRenderer != null;
            spriteBeforeAnimation = spriteRenderer != null ? spriteRenderer.sprite : null;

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

            RestoreCapturedSprite();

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

            RestoreCapturedSprite();

            if (animator != null)
                animator.enabled = true;

            if (playerController != null && lockedMovementForAnimation)
                playerController.SetMovementLocked(false);

            lockedMovementForAnimation = false;
        }

        private void RestoreCapturedSprite()
        {
            if (hasSpriteBeforeAnimation && spriteRenderer != null)
                spriteRenderer.sprite = spriteBeforeAnimation;

            hasSpriteBeforeAnimation = false;
            spriteBeforeAnimation = null;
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
