// レンズに付いたほこりが、強い光を受けて浮かび上がる見た目（加算）。Battlefield 3 の発煙筒のレンズフレアを参考にした。
// ほこりの粒は画面に固定されていて動かない。光に近い所の粒だけが明るくなるので、光が動くと、違う粒が順に光る。
// 使い方：光の位置に置いた四角い板（Quad）に付けるだけ。板の大きさと向きは使わず、いつも画面に向けて光のまわりに描く。
Shader "ReSurvivor2/Effect/LensDust"
{
    Properties
    {
        [NoScaleOffset] _DustMap("Dust on the lens (covers the whole screen)", 2D) = "black" {}
        [HDR] _DustColor("Colour of the dust next to the light", Color) = (0.8, 0.32, 0.36, 1)
        [HDR] _HazeColor("Colour of the soft haze round the light", Color) = (0.2, 0.024, 0.022, 1)
        _Radius("How far the light reaches on the lens (1 = height of the screen)", Float) = 1
        _Falloff("How fast it gets darker away from the light", Float) = 1.25
        _Intensity("Intensity (driven by the script)", Float) = 1
        _SourceRadius("Radius of the light source, used to find out how much of it is hidden (m)", Float) = 0.08
        _SourceOffset("Things this close to the light do not hide it (m)", Float) = 0.25
        _FadeEndDistance("Farther than this nothing is drawn (m)", Float) = 60
        _FarSizeRate("Size at that distance (1 = same as next to the camera)", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+900" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "LensDust"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_DustMap);
            SAMPLER(sampler_DustMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _DustColor;
                half4 _HazeColor;
                float _Radius;
                float _Falloff;
                float _Intensity;
                float _SourceRadius;
                float _SourceOffset;
                float _FadeEndDistance;
                float _FarSizeRate;
            CBUFFER_END

            // 光が隠れているかを調べる点の数
            static const int ProbeCount = 12;
            // 点をうずまき状に並べるための角度（ラジアン）
            static const float ProbeAngle = 2.39996;
            // 光が画面の端からこの割合に入ると、だんだん消える
            static const float ScreenEdgeRate = 0.06;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                // xy = 光からの位置（端が 1）、z = 明るさ
                float3 offsetAndPower : TEXCOORD0;
            };

            // 光のうち、壁や人に隠れずに見えている割合（0〜1）
            float GetVisibleRate(float2 sourceNDC, float sourceDepth)
            {
                // 画面上での光の半径。UNITY_MATRIX_P._m11 は、画面の縦の半分に入る広さを表す（画面が上下逆の時は負になる）
                float radius = _SourceRadius * abs(UNITY_MATRIX_P._m11) / sourceDepth;
                float aspect = _ScaledScreenParams.y / _ScaledScreenParams.x;
                float visibleCount = 0;

                for (int i = 0; i < ProbeCount; i++)
                {
                    float2 direction;
                    sincos(i * ProbeAngle, direction.y, direction.x);
                    float2 probeNDC = sourceNDC + direction * float2(aspect, 1) * (radius * sqrt((i + 0.5) / ProbeCount));
                    float2 probeUV = saturate(float2(probeNDC.x, probeNDC.y * _ProjectionParams.x) * 0.5 + 0.5);
                    float sceneDepth = LinearEyeDepth(LoadSceneDepth(uint2(probeUV * (_ScaledScreenParams.xy - 1))), _ZBufferParams);
                    visibleCount += sourceDepth - _SourceOffset < sceneDepth ? 1 : 0;
                }

                return visibleCount / ProbeCount;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 sourceCS = TransformWorldToHClip(TransformObjectToWorld(float3(0, 0, 0)));
                float sourceDepth = max(sourceCS.w, 0.01);
                float2 sourceNDC = sourceCS.xy / sourceDepth;

                // 光がカメラの後ろにある時は 0、画面の端に近づくと 0 に近づく
                float power = sourceCS.w < _ProjectionParams.y ? 0 : _Intensity;
                power *= saturate((1 - max(abs(sourceNDC.x), abs(sourceNDC.y))) / ScreenEdgeRate);

                float distanceRate = saturate(sourceDepth / _FadeEndDistance);
                power *= 1 - distanceRate * distanceRate;

                if (0 < power)
                {
                    power *= GetVisibleRate(sourceNDC, sourceDepth);
                }

                // 板を、光を中心にした画面上の四角に広げる。見えない時は大きさを 0 にして、何も描かない
                float2 corner = sign(input.positionOS.xy);
                float size = 0 < power ? _Radius * lerp(1, _FarSizeRate, distanceRate) * 2 : 0;
                float2 cornerNDC = sourceNDC + corner * size * float2(_ScaledScreenParams.y / _ScaledScreenParams.x, 1);
                output.positionCS = float4(cornerNDC, UNITY_NEAR_CLIP_VALUE * 0.5, 1);
                output.offsetAndPower = float3(corner, power);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 光に近いほど 1、_Radius だけ離れると 0
                half light = pow(saturate(1 - length(input.offsetAndPower.xy)), _Falloff);
                half dust = SAMPLE_TEXTURE2D(_DustMap, sampler_DustMap, input.positionCS.xy / _ScaledScreenParams.xy).r;
                half3 color = _DustColor.rgb * (dust * light) + _HazeColor.rgb * (light * light);
                return half4(color * input.offsetAndPower.z, 0);
            }
            ENDHLSL
        }
    }
}
