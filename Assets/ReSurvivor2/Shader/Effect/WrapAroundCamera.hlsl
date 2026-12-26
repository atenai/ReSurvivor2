// カメラのまわり一帯に舞う粒（火の粉、灰）で使う処理
#ifndef WRAP_AROUND_CAMERA_INCLUDED
#define WRAP_AROUND_CAMERA_INCLUDED

// 反対側に回る時に、急に出たり消えたりしないように、端で薄くする幅（m）
static const float WrapFade = 2.0;

// カメラのまわりの四角い範囲から出た粒を、反対側に回して見せる（走っても、粒の量が減らない）
// wrapSize = 範囲の一辺の長さ（m）、wrapForward = 範囲の中心を、カメラの何 m 前に置くか
float3 WrapAroundCamera(float3 positionWS, float wrapSize, float wrapForward, out half edgeFade)
{
    float2 forward = -UNITY_MATRIX_V[2].xz;
    float2 middle = GetCameraPositionWS().xz + forward * rcp(max(length(forward), 0.001)) * wrapForward;
    float2 offset = positionWS.xz - middle;
    offset -= wrapSize * round(offset / wrapSize);
    edgeFade = saturate((wrapSize * 0.5 - max(abs(offset.x), abs(offset.y))) / WrapFade);
    return float3(middle.x + offset.x, positionWS.y, middle.y + offset.y);
}

#endif
