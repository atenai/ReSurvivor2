// 雨のレンズフレア：カメラのレンズに付いた雨つぶが、ピントの外れた「丸い光」になって見える（Stage20 と Stage21 で使う）。
// ・小さな板を集めたメッシュ（RainLensFlare_Cards.asset）を 1 つ置くだけで動く。スクリプトは使わない。
//   メッシュの中身：POSITION = 板ごとの乱数 3 つ、TEXCOORD0 = 板の角（-1〜1）、TEXCOORD1 = 板ごとの乱数 2 つ。
// ・板 1 枚が、雨つぶ 1 つ。画面のどこかに「ふっ」と現れ、すぐに薄れて消え、また別の場所に現れる。これをくり返す。
// ・雨つぶの色は、つぶのまわりの画面の色から決める。赤い看板のそばでは赤く、暗い空では暗くなる。
// ・屋根の下に入ると、レンズに雨が当たらないので消える（屋根と天窓の場所は、雨のマテリアルと同じ値を入れる）。
Shader "ReSurvivor2/RainLensFlare"
{
    Properties
    {
        [Header(Drops)]
        _LifeTime("雨つぶ 1 つの一生の長さ（秒）：最短, 最長", Vector) = (1.6, 4, 0, 0)
        _FadeTime("現れてから薄れるまでの速さ（秒）：大きいつぶ, 小さいつぶ", Vector) = (0.85, 1.25, 0, 0)
        _LargeSize("大きいつぶの直径（画面の高さを 1 とする）：最小, 最大", Vector) = (0.1, 0.25, 0, 0)
        _SmallSize("小さいつぶの直径（画面の高さを 1 とする）：最小, 最大", Vector) = (0.022, 0.07, 0, 0)
        _LargeShare("大きいつぶの割合", Range(0, 1)) = 0.25
        _LeastShare("雨に背を向けたときに残るつぶの割合", Range(0, 1)) = 0.4
        _Velocity("雨の落ちる向き（雨のマテリアルと同じ値）", Vector) = (0, -14, 0, 0)

        [Header(Look)]
        _FillStrength("丸の内側の明るさ", Range(0, 2)) = 0.62
        _RimStrength("丸のふちの明るさ", Range(0, 2)) = 0.32
        _Softness("丸の外側のぼけ", Range(0.01, 0.5)) = 0.07
        _Wobble("丸のゆがみ", Range(0, 0.2)) = 0.03

        [Header(Light)]
        _GatherSize("色を集める広さ（画面の高さを 1 とする）：大きいつぶ, 小さいつぶ", Vector) = (0.3, 0.17, 0, 0)
        _SceneGain("集めた色の強さ：大きいつぶ, 小さいつぶ", Vector) = (9, 12, 0, 0)
        _Contrast("明るい所だけを拾う強さ", Range(0, 4)) = 1.5
        _Saturation("色のあざやかさ", Range(0, 3)) = 1.7
        _BaseLight("暗い所でも残る、ごく弱い光", Color) = (0.012, 0.016, 0.022, 1)
        _MaxLight("明るさの上限", Range(0, 2)) = 0.7

        [Header(Quiet area)]
        _QuietArea("つぶを弱くする所：中心 x, 中心 y, 横の広さ, 縦の広さ（画面の割合）", Vector) = (0.53, 0.38, 0.16, 0.28)
        _QuietStrength("つぶを弱くする強さ（プレイヤーと照準を見やすくする）", Range(0, 1)) = 0.9
        _LowerFade("画面の下半分で弱くする強さ", Range(0, 1)) = 0.4

        [Header(Lamps and fires)]
        [HDR] _LampColor("灯りの色", Color) = (0.8, 0.9, 1, 1)
        [HDR] _FireColor("炎の色", Color) = (1, 0.45, 0.12, 1)
        _LampRange("灯りがつぶを光らせる最も遠い距離（m）", Float) = 80
        _Lamp0("灯り 0：場所 x, y, z, 届く広さ（0 = 使わない）", Vector) = (0, 0, 0, 0)
        _Lamp1("灯り 1", Vector) = (0, 0, 0, 0)
        _Lamp2("灯り 2", Vector) = (0, 0, 0, 0)
        _Lamp3("灯り 3", Vector) = (0, 0, 0, 0)
        _Lamp4("灯り 4", Vector) = (0, 0, 0, 0)
        _Lamp5("灯り 5", Vector) = (0, 0, 0, 0)
        _Lamp6("灯り 6", Vector) = (0, 0, 0, 0)
        _Lamp7("灯り 7", Vector) = (0, 0, 0, 0)
        _Fire0("炎 0：場所 x, y, z, 届く広さ（0 = 使わない）", Vector) = (0, 0, 0, 0)
        _Fire1("炎 1", Vector) = (0, 0, 0, 0)
        _Fire2("炎 2", Vector) = (0, 0, 0, 0)
        _Fire3("炎 3", Vector) = (0, 0, 0, 0)

        [Header(Roofs)]
        _ShelterDistance("屋根のふちから、つぶが消えるまでの距離（m）", Range(0.5, 5)) = 1.8
        _Roof0("屋根 0：x 最小, x 最大, z 最小, z 最大（雨のマテリアルと同じ値）", Vector) = (0, 0, 0, 0)
        _Roof1("屋根 1", Vector) = (0, 0, 0, 0)
        _Roof2("屋根 2", Vector) = (0, 0, 0, 0)
        _Roof3("屋根 3", Vector) = (0, 0, 0, 0)
        _Hole0("天窓 0：x, z, 半径（雨のマテリアルと同じ値）", Vector) = (0, 0, 0, 0)
        _Hole1("天窓 1", Vector) = (0, 0, 0, 0)
        _Hole2("天窓 2", Vector) = (0, 0, 0, 0)
        _Hole3("天窓 3", Vector) = (0, 0, 0, 0)
        _Hole4("天窓 4", Vector) = (0, 0, 0, 0)
        _Hole5("天窓 5", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        // Overlay：すべての物・炎・煙を描いたあとに、いちばん手前へ重ねる
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" "IgnoreProjector" = "True" }

        Pass
        {
            Name "RainLensFlare"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest Always      // レンズの上にあるので、どの物よりも手前に描く
            Blend One One     // 光なので、下の絵に明るさを足す
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            // マテリアルの値（意味は上の Properties と同じ）
            CBUFFER_START(UnityPerMaterial)
                float4 _LifeTime;
                float4 _FadeTime;
                float4 _LargeSize;
                float4 _SmallSize;
                float _LargeShare;
                float _LeastShare;
                float4 _Velocity;
                float _FillStrength;
                float _RimStrength;
                float _Softness;
                float _Wobble;
                float4 _GatherSize;
                float4 _SceneGain;
                float _Contrast;
                float _Saturation;
                float4 _BaseLight;
                float _MaxLight;
                float4 _QuietArea;
                float _QuietStrength;
                float _LowerFade;
                float4 _LampColor;
                float4 _FireColor;
                float _LampRange;
                float4 _Lamp0;
                float4 _Lamp1;
                float4 _Lamp2;
                float4 _Lamp3;
                float4 _Lamp4;
                float4 _Lamp5;
                float4 _Lamp6;
                float4 _Lamp7;
                float4 _Fire0;
                float4 _Fire1;
                float4 _Fire2;
                float4 _Fire3;
                float _ShelterDistance;
                float4 _Roof0;
                float4 _Roof1;
                float4 _Roof2;
                float4 _Roof3;
                float4 _Hole0;
                float4 _Hole1;
                float4 _Hole2;
                float4 _Hole3;
                float4 _Hole4;
                float4 _Hole5;
            CBUFFER_END

            // 雨つぶが現れるときにかかる時間（秒）。短いので「ふっ」と現れる
            static const float APPEAR_TIME = 0.04;
            // 画面の色を調べる点の数。多いほど、小さな灯りを見落としにくい
            static const int GATHER_COUNT = 32;
            // 調べる点を渦巻きに並べるときの、1 点ごとに回る角度（ラジアン）。この角度だと点がかたよらない
            static const float SPIRAL_ANGLE = 2.39996;
            // 渦巻きのいちばん外の点が、真ん中の点よりどれだけ弱いか
            static const float GATHER_FALLOFF = 0.7;
            // 雨が当たるかを調べる、カメラのまわりの点の数
            static const int SHELTER_COUNT = 12;
            // 灯りが物に隠れているかを調べるときの、点のずれ（画面の高さを 1 とする）と、許す奥行きの差（m）
            static const float LAMP_PROBE_STEP = 0.006;
            static const float LAMP_DEPTH_MARGIN = 2.5;
            // 画面の外へ出た灯りの光が消えるまでの幅（画面の割合）
            static const float LAMP_EDGE_FADE = 0.12;
            // これより暗いつぶは描かない
            static const float MIN_BRIGHTNESS = 0.02;

            // メッシュから受け取る値
            struct Attributes
            {
                float3 seed : POSITION;       // 板ごとの乱数 3 つ
                float2 corner : TEXCOORD0;    // 板の角（-1〜1）
                float2 random : TEXCOORD1;    // 板ごとの乱数 2 つ
            };

            // 頂点の計算から、点の計算へ渡す値
            struct Varyings
            {
                float4 positionCS : SV_POSITION;    // 画面の上の場所
                float2 corner : TEXCOORD0;          // 板の中の場所（-1〜1）
                half3 light : TEXCOORD1;            // このつぶの光の色
                half2 wobble : TEXCOORD2;           // このつぶのゆがみ方
            };

            // 2 つの数から、0〜1 の乱数を 2 つ作る（同じ数からは、いつも同じ乱数が出る）
            float2 Random2(float2 seed)
            {
                float3 mixed = frac(seed.xyx * float3(0.1031, 0.1030, 0.0973));
                mixed += dot(mixed, mixed.yzx + 33.33);
                return frac((mixed.xx + mixed.yz) * mixed.zy);
            }

            // その場所が屋根の下なら 1、外なら 0
            float InRoof(float2 xz, float4 roof)
            {
                return step(roof.x, xz.x) * step(xz.x, roof.y) * step(roof.z, xz.y) * step(xz.y, roof.w) * step(0.01, roof.y - roof.x);
            }

            // その場所が割れた天窓の下なら 1、外なら 0
            float InHole(float2 xz, float4 hole)
            {
                float2 toHole = xz - hole.xy;
                return step(dot(toHole, toHole), hole.z * hole.z) * step(0.01, hole.z);
            }

            // その場所に雨が落ちてくるなら 1、屋根で守られているなら 0
            float OpenSky(float2 xz)
            {
                float roof = InRoof(xz, _Roof0) + InRoof(xz, _Roof1) + InRoof(xz, _Roof2) + InRoof(xz, _Roof3);
                float hole = InHole(xz, _Hole0) + InHole(xz, _Hole1) + InHole(xz, _Hole2) + InHole(xz, _Hole3) + InHole(xz, _Hole4) + InHole(xz, _Hole5);
                return saturate(1.0 - roof + hole * (1.0 + roof));
            }

            // カメラのレンズがどれだけ雨にぬれるか（0〜1）。カメラのまわりの点を平均するので、屋根のふちで急に変わらない
            float LensWetness(float2 cameraXZ)
            {
                float wetness = 0.0;
                for (int i = 0; i < SHELTER_COUNT; i++)
                {
                    float angle = i * SPIRAL_ANGLE;
                    float distanceFromCamera = _ShelterDistance * sqrt((i + 0.5) / SHELTER_COUNT);
                    wetness += OpenSky(cameraXZ + float2(cos(angle), sin(angle)) * distanceFromCamera);
                }
                wetness /= SHELTER_COUNT;
                // 半分より多く屋根に入ったら、すっかり消える
                return smoothstep(0.35, 0.95, wetness);
            }

            // つぶのまわりの画面の色を集める。明るい所ほど強く拾う
            half3 GatherSceneLight(float2 screenUV, float gatherSize, float aspect)
            {
                half3 total = 0.0;
                float weightTotal = 0.0;
                for (int i = 0; i < GATHER_COUNT; i++)
                {
                    // 渦巻きに並んだ点の場所を決める
                    float share = (i + 0.5) / GATHER_COUNT;
                    float angle = i * SPIRAL_ANGLE;
                    float2 offset = float2(cos(angle) / aspect, sin(angle)) * gatherSize * sqrt(share);
                    // その点の色を読み、明るさに応じて強める
                    half3 color = saturate(SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, UnityStereoTransformScreenSpaceTex(saturate(screenUV + offset)), 0.0).rgb);
                    float brightness = max(color.r, max(color.g, color.b));
                    float weight = 1.0 - GATHER_FALLOFF * share;
                    total += color * pow(max(brightness, 0.0001), _Contrast) * weight;
                    weightTotal += weight;
                }
                half3 light = total / weightTotal;
                // 灰色から遠ざけて、色をあざやかにする
                half gray = dot(light, half3(0.333, 0.334, 0.333));
                return max(gray + (light - gray) * _Saturation, 0.0);
            }

            // 灯り 1 つが、このつぶをどれだけ光らせるか（0〜1）
            float LampAmount(float4 lamp, float2 screenUV, float aspect)
            {
                // 灯りが画面のどこに見えるかを調べる
                float4 lampCS = TransformWorldToHClip(lamp.xyz);
                float isUsed = step(0.001, lamp.w) * step(0.1, lampCS.w);
                float2 lampUV = float2(lampCS.x, lampCS.y * _ProjectionParams.x) / max(lampCS.w, 0.1) * 0.5 + 0.5;
                // 画面の外へ出るほど弱くする
                float2 outside = max(abs(lampUV - 0.5) - 0.5, 0.0);
                float inView = saturate(1.0 - max(outside.x, outside.y) / LAMP_EDGE_FADE);
                // 灯りのまわり 4 点の奥行きを見て、手前の物に隠れていれば弱くする
                float visible = 0.0;
                for (uint i = 0; i < 4; i++)
                {
                    float2 probe = float2(i < 2 ? -1.0 : 1.0, i % 2 == 0 ? -1.0 : 1.0) * float2(LAMP_PROBE_STEP / aspect, LAMP_PROBE_STEP);
                    float2 probeUV = clamp(lampUV + probe, 0.001, 0.999);
                    float sceneDistance = LinearEyeDepth(LoadSceneDepth(uint2(probeUV * _ScaledScreenParams.xy)), _ZBufferParams);
                    visible += 0.25 * step(lampCS.w - LAMP_DEPTH_MARGIN, sceneDistance);
                }
                // つぶが灯りに近いほど強く、灯りがカメラから遠いほど弱くする
                float2 fromLamp = (screenUV - lampUV) * float2(aspect, 1.0);
                float nearLamp = saturate(1.0 - length(fromLamp) / max(lamp.w, 0.001));
                float distanceFade = saturate(1.0 - lampCS.w / _LampRange);
                return isUsed * inView * visible * nearLamp * nearLamp * distanceFade;
            }

            // すべての灯りと炎が、このつぶに足す光
            half3 LampLight(float2 screenUV, float aspect)
            {
                float lamp = LampAmount(_Lamp0, screenUV, aspect) + LampAmount(_Lamp1, screenUV, aspect) + LampAmount(_Lamp2, screenUV, aspect);
                lamp += LampAmount(_Lamp3, screenUV, aspect) + LampAmount(_Lamp4, screenUV, aspect) + LampAmount(_Lamp5, screenUV, aspect);
                lamp += LampAmount(_Lamp6, screenUV, aspect) + LampAmount(_Lamp7, screenUV, aspect);
                float fire = LampAmount(_Fire0, screenUV, aspect) + LampAmount(_Fire1, screenUV, aspect) + LampAmount(_Fire2, screenUV, aspect) + LampAmount(_Fire3, screenUV, aspect);
                return lamp * _LampColor.rgb + fire * _FireColor.rgb;
            }

            // 板の角 1 つの場所と、つぶの光の色を決める
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float isLarge = step(input.seed.z, _LargeShare);

                // 1. いま何回目の一生か、現れてから何秒たったかを調べる
                float lifeTime = lerp(_LifeTime.x, _LifeTime.y, input.random.x);
                float lives = _Time.y / lifeTime + input.random.y;
                float lifeNumber = floor(lives);
                float age = frac(lives) * lifeTime;

                // 2. 一生ごとに乱数を引き直して、場所・大きさ・ゆがみを変える
                float2 seed = input.seed.xy * 512.0 + fmod(lifeNumber, 289.0);
                float2 screenUV = Random2(seed);
                float2 look = Random2(seed + 41.0);
                float2 other = Random2(seed + 97.0);
                float2 sizeRange = lerp(_SmallSize.xy, _LargeSize.xy, isLarge);
                float radius = 0.5 * lerp(sizeRange.x, sizeRange.y, look.x);

                // 3. すぐに現れ、だんだん薄れる
                float fadeTime = lerp(_FadeTime.y, _FadeTime.x, isLarge);
                float brightness = saturate(age / APPEAR_TIME) * exp(-age / fadeTime);

                // 4. 屋根の下では消す
                brightness *= LensWetness(GetCameraPositionWS().xz);

                // 5. 雨に向かって見るほど、つぶを多くする
                float3 viewDirection = -UNITY_MATRIX_V[2].xyz;
                float facingRain = saturate(0.5 - 0.5 * dot(viewDirection, normalize(_Velocity.xyz)));
                float shownShare = lerp(_LeastShare, 1.0, facingRain);
                brightness *= saturate((shownShare - other.x) * 12.0);

                // 6. プレイヤーと照準のあたりと、画面の下半分では弱くする
                float2 fromQuiet = (screenUV - _QuietArea.xy) / max(_QuietArea.zw, 0.001);
                brightness *= 1.0 - _QuietStrength * exp(-dot(fromQuiet, fromQuiet));
                brightness *= 1.0 - _LowerFade * smoothstep(0.5, 0.95, 1.0 - screenUV.y);

                // 7. まわりの画面の色と、灯り・炎の光から、つぶの色を決める
                half3 light = _BaseLight.rgb;
                if (MIN_BRIGHTNESS < brightness)
                {
                    float gatherSize = lerp(_GatherSize.y, _GatherSize.x, isLarge);
                    float sceneGain = lerp(_SceneGain.y, _SceneGain.x, isLarge);
                    light += GatherSceneLight(screenUV, gatherSize, aspect) * sceneGain;
                    light += LampLight(screenUV, aspect);
                    // 明るすぎるときは、色合いを保ったまま上限までおさえる
                    float strongest = max(light.r, max(light.g, light.b));
                    light *= min(1.0, _MaxLight / max(strongest, 0.0001));
                }
                output.light = light * brightness;
                output.wobble = (look.yx * 2.0 - 1.0) * _Wobble;
                output.corner = input.corner;

                // 8. 板を画面の上に置く。見えないつぶは、1 点につぶして描かない
                float2 cardSize = brightness < MIN_BRIGHTNESS ? 0.0 : radius * (1.0 + _Wobble);
                float2 cornerUV = screenUV + input.corner * cardSize * float2(1.0 / aspect, 1.0);
                float2 cornerCS = cornerUV * 2.0 - 1.0;
                output.positionCS = float4(cornerCS.x, cornerCS.y * _ProjectionParams.x, 0.5, 1.0);
                return output;
            }

            // 画面の 1 点の色を決める：少しゆがんだ丸を描き、ふちを少し明るくする
            half4 Frag(Varyings input) : SV_Target
            {
                // 丸の中心からの距離（0 = 中心、1 = ふち）を、向きごとに少しずらしてゆがませる
                float2 fromCenter = input.corner * (1.0 + _Wobble);
                float squared = max(dot(fromCenter, fromCenter), 0.0001);
                float2 direction = float2(fromCenter.x * fromCenter.x - fromCenter.y * fromCenter.y, 2.0 * fromCenter.x * fromCenter.y) / squared;
                float distanceFromCenter = sqrt(squared) * (1.0 + dot(direction, input.wobble));

                // 外側をぼかした丸
                float disc = 1.0 - smoothstep(1.0 - _Softness, 1.0, distanceFromCenter);
                // ふちの近くだけ明るい輪
                float rim = smoothstep(0.7, 0.94, distanceFromCenter) * disc;
                // 内側は、中心より外側を少し明るくする
                float fill = (0.7 + 0.3 * squared) * disc;
                return half4(input.light * (fill * _FillStrength + rim * _RimStrength), 0.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
