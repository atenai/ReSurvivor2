// 火の粉。小さい粒は、動く速さに合わせて伸びる光の点。大きい粒は、くるくる回る薄い燃えかす（縁だけが明るい）。
// 頂点ストリーム：Position, Color, UV, Center, SizeX, AgePercent, StableRandomXY, Velocity
Shader "ReSurvivor2/Effect/FireEmber"
{
    Properties
    {
        [NoScaleOffset] _FlakeMap("Flakes 4x4 (R = edge heat, G = shape, B = inner heat)", 2D) = "white" {}
        [Toggle] _Flake("1 = tumbling flake, 0 = small ember", Float) = 0
        _Intensity("Brightness", Range(0, 12)) = 3
        _CoolStart("Age at which the ember starts to cool", Range(0, 1)) = 0.35
        _Flicker("Flicker", Range(0, 1)) = 0.55
        _ShutterTime("Streak length = speed x this (seconds)", Range(0, 0.1)) = 0.022
        _MinPixels("Smallest width on the screen (pixels)", Range(0, 4)) = 1.8
        _FarBrightness("How bright an ember stays when it is thinner than that", Range(0, 1)) = 0.7
        _Cover("How much an ember hides what is behind it", Range(0, 1)) = 0.6
        _FogRate("How much fog dims the ember", Range(0, 1)) = 0.25
        _CameraFade("Fades out when closer to the camera than this (m)", Range(0.05, 3)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+15" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Ember"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_FlakeMap);
            SAMPLER(sampler_FlakeMap);

            CBUFFER_START(UnityPerMaterial)
                float _Flake;
                half _Intensity;
                half _CoolStart;
                half _Flicker;
                float _ShutterTime;
                float _MinPixels;
                half _FarBrightness;
                half _Cover;
                half _FogRate;
                float _CameraFade;
            CBUFFER_END

            // 光のにじみを描くために、粒の半径の何倍まで板を広げるか
            static const float GlowSize = 2.2;
            // 燃えかすの絵の、縦横のコマ数
            static const float FlakeTiles = 4.0;
            // 燃えかすの絵は、コマの中央６割ほどにしか描かれていないので、その分だけ板を大きくする
            static const float FlakeScale = 1.5;

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 uvCenter : TEXCOORD0;   // xy = UV、zw = 中心の xy
                float4 centerData : TEXCOORD1; // x = 中心の z、y = 大きさ、z = 寿命の割合、w = 乱数１
                float4 randomSpeed : TEXCOORD2; // x = 乱数２、yzw = 速度
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 local : TEXCOORD0;  // 小さい粒：xy = 粒の中の位置（m）、z = 線の長さの半分、w = 半径。燃えかす：xy = 絵の UV
                half4 heat : TEXCOORD1;    // x = 熱、y = 明るさの倍率、z = 見える割合、w = フォグの残り
                half3 ash : TEXCOORD2;     // 燃えかすの、火の付いていない所の色
            };

            // 燃えかすの絵を、少し細かい方の絵で読む（小さく映った時に、縁の光がぼやけて消えないようにする）
            static const float FlakeMipBias = -0.6;
            // 燃えかす全体の赤い光（小さく映っても、黒い点に見えないようにする）
            static const half FlakeBaseHeat = 0.28;

            // 熱 → 光の色（暗い赤 → オレンジ → 黄色）
            half3 HeatColor(half heat)
            {
                half3 color = lerp(half3(0.42, 0.03, 0.006), half3(1.0, 0.27, 0.035), smoothstep(0.12, 0.55, heat));
                color = lerp(color, half3(1.0, 0.60, 0.20), smoothstep(0.55, 1.05, heat));
                return color * (heat * heat);
            }

            // 軸のまわりに回す
            float3 Rotate(float3 v, float3 axis, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return v * c + cross(axis, v) * s + axis * (dot(axis, v) * (1 - c));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float2 corner = input.uvCenter.xy * 2 - 1;
                float3 centerWS = TransformObjectToWorld(float3(input.uvCenter.zw, input.centerData.x));
                float size = input.centerData.y;
                half age = input.centerData.z;
                float2 random = float2(input.centerData.w, input.randomSpeed.x);
                float3 centerVS = TransformWorldToView(centerWS);
                float depth = max(-centerVS.z, 0.01);

                // 粒ごとに熱さが違い、ちらつきながら冷めていく
                float time = _Time.y;
                half flicker = 0.5 + 0.5 * sin(time * lerp(7, 19, random.x) + random.y * 40) * sin(time * lerp(3, 11, random.y) + random.x * 55);
                half cooling = 1 - smoothstep(_CoolStart, 1.0, age);
                half heat = lerp(0.55, 1.1, random.y) * cooling * (1 - _Flicker * flicker * 0.6);
                half bright = 1;
                float3 positionVS;

                if (0.5 < _Flake)
                {
                    // 薄い燃えかす：ばらばらの軸で回りながら舞う
                    float3 axis = normalize(float3(random.x * 2 - 1, 0.35, random.y * 2 - 1) + 0.001);
                    float angle = time * lerp(1.5, 6.0, random.x) * (random.y < 0.5 ? -1 : 1) + random.y * 50;
                    float3 side = Rotate(float3(1, 0, 0), axis, angle);
                    float3 up = Rotate(Rotate(float3(0, 1, 0), float3(1, 0, 0), random.x * 6.28), axis, angle);
                    float3 positionWS = centerWS + (side * corner.x + up * corner.y) * (size * 0.5 * FlakeScale);
                    positionVS = TransformWorldToView(positionWS);
                    float tile = floor(random.x * FlakeTiles * FlakeTiles * 0.999);
                    float2 tileIndex = float2(fmod(tile, FlakeTiles), floor(tile / FlakeTiles));
                    output.local = float4((input.uvCenter.xy + tileIndex) / FlakeTiles, 0, 0);
                }
                else
                {
                    // 小さい粒：遠くでも消えないように、画面での太さに下限を付ける。その分、暗くする
                    float pixel = 2 * depth / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                    float radius = size * 0.5 * lerp(0.65, 1.0, random.x);
                    float grow = max(1, _MinPixels * 0.5 * pixel / radius);
                    radius *= grow;
                    bright = pow(1 / grow, 1 - _FarBrightness);

                    // シャッターが開いている間に動いた分だけ、線に伸びる
                    float2 streak = mul((float3x3)UNITY_MATRIX_V, input.randomSpeed.yzw).xy * (_ShutterTime * 0.5);
                    float streakLength = length(streak);
                    float2 direction = 0.0001 < streakLength ? streak / streakLength : float2(0, 1);
                    float border = radius * GlowSize;
                    float2 local = float2(corner.y * (streakLength + border), corner.x * border);
                    positionVS = centerVS;
                    positionVS.xy += direction * local.x + float2(-direction.y, direction.x) * local.y;
                    bright *= rcp(sqrt(1 + streakLength / radius));
                    output.local = float4(local, streakLength, radius);
                }

                output.positionCS = TransformWViewToHClip(positionVS);
                half fog = ComputeFogIntensity(ComputeFogFactor(output.positionCS.z));
                half nearFade = saturate(depth / _CameraFade * 2 - 1);
                output.heat = half4(heat, bright, input.color.a * nearFade, lerp(1, fog, _FogRate));
                output.ash = 0.10 * max(SampleSH(half3(0, 1, 0)), 0) + 0.004;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half heat = input.heat.x;
                half visible = input.heat.z * input.heat.w;

                if (0.5 < _Flake)
                {
                    half3 flake = SAMPLE_TEXTURE2D_BIAS(_FlakeMap, sampler_FlakeMap, input.local.xy, FlakeMipBias).rgb;
                    half flakeHeat = (flake.r * 1.5 + flake.b * 0.7 + FlakeBaseHeat) * heat;
                    half3 color = HeatColor(flakeHeat) * _Intensity + input.ash;
                    half cover = flake.g * visible;
                    return half4(color * cover, cover);
                }

                // 線の両端へ行くほど細く、暗くなる形
                float along = abs(input.local.x) / (input.local.z + input.local.w);
                float across = input.local.y / input.local.w;
                half shape = saturate(exp(-(across * across + along * along * along) * 1.6) - 0.0007);
                shape *= saturate((GlowSize - abs(across)) * 2);
                half light = shape * input.heat.y * visible;
                return half4(HeatColor(heat) * (_Intensity * light), saturate(light * heat) * _Cover);
            }
            ENDHLSL
        }
    }
}
