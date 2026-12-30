// 草と木を風で揺らす計算。頂点の位置を、風下へ少しずらして返す
// 全部の草と木がここを使うので、この下の数字を変えると、全ステージの揺れ方がまとめて変わる
#ifndef WIND_SWAY_INCLUDED
#define WIND_SWAY_INCLUDED

// 風全体の強さ。1 が基準で、0 にすると全部止まり、2 にすると2倍大きく揺れる
static const float WindPower = 1.0;
// 風が吹いていく向き（x, z）。長さは 1 にする。舞っている落ち葉や灰が流れる向きと同じ
static const float2 WindDirection = float2(0.91, 0.41);

// 突風（風の強弱の波）。風下へ流れていくので、林や草むらの上を波が通り過ぎて見える
// 一番弱い時の強さ（1 = 一番強い時）
static const float GustLowest = 0.5;
// 波の細かさ（1 m 進むごとの角度）。大きいほど、強い所と弱い所が近くに並ぶ
static const float GustDensity = 0.09;
// 波の速さ（1 秒ごとの角度）
static const float GustSpeed = 0.55;

// しなり（根元は動かず、高い所ほど風下へ倒れて戻る）の速さ（1 秒ごとの角度）
static const float BendSpeed = 1.5;
// 風と直角の向きにも揺れる大きさ（風下へ倒れる大きさに対する割合）
static const float SideRate = 0.3;

// 枝の揺れの速さ（1 秒ごとの角度）
static const float BranchSpeed = 2.2;
// 枝が風下へも押される大きさ（上下の揺れに対する割合）
static const float BranchPushRate = 0.7;
// 枝の揺れが大きくなるのを止める、幹からの距離（m）
static const float BranchReachLimit = 6.0;
// 枝の伸びる向き（東西・南北）ごとに、揺れの始まりをずらす大きさ（角度）。1本の枝は、根元から先まで同じ順番で動く
static const float2 BranchPhaseByDirection = float2(1.9, 1.3);
// 高い枝ほど、揺れの始まりを遅らせる大きさ（1 m ごとの角度）
static const float BranchPhaseByHeight = 0.12;

// 葉のかたまりがゆれる速さ（1 秒ごとの角度）
static const float LeafSpeed = 3.0;
// となり合う葉のかたまりが、どれだけ別々に動くか（1 m 離れるごとの角度）
static const float LeafDensity = 1.3;
// 葉先のふるえの大きさ（葉のかたまりのゆれに対する割合）
static const float FlutterRate = 0.4;
// 葉先のふるえの速さ（1 秒ごとの角度）
static const float FlutterSpeed = 8.0;
// となり合う葉が、どれだけ別々に動くか（1 m 離れるごとの角度）
static const float FlutterDensity = 3.5;
// 根元はふるえず、この高さ（m）から上で全部ふるえる
static const float FlutterFullHeight = 0.4;
// カメラから遠い葉は、画面でちらつくだけなので、この距離（m）の間でふるえを止める
static const float FlutterFadeStart = 15.0;
static const float FlutterFadeEnd = 40.0;

// 揺れた後の頂点の位置を返す
//   positionOS      … 模型の中での頂点の位置
//   windBend        … 高さ 1 m の所が、風で倒れる幅（m）。高さの2乗で大きくなる
//   windBranch      … 幹から 1 m 離れた枝が揺れる幅（m）。距離の2乗で大きくなる
//   windFlutter     … 葉が揺れる幅（m）
//   windSpeed       … 揺れの速さ（1 = 木）
//   windStartHeight … 根元から揺れ始めるまでの高さ（m）
float3 SwayByWind(float3 positionOS, float windBend, float windBranch, float windFlutter, float windSpeed, float windStartHeight)
{
    float3 positionWS = TransformObjectToWorld(positionOS);
    // 模型の原点 = 草や木の根元
    float3 rootWS = TransformObjectToWorld(float3(0, 0, 0));
    float3 fromRoot = positionWS - rootWS;
    // 揺れ始める高さより、どれだけ上にあるか（m）
    float height = max(fromRoot.y - windStartHeight, 0);
    float time = _Time.y * windSpeed;
    // となりの木と動きがそろわないように、根元の場所ごとに始まりをずらす
    float rootPhase = dot(rootWS.xz, float2(1.7, 2.3));

    // 突風：弱い時（GustLowest）と強い時（1）の間を行き来する
    float gustWave = sin(dot(positionWS.xz, WindDirection) * GustDensity - _Time.y * GustSpeed);
    float gust = lerp(GustLowest, 1, gustWave * 0.5 + 0.5) * WindPower;

    // しなり：ゆっくりした波に細かい波を足して、0（まっすぐ）〜 1（一番倒れた時）を行き来する
    float bendPhase = time * BendSpeed + rootPhase;
    float bend = 0.5 + 0.35 * sin(bendPhase) + 0.15 * sin(bendPhase * 2.7);
    // 高さの2乗をかけるので、足元はほとんど動かず、先ほど大きく動く
    float bendSize = windBend * height * height * gust;
    float2 sideDirection = float2(-WindDirection.y, WindDirection.x);
    float3 offset = 0;
    offset.xz = (WindDirection * bend + sideDirection * (SideRate * sin(bendPhase * 0.7))) * bendSize;

    // 枝：幹からの距離の2乗をかけるので、幹と枝の太い付け根はほとんど動かず、細い枝先ほど大きく動く
    float distanceFromTrunk = length(fromRoot.xz);
    float reach = min(distanceFromTrunk, BranchReachLimit);
    float branchSize = windBranch * reach * reach * gust;
    // 幹から見て、枝が伸びている向き（長さ 1）
    float2 branchDirection = fromRoot.xz / max(distanceFromTrunk, 0.01);
    float branchPhase = time * BranchSpeed + rootPhase + dot(branchDirection, BranchPhaseByDirection) + height * BranchPhaseByHeight;
    // 上下と風下へ揺らす
    offset.y += branchSize * sin(branchPhase);
    offset.xz += WindDirection * (branchSize * BranchPushRate * sin(branchPhase * 0.7));

    // 葉：近くの葉だけ、かたまりのゆっくりしたゆれに、葉先の細かいふるえを足して動かす
    float flutterFade = 1 - smoothstep(FlutterFadeStart, FlutterFadeEnd, distance(positionWS, _WorldSpaceCameraPos));
    float3 leafPosition = positionWS + positionWS.yzx;
    float3 leafSway = sin(time * LeafSpeed + leafPosition * LeafDensity + rootPhase);
    float3 flutter = sin(time * FlutterSpeed + leafPosition * FlutterDensity + rootPhase);
    offset += (leafSway + flutter * FlutterRate) * (windFlutter * gust * flutterFade * saturate(height / FlutterFullHeight));

    return TransformWorldToObject(positionWS + offset);
}

#endif
