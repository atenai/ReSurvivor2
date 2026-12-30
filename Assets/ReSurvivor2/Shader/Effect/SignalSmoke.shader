// 色つきの煙。煙のかたまりを 6 方向（右・上・奥・左・下・手前）から照らした明るさを焼いたテクスチャを使い、太陽の向きに合わせて陰影が変わる。
Shader "ReSurvivor2/Effect/SignalSmoke"
{
    Properties
    {
        [NoScaleOffset] _SmokeMapA("Light from right / top / back, density", 2D) = "white" {}
        [NoScaleOffset] _SmokeMapB("Light from left / bottom / front", 2D) = "white" {}
        _SmokeColor("Colour of the smoke (driven by SignalSmoke)", Color) = (0.85, 0.12, 0.08, 1)
        _AmbientRate("Strength of the light from the sky", Float) = 1
        _ShadeSaturation("How much deeper the colour gets in the shade", Range(0, 1)) = 0.35
        _BackSoftness("How evenly the light from behind spreads through the smoke", Range(0, 1)) = 0.7
        _FogRate("How much the stage fog hides the smoke (0 = never)", Range(0, 1)) = 0.45
        _CameraFadeDistance("Closer than this the smoke thins out (m)", Float) = 3
        _GroundHeight("Height of the ground (driven by SignalSmoke)", Float) = -1000
        _GroundFadeHeight("The smoke thins out this close to the ground (m)", Float) = 0.7
        _GlowPosition("Position of the burning tip (driven by SignalSmoke)", Vector) = (0, 0, 0, 0)
        [HDR] _GlowColor("Colour of the light from the tip (driven by SignalSmoke)", Color) = (0, 0, 0, 1)
        _GlowDistance("Distance at which the light from the tip halves (m)", Float) = 2.5
        _GlowShade("How much the light from the tip shades the smoke (0 = evenly lit, 1 = only the side facing the tip)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Smoke"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_SmokeMapA);
            SAMPLER(sampler_SmokeMapA);
            TEXTURE2D(_SmokeMapB);
            SAMPLER(sampler_SmokeMapB);

            CBUFFER_START(UnityPerMaterial)
                half4 _SmokeColor;
                half4 _GlowColor;
                float4 _GlowPosition;
                float _GlowDistance;
                float _GroundHeight;
                float _GroundFadeHeight;
                float _CameraFadeDistance;
                half _AmbientRate;
                half _ShadeSaturation;
                half _FogRate;
                half _BackSoftness;
                half _GlowShade;
            CBUFFER_END

            // パーティクルの頂点データ：位置、色、UV（今のコマ xy・次のコマ zw）、コマの混ぜ具合
            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                float blend : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 blendAndFog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.color = input.color;
                output.uv = input.uv;
                output.blendAndFog = float2(input.blend, ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half4 SampleSmoke(TEXTURE2D_PARAM(map, mapSampler), Varyings input)
            {
                return lerp(SAMPLE_TEXTURE2D(map, mapSampler, input.uv.xy), SAMPLE_TEXTURE2D(map, mapSampler, input.uv.zw), input.blendAndFog.x);
            }

            // 後ろから照らされた時の、煙全体の平均の明るさ
            static const half BackLightLevel = 0.42;

            // その向きから来る光で、煙がどれだけ明るく見えるか（6 方向のうち、光の向きに合う 3 面を混ぜる）
            half SampleLight(float3 directionWS, float3 right, float3 up, float3 toCamera, half4 mapA, half4 mapB)
            {
                float3 direction = float3(dot(directionWS, right), dot(directionWS, up), dot(directionWS, toCamera));
                half3 weight = direction * direction / max(dot(direction, direction), 0.0001);
                // 後ろからの光は、重なった煙の中で広がる。粒ごとの縁だけが光らないように、平均の明るさに近づける
                half back = lerp(mapA.b, BackLightLevel, _BackSoftness);
                half3 lit = half3(direction.x < 0 ? mapB.r : mapA.r, direction.y < 0 ? mapB.g : mapA.g, direction.z < 0 ? back : mapB.b);
                return dot(lit, weight);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 mapA = SampleSmoke(TEXTURE2D_ARGS(_SmokeMapA, sampler_SmokeMapA), input);
                half4 mapB = SampleSmoke(TEXTURE2D_ARGS(_SmokeMapB, sampler_SmokeMapB), input);

                // 板の右・上の向きを、画面上の UV の変わり方から求める（板が回転していても光の向きが合う）
                float3 dpx = ddx(input.positionWS);
                float3 dpy = ddy(input.positionWS);
                float2 dux = ddx(input.uv.xy);
                float2 duy = ddy(input.uv.xy);
                float side = dux.x * duy.y - duy.x * dux.y < 0 ? -1 : 1;
                float3 right = normalize((dpx * duy.y - dpy * dux.y) * side);
                float3 up = normalize((dpy * dux.x - dpx * duy.x) * side);
                float3 toCamera = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // 太陽と、空・地面からの光
                Light mainLight = GetMainLight();
                float3 sky = float3(0, 1, 0);
                half sun = SampleLight(mainLight.direction, right, up, toCamera, mapA, mapB);
                half3 ambient = SampleSH(sky) * SampleLight(sky, right, up, toCamera, mapA, mapB) * 0.65;
                ambient += SampleSH(-sky) * SampleLight(-sky, right, up, toCamera, mapA, mapB) * 0.35;

                // 煙の中で何度も跳ね返った光ほど、色が濃くなる
                half3 deep = _SmokeColor.rgb * lerp(half3(1, 1, 1), _SmokeColor.rgb, _ShadeSaturation);
                half3 albedo = lerp(deep, _SmokeColor.rgb, smoothstep(0.25, 0.85, sun)) * input.color.rgb;

                // 先端の火からの光
                float3 toGlow = (input.positionWS - _GlowPosition.xyz) / _GlowDistance;
                half3 glow = _GlowColor.rgb / (1 + dot(toGlow, toGlow) * dot(toGlow, toGlow));
                // 火の方を向いた面を明るく、裏側を暗くして、煙のでこぼこを見せる。平均の明るさが変わらないように、平均で割っておく
                half glowSide = SampleLight(-toGlow, right, up, toCamera, mapA, mapB) / BackLightLevel;
                glow *= lerp(1, glowSide, _GlowShade);

                half3 color = albedo * (mainLight.color * sun + ambient * _AmbientRate + glow);
                color = lerp(color, MixFog(color, input.blendAndFog.y), _FogRate);

                half alpha = mapA.a * input.color.a * _SmokeColor.a;
                alpha *= saturate(distance(input.positionWS, GetCameraPositionWS()) / _CameraFadeDistance - 0.25);
                alpha *= saturate((input.positionWS.y - _GroundHeight) / _GroundFadeHeight);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
