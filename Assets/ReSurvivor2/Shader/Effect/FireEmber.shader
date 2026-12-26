// 火の粉。赤い光がにじむ丸い粒で、ちらつきながら冷めて消えていく
// 頂点ストリーム：Position, Color, UV, Center, SizeX, AgePercent, StableRandomXY
Shader "ReSurvivor2/Effect/FireEmber"
{
    Properties
    {
        _Intensity("Brightness", Range(0, 12)) = 6.5
        _CoolStart("Age at which the ember starts to cool", Range(0, 1)) = 0.6
        _Flicker("Flicker", Range(0, 1)) = 0.8
        _Halo("Soft red light around the ember", Range(0, 2)) = 0.5
        _MinPixels("Smallest width on the screen (pixels)", Range(0, 4)) = 2.2
        _FarBrightness("How bright an ember stays when it is thinner than that", Range(0, 1)) = 0.75
        _Cover("How much an ember hides what is behind it", Range(0, 1)) = 0.6
        _FogRate("How much fog dims the ember", Range(0, 1)) = 0.25
        _WrapSize("Repeats the embers around the camera in a square of this size (m, 0 = off)", Float) = 0
        _WrapForward("How far in front of the camera that square is (m)", Float) = 8
        _CameraFade("Fades out when closer to the camera than this (m)", Range(0.05, 3)) = 0.6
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WrapAroundCamera.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Intensity;
                half _CoolStart;
                half _Flicker;
                half _Halo;
                float _MinPixels;
                half _FarBrightness;
                half _Cover;
                half _FogRate;
                float _CameraFade;
                float _WrapSize;
                float _WrapForward;
            CBUFFER_END

            // 粒の光が消える所（粒の半径の何倍か）
            static const float GlowSize = 2.2;
            // 赤い光のにじみを描くために、粒の半径の何倍まで板を広げるか
            static const float HaloSize = 7.0;
            // 赤い光のにじみの、色と、外へ向かって暗くなる速さ
            static const half3 HaloColor = half3(1.0, 0.13, 0.02);
            static const half HaloFalloff = 0.11;

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 uvCenter : TEXCOORD0;   // xy = UV、zw = 中心の xy
                float4 centerData : TEXCOORD1; // x = 中心の z、y = 大きさ、z = 寿命の割合、w = 乱数１
                float random2 : TEXCOORD2;     // 乱数２
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 local : TEXCOORD0; // 粒の中の位置（1 = 粒の半径）
                half4 heat : TEXCOORD1;   // x = 熱、y = 明るさの倍率、z = 見える割合、w = フォグの残り
            };

            // 熱 → 光の色（暗い赤 → オレンジ → 黄色）
            half3 HeatColor(half heat)
            {
                half3 color = lerp(half3(0.42, 0.03, 0.006), half3(1.0, 0.27, 0.035), smoothstep(0.12, 0.55, heat));
                color = lerp(color, half3(1.0, 0.60, 0.20), smoothstep(0.55, 1.05, heat));
                return color * (heat * heat);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float2 corner = input.uvCenter.xy * 2 - 1;
                float3 centerWS = TransformObjectToWorld(float3(input.uvCenter.zw, input.centerData.x));
                float size = input.centerData.y;
                half age = input.centerData.z;
                float2 random = float2(input.centerData.w, input.random2);
                half edgeFade = 1;

                if (0 < _WrapSize)
                {
                    centerWS = WrapAroundCamera(centerWS, _WrapSize, _WrapForward, edgeFade);
                }

                float3 positionVS = TransformWorldToView(centerWS);
                float depth = max(-positionVS.z, 0.01);

                // 粒ごとに熱さが違い、ちらつきながら冷めていく
                float time = _Time.y;
                half flicker = 0.5 + 0.5 * sin(time * lerp(7, 19, random.x) + random.y * 40) * sin(time * lerp(3, 11, random.y) + random.x * 55);
                half cooling = 1 - smoothstep(_CoolStart, 1.0, age);
                half heat = lerp(0.55, 1.1, random.y) * cooling * (1 - _Flicker * flicker * 0.6);

                // 遠くでも消えないように、画面での太さに下限を付ける。その分、暗くする
                float pixel = 2 * depth / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                float radius = size * 0.5 * lerp(0.65, 1.0, random.x);
                float grow = max(1, _MinPixels * 0.5 * pixel / radius);
                half bright = pow(1 / grow, 1 - _FarBrightness);
                positionVS.xy += corner * (radius * grow * HaloSize);

                output.local = corner * HaloSize;
                output.positionCS = TransformWViewToHClip(positionVS);
                half fog = ComputeFogIntensity(ComputeFogFactor(output.positionCS.z));
                half nearFade = saturate(depth / _CameraFade * 2 - 1);
                output.heat = half4(heat, bright, input.color.a * nearFade * edgeFade, lerp(1, fog, _FogRate));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half heat = input.heat.x;
                half visible = input.heat.y * input.heat.z * input.heat.w;

                // 少しだけ縦に長い、丸い粒
                float2 fromCenter = abs(input.local);
                half shape = saturate(exp(-(fromCenter.x * fromCenter.x + fromCenter.y * fromCenter.y * fromCenter.y) * 1.6) - 0.0007);
                shape *= saturate((GlowSize - fromCenter.x) * 2);
                half light = shape * visible;
                half3 color = HeatColor(heat) * (_Intensity * light);

                // 粒のまわりに、広くて弱い赤い光をにじませる（後ろは隠さない）
                half halo = exp(-dot(input.local, input.local) * HaloFalloff) * saturate(HaloSize - length(input.local));
                color += HaloColor * (halo * _Halo * heat * visible);

                return half4(color, saturate(light * heat) * _Cover);
            }
            ENDHLSL
        }
    }
}
