// Small splashes where the rain hits the ground (Stage20 shopping mall).
// - Uses the cards of StageWeather_Cards.asset: every card is one splash. It waits at a random place on the ground round the
//   camera, throws up three drops, and starts again at another place. No script and no particles to simulate.
// - _Roof.. and _Hole.. are the same as in StageWeather: no splashes under a roof, but again below a broken skylight.
// - _NeonMap colours the drops with the light of the neon signs near them.
Shader "ReSurvivor2/StageRainSplash"
{
    Properties
    {
        [HDR] _Color("Colour", Color) = (0.5, 0.6, 0.7, 0.6)
        _Area("Size of the area round the camera (m)", Float) = 18
        _Ground("Height of the ground (m)", Float) = 0.01
        _Size("Splash half width, height (m)", Vector) = (0.05, 0.1, 0, 0)
        _Rounds("Splashes per second and card", Float) = 2.4
        _NearFade("Fade in from the camera: start, end (m)", Vector) = (0.6, 1.6, 0, 0)
        [NoScaleOffset] _NeonMap("Light of the neon signs (left: low, right: high)", 2D) = "black" {}
        _NeonRect("Area of the neon map: x min, z min, 1 / width, 1 / depth", Vector) = (0, 0, 0.01, 0.01)
        _NeonGain("Strength of the neon light", Range(0, 8)) = 0
        _Roof0("Roof 0", Vector) = (0, 0, 0, 0)
        _Roof1("Roof 1", Vector) = (0, 0, 0, 0)
        _Roof2("Roof 2", Vector) = (0, 0, 0, 0)
        _Roof3("Roof 3", Vector) = (0, 0, 0, 0)
        _Hole0("Hole 0", Vector) = (0, 0, 0, 0)
        _Hole1("Hole 1", Vector) = (0, 0, 0, 0)
        _Hole2("Hole 2", Vector) = (0, 0, 0, 0)
        _Hole3("Hole 3", Vector) = (0, 0, 0, 0)
        _Hole4("Hole 4", Vector) = (0, 0, 0, 0)
        _Hole5("Hole 5", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+15" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha One
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Area;
                float _Ground;
                float4 _Size;
                float _Rounds;
                float4 _NearFade;
                float4 _NeonRect;
                float _NeonGain;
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

            TEXTURE2D(_NeonMap);
            SAMPLER(sampler_NeonMap);

            // the splashes fade out over this share of the half area at its border
            static const float BORDER_FADE = 0.25;

            struct Attributes
            {
                float3 place : POSITION;
                float2 corner : TEXCOORD0;
                float2 random : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 cornerAge : TEXCOORD0;
                half4 color : TEXCOORD1;
            };

            float InRoof(float2 xz, float4 roof)
            {
                return step(roof.x, xz.x) * step(xz.x, roof.y) * step(roof.z, xz.y) * step(xz.y, roof.w) * step(0.01, roof.y - roof.x);
            }

            float InHole(float2 xz, float4 hole)
            {
                float2 toHole = xz - hole.xy;
                return step(dot(toHole, toHole), hole.z * hole.z) * step(0.01, hole.z);
            }

            float OpenSky(float2 xz)
            {
                float roof = InRoof(xz, _Roof0) + InRoof(xz, _Roof1) + InRoof(xz, _Roof2) + InRoof(xz, _Roof3);
                float hole = InHole(xz, _Hole0) + InHole(xz, _Hole1) + InHole(xz, _Hole2) + InHole(xz, _Hole3) + InHole(xz, _Hole4) + InHole(xz, _Hole5);
                return saturate(1.0 - roof + hole * (1.0 + roof));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 camera = GetCameraPositionWS();
                float clock = _Time.y * _Rounds * (0.8 + 0.4 * input.random.x) + input.place.y * 13.0;
                float turn = floor(clock);
                float age = clock - turn;
                float2 place = input.place.xz + frac(turn * float2(0.7548, 0.5698));
                float2 fromCamera = (frac(place - camera.xz / _Area) - 0.5) * _Area;
                float3 foot = float3(camera.x + fromCamera.x, _Ground, camera.z + fromCamera.y);

                float3 toCamera = camera - foot;
                float distanceToCamera = length(toCamera);
                float3 side = normalize(cross(float3(0.0, 1.0, 0.0), toCamera) + float3(0.0001, 0.0, 0.0));
                float2 size = _Size.xy * (0.6 + 0.8 * input.random.y);
                float3 positionWS = foot + side * input.corner.x * size.x + float3(0.0, (input.corner.y * 0.5 + 0.5) * size.y, 0.0);

                float2 borderDistance = 1.0 - abs(fromCamera) / (0.5 * _Area);
                float fade = saturate(min(borderDistance.x, borderDistance.y) / BORDER_FADE);
                fade *= saturate((distanceToCamera - _NearFade.x) / max(_NearFade.y - _NearFade.x, 0.001));
                fade *= OpenSky(foot.xz);

                float2 uv = saturate((foot.xz - _NeonRect.xy) * _NeonRect.zw);
                uv.x = clamp(uv.x * 0.5, 0.002, 0.498);
                half3 neon = SAMPLE_TEXTURE2D_LOD(_NeonMap, sampler_NeonMap, uv, 0.0).rgb;
                output.color = half4(_Color.rgb + neon * _NeonGain, _Color.a * fade * (1.0 - age));
                output.cornerAge = float4(input.corner.x, input.corner.y * 0.5 + 0.5, age, input.random.y);
                // a card with nothing to show is thrown away as one point
                output.positionCS = TransformWorldToHClip(fade < 0.004 ? foot : positionWS);
                return output;
            }

            // one drop on its way up and down again
            float Drop(float2 corner, float age, float direction, float top)
            {
                float2 middle = float2(direction * age * 0.8, 4.0 * age * (1.0 - age) * top + 0.05);
                float2 offset = (corner - middle) / float2(0.13, 0.10);
                return saturate(1.0 - dot(offset, offset));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 corner = input.cornerAge.xy;
                float age = input.cornerAge.z;
                float random = input.cornerAge.w;
                float shape = Drop(corner, age, -0.9, 0.45 + 0.3 * random) + Drop(corner, age, 0.15 - 0.3 * random, 0.85) + Drop(corner, age, 0.95, 0.65 - 0.3 * random);
                return half4(input.color.rgb, input.color.a * saturate(shape));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
