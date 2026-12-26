// Rain and snow of the stormy stages (Stage19 airport, Stage20 shopping mall, Stage21 oil terminal).
// - One mesh of small cards (StageWeather_Cards.asset: POSITION = a random place in the unit cube, TEXCOORD0 = the card's
//   corner, TEXCOORD1 = random numbers) is moved in the vertex shader: every card falls with _Velocity and wraps round in a
//   box of the size _BoxSize that stays centred on the camera, so a few thousand cards fill the view everywhere in the
//   stage, without a script and without particles to simulate.
// - _Roof0.._Roof7 (world x min, x max, z min, z max) keep the inside of buildings dry, _Hole0.._Hole7 (world x, z, radius)
//   let it through again below a broken skylight.
// - _NeonMap is a plan of the stage with the light of its neon signs (left half: near the ground, right half: high up).
//   A drop takes the colour of the place it falls through; _NeonGain 0 (the other stages) leaves it out.
// - _Sparkle makes a few drops bright and most of them faint.
// - _Stretch 1 = streaks along the falling direction (rain), 0 = round flakes facing the camera (snow).
Shader "ReSurvivor2/StageWeather"
{
    Properties
    {
        [HDR] _Color("Colour", Color) = (0.7, 0.75, 0.8, 0.3)
        _AmbientShare("Share of the colour that follows the ambient light", Range(0, 1)) = 0.5
        _BoxSize("Box round the camera (m)", Vector) = (24, 14, 24, 0)
        _Velocity("Falling velocity (m/s)", Vector) = (1.5, -13, 0.5, 0)
        _SpeedSpread("Difference in speed between cards", Range(0, 1)) = 0.25
        _CardSize("Card width, length (m)", Vector) = (0.012, 0.55, 0, 0)
        _Sway("Sway: metres, speed", Vector) = (0, 1, 0, 0)
        [Toggle] _Stretch("Streaks (1) or flakes (0)", Float) = 1
        _NearFade("Fade in from the camera: start, end (m)", Vector) = (0.8, 2.5, 0, 0)
        [NoScaleOffset] _NeonMap("Light of the neon signs (left: low, right: high)", 2D) = "black" {}
        _NeonRect("Area of the neon map: x min, z min, 1 / width, 1 / depth", Vector) = (0, 0, 0.01, 0.01)
        _NeonHeights("Heights of the two halves (m)", Vector) = (1.5, 7, 0, 0)
        _NeonGain("Strength of the neon light", Range(0, 8)) = 0
        _Sparkle("Difference in brightness between cards", Range(0, 1)) = 0
        _Roof0("Roof 0", Vector) = (0, 0, 0, 0)
        _Roof1("Roof 1", Vector) = (0, 0, 0, 0)
        _Roof2("Roof 2", Vector) = (0, 0, 0, 0)
        _Roof3("Roof 3", Vector) = (0, 0, 0, 0)
        _Roof4("Roof 4", Vector) = (0, 0, 0, 0)
        _Roof5("Roof 5", Vector) = (0, 0, 0, 0)
        _Roof6("Roof 6", Vector) = (0, 0, 0, 0)
        _Roof7("Roof 7", Vector) = (0, 0, 0, 0)
        _Hole0("Hole 0", Vector) = (0, 0, 0, 0)
        _Hole1("Hole 1", Vector) = (0, 0, 0, 0)
        _Hole2("Hole 2", Vector) = (0, 0, 0, 0)
        _Hole3("Hole 3", Vector) = (0, 0, 0, 0)
        _Hole4("Hole 4", Vector) = (0, 0, 0, 0)
        _Hole5("Hole 5", Vector) = (0, 0, 0, 0)
        _Hole6("Hole 6", Vector) = (0, 0, 0, 0)
        _Hole7("Hole 7", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _AmbientShare;
                float4 _BoxSize;
                float4 _Velocity;
                float _SpeedSpread;
                float4 _CardSize;
                float4 _Sway;
                float _Stretch;
                float4 _NearFade;
                float4 _NeonRect;
                float4 _NeonHeights;
                float _NeonGain;
                float _Sparkle;
                float4 _Roof0;
                float4 _Roof1;
                float4 _Roof2;
                float4 _Roof3;
                float4 _Roof4;
                float4 _Roof5;
                float4 _Roof6;
                float4 _Roof7;
                float4 _Hole0;
                float4 _Hole1;
                float4 _Hole2;
                float4 _Hole3;
                float4 _Hole4;
                float4 _Hole5;
                float4 _Hole6;
                float4 _Hole7;
            CBUFFER_END

            TEXTURE2D(_NeonMap);
            SAMPLER(sampler_NeonMap);

            // the cards fade out over this share of the half box at its border, so nobody sees them wrap round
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
                float2 corner : TEXCOORD0;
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
                float roof = InRoof(xz, _Roof0) + InRoof(xz, _Roof1) + InRoof(xz, _Roof2) + InRoof(xz, _Roof3) + InRoof(xz, _Roof4) + InRoof(xz, _Roof5) + InRoof(xz, _Roof6) + InRoof(xz, _Roof7);
                float hole = InHole(xz, _Hole0) + InHole(xz, _Hole1) + InHole(xz, _Hole2) + InHole(xz, _Hole3) + InHole(xz, _Hole4) + InHole(xz, _Hole5) + InHole(xz, _Hole6) + InHole(xz, _Hole7);
                return saturate(1.0 - roof + hole * (1.0 + roof));
            }

            half3 NeonLight(float3 positionWS)
            {
                float2 uv = saturate((positionWS.xz - _NeonRect.xy) * _NeonRect.zw);
                uv.x = clamp(uv.x * 0.5, 0.002, 0.498);
                half3 low = SAMPLE_TEXTURE2D_LOD(_NeonMap, sampler_NeonMap, uv, 0.0).rgb;
                half3 high = SAMPLE_TEXTURE2D_LOD(_NeonMap, sampler_NeonMap, uv + float2(0.5, 0.0), 0.0).rgb;
                float height = saturate((positionWS.y - _NeonHeights.x) / max(_NeonHeights.y - _NeonHeights.x, 0.001));
                return lerp(low, high, height);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 box = _BoxSize.xyz;
                float3 camera = GetCameraPositionWS();
                float3 velocity = _Velocity.xyz * (1.0 + _SpeedSpread * (input.random.x * 2.0 - 1.0));
                float3 moved = input.place * box + velocity * _Time.y;
                float swayPhase = _Time.y * _Sway.y + input.random.y * TWO_PI;
                moved.xz += _Sway.x * float2(sin(swayPhase), cos(swayPhase * 0.83 + input.random.x * TWO_PI));
                float3 fromCamera = frac((moved - camera) / box) * box - 0.5 * box;
                float3 center = camera + fromCamera;
                float distanceToCamera = length(fromCamera);

                float3 toCamera = -fromCamera / max(distanceToCamera, 0.001);
                float3 streakUp = normalize(velocity);
                float3 streakSide = normalize(cross(streakUp, toCamera) + float3(0.0001, 0.0, 0.0));
                float3 flakeSide = UNITY_MATRIX_V[0].xyz;
                float3 flakeUp = UNITY_MATRIX_V[1].xyz;
                float3 side = _Stretch < 0.5 ? flakeSide : streakSide;
                float3 up = _Stretch < 0.5 ? flakeUp : streakUp;
                float2 size = _CardSize.xy * (0.7 + 0.6 * input.random.y);
                float3 positionWS = center + side * input.corner.x * size.x * 0.5 + up * input.corner.y * size.y * 0.5;

                float3 borderDistance = 1.0 - abs(fromCamera) / (0.5 * box);
                float fade = saturate(min(borderDistance.x, min(borderDistance.y, borderDistance.z)) / BORDER_FADE);
                fade *= saturate((distanceToCamera - _NearFade.x) / max(_NearFade.y - _NearFade.x, 0.001));
                fade *= OpenSky(center.xz);

                half3 ambient = SampleSH(half3(0.0, 1.0, 0.0));
                output.color.rgb = _Color.rgb * lerp(half3(1.0, 1.0, 1.0), ambient, _AmbientShare);
                output.color.rgb += NeonLight(center) * _NeonGain;
                float spark = frac(input.random.x * 7.13 + input.random.y * 3.71);
                output.color.rgb *= lerp(1.0, 0.25 + 3.0 * spark * spark * spark * spark, _Sparkle);
                output.color.a = _Color.a * fade;
                output.corner = input.corner;
                // a card with nothing to show is thrown away as one point
                output.positionCS = TransformWorldToHClip(fade < 0.004 ? center : positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float across = 1.0 - input.corner.x * input.corner.x;
                float along = 1.0 - input.corner.y * input.corner.y;
                float flake = saturate(1.0 - dot(input.corner, input.corner));
                float shape = _Stretch < 0.5 ? flake : across * along;
                return half4(input.color.rgb, input.color.a * shape);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
