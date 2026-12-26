// 灰。自分では光らず、太陽・空・近くの明かりに照らされて見える。大きい粒は、ひらひら揺れる薄い灰。小さい粒は、細かい灰の点。
// 頂点ストリーム：Position, Color, UV, Center, SizeX, AgePercent, StableRandomXY, Velocity
Shader "ReSurvivor2/Effect/FlyingAsh"
{
    Properties
    {
        [NoScaleOffset] _FlakeMap("Ash flakes 4x4 (R = tone, G = shape, B = burnt white)", 2D) = "white" {}
        [Toggle] _Flake("1 = fluttering flake, 0 = fine ash", Float) = 0
        _AshColor("Pale ash", Color) = (0.62, 0.61, 0.59, 1)
        _CharColor("Charred flake", Color) = (0.075, 0.07, 0.068, 1)
        _CharRate("How many flakes are charred", Range(0, 1)) = 0.22
        _Brightness("Brightness", Range(0, 4)) = 1.3
        _Translucency("Light that passes through a flake", Range(0, 1)) = 0.45
        _ShadeLight("How much sunlight still reaches an ash in the shade", Range(0, 1)) = 0.25
        _Sway("Side to side sway while falling (m)", Range(0, 0.5)) = 0.12
        _ShutterTime("Streak length = speed x this (seconds)", Range(0, 0.1)) = 0.012
        _MinPixels("Smallest width on the screen (pixels)", Range(0, 4)) = 2
        _FarCover("How solid an ash stays when it is thinner than that", Range(0, 1)) = 0.75
        _WrapSize("Repeats the ash around the camera in a square of this size (m, 0 = off)", Float) = 0
        _WrapForward("How far in front of the camera that square is (m)", Float) = 8
        _NearBlur("Flakes closer than this look out of focus (m, 0 = off)", Range(0, 6)) = 0
        _CameraFade("Fades out when closer to the camera than this (m)", Range(0.05, 3)) = 0.7
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+12" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Ash"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "WrapAroundCamera.hlsl"

            TEXTURE2D(_FlakeMap);
            SAMPLER(sampler_FlakeMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _AshColor;
                half4 _CharColor;
                float _Flake;
                half _CharRate;
                half _Brightness;
                half _Translucency;
                half _ShadeLight;
                float _Sway;
                float _ShutterTime;
                float _MinPixels;
                half _FarCover;
                float _NearBlur;
                float _CameraFade;
                float _WrapSize;
                float _WrapForward;
            CBUFFER_END

            // 灰の絵の、縦横のコマ数
            static const float FlakeTiles = 4.0;
            // 灰の絵は、コマいっぱいには描かれていないので、その分だけ板を大きくする
            static const float FlakeScale = 1.6;
            // ひらひら揺れる灰の割合（残りは、くるくる回る）
            static const float RockRate = 0.65;
            // ひらひら揺れる時に、水平から傾く角度（ラジアン）
            static const float RockAngle = 1.15;
            // 薄い灰の反り（1 に近いほど、丸まって見える）
            static const half FlakeCurl = 0.55;
            // 細かい灰の点の、縁のぼけ方
            static const half FineEdge = 0.35;
            // 近くの明かりで明るくなる上限（炎のすぐ横でも、灰が火の粉のように光らないようにする）
            static const half AroundLimit = 0.55;
            // カメラのすぐ前の灰を、どれだけ粗い絵で読んでぼかすか（ミップの段数）
            static const half BlurMip = 5.0;
            // ぼけた灰の、薄くなる割合（光が広がる分、向こう側が透ける）
            static const half BlurThin = 0.4;
            // 白い灰の、濃さのむら（0 = 全部同じ白さ、1 = 燃えかすの黒まで混ざる）
            static const half ToneVariation = 0.5;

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
                float4 local : TEXCOORD0;    // 薄い灰：xy = 絵の UV、zw = 板の中の位置。細かい灰：xy = 粒の中の位置（半径が 1）、z = 線の長さの半分
                half4 normalAndCover : TEXCOORD1; // xyz = 面の向き、w = 見える割合
                half4 curlAndChar : TEXCOORD2;    // xyz = 反りの向き、w = 濃さ（0 = 白い灰、1 = 黒い燃えかす）
                half4 sunAndBlur : TEXCOORD3; // xyz = 太陽の光（影の中では弱い）、w = ぼけ（0 = くっきり、1 = 一番ぼける）
                half4 aroundAndFog : TEXCOORD4;   // xyz = 近くの明かり、w = フォグ
            };

            // 軸のまわりに回す
            float3 Rotate(float3 v, float3 axis, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return v * c + cross(axis, v) * s + axis * (dot(axis, v) * (1 - c));
            }

            // その場所に届く太陽の光（影の中でも、明るい壁や煙から回り込む光を、少し残す）
            half3 SunLight(float3 positionWS)
            {
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    Light light = GetMainLight(TransformWorldToShadowCoord(positionWS));
                    half shadow = lerp(light.shadowAttenuation, 1, GetMainLightShadowFade(positionWS));
                    return light.color * lerp(_ShadeLight, 1, shadow);
                #else
                    return GetMainLight().color;
                #endif
            }

            // その場所に届く、近くの明かり（火や電灯）の光
            half3 AroundLight(float3 positionWS)
            {
                half3 around = 0;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    int count = GetAdditionalLightsCount();
                    for (int i = 0; i < count; i++)
                    {
                        Light light = GetAdditionalLight(i, positionWS);
                        around += light.color * light.distanceAttenuation;
                    }
                #endif
                half strongest = max(max(around.r, around.g), around.b);
                return around * (AroundLimit * rcp(AroundLimit + strongest));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float2 corner = input.uvCenter.xy * 2 - 1;
                float3 centerWS = TransformObjectToWorld(float3(input.uvCenter.zw, input.centerData.x));
                float size = input.centerData.y;
                float2 random = float2(input.centerData.w, input.randomSpeed.x);
                float time = _Time.y;
                float3 positionWS;
                half cover = 1;
                half edgeFade = 1;

                if (0 < _WrapSize)
                {
                    centerWS = WrapAroundCamera(centerWS, _WrapSize, _WrapForward, edgeFade);
                }

                if (0.5 < _Flake)
                {
                    float3 side;
                    float3 up;
                    float turn = random.y * 6.28 + time * lerp(-0.8, 0.8, random.x);
                    float3 slide = float3(cos(turn), 0, sin(turn));

                    if (random.x < RockRate)
                    {
                        // 木の葉のように、左右に滑りながら落ちる（滑る向きに合わせて傾く）
                        float phase = time * lerp(1.6, 3.4, random.y) + random.x * 80;
                        float3 across = float3(-slide.z, 0, slide.x);
                        side = Rotate(slide, across, RockAngle * cos(phase));
                        up = across;
                        centerWS += slide * (_Sway * sin(phase)) + float3(0, _Sway * 0.35 * cos(phase * 2), 0);
                    }
                    else
                    {
                        // ばらばらの軸で、くるくる回る
                        float3 axis = normalize(float3(random.y * 2 - 1, 0.3, frac(random.x * 7.31) * 2 - 1) + 0.001);
                        float angle = time * lerp(2.0, 6.5, random.y) + random.x * 50;
                        side = Rotate(float3(1, 0, 0), axis, angle);
                        up = Rotate(float3(0, 0, 1), axis, angle);
                    }

                    // 遠くでも、ちらちら見えるように、画面での大きさに下限を付ける
                    float flakeDepth = max(-TransformWorldToView(centerWS).z, 0.01);
                    float flakePixel = 2 * flakeDepth / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                    float flakeGrow = max(1, _MinPixels * 1.5 * flakePixel / size);
                    cover = pow(1 / flakeGrow, 1 - _FarCover);
                    positionWS = centerWS + (side * corner.x + up * corner.y) * (size * flakeGrow * 0.5 * FlakeScale);

                    float tile = floor(frac(random.x * 13.7) * FlakeTiles * FlakeTiles * 0.999);
                    float2 tileIndex = float2(fmod(tile, FlakeTiles), floor(tile / FlakeTiles));
                    output.local = float4((input.uvCenter.xy + tileIndex) / FlakeTiles, corner);
                    output.normalAndCover.xyz = normalize(cross(up, side));
                    output.curlAndChar = half4(side * (FlakeCurl * (random.y < 0.5 ? -1 : 1)), frac(random.y * 17.3) < _CharRate ? 1 : ToneVariation * frac(random.x * 29.7));
                }
                else
                {
                    // 細かい灰：遠くでも消えないように、画面での太さに下限を付ける。その分、薄くする
                    float3 centerVS = TransformWorldToView(centerWS);
                    float pixel = 2 * max(-centerVS.z, 0.01) / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                    float radius = size * 0.5;
                    float grow = max(1, _MinPixels * 0.5 * pixel / radius);
                    radius *= grow;
                    cover = pow(1 / grow, 1 - _FarCover);

                    // シャッターが開いている間に動いた分だけ、線に伸びる
                    float2 streak = mul((float3x3)UNITY_MATRIX_V, input.randomSpeed.yzw).xy * (_ShutterTime * 0.5);
                    float streakLength = length(streak);
                    float2 direction = 0.0001 < streakLength ? streak / streakLength : float2(0, 1);
                    float2 local = float2(corner.y * (streakLength + radius), corner.x * radius);
                    centerVS.xy += direction * local.x + float2(-direction.y, direction.x) * local.y;
                    positionWS = mul(UNITY_MATRIX_I_V, float4(centerVS, 1)).xyz;
                    cover *= rcp(1 + streakLength / radius);
                    output.local = float4(local / radius, streakLength / radius, 0);
                    output.normalAndCover.xyz = normalize(GetCameraPositionWS() - centerWS);
                    output.curlAndChar = half4(0, 0, 0, random.y < _CharRate ? 1 : 0);
                }

                output.positionCS = TransformWorldToHClip(positionWS);
                half nearFade = saturate(distance(centerWS, GetCameraPositionWS()) / _CameraFade * 2 - 1);
                output.normalAndCover.w = cover * input.color.a * nearFade * edgeFade;
                half blur = 0 < _NearBlur ? saturate(1 - distance(centerWS, GetCameraPositionWS()) / _NearBlur) : 0;
                output.sunAndBlur = half4(SunLight(centerWS), blur);
                output.aroundAndFog = half4(AroundLight(centerWS), ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half cover = input.normalAndCover.w;
                half3 normal = input.normalAndCover.xyz;
                half3 toSun = GetMainLight().direction;
                half3 albedo;
                half sun;

                if (0.5 < _Flake)
                {
                    half blur = input.sunAndBlur.w;
                    half3 flake = SAMPLE_TEXTURE2D_BIAS(_FlakeMap, sampler_FlakeMap, input.local.xy, blur * BlurMip).rgb;
                    cover *= flake.g * (1 - blur * BlurThin);

                    if (0 < blur)
                    {
                        // 粗い絵では隣のコマがにじんでくるので、板の端に向かって消す
                        cover *= saturate((1 - max(abs(input.local.z), abs(input.local.w))) * 4);
                    }

                    half3 pale = _AshColor.rgb * (0.35 + 0.75 * flake.r);
                    half3 charred = lerp(_CharColor.rgb, _AshColor.rgb, flake.b * 0.65);
                    albedo = lerp(pale, charred, input.curlAndChar.w);

                    // 薄いので、裏から照らされても、光が少し通り抜けて明るく見える
                    normal = normalize(normal + input.curlAndChar.xyz * input.local.z);
                    half3 toCamera = half3(UNITY_MATRIX_V._m20, UNITY_MATRIX_V._m21, UNITY_MATRIX_V._m22);
                    normal = dot(normal, toCamera) < 0 ? -normal : normal;
                    half facing = dot(normal, toSun);
                    sun = saturate(facing) + saturate(-facing) * _Translucency * (1 - input.curlAndChar.w * 0.7);
                }
                else
                {
                    float2 nearest = float2(max(abs(input.local.x) - input.local.z, 0), input.local.y);
                    cover *= saturate((1 - length(nearest)) / FineEdge);
                    albedo = lerp(_AshColor.rgb * 0.9, _CharColor.rgb * 2, input.curlAndChar.w);
                    sun = lerp(_Translucency, 0.8, saturate(dot(normal, toSun) * 0.5 + 0.5));
                }

                half3 light = input.sunAndBlur.xyz * sun + max(SampleSH(normal), 0) + input.aroundAndFog.xyz;
                half3 color = MixFog(albedo * light * _Brightness, input.aroundAndFog.w);
                return half4(color * cover, cover);
            }
            ENDHLSL
        }
    }
}
