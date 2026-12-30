// 風で揺れる草と木の、素材の値と絵の読み方
// URP の標準のシェーダー（Lit）の LitInput.hlsl の代わり。色や光り方は標準と同じ計算で、風の値だけを足してある
#ifndef WIND_FOLIAGE_INPUT_INCLUDED
#define WIND_FOLIAGE_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
#include "WindSway.hlsl"

// 素材ごとの値。SRP Batcher（描画をまとめて軽くする仕組み）が使えるように、全部のパスで同じ並びにする
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half _Cutoff;
    half _Smoothness;
    half _Metallic;
    half _BumpScale;
    half _OcclusionStrength;
    // 0 = 不透明。草と木は全部 0（標準のパスが読むので置いてある）
    half _Surface;
    // 高さ 1 m の所が、風で倒れる幅（m）。高さの2乗で大きくなる
    float _WindBend;
    // 幹から 1 m 離れた枝が揺れる幅（m）
    float _WindBranch;
    // 葉先がふるえる幅（m）
    float _WindFlutter;
    // 揺れの速さ（1 = 木。草や低木は軽いので速くする）
    float _WindSpeed;
    // 根元から揺れ始めるまでの高さ（m）。植木鉢の高さなど
    float _WindStartHeight;
CBUFFER_END

// 頂点の位置を、この素材の風の値で動かす（どのパスも、頂点を描く前に呼ぶ）
float3 SwayByMaterialWind(float3 positionOS)
{
    return SwayByWind(positionOS, _WindBend, _WindBranch, _WindFlutter, _WindSpeed, _WindStartHeight);
}

// 金属らしさとなめらかさの絵（R = 金属らしさ、A = なめらかさ）
TEXTURE2D(_MetallicGlossMap);
SAMPLER(sampler_MetallicGlossMap);
// 影になりやすさの絵（G）
TEXTURE2D(_OcclusionMap);
SAMPLER(sampler_OcclusionMap);

// 表面の色・でこぼこ・なめらかさを、絵から読む（標準の LitForwardPass.hlsl が呼ぶ）
void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData outSurfaceData)
{
    outSurfaceData = (SurfaceData)0;

    // 色と、葉の形の切り抜き
    half4 baseColor = SampleAlbedoAlpha(uv, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap));
    outSurfaceData.albedo = baseColor.rgb * _BaseColor.rgb;
    outSurfaceData.alpha = Alpha(baseColor.a, _BaseColor, _Cutoff);

    // 金属らしさとなめらかさ
#ifdef _METALLICSPECGLOSSMAP
    half4 metallicGloss = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv);
    outSurfaceData.metallic = metallicGloss.r;
    outSurfaceData.smoothness = metallicGloss.a * _Smoothness;
#else
    outSurfaceData.metallic = _Metallic;
    outSurfaceData.smoothness = _Smoothness;
#endif

    // でこぼこ
    outSurfaceData.normalTS = SampleNormal(uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);

    // すき間の暗さ
#ifdef _OCCLUSIONMAP
    outSurfaceData.occlusion = LerpWhiteTo(SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, uv).g, _OcclusionStrength);
#else
    outSurfaceData.occlusion = 1;
#endif
}

#endif
