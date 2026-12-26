// Light of the neon signs that hangs in the wet air (Stage20 shopping mall): soft additive clouds that face the camera.
// Round the signs they are the glow in the rain haze; near the ground they are drifting mist in the colour of the signs.
// Mesh: POSITION = centre, TEXCOORD0 = the card's corner, TEXCOORD1 = colour and radius (m),
// TEXCOORD2 = how far the cloud is drawn in front of itself (m), share of drifting mist, height squeeze, random number.
Shader "ReSurvivor2/StageNeonGlow"
{
    Properties
    {
        _Strength("Strength", Range(0, 4)) = 1
        [NoScaleOffset] _MistNoise("Mist picture", 2D) = "gray" {}
        _Drift("Drift of the mist (m/s) x z, size of the mist picture (m)", Vector) = (0.25, 0.1, 7, 0)
        _Ground("Height of the ground (m)", Float) = 0
        _GroundFade("Mist fades out over this height above the ground (m)", Float) = 0.7
        _FarFade("Fade out: start, end (m)", Vector) = (70, 110, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Blend One One
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Strength;
                float4 _Drift;
                float _Ground;
                float _GroundFade;
                float4 _FarFade;
            CBUFFER_END

            TEXTURE2D(_MistNoise);
            SAMPLER(sampler_MistNoise);

            struct Attributes
            {
                float3 center : POSITION;
                float2 corner : TEXCOORD0;
                float4 colorRadius : TEXCOORD1;
                float4 shape : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 cornerMist : TEXCOORD0;
                half3 color : TEXCOORD1;
                float2 height : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 center = TransformObjectToWorld(input.center);
                float3 toCamera = GetCameraPositionWS() - center;
                float distanceToCamera = max(length(toCamera), 0.001);
                float radius = input.colorRadius.w;
                float3 side = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                float3 positionWS = center + (side * input.corner.x + up * input.corner.y * input.shape.z) * radius;
                output.positionCS = TransformWorldToHClip(positionWS);
                // drawn at its place, but tested against the depth a little nearer: walls behind the sign do not cut it
                float pull = min(input.shape.x, distanceToCamera * 0.6);
                float4 nearer = TransformWorldToHClip(positionWS + toCamera / distanceToCamera * pull);
                output.positionCS.z = nearer.z / max(nearer.w, 0.0001) * output.positionCS.w;

                float fade = saturate((distanceToCamera - radius * 0.35) / max(radius * 0.9, 0.001));
                fade *= saturate((_FarFade.y - distanceToCamera) / max(_FarFade.y - _FarFade.x, 0.001));
                output.color = input.colorRadius.rgb * _Strength * fade;
                float2 drift = _Time.y * _Drift.xy + input.shape.w * 5.0;
                output.cornerMist = float4(input.corner, 0.0, 0.0);
                output.cornerMist.zw = (float2(dot(positionWS, side), positionWS.y) + drift) / max(_Drift.z, 0.001) + input.shape.w;
                output.height = float2(positionWS.y - _Ground, input.shape.y);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float disc = saturate(1.0 - dot(input.cornerMist.xy, input.cornerMist.xy));
                float cloud = disc * disc;
                float mist = SAMPLE_TEXTURE2D(_MistNoise, sampler_MistNoise, input.cornerMist.zw).r;
                cloud *= lerp(1.0, saturate(mist * 2.2 - 0.45), input.height.y);
                cloud *= lerp(1.0, saturate(input.height.x / max(_GroundFade, 0.001)), input.height.y);
                return half4(input.color * cloud, 0.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
