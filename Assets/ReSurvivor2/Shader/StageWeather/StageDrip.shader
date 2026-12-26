// Water that runs off broken roofs and ledges (Stage20 shopping mall): thin threads that break up into drops on the way down.
// Mesh: POSITION = where the thread leaves the ledge, TEXCOORD0 = the card's corner, TEXCOORD1 = length (m), random number.
Shader "ReSurvivor2/StageDrip"
{
    Properties
    {
        [HDR] _Color("Colour", Color) = (0.5, 0.6, 0.7, 0.5)
        _HalfWidth("Half width of a thread (m)", Float) = 0.012
        _Drops("Drops per second", Float) = 7
        [NoScaleOffset] _NeonMap("Light of the neon signs (left: low, right: high)", 2D) = "black" {}
        _NeonRect("Area of the neon map: x min, z min, 1 / width, 1 / depth", Vector) = (0, 0, 0.01, 0.01)
        _NeonHeights("Heights of the two halves (m)", Vector) = (1.5, 7, 0, 0)
        _NeonGain("Strength of the neon light", Range(0, 8)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+18" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha One
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _HalfWidth;
                float _Drops;
                float4 _NeonRect;
                float4 _NeonHeights;
                float _NeonGain;
            CBUFFER_END

            TEXTURE2D(_NeonMap);
            SAMPLER(sampler_NeonMap);

            static const float GRAVITY = 9.8;

            struct Attributes
            {
                float3 top : POSITION;
                float2 corner : TEXCOORD0;
                float2 lengthRandom : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 acrossFallenRandom : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 top = TransformObjectToWorld(input.top);
                float fallen = (0.5 - 0.5 * input.corner.y) * input.lengthRandom.x;
                float3 toCamera = GetCameraPositionWS() - top;
                float3 side = normalize(cross(float3(0.0, 1.0, 0.0), toCamera) + float3(0.0001, 0.0, 0.0));
                float distanceToCamera = length(toCamera.xz);
                float halfWidth = max(_HalfWidth * (0.6 + 0.8 * input.lengthRandom.y), distanceToCamera * 0.0009);
                output.positionWS = top + side * input.corner.x * halfWidth - float3(0.0, fallen, 0.0);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.acrossFallenRandom = float4(input.corner.x, fallen, input.lengthRandom.y, saturate(1.5 - distanceToCamera / 40.0));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float fallen = input.acrossFallenRandom.y;
                float random = input.acrossFallenRandom.z;
                // the time a drop has been falling when it passes this point, so the gaps grow on the way down
                float seconds = sqrt(2.0 * fallen / GRAVITY);
                float place = (_Time.y - seconds) * _Drops * (0.7 + 0.6 * random) + random * 19.0;
                float phase = abs(frac(place) - 0.5) * 2.0;
                float broken = saturate(fallen / 1.2);
                float drop = smoothstep(lerp(0.0, 0.62, broken), 1.0, phase);
                float gush = 0.55 + 0.45 * sin(_Time.y * 1.7 + random * 40.0) * sin(_Time.y * 0.61 + random * 11.0);
                float across = 1.0 - input.acrossFallenRandom.x * input.acrossFallenRandom.x;

                float2 uv = saturate((input.positionWS.xz - _NeonRect.xy) * _NeonRect.zw);
                uv.x = clamp(uv.x * 0.5, 0.002, 0.498);
                half3 low = SAMPLE_TEXTURE2D_LOD(_NeonMap, sampler_NeonMap, uv, 0.0).rgb;
                half3 high = SAMPLE_TEXTURE2D_LOD(_NeonMap, sampler_NeonMap, uv + float2(0.5, 0.0), 0.0).rgb;
                float height = saturate((input.positionWS.y - _NeonHeights.x) / max(_NeonHeights.y - _NeonHeights.x, 0.001));
                half3 color = _Color.rgb + lerp(low, high, height) * _NeonGain;
                return half4(color, _Color.a * drop * across * gush * input.acrossFallenRandom.w);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
