// 照明弾の光（加算）。フォグで消えないので、霧や煙のあるステージでも空にはっきり見える。
// _Billboard = 1 の時は、板をカメラの方へ向ける（板の大きさ = Transform の Scale）。0 の時はそのままの形（パーティクル用）。
Shader "ReSurvivor2/Effect/FlareGlow"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Glow", 2D) = "black" {}
        [HDR] _Color("Colour", Color) = (1, 1, 1, 1)
        _Intensity("Intensity (driven by IlluminationFlare)", Float) = 1
        [Toggle] _Billboard("Face the camera", Float) = 0
        _PullToCamera("Move toward the camera (m)", Float) = 0
        _FullSizeDistance("Closer than this the glow shrinks so it does not cover the flare (m)", Float) = 0.01
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Intensity;
                float _Billboard;
                float _PullToCamera;
                float _FullSizeDistance;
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
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionVS = TransformWorldToView(TransformObjectToWorld(input.positionOS.xyz));

                if (0.5 < _Billboard)
                {
                    float3 centerVS = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                    float size = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                    size *= saturate(length(centerVS) / _FullSizeDistance);
                    positionVS = centerVS + float3(input.positionOS.xy * size, 0);
                }

                positionVS -= normalize(positionVS) * min(_PullToCamera, length(positionVS) * 0.5);
                output.positionCS = TransformWViewToHClip(positionVS);
                output.uv = input.uv;
                // 板のメッシュには頂点カラーが無いので、パーティクルの時だけ使う
                output.color = lerp(input.color, half4(1, 1, 1, 1), _Billboard);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 glow = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                return half4(glow * _Color.rgb * input.color.rgb * (input.color.a * _Intensity), 0);
            }
            ENDHLSL
        }
    }
}
