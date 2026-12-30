// シェーダーグラフ（WindElmTree）から、風の揺れの計算を呼ぶための入口
#ifndef WIND_SWAY_NODE_INCLUDED
#define WIND_SWAY_NODE_INCLUDED

#include "WindSway.hlsl"

// ニレの木の揺れ方。それぞれの意味は、WindSway.hlsl の SwayByWind と同じ
static const float ElmBend = 0.0016;
static const float ElmBranch = 0.013;
static const float ElmFlutter = 0.03;
// ニレは幹と葉が1つの素材なので、幹から離れた所だけを葉として揺らす。揺れ始める距離と、全部揺れる距離（m）
static const float ElmLeafStart = 0.5;
static const float ElmLeafFull = 2.0;

// 揺れた後の位置を返す（名前の最後の _float は、シェーダーグラフの決まり）
//   PositionOS   … 模型の中での頂点の位置
//   WindSpeed    … 揺れの速さ（素材の Wind Speed。1 = ふつう）
//   WindStrength … 揺れの大きさ（素材の Wind Strength。1 = ふつう、0 = 止まる）
void SwayByWindNode_float(float3 PositionOS, float WindSpeed, float WindStrength, out float3 Swayed)
{
    // 幹からの向きと距離（m）
    float2 fromTrunk = (TransformObjectToWorld(PositionOS) - TransformObjectToWorld(float3(0, 0, 0))).xz;
    float leafRate = smoothstep(ElmLeafStart, ElmLeafFull, length(fromTrunk));
    Swayed = SwayByWind(PositionOS, ElmBend * WindStrength, ElmBranch * WindStrength, ElmFlutter * WindStrength * leafRate, WindSpeed, 0);
}

#endif
