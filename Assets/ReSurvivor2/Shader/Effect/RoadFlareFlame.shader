// 発煙筒の炎。筒の先から前へ噴き出す、中が白く、縁が赤い炎。
// ・板（Unity の Quad）1 枚を、炎の根元からカメラの方へ向けて描く。物の前（+Z）が、炎の噴き出す向き。
// ・炎の形は、流れる乱数（ノイズ）で毎フレーム計算する。画像は使わない。
Shader "ReSurvivor2/Effect/RoadFlareFlame"
{
    Properties
    {
        [HDR] _CoreColor("炎の中の色", Color) = (2.6, 1.9, 2.0, 1)
        [HDR] _EdgeColor("炎の縁の色", Color) = (2.6, 0.13, 0.22, 1)
        _FlameLength("炎の長さ（m）", Float) = 0.34
        _FlameWidth("炎のいちばん太い所の、中心から縁までの幅（m）", Float) = 0.05
        _Rise("炎の先が、熱で上へ曲がる大きさ（m）", Float) = 0.035
        _FlowSpeed("炎が前へ流れる速さ", Float) = 7
        _Ragged("炎の縁の乱れ方", Range(0, 1)) = 0.6
        _Cover("炎が、後ろの物をかくす割合（昼でも赤く見せるため）", Range(0, 1)) = 0.75
        _PullToCamera("地面に埋まらないように、カメラの方へ寄せる長さ（m）", Float) = 0.12
        _Intensity("炎の強さ（RoadFlare が毎フレーム決める）", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+16" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Flame"
            Tags { "LightMode" = "UniversalForward" }
            // 光を足しながら、後ろの物も少しかくす
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // マテリアルの値（意味は上の Properties と同じ）
            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _EdgeColor;
                float _FlameLength;
                float _FlameWidth;
                float _Rise;
                float _FlowSpeed;
                float _Ragged;
                half _Cover;
                float _PullToCamera;
                float _Intensity;
            CBUFFER_END

            // 板の横幅は、炎の幅の何倍か（曲がったり乱れたりしても、板からはみ出さない大きさ）
            static const float BoardWidth = 2.6;
            // 板は、炎の根元よりこの割合だけ後ろから始める（根元の光のにじみを描くため）
            static const float BackMargin = 0.12;
            // 炎を正面から見た時も、少なくとも幅のこの倍率の長さで描く
            static const float MinLengthRate = 1.3;
            // 弱い炎は短くなる。強さ 0 の時の長さの割合
            static const float WeakLength = 0.25;

            // 頂点から受け取る値
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            // 頂点の計算から、点の計算へ渡す値
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 flame : TEXCOORD0;                    // x = 根元 0 → 先 1、y = 中心からの距離（炎の幅を 1 とする）
                nointerpolation float2 bendSeed : TEXCOORD1; // x = 上へ曲がる分の、板の横向きの成分、y = 発煙筒ごとの乱数
            };

            // 決まった場所には、いつも同じ乱数（0〜1）を返す
            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            }

            // となりとなめらかにつながる乱数（0〜1）
            float Noise(float2 position)
            {
                float2 cell = floor(position);
                float2 t = frac(position);
                t = t * t * (3.0 - 2.0 * t);
                float bottom = lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x);
                float top = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), t.x);
                return lerp(bottom, top, t.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // 1. 炎の根元の場所と、噴き出す向き
                float3 basePosition = TransformObjectToWorld(float3(0, 0, 0));
                float3 axis = normalize(TransformObjectToWorldDir(float3(0, 0, 1)));
                float3 toCamera = normalize(GetCameraPositionWS() - basePosition);

                // 2. 炎の向きを、カメラから見た画面の上の向きに直す（正面から見ると短くなる）
                float3 along = axis - toCamera * dot(axis, toCamera);
                float shortened = length(along);
                float3 cameraUp = UNITY_MATRIX_V[1].xyz;
                along = normalize(lerp(cameraUp, along / max(shortened, 0.001), saturate(shortened * 6)));
                float3 side = cross(along, toCamera);

                // 3. 弱い炎ほど短くする
                float power = saturate(_Intensity);
                float flameLength = max(_FlameLength * shortened, _FlameWidth * MinLengthRate) * lerp(WeakLength, 1, power);

                // 4. 板の角を置く。根元より少し後ろから始める
                float forward = lerp(-BackMargin, 1, input.uv.y);
                float lateral = (input.uv.x * 2 - 1) * BoardWidth;
                float3 positionWS = basePosition + along * (forward * flameLength) + side * (lateral * _FlameWidth) + toCamera * _PullToCamera;

                output.positionCS = TransformWorldToHClip(positionWS);
                output.flame = float2(forward, lateral);
                output.bendSeed = float2(dot(float3(0, 1, 0), side) * _Rise / _FlameWidth, frac(dot(basePosition, float3(3.1, 1.7, 5.3))) * 50);
                return output;
            }

            // 大きさの違う乱数を 3 つ重ねる。大きなうねりの中に、細かい裂け目ができる（0〜1）
            float Turbulence(float2 position)
            {
                float sum = Noise(position) * 0.571;
                position = position * 2.03 + float2(17.1, 9.2);
                sum += Noise(position) * 0.286;
                position = position * 2.03 + float2(17.1, 9.2);
                sum += Noise(position) * 0.143;
                return sum;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float forward = input.flame.x;
                float ahead = saturate(forward);
                float time = _Time.y * _FlowSpeed;
                float seed = input.bendSeed.y;

                // 1. 中心の線。先へ行くほど、うねって上へ曲がる
                float sway = Noise(float2(forward * 2.2 - time * 0.8, seed)) - 0.5;
                float lateral = input.flame.y - sway * _Ragged * 1.1 * ahead - input.bendSeed.x * ahead * ahead;

                // 2. 前へ流れる乱れ。渦で少しねじってから重ねると、縁がギザギザに裂ける
                float curl = Noise(float2(forward * 5.0 - time * 1.1, lateral * 1.3 + seed)) - 0.5;
                float turbulence = Turbulence(float2(forward * 5.5 - time * 1.5, lateral * 1.9 + curl * 1.1 + seed)) - 0.5;

                // 3. 熱：中心 1 → 縁 0。根元は細く、中ほどで太い
                float width = lerp(0.36, 1, smoothstep(0, 0.45, ahead)) * lerp(1, 0.75, smoothstep(0.6, 1, ahead));
                float heat = 1 - abs(lateral) / width;
                // 根元はまっすぐ噴き出し、離れるほど乱れる
                heat += turbulence * _Ragged * 3.4 * smoothstep(0, 0.5, ahead);
                // 先へ行くほど冷めて、火の舌がちぎれて消える
                heat -= 1.25 * pow(smoothstep(0.38, 1.02, ahead), 1.3);
                heat = saturate(heat) * smoothstep(-0.03, 0.02, forward);

                // 4. 熱い所ほど白く、縁は赤い
                half core = smoothstep(0.30, 0.85, heat);
                half edge = pow(smoothstep(0, 0.42, heat), 1.35);
                half3 color = (_EdgeColor.rgb * edge + _CoreColor.rgb * core) * _Intensity;
                return half4(color, saturate(edge * _Cover * _Intensity));
            }
            ENDHLSL
        }
    }
}
