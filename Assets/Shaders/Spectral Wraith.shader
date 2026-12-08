// The evil spirit's creature, only visible through the viewfinder: a dark, smoky body with a pale, sickly edge that twitches and slips in glitching bands,
// and a faint outline that shows through walls. Takes the same Outline Strength and Image Strength the spirit sets on Spectral Spirit, so it drops in for it.
Shader "Look Again/Spectral Wraith"
{
    Properties
    {
        [Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        _BodyColor ("Body Color", Color) = (0.015, 0.015, 0.02, 1)
        _RimColor ("Edge Color", Color) = (0.7, 0.75, 0.62, 1)
        _OutlineColor ("Outline Color, through walls", Color) = (0.42, 0.46, 0.38, 1)
        _RimPower ("Edge Sharpness", Range(0.5, 8)) = 3
        _Opacity ("Body Opacity", Range(0, 1)) = 0.94
        _Silhouette ("Outline Strength", Range(0, 2)) = 1
        _Image ("Image Strength", Range(0, 2)) = 1
        _Flicker ("Flicker", Range(0, 1)) = 0.35
        _Rate ("Twitches per Second", Range(1, 30)) = 9
        _Jitter ("Twitch, in meters", Range(0, 0.05)) = 0.008
        _Glitch ("Glitch Slip, in meters", Range(0, 0.3)) = 0.07
        _GlitchChance ("Glitch Chance", Range(0, 1)) = 0.16
        _Bands ("Glitch Bands per Meter", Range(1, 40)) = 9
        _Smoke ("Smoky Edges", Range(0, 1)) = 0.6
        _SmokeScale ("Smoke Scale", Range(0.5, 20)) = 5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _NormalMap_ST;
        half4 _BodyColor;
        half4 _RimColor;
        half4 _OutlineColor;
        half _RimPower;
        half _Opacity;
        half _Silhouette;
        half _Image;
        half _Flicker;
        float _Rate;
        float _Jitter;
        float _Glitch;
        float _GlitchChance;
        float _Bands;
        half _Smoke;
        float _SmokeScale;
        CBUFFER_END

        float _SpectralReveal;
        TEXTURE2D(_NormalMap);
        SAMPLER(sampler_NormalMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float4 tangentWS : TEXCOORD2;
            float2 uv : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        float Hash(float2 p)
        {
            float3 q = frac(float3(p.xyx) * 0.1031);
            q += dot(q, q.yzx + 33.33);
            return frac((q.x + q.y) * q.z);
        }

        float Hash3(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.zyx + 31.32);
            return frac((p.x + p.y) * p.z);
        }

        float Noise(float3 p)
        {
            float3 i = floor(p);
            float3 f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        // Which twitch it's on: the body only moves in steps, like film missing frames
        float Step() { return floor(_Time.y * _Rate); }

        Varyings Vertex(Attributes input)
        {
            Varyings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 origin = TransformObjectToWorld(float3(0, 0, 0));
            float3 world = TransformObjectToWorld(input.positionOS.xyz);
            float twitch = Step();

            // Now and then a band of the body slips sideways for a twitch
            float band = floor((world.y - origin.y) * _Bands);
            float slip = Hash(float2(band, twitch)) < _GlitchChance ? (Hash(float2(band + 17.3, twitch)) - 0.5) * 2 * _Glitch : 0;
            world += TransformObjectToWorldDir(float3(1, 0, 0)) * slip;

            // And the whole of it jerks a little each twitch
            world += (float3(Hash(float2(twitch, 1.7)), Hash(float2(twitch, 5.1)), Hash(float2(twitch, 9.3))) - 0.5) * 2 * _Jitter;

            output.positionWS = world;
            output.positionCS = TransformWorldToHClip(world);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
            output.uv = input.uv;
            return output;
        }

        // How squarely the surface faces the eye, from its folds in the normal map
        half Facing(Varyings input)
        {
            float3 normal = normalize(input.normalWS);
            float3 tangent = normalize(input.tangentWS.xyz);
            float3 bitangent = cross(normal, tangent) * input.tangentWS.w;
            half3 bumped = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, TRANSFORM_TEX(input.uv, _NormalMap)));
            normal = normalize(bumped.x * tangent + bumped.y * bitangent + bumped.z * normal);
            return saturate(dot(normal, normalize(GetWorldSpaceViewDir(input.positionWS))));
        }

        // Its edges are eaten away by drifting smoke
        half Smoke(Varyings input, half facing)
        {
            float t = _Time.y;
            half smoke = Noise(input.positionWS * _SmokeScale + float3(t * 0.2, -t * 0.8, t * 0.3));
            return saturate((smoke - (1 - facing) * _Smoke * 1.3 + 0.25) * 4);
        }

        // Drops out for a twitch now and then, rather than glowing steadily
        half Flicker()
        {
            float twitch = Step();
            return 1 - _Flicker * step(0.8, Hash(float2(twitch, 3.7))) * Hash(float2(twitch, 8.1));
        }
        ENDHLSL

        // The outline, drawn over everything so it shows through walls
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Back
            Stencil
            {
                Ref 1
                Comp [_SpectralStencilComp]
            }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            half4 Fragment(Varyings input) : SV_Target
            {
                half facing = Facing(input);
                half rim = pow(1 - facing, _RimPower);
                return half4(_OutlineColor.rgb * rim * Smoke(input, facing) * _Silhouette * Flicker() * _SpectralReveal, 0);
            }
            ENDHLSL
        }

        // The body itself, a dark shape hidden behind anything in the way
        Pass
        {
            Name "Image"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            Stencil
            {
                Ref 1
                Comp [_SpectralStencilComp]
            }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            half4 Fragment(Varyings input) : SV_Target
            {
                half facing = Facing(input);
                half edge = pow(1 - facing, _RimPower);
                half3 color = lerp(_BodyColor.rgb, _RimColor.rgb, saturate(edge * 1.5));
                // Faint lines running down it, like a bad picture
                color *= 0.8 + 0.2 * sin(input.positionWS.y * 220 + _Time.y * 30);
                half alpha = saturate(_Opacity + edge * 0.3) * Smoke(input, facing) * saturate(_Image) * Flicker() * _SpectralReveal;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
