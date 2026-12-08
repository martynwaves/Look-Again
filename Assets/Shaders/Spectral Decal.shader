// Writing and marks on the walls that only the viewfinder shows: the texture's alpha laid flat on a surface in a pale color, faintly flickering and crawling.
Shader "Look Again/Spectral Decal"
{
    Properties
    {
        _MainTex ("Marks (alpha)", 2D) = "white" {}
        _Color ("Color", Color) = (0.75, 0.8, 0.7, 1)
        _Brightness ("Brightness", Range(0, 3)) = 1
        _Flicker ("Flicker", Range(0, 1)) = 0.3
        _Crawl ("Crawl", Range(0, 0.02)) = 0.004
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -1
            Stencil
            {
                Ref 1
                Comp [_SpectralStencilComp]
            }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _Color;
            half _Brightness;
            half _Flicker;
            float _Crawl;
            CBUFFER_END

            float _SpectralReveal;
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float t = _Time.y;
                // The marks crawl a little, as if still wet
                float2 uv = input.uv + float2(sin(input.uv.y * 40 + t * 3), cos(input.uv.x * 33 - t * 2)) * _Crawl;
                half mark = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
                half flicker = 1 - _Flicker * (0.5 + 0.5 * sin(t * 6.1) * sin(t * 2.3));
                return half4(_Color.rgb * _Brightness, mark * _Color.a * flicker * _SpectralReveal);
            }
            ENDHLSL
        }
    }
}
