using UnityEngine;
using UnityEngine.Rendering;

namespace MagicalCube
{
    /// <summary>
    /// Blends the whole world between three moods: the grey "Blender default scene",
    /// the magical world after the wand wave and the transformation space.
    /// Drives the procedural skybox (global shader values), fog, ambient light, the
    /// grid floor and the colours of the primitive "spectators".
    /// </summary>
    [ExecuteAlways]
    public class WorldMood : MonoBehaviour
    {
        [Header("Animated by Timeline")]
        [Range(0f, 1f)] public float magic;
        [Range(0f, 1f)] public float transformation;

        [Header("Fog (linear colours)")]
        public Color fogGray = new Color(0.078f, 0.078f, 0.084f);
        public Color fogMagic = new Color(0.72f, 0.42f, 0.55f);
        public float fogDensityGray = 0.011f;
        public float fogDensityMagic = 0.005f;

        [Header("Ambient light (linear colours)")]
        public Color ambientSkyGray = new Color(0.28f, 0.29f, 0.33f);
        public Color ambientSkyMagic = new Color(0.62f, 0.48f, 0.75f);
        public Color ambientSkyTransform = new Color(0.26f, 0.15f, 0.38f);
        public Color ambientGroundGray = new Color(0.12f, 0.12f, 0.13f);
        public Color ambientGroundMagic = new Color(0.35f, 0.22f, 0.30f);
        public Color ambientGroundTransform = new Color(0.10f, 0.04f, 0.16f);

        [Header("Floor")]
        public Renderer floor;
        public Color floorMagicTint = new Color(1f, 0.86f, 0.95f);
        [ColorUsage(false, true)] public Color floorGlowColor = new Color(1f, 0.45f, 0.8f);
        public float floorGlowIntensity = 0.9f;

        [Header("Primitive spectators")]
        public Renderer[] primitives = new Renderer[0];
        public Color primitiveGray = new Color(0.55f, 0.55f, 0.57f);
        public Color[] primitivePastels = new Color[0];

        static readonly int MagicId = Shader.PropertyToID("_MC_Magic");
        static readonly int TransformationId = Shader.PropertyToID("_MC_Transformation");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;

        void OnEnable()
        {
            Apply();
        }

        void LateUpdate()
        {
            Apply();
        }

        void OnDidApplyAnimationProperties()
        {
            Apply();
        }

        /// <summary>Pushes the current mood to render settings, shaders and renderers.</summary>
        public void Apply()
        {
            Shader.SetGlobalFloat(MagicId, magic);
            Shader.SetGlobalFloat(TransformationId, transformation);

            RenderSettings.fog = transformation < 0.5f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(fogGray, fogMagic, magic).gamma;
            RenderSettings.fogDensity = Mathf.Lerp(fogDensityGray, fogDensityMagic, magic);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            Color sky = Color.Lerp(Color.Lerp(ambientSkyGray, ambientSkyMagic, magic), ambientSkyTransform, transformation);
            Color ground = Color.Lerp(Color.Lerp(ambientGroundGray, ambientGroundMagic, magic), ambientGroundTransform, transformation);
            RenderSettings.ambientSkyColor = sky.gamma;
            RenderSettings.ambientEquatorColor = Color.Lerp(sky, ground, 0.5f).gamma;
            RenderSettings.ambientGroundColor = ground.gamma;

            if (block == null)
            {
                block = new MaterialPropertyBlock();
            }

            if (floor != null)
            {
                floor.GetPropertyBlock(block);
                block.SetColor(BaseColorId, Color.Lerp(Color.white, floorMagicTint, magic));
                block.SetColor(EmissionColorId, (floorGlowColor * (magic * floorGlowIntensity)).gamma);
                floor.SetPropertyBlock(block);
            }

            for (int i = 0; i < primitives.Length; i++)
            {
                Renderer primitive = primitives[i];
                if (primitive == null)
                {
                    continue;
                }
                Color pastel = primitivePastels.Length > 0 ? primitivePastels[i % primitivePastels.Length] : primitiveGray;
                primitive.GetPropertyBlock(block);
                block.SetColor(BaseColorId, Color.Lerp(primitiveGray, pastel, magic));
                block.SetColor(EmissionColorId, (pastel.linear * (magic * 0.15f)).gamma);
                primitive.SetPropertyBlock(block);
            }
        }
    }
}
