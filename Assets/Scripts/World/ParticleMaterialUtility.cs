using UnityEngine;

namespace MyProject.World
{
    internal static class ParticleMaterialUtility
    {
        private static Material runtimeParticleMaterial;

        public static Material GetParticleMaterial()
        {
            if (runtimeParticleMaterial != null)
                return runtimeParticleMaterial;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            if (shader == null)
                return null;

            runtimeParticleMaterial = new Material(shader)
            {
                name = "Runtime Reward Particle Material",
                hideFlags = HideFlags.HideAndDontSave
            };

            if (runtimeParticleMaterial.HasProperty("_BaseColor"))
                runtimeParticleMaterial.SetColor("_BaseColor", Color.white);
            if (runtimeParticleMaterial.HasProperty("_Color"))
                runtimeParticleMaterial.SetColor("_Color", Color.white);

            return runtimeParticleMaterial;
        }
    }
}
