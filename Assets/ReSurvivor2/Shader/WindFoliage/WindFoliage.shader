// 風で揺れる草と木のシェーダー
// 色・光・影は URP の標準のシェーダー（Lit）と同じで、頂点を描く前に風で動かす所だけが違う
// 根元の位置（模型の原点）を使って揺らすので、「静的バッチ」の印が付いた物では正しく揺れない（草と木のプレハブは、その印を外してある）
Shader "ReSurvivor2/WindFoliage"
{
    Properties
    {
        [MainTexture] _BaseMap("色の絵（A = 葉の形）", 2D) = "white" {}
        [MainColor] _BaseColor("色", Color) = (1, 1, 1, 1)
        [Toggle(_ALPHATEST_ON)] _AlphaClip("葉の形に切り抜く", Float) = 0
        _Cutoff("切り抜きの境目（大きいほど細くなる）", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("描かない面（Off = 両面を描く）", Float) = 2
        [Toggle(_NORMALMAP)] _UseNormalMap("でこぼこの絵を使う", Float) = 0
        _BumpMap("でこぼこの絵", 2D) = "bump" {}
        _BumpScale("でこぼこの強さ", Float) = 1
        [Toggle(_METALLICSPECGLOSSMAP)] _UseMetallicMap("なめらかさの絵を使う", Float) = 0
        _MetallicGlossMap("なめらかさの絵（R = 金属らしさ、A = なめらかさ）", 2D) = "white" {}
        _Metallic("金属らしさ", Range(0, 1)) = 0
        _Smoothness("なめらかさ", Range(0, 1)) = 0.5
        [Toggle(_OCCLUSIONMAP)] _UseOcclusionMap("すき間の暗さの絵を使う", Float) = 0
        _OcclusionMap("すき間の暗さの絵（G）", 2D) = "white" {}
        _OcclusionStrength("すき間の暗さの強さ", Range(0, 1)) = 1

        [Header(Wind)]
        _WindBend("しなり：高さ1mの所が倒れる幅（m）。高さの2乗で大きくなる", Range(0, 1)) = 0
        _WindBranch("枝：幹から1m離れた所が揺れる幅（m）", Range(0, 0.1)) = 0
        _WindFlutter("葉先がふるえる幅（m）", Range(0, 0.1)) = 0
        _WindSpeed("揺れの速さ（1 = 木、草は速くする）", Range(0, 4)) = 1
        _WindStartHeight("揺れ始める高さ（m）。植木鉢の高さなど", Range(0, 5)) = 0

        [HideInInspector] _Surface("", Float) = 0
        [HideInInspector] _AlphaToMask("", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        // 画面に見える色を描く
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            AlphaToMask [_AlphaToMask]

            HLSLPROGRAM
            #pragma vertex WindForwardVertex
            #pragma fragment LitPassFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "WindFoliageInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            // 風で動かしてから、標準の頂点の処理に渡す
            Varyings WindForwardVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS.xyz = SwayByMaterialWind(input.positionOS.xyz);
                return LitPassVertex(input);
            }
            ENDHLSL
        }

        // 太陽の影を描く（影も一緒に揺れる）
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex WindShadowVertex
            #pragma fragment ShadowPassFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "WindFoliageInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"

            Varyings WindShadowVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS.xyz = SwayByMaterialWind(input.positionOS.xyz);
                return ShadowPassVertex(input);
            }
            ENDHLSL
        }

        // カメラからの距離だけを描く（ほかの効果が使う）
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex WindDepthVertex
            #pragma fragment DepthOnlyFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include "WindFoliageInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"

            Varyings WindDepthVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.position.xyz = SwayByMaterialWind(input.position.xyz);
                return DepthOnlyVertex(input);
            }
            ENDHLSL
        }

        // カメラからの距離と、面の向きを描く（ほかの効果が使う）
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex WindDepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include "WindFoliageInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"

            Varyings WindDepthNormalsVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS.xyz = SwayByMaterialWind(input.positionOS.xyz);
                return DepthNormalsVertex(input);
            }
            ENDHLSL
        }
    }
}
