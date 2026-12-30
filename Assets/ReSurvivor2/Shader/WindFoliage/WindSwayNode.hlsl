// シェーダーグラフ（WindElmTree）から、風の揺れの計算を呼ぶための入口
#ifndef WIND_SWAY_NODE_INCLUDED
#define WIND_SWAY_NODE_INCLUDED

#include "WindSway.hlsl"

// ニレの木の揺れ方。それぞれの意味は、WindSway.hlsl の SwayByWind と同じ
static const float ElmBend = 0.0085;
static const float ElmBranch = 0.045;
static const float ElmFlutter = 0.025;
// 幹の太さの半分（m）。ニレは幹と葉が1つの素材なので、幹から離れた所だけをふるわせる
static const float ElmTrunkRadius = 0.4;

// 揺れた後の位置を返す（名前の最後の _float は、シェーダーグラフの決まり）
//   PositionOS   … 模型の中での頂点の位置
//   WindSpeed    … 揺れの速さ（素材の Wind Speed。1 = ふつう）
//   WindStrength … 揺れの大きさ（素材の Wind Strength。1 = ふつう、0 = 止まる）
void SwayByWindNode_float(float3 PositionOS, float WindSpeed, float WindStrength, out float3 Swayed)
{
    // 幹からの距離（m）。幹の中は 0、幹から 1 m 離れると 1
    float2 fromTrunk = (TransformObjectToWorld(PositionOS) - TransformObjectToWorld(float3(0, 0, 0))).xz;
    float leafRate = saturate(length(fromTrunk) - ElmTrunkRadius);
    Swayed = SwayByWind(PositionOS, ElmBend * WindStrength, ElmBranch * WindStrength, ElmFlutter * WindStrength * leafRate, WindSpeed, 0);
}

#endif
