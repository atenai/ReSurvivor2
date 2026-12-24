// 照明弾の煙。照明弾に近い煙ほど明るく照らされ、離れたり火が消えたりすると暗い煙に戻る。
Shader "ReSurvivor2/Effect/FlareSmoke"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Smoke", 2D) = "white" {}
        _DarkColor("Colour of the smoke away from the flare", Color) = (0.16, 0.17, 0.19, 1)
        [HDR] _LitColor("Colour of the smoke at the flare", Color) = (1.6, 1.25, 0.8, 1)
        _LitDistance("Distance at which the light on the smoke halves (m)", Float) = 5
        _FlarePosition("Flare position (driven by IlluminationFlare)", Vector) = (0, 0, 0, 0)
        _Intensity("Flare power (driven by IlluminationFlare)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Smoke"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _DarkColor;
                half4 _LitColor;
                float4 _FlarePosition;
                float _LitDistance;
                float _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 smoke = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                float3 toFlare = (input.positionWS - _FlarePosition.xyz) / _LitDistance;
                half lit = _Intensity / (1 + dot(toFlare, toFlare));
                half3 dark = MixFog(_DarkColor.rgb * smoke.rgb * input.color.rgb, input.fogFactor);
                return half4(dark + _LitColor.rgb * smoke.rgb * lit, smoke.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
