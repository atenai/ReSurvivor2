// 夜の灯り：街灯・投光器・炎のまわりを、そこだけ明るくする（もともと夜のステージ 11・16・18・21 で使う）。
// ・Unity のライトは、1 つの物（広い地面など）に 8 個までしか届かない（URPAsset_my で 4 個から増やした数）。このシェーダーは「画面にもう描かれた絵」を
//   明るくするので、灯りがいくつあっても、地面・壁・人のすべてに光が届く。影は作らない。
// ・灯り 1 つ＝立方体 1 つ（Unity の Cube）。立方体の中心が灯りの場所、大きさの半分が光の届く距離（m）になる。
// ・立方体の下向き（-Y）が、光の向き。広がりを 180 度にすると、炎のように全方向を照らす。
Shader "ReSurvivor2/NightLight"
{
    Properties
    {
        [Header(Light)]
        [HDR] _Color("灯りの色", Color) = (1, 0.62, 0.3, 1)
        _Strength("照らす強さ", Range(0, 40)) = 10
        _ConeAngle("光の広がり（度）：明るい所, 光の終わり", Vector) = (50, 74, 0, 0)
        _Wrap("光の回り込み（大きいほど、光の当たらない面も少し明るい）", Range(0, 1)) = 0.3
        _MaxBrightness("いちばん明るくしてよい明るさ（白く飛ぶのを防ぐ）", Range(0.1, 3)) = 0.85
        _Gloss("ぬれた地面のような照り返しの強さ", Range(0, 8)) = 1.5
        _GlossSharpness("照り返しの鋭さ", Range(2, 200)) = 24

        [Header(Haze)]
        _HazeStrength("霧の中に見える光の筋の強さ", Range(0, 2)) = 0.25
        _HazeSize("光の筋の長さ（光の届く距離を 1 とする）", Range(0.05, 1)) = 0.6
        _CoreStrength("電球のまわりのにじみの強さ", Range(0, 2)) = 0.35

        [Header(Flicker)]
        _Flicker("ちらつきの強さ（0 = ちらつかない）", Range(0, 1)) = 0
        _FlickerSpeed("ちらつきの速さ", Float) = 6
    }

    SubShader
    {
        // 地面・壁・人を描いたあと、炎や煙を描く前に重ねる
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "IgnoreProjector" = "True" "DisableBatching" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

        // マテリアルの値（意味は上の Properties と同じ）
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Strength;
            float4 _ConeAngle;
            float _Wrap;
            float _MaxBrightness;
            float _Gloss;
            float _GlossSharpness;
            float _HazeStrength;
            float _HazeSize;
            float _CoreStrength;
            float _Flicker;
            float _FlickerSpeed;
        CBUFFER_END

        // 光の広がりがこの角度（度）より広いときは、全方向の灯りとして扱う
        static const float ALL_AROUND_ANGLE = 170.0;
        // 夜の光の色を求めるとき、月の光を数える割合（面の向きや影で平均して半分ほど届く）
        static const half MOON_SHARE = 0.5;
        // 下向きの灯りで、立方体の上側をここまで切りつめる（灯りより上には光が届かないので、描く面積を減らす）
        static const float TOP_CUT = 0.04;
        // 霧でこの割合より見えにくくなった灯りは、もう見えないので描かない（軽くするため）
        static const float FOG_HIDE = 0.12;
        // 光の筋は、この距離（m）から薄くし始めて、次の距離で消す。遠くではレンズフレアだけが見える
        static const float HAZE_FADE_START = 45.0;
        static const float HAZE_FADE_END = 65.0;
        // 光の筋の中心をぼかす大きさ（m）。小さいと、灯りの場所に小さな光の玉が見えてしまう
        static const float HAZE_SOFTNESS = 0.35;

        // 頂点から受け取る値
        struct Attributes
        {
            float3 positionOS : POSITION;    // 立方体の角（-0.5〜0.5）
        };

        // 頂点の計算から、点の計算へ渡す値
        struct Varyings
        {
            float4 positionCS : SV_POSITION;                 // 画面の上の場所
            float3 positionWS : TEXCOORD0;                   // ステージの中の場所
            nointerpolation float4 lamp : TEXCOORD1;         // 灯りの場所 x, y, z と、光の届く距離
            nointerpolation float4 direction : TEXCOORD2;    // 光の向き x, y, z と、今の明るさ（ちらつき込み）
        };

        // 0〜1 の間を、急に飛ばずに動く乱数
        float SmoothNoise(float x)
        {
            float cell = floor(x);
            float t = frac(x);
            t = t * t * (3.0 - 2.0 * t);
            float a = frac(sin(cell * 12.9898) * 43758.5453);
            float b = frac(sin((cell + 1.0) * 12.9898) * 43758.5453);
            return lerp(a, b, t);
        }

        // 立方体の角の場所と、灯りの値を決める。boxScale = 立方体を縮める割合（1 = そのまま）
        Varyings MakeVaryings(Attributes input, float boxScale)
        {
            Varyings output;
            // 1. 灯りの場所・向き・届く距離を、物の Transform から読む
            float3 lampPosition = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
            float3 upAxis = float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21);
            float range = 0.5 * length(upAxis);

            // 2. 下向きの灯りは、立方体の上側を切りつめる
            float3 positionOS = input.positionOS * boxScale;
            float topLimit = ALL_AROUND_ANGLE < _ConeAngle.y ? 0.5 : TOP_CUT;
            positionOS.y = min(positionOS.y, topLimit);

            // 3. ちらつき。灯りの場所を種にして、となりの灯りとそろわないようにする
            float seed = dot(lampPosition, float3(3.1, 1.7, 5.3));
            float flicker = 1.0 - _Flicker * SmoothNoise(_Time.y * _FlickerSpeed + seed);

            output.positionWS = TransformObjectToWorld(positionOS);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.lamp = float4(lampPosition, range);
            output.direction = float4(-normalize(upAxis), flicker);
            return output;
        }

        // 灯りから見た向きが、光の広がりの中なら 1、外なら 0（境目はなめらか）
        float ConeAmount(float3 fromLamp, float3 lampDirection)
        {
            if (ALL_AROUND_ANGLE < _ConeAngle.y)
            {
                return 1.0;
            }
            float cosAngle = dot(fromLamp, lampDirection);
            return smoothstep(cos(radians(_ConeAngle.y)), cos(radians(_ConeAngle.x)), cosAngle);
        }

        // 画面の絵は、もう夜の青い光で青く染まっている。その染まりを打ち消して、灯りの色がそのまま見えるようにする倍率
        half3 NightTintUndo()
        {
            half3 nightLight = max(unity_AmbientSky.rgb + _MainLightColor.rgb * MOON_SHARE, 0.05);
            return dot(nightLight, half3(0.333, 0.333, 0.333)) / nightLight;
        }

        // カメラから画面の 1 点へ向かう線。長さは「奥行き 1 m あたり」なので、奥行きをかけると物の場所になる
        float3 ViewRay(Varyings input)
        {
            return (input.positionWS - _WorldSpaceCameraPos) / input.positionCS.w;
        }

        // 画面の 1 点に、もう描かれている物までの奥行き（m）
        float SceneEyeDepth(float2 pixel)
        {
            return LinearEyeDepth(LoadSceneDepth(uint2(pixel)), _ZBufferParams);
        }

        // 2 つのとなりの点のうち、奥行きが近い方（同じ物の上にある方）との、場所の差を求める。
        // 物のふちで別の物の点を使わないので、ふちの光がカクカクしない
        float3 SurfaceStep(float3 ray, float3 rayStep, float depth, float depthBefore, float depthAfter)
        {
            float3 fromBefore = ray * depth - (ray - rayStep) * depthBefore;
            float3 toAfter = (ray + rayStep) * depthAfter - ray * depth;
            return abs(depthAfter - depth) < abs(depth - depthBefore) ? toAfter : fromBefore;
        }
        ENDHLSL

        // 1 回目：物の表面を照らす。もう描かれた色に「1 + 光の強さ」をかけるので、物の模様や色がそのまま残る
        Pass
        {
            Name "Surface"
            Tags { "LightMode" = "SRPDefaultUnlit" }    // こちらが先に描かれる
            ZWrite Off
            ZTest GEqual             // 立方体の奥の面より手前に物がある所だけ描く（空や遠くは描かない）
            Cull Front               // カメラが立方体の中に入っても消えないように、奥の面を描く
            Blend DstColor One       // 結果 = もとの色 × 光 + もとの色

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertSurface
            #pragma fragment FragSurface
            #pragma multi_compile_fog    // ステージの霧の種類に合わせる

            // 立方体をそのままの大きさで置く
            Varyings VertSurface(Attributes input)
            {
                Varyings output = MakeVaryings(input, 1.0);
                // 光の届く所のうち、カメラにいちばん近い点でも霧で見えないときは、箱を 1 点につぶして描かない
                float distanceToCamera = max(distance(output.lamp.xyz, _WorldSpaceCameraPos) - output.lamp.w, 0.0);
                float3 nearestPoint = _WorldSpaceCameraPos - UNITY_MATRIX_V[2].xyz * distanceToCamera;
                float fog = ComputeFogIntensity(ComputeFogFactor(TransformWorldToHClip(nearestPoint).z));
                output.positionCS = fog < FOG_HIDE ? float4(0.0, 0.0, 0.0, 1.0) : output.positionCS;
                return output;
            }

            // 画面の 1 点が、灯りからどれだけ光を受けるかを決める
            half4 FragSurface(Varyings input) : SV_Target
            {
                // 1. その点にある物の場所と、灯りからの距離
                float2 pixel = input.positionCS.xy;
                float3 ray = ViewRay(input);
                float depth = SceneEyeDepth(pixel);
                float3 scenePosition = _WorldSpaceCameraPos + ray * depth;
                float3 toLamp = input.lamp.xyz - scenePosition;
                float distanceToLamp = length(toLamp);
                float share = distanceToLamp / input.lamp.w;
                float3 rayStepX = ddx(ray);    // となりの点では、線の向きがどれだけ変わるか
                float3 rayStepY = ddy(ray);
                float3 lampVector = toLamp / max(distanceToLamp, 0.001);
                float cone = ConeAmount(-lampVector, input.direction.xyz);
                // 光の届かない点は、ここで終わりにする（この先の重い計算をしない）
                UNITY_BRANCH
                if (1.0 <= share || cone <= 0.0)
                {
                    return 0.0;
                }

                // 2. 面の向き。左右と上下の、となりの点との場所の差から求める
                float3 stepX = SurfaceStep(ray, rayStepX, depth, SceneEyeDepth(pixel - float2(1.0, 0.0)), SceneEyeDepth(pixel + float2(1.0, 0.0)));
                float3 stepY = SurfaceStep(ray, rayStepY, depth, SceneEyeDepth(pixel - float2(0.0, 1.0)), SceneEyeDepth(pixel + float2(0.0, 1.0)));
                float3 surfaceNormal = normalize(cross(stepY, stepX));
                float3 viewVector = normalize(_WorldSpaceCameraPos - scenePosition);
                surfaceNormal *= dot(surfaceNormal, viewVector) < 0.0 ? -1.0 : 1.0;

                // 3. 近いほど明るく、届く距離の終わりでちょうど 0 になる弱まり方
                float window = saturate(1.0 - share * share * share * share);
                float attenuation = window * window / (share * share * 6.0 + 0.35);

                // 4. 灯りの方を向いた面ほど明るくする
                float facing = saturate((dot(surfaceNormal, lampVector) + _Wrap) / (1.0 + _Wrap));

                // 5. ぬれた地面のような照り返し。灯りの光がカメラへはね返る向きの所だけ光る
                float3 halfVector = normalize(lampVector + viewVector);
                float gloss = pow(saturate(dot(surfaceNormal, halfVector)), _GlossSharpness) * _Gloss;

                float amount = attenuation * cone * (facing + gloss) * input.direction.w;
                // 6. 霧で遠くの物が見えなくなるほど、光も弱くする
                float fog = ComputeFogIntensity(ComputeFogFactor(TransformWorldToHClip(scenePosition).z));
                half3 light = _Color.rgb * NightTintUndo() * (_Strength * amount * fog * fog);

                // 7. もとから明るい所には足さず、「いちばん明るくしてよい明るさ」を超えないようにする（白く飛ぶのを防ぐ）
                half3 sceneColor = SampleSceneColor(input.positionCS.xy / _ScaledScreenParams.xy);
                half3 luminanceWeight = half3(0.299, 0.587, 0.114);
                float room = max(_MaxBrightness - dot(sceneColor, luminanceWeight), 0.0);
                float added = dot(sceneColor * light, luminanceWeight);
                return half4(light * (room / (added + room + 0.0001)), 0.0);
            }
            ENDHLSL
        }

        // 2 回目：灯りと、その下にのびる光の筋を、霧に光が当たったように描く
        Pass
        {
            Name "Haze"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest Always             // 物の奥にかくれるかどうかは、下の計算で決める
            Cull Front
            Blend One One            // 光なので、下の絵に明るさを足す

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertHaze
            #pragma fragment FragHaze
            #pragma multi_compile_fog    // ステージの霧の種類に合わせる

            // 光の筋が見える大きさまで、立方体を縮めて置く
            Varyings VertHaze(Attributes input)
            {
                Varyings output = MakeVaryings(input, _HazeSize);
                // 遠くの光の筋はなめらかに消し、消えたら箱を 1 点につぶして描かない
                float distanceToCamera = distance(output.lamp.xyz, _WorldSpaceCameraPos);
                float farFade = saturate((HAZE_FADE_END - distanceToCamera) / (HAZE_FADE_END - HAZE_FADE_START));
                output.direction.w *= farFade;
                output.positionCS = farFade <= 0.0 ? float4(0.0, 0.0, 0.0, 1.0) : output.positionCS;
                return output;
            }

            // カメラからの視線の上に、どれだけ「光った霧」があるかを足し合わせる
            half4 FragHaze(Varyings input) : SV_Target
            {
                // 1. 視線の向きと、視線が灯りにいちばん近づく所を求める
                float3 depthRay = ViewRay(input);
                float raySize = length(depthRay);
                float3 ray = depthRay / raySize;
                float3 toLamp = input.lamp.xyz - _WorldSpaceCameraPos;
                float closest = dot(toLamp, ray);
                float3 offset = ray * closest - toLamp;
                float nearest = sqrt(dot(offset, offset) + HAZE_SOFTNESS * HAZE_SOFTNESS);
                float reach = input.lamp.w * _HazeSize;
                // 光の筋に届かない視線は、ここで終わりにする（この先の重い計算をしない）
                UNITY_BRANCH
                if (reach <= nearest)
                {
                    return 0.0;
                }

                // 2. カメラから、物にぶつかるまでの長さ
                float rayLength = raySize * SceneEyeDepth(input.positionCS.xy);

                // 3. 1 ÷（灯りからの距離の 2 乗）を、視線にそって足し合わせた答え（atan の式で一度に求まる）
                float inScatter = (atan((rayLength - closest) / nearest) + atan(closest / nearest)) / nearest;
                inScatter = max(inScatter, 0.0);

                // 4. 光の広がりの外では消し、筋の終わりへ向かってなめらかに弱くする
                float fade = saturate(1.0 - nearest / reach);
                fade *= fade;
                float cone = ConeAmount(offset / nearest, input.direction.xyz);
                float core = exp(-nearest * 5.0) * _CoreStrength;
                float amount = (inScatter * cone * _HazeStrength * 0.1 + inScatter * core * 0.1) * fade * input.direction.w;

                // 5. 遠くの灯りは、霧で少しだけ弱くする（霧の中でも灯りは見えるので、弱め方は半分）
                float fog = ComputeFogIntensity(ComputeFogFactor(TransformWorldToHClip(input.lamp.xyz).z));
                return half4(_Color.rgb * (amount * lerp(fog, 1.0, 0.35)), 0.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
