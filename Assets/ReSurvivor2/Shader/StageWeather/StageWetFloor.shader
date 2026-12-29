// Film of rain water on a flat floor that mirrors the neon signs and lamps around it (Stage20 shopping mall).
// - Drawn on a thin mesh just above the ground, after the opaque things: it darkens the ground and adds the mirror picture.
// - Nothing is rendered twice: every sign is a rectangle and every lamp a ball in the material (_Sign.., _Lamp..), and the
//   mirrored view ray of each pixel is tested against them. So signs outside the screen are mirrored as well.
// - Lamps 0 and 1 may be big far lights (Stage21: the burning oil tank). The alpha of the water picture says from where on the
//   ground they are seen, so that they are not mirrored through a building. A picture without alpha shows them everywhere.
// - Rough film: water beads tilt the ray, which breaks the signs into thousands of glints. Puddles: only the rings of the
//   rain drops tilt it, so the letters can be read. Further away both turn into long upright streaks of colour.
Shader "ReSurvivor2/StageWetFloor"
{
    Properties
    {
        [NoScaleOffset] _WetMask("Water: R film, G puddles, B open to the rain, A sees lamps 0 and 1", 2D) = "white" {}
        _WetRect("Area of the water picture: x min, z min, 1 / width, 1 / depth", Vector) = (0, 0, 0.01, 0.01)
        [NoScaleOffset] _SignAtlas("Pictures of the signs (4 columns, 16 rows)", 2D) = "white" {}
        [NoScaleOffset][Normal] _BeadNormal("Water beads normal", 2D) = "bump" {}
        _BeadSize("Bead picture: size near, size far (m)", Vector) = (0.9, 2.7, 0, 0)
        _BeadTilt("Tilt of the beads", Range(0, 1)) = 0.42
        _FilmBlur("Blur of the film: across, upright", Vector) = (0.05, 0.22, 0, 0)
        _PuddleBlur("Blur of the puddles: across, upright", Vector) = (0.006, 0.025, 0, 0)
        _Gain("Strength of the mirrored signs and lamps", Range(0, 4)) = 1
        _Mirror("Mirror strength: from above, at a flat angle", Vector) = (0.35, 1.0, 0, 0)
        _Glints("Extra strength of the glints", Range(0, 4)) = 1.4
        _Halo("Soft light round the mirrored signs", Range(0, 1)) = 0.12
        _Darken("How much the water darkens the ground", Range(0, 1)) = 0.45
        [HDR] _SkyColor("Mirrored sky", Color) = (0.02, 0.03, 0.05, 1)
        [NoScaleOffset] _NeonMap("Light of the neon signs (left: low, right: high)", 2D) = "black" {}
        _NeonRect("Area of the neon map: x min, z min, 1 / width, 1 / depth", Vector) = (0, 0, 0.01, 0.01)
        _Spill("Neon light that falls on the ground itself", Range(0, 2)) = 0.2
        _Zone("Area of this floor piece: x min, x max, z min, z max", Vector) = (-1000, 1000, -1000, 1000)
        _ZoneFade("Width in which signs unknown to the next piece fade out (m)", Float) = 3
        _Rings("Rain rings: cell (m), rounds per second, tilt", Vector) = (0.42, 1.5, 0.35, 0)
        _SignA0("Sign 0: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB0("Sign 0: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC0("Sign 0: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD0("Sign 0: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA1("Sign 1: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB1("Sign 1: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC1("Sign 1: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD1("Sign 1: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA2("Sign 2: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB2("Sign 2: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC2("Sign 2: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD2("Sign 2: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA3("Sign 3: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB3("Sign 3: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC3("Sign 3: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD3("Sign 3: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA4("Sign 4: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB4("Sign 4: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC4("Sign 4: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD4("Sign 4: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA5("Sign 5: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB5("Sign 5: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC5("Sign 5: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD5("Sign 5: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA6("Sign 6: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB6("Sign 6: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC6("Sign 6: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD6("Sign 6: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA7("Sign 7: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB7("Sign 7: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC7("Sign 7: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD7("Sign 7: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA8("Sign 8: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB8("Sign 8: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC8("Sign 8: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD8("Sign 8: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA9("Sign 9: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB9("Sign 9: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC9("Sign 9: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD9("Sign 9: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA10("Sign 10: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB10("Sign 10: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC10("Sign 10: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD10("Sign 10: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _SignA11("Sign 11: centre, reach (m)", Vector) = (0, 0, 0, 0)
        _SignB11("Sign 11: right axis x z, half width, half height", Vector) = (1, 0, 0, 0)
        _SignC11("Sign 11: colour, picture number (+0.5 = bad tube)", Vector) = (0, 0, 0, -1)
        _SignD11("Sign 11: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _LampA0("Lamp 0: centre, radius (m)", Vector) = (0, 0, 0, 0)
        _LampB0("Lamp 0: colour, reach (m)", Vector) = (0, 0, 0, 0)
        _LampC0("Lamp 0: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _LampA1("Lamp 1: centre, radius (m)", Vector) = (0, 0, 0, 0)
        _LampB1("Lamp 1: colour, reach (m)", Vector) = (0, 0, 0, 0)
        _LampC1("Lamp 1: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _LampA2("Lamp 2: centre, radius (m)", Vector) = (0, 0, 0, 0)
        _LampB2("Lamp 2: colour, reach (m)", Vector) = (0, 0, 0, 0)
        _LampC2("Lamp 2: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _LampA3("Lamp 3: centre, radius (m)", Vector) = (0, 0, 0, 0)
        _LampB3("Lamp 3: colour, reach (m)", Vector) = (0, 0, 0, 0)
        _LampC3("Lamp 3: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _LampA4("Lamp 4: centre, radius (m)", Vector) = (0, 0, 0, 0)
        _LampB4("Lamp 4: colour, reach (m)", Vector) = (0, 0, 0, 0)
        _LampC4("Lamp 4: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _LampA5("Lamp 5: centre, radius (m)", Vector) = (0, 0, 0, 0)
        _LampB5("Lamp 5: colour, reach (m)", Vector) = (0, 0, 0, 0)
        _LampC5("Lamp 5: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _LampA6("Lamp 6: centre, radius (m)", Vector) = (0, 0, 0, 0)
        _LampB6("Lamp 6: colour, reach (m)", Vector) = (0, 0, 0, 0)
        _LampC6("Lamp 6: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
        _LampA7("Lamp 7: centre, radius (m)", Vector) = (0, 0, 0, 0)
        _LampB7("Lamp 7: colour, reach (m)", Vector) = (0, 0, 0, 0)
        _LampC7("Lamp 7: fades out at the border x min, x max, z min, z max (1 = yes)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-90" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Blend One OneMinusSrcAlpha
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _WetRect;
                float4 _BeadSize;
                float _BeadTilt;
                float4 _FilmBlur;
                float4 _PuddleBlur;
                float _Gain;
                float4 _Mirror;
                float _Glints;
                float _Halo;
                float _Darken;
                half4 _SkyColor;
                float4 _NeonRect;
                float _Spill;
                float4 _Zone;
                float _ZoneFade;
                float4 _Rings;
                float4 _SignA0;
                float4 _SignB0;
                float4 _SignC0;
                float4 _SignD0;
                float4 _SignA1;
                float4 _SignB1;
                float4 _SignC1;
                float4 _SignD1;
                float4 _SignA2;
                float4 _SignB2;
                float4 _SignC2;
                float4 _SignD2;
                float4 _SignA3;
                float4 _SignB3;
                float4 _SignC3;
                float4 _SignD3;
                float4 _SignA4;
                float4 _SignB4;
                float4 _SignC4;
                float4 _SignD4;
                float4 _SignA5;
                float4 _SignB5;
                float4 _SignC5;
                float4 _SignD5;
                float4 _SignA6;
                float4 _SignB6;
                float4 _SignC6;
                float4 _SignD6;
                float4 _SignA7;
                float4 _SignB7;
                float4 _SignC7;
                float4 _SignD7;
                float4 _SignA8;
                float4 _SignB8;
                float4 _SignC8;
                float4 _SignD8;
                float4 _SignA9;
                float4 _SignB9;
                float4 _SignC9;
                float4 _SignD9;
                float4 _SignA10;
                float4 _SignB10;
                float4 _SignC10;
                float4 _SignD10;
                float4 _SignA11;
                float4 _SignB11;
                float4 _SignC11;
                float4 _SignD11;
                float4 _LampA0;
                float4 _LampB0;
                float4 _LampC0;
                float4 _LampA1;
                float4 _LampB1;
                float4 _LampC1;
                float4 _LampA2;
                float4 _LampB2;
                float4 _LampC2;
                float4 _LampA3;
                float4 _LampB3;
                float4 _LampC3;
                float4 _LampA4;
                float4 _LampB4;
                float4 _LampC4;
                float4 _LampA5;
                float4 _LampB5;
                float4 _LampC5;
                float4 _LampA6;
                float4 _LampB6;
                float4 _LampC6;
                float4 _LampA7;
                float4 _LampB7;
                float4 _LampC7;
            CBUFFER_END

            TEXTURE2D(_WetMask);
            SAMPLER(sampler_WetMask);
            TEXTURE2D(_SignAtlas);
            SAMPLER(sampler_SignAtlas);
            TEXTURE2D(_BeadNormal);
            SAMPLER(sampler_BeadNormal);

            TEXTURE2D(_NeonMap);
            SAMPLER(sampler_NeonMap);

            static const float2 ATLAS_CELLS = float2(4.0, 16.0);
            static const float2 ATLAS_CELL_PIXELS = float2(256.0, 128.0);

            // dark share and speed of a bad tube
            static const float2 BAD_TUBE = float2(0.35, 9.0);

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float2 Hash2(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.xx + p.yz) * p.zy);
            }

            // slope of the rings of one layer of rain drops: one drop per cell, at a new place every round
            float2 RainRings(float2 xz, float layer)
            {
                float2 place = xz / _Rings.x + layer * 17.3;
                float2 cell = floor(place);
                float2 random = Hash2(cell + layer * 5.0);
                float clock = _Time.y * _Rings.y * (0.8 + 0.4 * random.x) + random.y * 7.0;
                float turn = floor(clock);
                float age = clock - turn;
                float2 middle = 0.3 + 0.4 * Hash2(cell + turn * 3.7);
                float2 toPixel = place - cell - middle;
                float distanceToDrop = max(length(toPixel), 0.001);
                float wave = distanceToDrop - age * 0.42;
                float ring = sin(wave * 62.0) * exp(-abs(wave) * 22.0) * (1.0 - age);
                float inside = saturate((0.5 - max(abs(place.x - cell.x - 0.5), abs(place.y - cell.y - 0.5))) * 8.0);
                return toPixel / distanceToDrop * ring * inside;
            }

            float Random(float value)
            {
                return frac(sin(value * 127.1) * 43758.5);
            }

            // a bad tube goes out now and then: the same clock as in StageNeonTube, so sign and mirror picture stutter together
            float TubePower(float seed)
            {
                float slow = Random(floor(_Time.y * 0.7) + seed);
                float fast = Random(floor(_Time.y * BAD_TUBE.y) + seed * 7.0);
                return 1.0 - 0.92 * step(slow, BAD_TUBE.x) * step(fast, 0.6);
            }

            // light of one sign on the mirrored ray. The sign is a rectangle that shines to its front side only
            half3 SignLight(float3 positionWS, float3 ray, float2 blur, float4 a, float4 b, float4 c)
            {
                half3 light = half3(0.0, 0.0, 0.0);
                float3 front = float3(b.y, 0.0, -b.x);
                float3 toSign = a.xyz - positionWS;
                float ahead = -dot(toSign, front);
                float closing = -dot(ray, front);
                float travel = ahead / max(closing, 0.0001);
                UNITY_BRANCH
                if (0.05 < ahead && 0.0001 < closing && travel < a.w)
                {
                    float3 hit = ray * travel - toSign;
                    float2 place = float2(hit.x * b.x + hit.z * b.y, hit.y);
                    float2 soft = max(blur * travel, 0.004);
                    float2 cover = saturate((b.zw - abs(place)) / soft + 0.5);
                    float2 thin = b.zw / (b.zw + soft * 0.5);
                    float inside = cover.x * cover.y * thin.x * thin.y;
                    half3 picture = half3(1.0, 1.0, 1.0);
                    UNITY_BRANCH
                    if (0.002 < inside)
                    {
                        float2 pixels = soft / b.zw * 0.5 * ATLAS_CELL_PIXELS;
                        float level = min(log2(max(max(pixels.x, pixels.y), 1.0)), 5.0);
                        float2 margin = 0.5 * exp2(level) / ATLAS_CELL_PIXELS;
                        float2 uv = clamp(place / b.zw * 0.5 + 0.5, margin, 1.0 - margin);
                        float number = floor(c.w);
                        float2 cell = float2(fmod(number, ATLAS_CELLS.x), floor(number / ATLAS_CELLS.x));
                        picture = SAMPLE_TEXTURE2D_LOD(_SignAtlas, sampler_SignAtlas, (cell + uv) / ATLAS_CELLS, level).rgb;
                    }
                    float2 outside = max(abs(place) - b.zw, 0.0) / (0.25 + 0.12 * travel * float2(1.0, 3.0));
                    float halo = _Halo * exp(-dot(outside, outside));
                    light = c.rgb * (inside * picture + halo) * (1.0 - travel / a.w);
                    if (0.25 < frac(c.w))
                    {
                        light *= TubePower(floor(c.w));
                    }
                }
                return light;
            }

            // light of one lamp on the mirrored ray: a ball, drawn out upright by the rough water
            half3 LampLight(float3 positionWS, float3 ray, float blurUpright, float4 a, float4 b)
            {
                half3 light = half3(0.0, 0.0, 0.0);
                float3 toLamp = a.xyz - positionWS;
                float along = dot(toLamp, ray);
                UNITY_BRANCH
                if (0.0 < along && along < b.w)
                {
                    float3 offset = toLamp - ray * along;
                    float size = a.w + 0.03 * along;
                    float upright = size + blurUpright * along;
                    float across2 = dot(offset.xz, offset.xz) / (size * size);
                    float up2 = offset.y * offset.y / (upright * upright);
                    light = b.rgb * exp(-(across2 + up2)) * a.w / upright * (1.0 - along / b.w);
                }
                return light;
            }

            // 1 = fully shown; a sign or lamp that the neighbour zone does not know goes out before the border, so no cut is seen
            float Shown(float4 leaves, float4 border)
            {
                return saturate(1.0 - dot(leaves, border));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 positionWS = input.positionWS;
                half4 water = SAMPLE_TEXTURE2D(_WetMask, sampler_WetMask, (positionWS.xz - _WetRect.xy) * _WetRect.zw);
                float film = water.r;
                clip(film - 0.01);

                float3 toCamera = GetCameraPositionWS() - positionWS;
                float distanceToCamera = length(toCamera);
                float3 view = toCamera / distanceToCamera;

                half3 beadNear = UnpackNormal(SAMPLE_TEXTURE2D(_BeadNormal, sampler_BeadNormal, positionWS.xz / _BeadSize.x));
                half3 beadFar = UnpackNormal(SAMPLE_TEXTURE2D(_BeadNormal, sampler_BeadNormal, positionWS.zx / _BeadSize.y + 0.37));
                float2 beads = beadNear.xy + 0.6 * beadFar.xy;
                float puddle = smoothstep(0.35, 0.65, water.g + 0.25 * (beadFar.x + beadFar.y));

                float2 rings = 0.0;
                UNITY_BRANCH
                if (water.b > 0.02 && distanceToCamera < 24.0)
                {
                    rings = (RainRings(positionWS.xz, 0.0) + RainRings(positionWS.xz, 1.0)) * water.b * saturate(2.0 - distanceToCamera / 12.0);
                }

                float2 tilt = lerp(beads * _BeadTilt, beads * _BeadTilt * 0.03, puddle) + rings * _Rings.z * lerp(0.5, 1.0, puddle);
                float3 normal = normalize(float3(tilt.x, 1.0, tilt.y));
                float3 ray = reflect(-view, normal);
                ray.y = max(ray.y, 0.02);
                ray = normalize(ray);
                // what the beads can no longer show at a distance (they are smaller than a pixel) becomes blur
                float2 filmBlur = _FilmBlur.xy * (0.35 + 0.65 * saturate(distanceToCamera / 9.0));
                float2 blur = lerp(filmBlur, _PuddleBlur.xy, puddle);

                float4 toBorder = float4(positionWS.x - _Zone.x, _Zone.y - positionWS.x, positionWS.z - _Zone.z, _Zone.w - positionWS.z);
                float4 border = smoothstep(_ZoneFade, 0.0, toBorder);
                half3 light = 0.0;
                light += SignLight(positionWS, ray, blur, _SignA0, _SignB0, _SignC0) * Shown(_SignD0, border);
                light += SignLight(positionWS, ray, blur, _SignA1, _SignB1, _SignC1) * Shown(_SignD1, border);
                light += SignLight(positionWS, ray, blur, _SignA2, _SignB2, _SignC2) * Shown(_SignD2, border);
                light += SignLight(positionWS, ray, blur, _SignA3, _SignB3, _SignC3) * Shown(_SignD3, border);
                light += SignLight(positionWS, ray, blur, _SignA4, _SignB4, _SignC4) * Shown(_SignD4, border);
                light += SignLight(positionWS, ray, blur, _SignA5, _SignB5, _SignC5) * Shown(_SignD5, border);
                light += SignLight(positionWS, ray, blur, _SignA6, _SignB6, _SignC6) * Shown(_SignD6, border);
                light += SignLight(positionWS, ray, blur, _SignA7, _SignB7, _SignC7) * Shown(_SignD7, border);
                light += SignLight(positionWS, ray, blur, _SignA8, _SignB8, _SignC8) * Shown(_SignD8, border);
                light += SignLight(positionWS, ray, blur, _SignA9, _SignB9, _SignC9) * Shown(_SignD9, border);
                light += SignLight(positionWS, ray, blur, _SignA10, _SignB10, _SignC10) * Shown(_SignD10, border);
                light += SignLight(positionWS, ray, blur, _SignA11, _SignB11, _SignC11) * Shown(_SignD11, border);
                light += LampLight(positionWS, ray, blur.y, _LampA0, _LampB0) * Shown(_LampC0, border) * water.a;
                light += LampLight(positionWS, ray, blur.y, _LampA1, _LampB1) * Shown(_LampC1, border) * water.a;
                light += LampLight(positionWS, ray, blur.y, _LampA2, _LampB2) * Shown(_LampC2, border);
                light += LampLight(positionWS, ray, blur.y, _LampA3, _LampB3) * Shown(_LampC3, border);
                light += LampLight(positionWS, ray, blur.y, _LampA4, _LampB4) * Shown(_LampC4, border);
                light += LampLight(positionWS, ray, blur.y, _LampA5, _LampB5) * Shown(_LampC5, border);
                light += LampLight(positionWS, ray, blur.y, _LampA6, _LampB6) * Shown(_LampC6, border);
                light += LampLight(positionWS, ray, blur.y, _LampA7, _LampB7) * Shown(_LampC7, border);

                float facing = saturate(dot(view, normal));
                float grazing = pow(1.0 - facing, 3.0);
                float mirror = lerp(_Mirror.x, _Mirror.y, grazing) * film;
                float steep = saturate(dot(tilt, tilt) * 14.0) * (1.0 - puddle);
                light *= _Gain * (1.0 + _Glints * steep);
                light += _SkyColor.rgb * (0.4 + 0.6 * puddle);
                float2 neonUv = saturate((positionWS.xz - _NeonRect.xy) * _NeonRect.zw);
                neonUv.x = clamp(neonUv.x * 0.5, 0.002, 0.498);
                half3 spill = SAMPLE_TEXTURE2D(_NeonMap, sampler_NeonMap, neonUv).rgb * _Spill * (1.0 - 0.6 * puddle) * (0.75 + beads.x + beads.y);
                half3 color = light * mirror + spill * film;
                float cover = film * lerp(_Darken * 0.7, _Darken, puddle);
                float clear = saturate(ComputeFogIntensity(input.fogFactor));
                return half4(color * clear, cover * clear);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
