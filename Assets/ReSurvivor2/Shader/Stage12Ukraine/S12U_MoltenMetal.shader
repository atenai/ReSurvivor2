// 溶けた鉄とスラグ（高炉から出る溶けた石のかす）のシェーダー。Stage12「製鉄所の高炉」で使う。
// ・絵をそのまま貼るのではなく、模様の絵（_NoiseMap）を流れの向きに動かして、毎フレーム表面を計算する。
// ・熱さ（0 = 冷えて黒い、1 = 白く光る）を 1 点ごとに求めて、黒 → 暗い赤 → オレンジ → 黄色 → 白 の光の色に変える。
// ・表面には冷えて固まった黒い皮が浮き、皮と皮の割れ目から中の熱い所が見える。
// ・_FALL を入れると「落ちる流れ」になる。縦の筋が下へ走り、下へ行くほど筋と筋の間が切れる。
// 模型の頂点が持っている値
//   UV0 : x = 流れの横の位置（m）、y = 流れに沿った位置（m）。落ちる流れでは y = 落ち始めてからの時間（秒）
//   UV1 : x = 熱さ（0〜1）、y = 流れる速さの割合（0〜1）
//   UV2 : x = 黒い皮の多さ（0〜1）。落ちる流れでは筋の切れやすさ、y = 波の高さの割合（0〜1）
Shader "ReSurvivor2/S12U_MoltenMetal"
{
    Properties
    {
        [Header(Pattern)]
        [NoScaleOffset] _NoiseMap("模様の絵：R もやもや、G 割れ目までの距離、B 縦の筋、A 細かいざらつき", 2D) = "gray" {}
        _SwirlSize("もやもやの大きさ（m）", Float) = 2.2
        _PlateSize("黒い皮の模様 1 枚の大きさ（m）。大きいほど皮が大きい", Float) = 2.6
        _StreakSize("縦の筋の模様の大きさ：横（m）、縦（m。落ちる流れでは秒）", Vector) = (1.2, 3, 0, 0)

        [Header(Flow)]
        _FlowSpeed("流れる速さ（m/秒）", Float) = 0.5
        _FlowCycle("模様を入れかえる周期（秒）。短いほど模様が伸びにくい", Float) = 4
        _WaveHeight("表面の波の高さ（m）", Float) = 0.02

        [Header(Heat)]
        _HeatOffset("熱さの底上げ（大きいほど全体が明るい）", Range(-1, 1)) = 0
        _HeatVariation("もやもやによる熱さのむら", Range(0, 1)) = 0.35
        _Pulse("ゆっくり明るくなったり暗くなったりする強さ", Range(0, 0.3)) = 0.05
        _Brightness("いちばん熱い所の明るさ", Float) = 3
        _GlowTint("光の色の調整", Color) = (1, 1, 1, 1)

        [Header(Crust)]
        [NoScaleOffset] _CrustMap("黒い皮の絵", 2D) = "gray" {}
        [NoScaleOffset][Normal] _CrustNormal("黒い皮のでこぼこ", 2D) = "bump" {}
        _CrustColor("黒い皮の色", Color) = (0.5, 0.5, 0.5, 1)
        _CrustSize("黒い皮の絵の大きさ（m）", Float) = 1.6
        _CrustOffset("黒い皮の多さの底上げ", Range(-1, 1)) = 0
        _CrustEdge("皮のふちのぼけ", Range(0.005, 0.5)) = 0.07
        _CrustRim("皮のふちに残る赤い熱の幅", Range(0.01, 1)) = 0.22
        _CrustHeat("皮そのものに残っている熱", Range(0, 1)) = 0.18

        [Header(Falling stream)]
        [Toggle(_FALL)] _Fall("落ちる流れとして描く", Float) = 0
        _FallCut("筋の切れやすさ（大きいほど下の方で細かく切れる）", Range(0, 1.5)) = 0.8

        [Enum(UnityEngine.Rendering.CullMode)] _Cull("描かない面（2 = 裏は描かない、0 = 両面を描く）", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _SwirlSize;
            float _PlateSize;
            float4 _StreakSize;
            float _FlowSpeed;
            float _FlowCycle;
            float _WaveHeight;
            float _HeatOffset;
            float _HeatVariation;
            float _Pulse;
            float _Brightness;
            half4 _GlowTint;
            half4 _CrustColor;
            float _CrustSize;
            float _CrustOffset;
            float _CrustEdge;
            float _CrustRim;
            float _CrustHeat;
            float _Fall;
            float _FallCut;
            float _Cull;
        CBUFFER_END

        TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
        TEXTURE2D(_CrustMap); SAMPLER(sampler_CrustMap);
        TEXTURE2D(_CrustNormal); SAMPLER(sampler_CrustNormal);

        // 模様の真ん中の値（絵の 0〜1 を、-0.5〜0.5 のむらに直す時に引く）
        static const float NOISE_MIDDLE = 0.5;

        // 頂点を動かす量（m）。流れに沿って進む大小 3 つの波を足して、表面をゆらす。
        // uv = 流れの上の位置、speed = 流れる速さの割合、amount = 波の高さの割合
        float WaveOffset(float2 uv, float speed, float amount)
        {
            float time = _Time.y;
            // 大きな波：流れと一緒に下流へ進む
            float wave = sin(uv.y * 2.7 - time * (1.1 + speed * 2.2) + uv.x * 1.3);
            // 中くらいの波：少しななめに進む
            wave += 0.6 * sin(uv.y * 5.9 - time * (1.7 + speed * 3.1) - uv.x * 4.1);
            // 小さな波：横にゆれる
            wave += 0.35 * sin(uv.x * 9.7 + time * 2.3 + uv.y * 3.3);
            return wave * amount * _WaveHeight;
        }

        // 落ちる流れの太さをゆらす量（m）。uv.y は落ち始めてからの時間なので、時間を引くと模様が流れと同じ速さで落ちる。
        float FallOffset(float2 uv, float amount)
        {
            float2 noiseUv = float2(uv.x / _StreakSize.x, (uv.y - _Time.y) / _StreakSize.y);
            float bulge = SAMPLE_TEXTURE2D_LOD(_NoiseMap, sampler_NoiseMap, noiseUv, 2).r - NOISE_MIDDLE;
            return bulge * amount * _WaveHeight;
        }

        // 熱さ（0〜1）を光の色に変える。本物の溶けた鉄と同じ順（暗い赤 → オレンジ → 黄色 → 白っぽい黄色）に明るくなる。
        float3 HeatToColor(float heat)
        {
            float h = saturate(heat);
            // 赤はすぐに明るくなり、緑（黄色み）は中ほどから、青（白っぽさ）はいちばん熱い所だけで増える
            float red = smoothstep(0.0, 0.5, h);
            float green = pow(saturate((h - 0.22) / 0.78), 1.6) * 0.82;
            float blue = pow(saturate((h - 0.62) / 0.38), 2.0) * 0.5;
            // 熱い所ほど、画面の白さをこえる明るさにする（まわりに光がにじむ）
            float strength = lerp(0.35, _Brightness, h * h);
            return float3(red, green, blue) * strength * _GlowTint.rgb;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _FALL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float2 heatSpeed : TEXCOORD1;
                float2 crustWave : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 state : TEXCOORD1;       // x = 熱さ、y = 速さ、z = 黒い皮の多さ、w = 霧の濃さ
                float3 positionWS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                float4 tangentWS : TEXCOORD4;
            };

            // 模様の絵から読んだ値のまとまり
            struct Pattern
            {
                float swirl;    // もやもや（0〜1）
                float plate;    // 割れ目までの距離（0 = 割れ目、1 = 皮の真ん中）
                float streak;   // 流れに沿った筋（0〜1）
            };

            // 1 か所ぶんの模様を読む（uv は流れの上の位置。m）
            Pattern SamplePattern(float2 uv)
            {
                Pattern pattern;
                float4 swirl = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv / _SwirlSize);
                pattern.swirl = swirl.r;
                // 皮の形は、もやもやで少しゆがめてから読む（同じ形がくり返して見えないように）
                float2 plateUv = uv / _PlateSize + (swirl.rg - NOISE_MIDDLE) * 0.06;
                float4 plate = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, plateUv);
                pattern.plate = plate.g + (plate.a - NOISE_MIDDLE) * 0.1;
                pattern.streak = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv / _StreakSize.xy).b;
                return pattern;
            }

            // 流れている模様を読む。場所ごとに速さが違うので、そのまま動かし続けると模様が伸びてしまう。
            // そこで、半周期ずらした 2 枚の模様を交互に出して、伸びきる前に入れかえる。速さが 0 の所では 2 枚が同じになり、皮は動かない。
            Pattern SampleFlow(float2 uv, float speed)
            {
                // 入れかえる時刻を場所ごとに少しずらす（全体が同時に脈打って見えないように）
                float shift = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv * 0.13).r;
                float phaseA = frac(_Time.y / _FlowCycle + shift);
                float phaseB = frac(phaseA + 0.5);
                float distance = speed * _FlowSpeed * _FlowCycle;
                Pattern a = SamplePattern(uv - float2(0, distance * (phaseA - 0.5)));
                Pattern b = SamplePattern(uv - float2(0, distance * (phaseB - 0.5)));
                // 入れかわる瞬間（0 と 1）の模様は、もう片方だけを見せて隠す
                float blend = abs(phaseA * 2 - 1);
                Pattern result;
                result.swirl = lerp(a.swirl, b.swirl, blend);
                result.plate = lerp(a.plate, b.plate, blend);
                result.streak = lerp(a.streak, b.streak, blend);
                return result;
            }

            // 黒い皮に当たる光（太陽・まわりの明るさ・近くのランプ）を計算する
            float3 LightCrust(float3 albedo, float3 positionWS, float3 normalWS)
            {
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(positionWS));
                float3 light = mainLight.color * (mainLight.shadowAttenuation * saturate(dot(normalWS, mainLight.direction)));
                light += SampleSH(normalWS);
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; i++)
                {
                    Light lamp = GetAdditionalLight(i, positionWS);
                    light += lamp.color * (lamp.distanceAttenuation * saturate(dot(normalWS, lamp.direction)));
                }
                #endif
                return albedo * light;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionOS = input.positionOS.xyz;
                #if defined(_FALL)
                positionOS += input.normalOS * FallOffset(input.uv, input.crustWave.y);
                #else
                positionOS += input.normalOS * WaveOffset(input.uv, input.heatSpeed.y, input.crustWave.y);
                #endif
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.state = float4(input.heatSpeed, input.crustWave.x, ComputeFogFactor(output.positionCS.z));
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w * GetOddNegativeScale());
                return output;
            }

            half4 Frag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float heat = input.state.x + _HeatOffset;
                float3 color;

                #if defined(_FALL)
                // 落ちる流れ：速さの違う太い筋と細い筋を重ねる
                float2 fallUv = float2(input.uv.x / _StreakSize.x, (input.uv.y - _Time.y) / _StreakSize.y);
                float wide = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, fallUv).b;
                float fine = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, fallUv * float2(2.3, 1.7) + float2(0.31, 0.17)).b;
                float streak = wide * 0.65 + fine * 0.35;
                // 筋の弱い所を切り抜く（下へ行くほど input.state.z が大きくなり、細かく切れる）
                clip(streak - input.state.z * _FallCut);
                // 切れ目に近い所は薄いので早く冷える（赤くなる）
                heat += (streak - NOISE_MIDDLE) * _HeatVariation * 2;
                color = HeatToColor(heat);
                #else
                Pattern pattern = SampleFlow(input.uv, input.state.y);

                // 熱さ ＝ 場所ごとの熱さ ＋ もやもやと筋のむら ＋ ゆっくりした明るさの変化
                heat += (pattern.swirl - NOISE_MIDDLE) * _HeatVariation;
                heat += (pattern.streak - NOISE_MIDDLE) * _HeatVariation * 0.6 * input.state.y;
                heat += sin(_Time.y * 1.3 + pattern.swirl * 9) * _Pulse;
                float3 melt = HeatToColor(heat);

                // 黒い皮：皮の多さに合わせて「割れ目からどれだけ離れたら皮になるか」を決める
                float amount = saturate(input.state.z + _CrustOffset);
                float border = lerp(1.25, 0.05, amount);
                float inside = pattern.plate + (pattern.swirl - NOISE_MIDDLE) * 0.35 - border;
                float crust = smoothstep(0, _CrustEdge, inside);

                // 皮のでこぼこ（絵）を面の向きに足してから、光を当てる
                float2 crustUv = input.uv / _CrustSize;
                float3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_CrustNormal, sampler_CrustNormal, crustUv));
                float3 bitangent = cross(input.normalWS, input.tangentWS.xyz) * input.tangentWS.w;
                float3 normalWS = normalize(normalTS.x * input.tangentWS.xyz + normalTS.y * bitangent + normalTS.z * input.normalWS);
                float3 albedo = SAMPLE_TEXTURE2D(_CrustMap, sampler_CrustMap, crustUv).rgb * _CrustColor.rgb;
                float3 crustColor = LightCrust(albedo, input.positionWS, isFront ? normalWS : -normalWS);

                // 皮のふちは割れ目の熱でまだ赤い。離れるほど暗くなる
                float rim = exp(-max(inside, 0) / _CrustRim);
                crustColor += HeatToColor(saturate(heat) * (rim * 0.62 + _CrustHeat * (0.4 + pattern.swirl)));

                color = lerp(melt, crustColor, crust);
                #endif

                color = MixFog(color, input.state.w);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // 奥行きだけを描くパス（奥行きの絵を使う設定にした時に、溶けた鉄が抜けないようにする）
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma shader_feature_local _FALL

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 heatSpeed : TEXCOORD1;
                float2 crustWave : TEXCOORD2;
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 uvCut : TEXCOORD0;       // xy = 流れの上の位置、z = 筋の切れやすさ
            };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                float3 positionOS = input.positionOS.xyz;
                // 見た目のパスと同じだけ頂点を動かす（ずれると、ちらつくため）
                #if defined(_FALL)
                positionOS += input.normalOS * FallOffset(input.uv, input.crustWave.y);
                #else
                positionOS += input.normalOS * WaveOffset(input.uv, input.heatSpeed.y, input.crustWave.y);
                #endif
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uvCut = float3(input.uv, input.crustWave.x);
                return output;
            }

            half DepthFrag(DepthVaryings input) : SV_Target
            {
                #if defined(_FALL)
                // 見た目のパスと同じ所を切り抜く
                float2 fallUv = float2(input.uvCut.x / _StreakSize.x, (input.uvCut.y - _Time.y) / _StreakSize.y);
                float wide = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, fallUv).b;
                float fine = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, fallUv * float2(2.3, 1.7) + float2(0.31, 0.17)).b;
                clip(wide * 0.65 + fine * 0.35 - input.uvCut.z * _FallCut);
                #endif
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
