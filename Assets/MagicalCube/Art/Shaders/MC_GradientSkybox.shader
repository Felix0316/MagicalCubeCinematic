// Procedural sky for the Magical Cube cinematic (URP).
// Blends three moods driven by WorldMood through global shader values:
//   grey Blender-viewport gradient  ->  pastel sunset with stars  ->  swirling transformation space.
Shader "MagicalCube/Gradient Skybox"
{
    Properties
    {
        _StarDensity ("Star Density", Range(0.9, 0.999)) = 0.985
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Sky"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _StarDensity;
            CBUFFER_END

            // Set globally by MagicalCube.WorldMood.
            float _MC_Magic;
            float _MC_Transformation;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float h = d.y;
                float t = _Time.y;

                // Grey "default scene" viewport gradient.
                float3 grayTop = float3(0.046, 0.046, 0.050);
                float3 grayHorizon = float3(0.078, 0.078, 0.084);
                float3 grayBottom = float3(0.034, 0.034, 0.037);
                float3 gray = h > 0.0
                    ? lerp(grayHorizon, grayTop, pow(saturate(h), 0.6))
                    : lerp(grayHorizon, grayBottom, pow(saturate(-h), 0.5));

                // Pastel sunset.
                float3 zenith = float3(0.16, 0.19, 0.62);
                float3 middle = float3(0.95, 0.38, 0.62);
                float3 horizon = float3(1.0, 0.62, 0.45);
                float3 below = float3(0.55, 0.32, 0.62);
                float3 magic;
                if (h > 0.0)
                {
                    magic = h < 0.25 ? lerp(horizon, middle, h / 0.25) : lerp(middle, zenith, pow(saturate((h - 0.25) / 0.75), 0.7));
                }
                else
                {
                    magic = lerp(horizon, below, saturate(-h * 3.0));
                }

                // Twinkling stars.
                float2 sphere = float2(atan2(d.x, d.z), asin(clamp(d.y, -1.0, 1.0))) * 60.0;
                float2 cell = floor(sphere);
                float2 f = frac(sphere) - 0.5;
                float star = step(_StarDensity, Hash21(cell)) * smoothstep(0.18, 0.0, length(f)) * smoothstep(0.05, 0.4, h);
                star *= 0.6 + 0.4 * sin(t * 3.0 + Hash21(cell + 7.0) * 30.0);
                magic += star * float3(2.2, 2.0, 2.4);

                // Transformation space: swirling bands of pink, violet and blue.
                float angle = atan2(d.x, d.z);
                float swirl = sin(angle * 6.0 + h * 8.0 - t * 1.3) * 0.5 + 0.5;
                float bands = sin(angle * 14.0 - h * 4.0 + t * 2.1) * 0.5 + 0.5;
                float3 spaceA = float3(0.035, 0.010, 0.085);
                float3 spaceB = float3(0.42, 0.05, 0.30);
                float3 spaceC = float3(0.06, 0.20, 0.55);
                float3 space = lerp(spaceA, spaceB, swirl * (0.55 + 0.45 * smoothstep(-0.6, 0.6, h)));
                space = lerp(space, spaceC, bands * 0.25 * (1.0 - abs(h)));
                space += star * 2.0 + step(0.975, Hash21(cell * 1.7)) * smoothstep(0.2, 0.0, length(f)) * 1.2;

                float3 colour = lerp(gray, magic, _MC_Magic);
                colour = lerp(colour, space, _MC_Transformation);
                return half4(colour, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
