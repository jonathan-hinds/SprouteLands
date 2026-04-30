using System.Collections;
using UnityEngine;

namespace MyProject.World
{
    public sealed class WeedBreakEffect : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private Color baseColor = Color.white;
        private int sortingOrder;

        public static WeedBreakEffect Spawn(Sprite sprite, Color color, Vector3 position, int sortingOrder)
        {
            GameObject effectObject = new GameObject("Weed Break Effect");
            effectObject.transform.position = position;

            WeedBreakEffect effect = effectObject.AddComponent<WeedBreakEffect>();
            effect.Configure(sprite, color, sortingOrder);
            return effect;
        }

        private void Configure(Sprite sprite, Color color, int order)
        {
            baseColor = color;
            sortingOrder = order;

            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = Color.white;
            spriteRenderer.sortingLayerName = "Default";
            spriteRenderer.sortingOrder = sortingOrder + 3;
            spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;

            StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            EmitBreakParticles(transform.position);

            float flashDuration = 0.11f;
            float elapsed = 0f;
            while (elapsed < flashDuration)
            {
                elapsed += Time.deltaTime;
                spriteRenderer.color = Mathf.FloorToInt(elapsed / 0.025f) % 2 == 0 ? Color.white : baseColor;
                yield return null;
            }

            float evaporateDuration = 0.18f;
            elapsed = 0f;
            Vector3 startScale = transform.localScale;
            Vector3 endScale = startScale * 0.65f;

            while (elapsed < evaporateDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / evaporateDuration);
                transform.localScale = Vector3.Lerp(startScale, endScale, t);
                transform.position += Vector3.up * (0.18f * Time.deltaTime);

                Color color = Color.Lerp(Color.white, baseColor, t);
                color.a = 1f - t;
                spriteRenderer.color = color;
                yield return null;
            }

            Destroy(gameObject);
        }

        private void EmitBreakParticles(Vector3 position)
        {
            GameObject particleObject = new GameObject("Weed Break Particles");
            particleObject.transform.position = position;

            ParticleSystem particles = particleObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.45f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.27f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.86f, 0.82f, 0.72f, 0.58f), new Color(1f, 0.96f, 0.86f, 0.28f));
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.24f;

            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = ParticleMaterialUtility.GetParticleMaterial();
            renderer.sortingLayerName = "Default";
            renderer.sortingOrder = sortingOrder + 4;

            particles.Emit(22);
            Destroy(particleObject, 1.1f);
        }
    }
}
