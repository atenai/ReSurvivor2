// Glowing neon tubes and letters (Stage20 shopping mall): a white-hot middle and a strongly coloured rim, as in a real glass
// tube seen from the side. It needs no light and is bright enough for the bloom.
// _Flicker: a bad tube goes out now and then (share of the time it is dark, speed, seed; share 0 = a good tube).
Shader "ReSurvivor2/StageNeonTube"
{
    Properties
    {
        [HDR] _CoreColor("Middle of the tube", Color) = (4, 3, 3.5, 1)
        [HDR] _RimColor("Rim of the tube", Color) = (2.5, 0.2, 1.2, 1)
        _CorePower("Width of the middle (small = wide)", Range(0.5, 12)) = 3
        _Flicker("Flicker: dark share, speed, seed", Vector) = (0, 9, 0, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _RimColor;
                float _CorePower;
                float4 _Flicker;
                float _Cull;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 toCamera : TEXCOORD1;
                float2 fogAndPower : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Random(float value)
            {
                return frac(sin(value * 127.1) * 43758.5);
            }

            // 1 = on; a bad tube stutters: whole blinks and a fast tremble
            float TubePower()
            {
                float tick = floor(_Time.y * _Flicker.y);
                float slow = Random(floor(_Time.y * 0.7) + _Flicker.z);
                float fast = Random(tick + _Flicker.z * 7.0);
                float dark = step(0.001, _Flicker.x) * step(slow, _Flicker.x) * step(fast, 0.6);
                float tremble = 1.0 - 0.06 * step(0.001, _Flicker.x) * fast;
                return (1.0 - 0.92 * dark) * tremble;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.toCamera = GetCameraPositionWS() - positionWS;
                output.fogAndPower = float2(ComputeFogFactor(output.positionCS.z), TubePower());
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float facing = saturate(abs(dot(normalize(input.normalWS), normalize(input.toCamera))));
                half3 color = lerp(_RimColor.rgb, _CoreColor.rgb, pow(facing, _CorePower)) * input.fogAndPower.y;
                color = MixFog(color, input.fogAndPower.x);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
