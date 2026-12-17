using UnityEngine;

namespace MagicalCube
{
    /// <summary>
    /// Adds an animatable emission glow on top of the materials of several renderers.
    /// Used for the "legs made of light" moment of the transformation.
    /// </summary>
    [ExecuteAlways]
    public class RendererGlow : MonoBehaviour
    {
        [Range(0f, 1f)] public float glow;
        [ColorUsage(false, true)] public Color glowColor = Color.white;
        public float intensity = 1f;
        public Renderer[] targets = new Renderer[0];

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;

        void LateUpdate()
        {
            Apply();
        }

        void OnDidApplyAnimationProperties()
        {
            Apply();
        }

        void OnDisable()
        {
            foreach (Renderer target in targets)
            {
                if (target != null)
                {
                    target.SetPropertyBlock(null);
                }
            }
        }

        void Apply()
        {
            if (block == null)
            {
                block = new MaterialPropertyBlock();
            }
            foreach (Renderer target in targets)
            {
                if (target == null || target.sharedMaterial == null)
                {
                    continue;
                }
                Color baseEmission = target.sharedMaterial.HasProperty(EmissionColorId)
                    ? target.sharedMaterial.GetColor(EmissionColorId).linear
                    : Color.black;
                Color linear = baseEmission + glowColor * (glow * intensity);
                target.GetPropertyBlock(block);
                block.SetColor(EmissionColorId, linear.gamma);
                target.SetPropertyBlock(block);
            }
        }
    }
}
