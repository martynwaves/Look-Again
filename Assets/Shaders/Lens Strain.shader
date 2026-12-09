// The spectral camera's lens fogging over from being held up too long: a milky haze full of static, with bands rolling through it,
// thickest at the edges and closing in on the middle as it gets worse. Drawn in each eye's screen but laid out around straight ahead, so both eyes match.
Shader "Look Again/Lens Strain"
{
    Properties
    {
        _Strength ("Strength", Range(0, 1)) = 0
        _Fog ("Fog Color", Color) = (0.55, 0.58, 0.6, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half _Strength;
            half4 _Fog;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 screen : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float2 ndc = input.uv * 2 - 1;
                output.positionCS = float4(ndc, UNITY_NEAR_CLIP_VALUE, 1);
                // Centred on straight ahead, not on this eye's screen, whose middle sits off to one side in a headset; so both eyes see it in the same place
                output.screen = ndc + float2(UNITY_MATRIX_P._m02, 0);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float frame = floor(t * 30);
                float radius = length(input.screen * float2(1, 1.15));
                // The haze creeps in from the edges and closes over the middle as it worsens
                half haze = saturate((radius - (1.3 - _Strength * 1.5)) * 1.6) * 0.85 + _Strength * _Strength * 0.25;
                half grain = Hash(floor((input.screen + 1) * 300) + frame * 7.13);
                // Bands of worse picture rolling up through it
                half band = smoothstep(0.75, 1, sin(input.screen.y * 9 + t * 5)) * 0.4;
                half3 color = lerp(_Fog.rgb, grain.xxx, 0.55);
                half alpha = saturate(haze + band * _Strength + (grain - 0.5) * 0.25 * _Strength) * saturate(_Strength * 2);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
