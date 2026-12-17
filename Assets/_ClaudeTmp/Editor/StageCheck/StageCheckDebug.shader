// ステージ点検（StageCheck）専用のシェーダー。ゲームでは使わない（Editor フォルダの中なので、ビルドにも入らない）。
// _Mode 0：カメラからの距離を色にする（赤と緑 = センチ単位の距離、青 = 表の面 60 / 裏の面 200）
// _Mode 1：裏の面だけ部品ごとの色（_IdColor）にする。表の面は (0, 0, 60)
// _Mode 2：表の面も裏の面も、部品ごとの色（_IdColor）にする
// _IsTerrain が 1 の時は地形として描き、地形の穴の部分は描かない。
Shader "Hidden/ReSurvivor2/StageCheckDebug"
{
    Properties
    {
        _IdColor("Id", Color) = (1, 0, 0, 1)
        _IsTerrain("Terrain", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
        _Mode("Mode", Float) = 0
        _Skip("Skip", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "StageCheck"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_TerrainHolesTexture);
            SAMPLER(sampler_TerrainHolesTexture);

            CBUFFER_START(UnityPerMaterial)
            float4 _IdColor;
            float _IsTerrain;
            float _Cull;
            float _Mode;
            float _Skip;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                // 混ざった部品のガラスなどの枠（_Skip）は描かない
                if (0.5 < _Skip)
                {
                    discard;
                }
                // 地形の穴（Terrain Holes）の部分は描かない
                if (0.5 < _IsTerrain)
                {
                    half hole = SAMPLE_TEXTURE2D(_TerrainHolesTexture, sampler_TerrainHolesTexture, input.uv).r;
                    clip(hole - 0.5);
                }
                half faceBlue = isFrontFace ? 60.0 / 255.0 : 200.0 / 255.0;
                if (_Mode < 0.5)
                {
                    float centimeters = clamp(round(length(input.positionWS - _WorldSpaceCameraPos) * 100.0), 1.0, 65535.0);
                    return half4(floor(centimeters / 256.0) / 255.0, fmod(centimeters, 256.0) / 255.0, faceBlue, 1.0);
                }
                if (_Mode < 1.5)
                {
                    return isFrontFace ? half4(0.0, 0.0, 60.0 / 255.0, 1.0) : half4(_IdColor.rgb, 1.0);
                }
                return half4(_IdColor.rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
