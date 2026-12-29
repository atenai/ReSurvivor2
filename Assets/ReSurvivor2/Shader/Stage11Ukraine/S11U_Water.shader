// Stage11 (steelworks port) sea.
// - A slow harbour swell (a few sine waves running in toward the quay) lifts the vertices inside _SwellArea (where the
//   mesh is fine) and bends the normals everywhere; two ripple layers of the normal map drift over it.
// - Foam where the water meets the quay wall and the ship hulls. Under the water there is nothing to compare depths
//   with (the terrain has a hole there), so the distance to them is given: the quay wall is the straight line
//   z = _QuayEdgeZ, the hulls come from _FoamMask (distance from their waterline outlines, 0..._FoamMaskRange m mapped
//   255...0, over the world rectangle _FoamMaskRect = x, z, size x, size z; baked from the placed ships).
// - The burning ships' fires (_Fire0.._Fire3: world position + strength) are mirrored on the rippled water: a sharp
//   image the size of the flames seen over the whole light path (camera - water - fire), so the ripples break it into a
//   glittering column like on real water, and a faint wide glow round it. A fire burning inside a hull is only mirrored
//   where the light path from the water to the fire clears the hull: _FireHull0.._FireHull3 = the outline of the hull
//   round that fire (world x min, z min, x max, z max; empty = no hull), _FireHullTops = the height of its bulwark top.
// - The sea renderer does not use the port's reflection probe (its box projection put quay buildings on the water); the
//   water mirrors the sky.
Shader "ReSurvivor2/Stage11Ukraine/Water"
{
    Properties
    {
        _BaseMap("Water colour variation", 2D) = "white" {}
        _BumpMap("Ripple normal", 2D) = "bump" {}
        _FoamMap("Foam (R lace, G patches)", 2D) = "black" {}
        _DeepColor("Deep colour", Color) = (0.045, 0.075, 0.085, 1)
        _ShallowColor("Colour close to walls and hulls", Color) = (0.075, 0.11, 0.11, 1)
        _ShallowReach("Close-to-wall colour reach (m)", Float) = 3
        _ColorTiling("Colour variation tiling (m)", Float) = 24
        _RippleA("Ripple A: tiling m, speed m/s, direction deg, strength", Vector) = (7, 0.22, 255, 0.55)
        _RippleB("Ripple B: tiling m, speed m/s, direction deg, strength", Vector) = (2.7, 0.15, 300, 0.4)
        _Smoothness("Smoothness", Range(0, 1)) = 0.93
        _SwellHeight("Swell height (m)", Float) = 0.07
        _SwellNormal("Swell normal strength", Range(0, 8)) = 3
        _SwellSpeed("Swell speed", Range(0, 2)) = 1
        _SwellArea("Swell lifts vertices in world x min, x max, z min, z max", Vector) = (-100, 100, -100, 66)
        _SwellFade("Swell lift fade at the area border (m)", Float) = 15
        _SwellTurn("Swell turned around the vertical (degrees, 0 = toward the Stage11 quay)", Range(-180, 180)) = 0
        _FoamMask("Hull foam distance mask", 2D) = "black" {}
        _FoamMaskRect("Hull foam mask world rectangle (x, z, size x, size z)", Vector) = (0, 0, 1, 1)
        _FoamMaskRange("Hull foam mask range (m)", Float) = 4
        _QuayEdgeZ("Quay wall face (world z)", Float) = 16.08
        _FoamColor("Foam colour", Color) = (0.6, 0.64, 0.66, 1)
        _FoamReach("Foam reach from walls and hulls (m)", Float) = 1.6
        _FoamTiling("Foam tiling (m)", Float) = 3.5
        _FoamSpeed("Foam drift (m/s)", Float) = 0.1
        _FoamWash("Foam wash in and out", Range(0, 1)) = 0.35
        _FoamSmoothness("Foam smoothness", Range(0, 1)) = 0.35
        _CapAmount("White caps on the crests and wind streaks in open water (0 = none)", Range(0, 1)) = 0
        _WindAngle("Direction the wind streaks run in (degrees, 0 = world +X)", Range(-180, 180)) = 180
        [HDR] _FireColor("Fire mirror colour", Color) = (4, 1.6, 0.5, 1)
        _Fire0("Fire 0 (xyz world, w strength)", Vector) = (0, 0, 0, 0)
        _Fire1("Fire 1 (xyz world, w strength)", Vector) = (0, 0, 0, 0)
        _Fire2("Fire 2 (xyz world, w strength)", Vector) = (0, 0, 0, 0)
        _Fire3("Fire 3 (xyz world, w strength)", Vector) = (0, 0, 0, 0)
        _FireHull0("Fire 0 hull outline (x min, z min, x max, z max)", Vector) = (0, 0, 0, 0)
        _FireHull1("Fire 1 hull outline (x min, z min, x max, z max)", Vector) = (0, 0, 0, 0)
        _FireHull2("Fire 2 hull outline (x min, z min, x max, z max)", Vector) = (0, 0, 0, 0)
        _FireHull3("Fire 3 hull outline (x min, z min, x max, z max)", Vector) = (0, 0, 0, 0)
        _FireHullTops("Fire 0..3 hull top (world y)", Vector) = (0, 0, 0, 0)
        _FireSize("Fire size (m)", Float) = 3
        _FireGlow("Fire glow round its image", Range(0, 1)) = 0.06
        _FireGlowSharpness("Fire glow sharpness", Float) = 10
        _FireGlowRange("Fire glow range (m)", Float) = 40
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _DeepColor;
        half4 _ShallowColor;
        float _ShallowReach;
        float _ColorTiling;
        float4 _RippleA;
        float4 _RippleB;
        half _Smoothness;
        float _SwellHeight;
        half _SwellNormal;
        float _SwellSpeed;
        float4 _SwellArea;
        float _SwellFade;
        float _SwellTurn;
        float4 _FoamMask_ST;
        float4 _FoamMaskRect;
        float _FoamMaskRange;
        float _QuayEdgeZ;
        half4 _FoamColor;
        float _FoamReach;
        float _FoamTiling;
        float _FoamSpeed;
        half _FoamWash;
        half _FoamSmoothness;
        half _CapAmount;
        float _WindAngle;
        half4 _FireColor;
        float4 _Fire0;
        float4 _Fire1;
        float4 _Fire2;
        float4 _Fire3;
        float4 _FireHull0;
        float4 _FireHull1;
        float4 _FireHull2;
        float4 _FireHull3;
        float4 _FireHullTops;
        float _FireSize;
        half _FireGlow;
        float _FireGlowSharpness;
        float _FireGlowRange;
    CBUFFER_END

    // the swell: direction of travel in degrees (x: 0 = world +X, 270 = world -Z = toward the quay), wavelength m (y),
    // relative height (z), phase (w)
    static const int SWELL_WAVE_COUNT = 4;
    static const float4 SWELL_WAVES[SWELL_WAVE_COUNT] =
    {
        float4(266.0, 17.0, 1.0, 0.0),
        float4(248.0, 11.0, 0.6, 1.7),
        float4(287.0, 7.5, 0.35, 4.1),
        float4(232.0, 4.6, 0.2, 2.3)
    };
    static const float GRAVITY = 9.81;

    // swell height (in units of _SwellHeight) at a world xz; slope = its gradient in x and z
    float SwellAt(float2 xz, float time, out float2 slope)
    {
        float height = 0.0;
        slope = float2(0.0, 0.0);
        for (int i = 0; i < SWELL_WAVE_COUNT; i++)
        {
            float4 wave = SWELL_WAVES[i];
            float angle = radians(wave.x + _SwellTurn);
            float2 direction = float2(cos(angle), sin(angle));
            float k = TWO_PI / wave.y;
            float omega = sqrt(GRAVITY * k);
            float phase = k * dot(direction, xz) - omega * time + wave.w;
            height += wave.z * sin(phase);
            slope += wave.z * k * cos(phase) * direction;
        }
        return height;
    }

    // 1 inside _SwellArea, falling to 0 over _SwellFade at its border (0 on the mesh where it is coarse)
    float SwellLiftMask(float2 xz)
    {
        float inX = min(xz.x - _SwellArea.x, _SwellArea.y - xz.x);
        float inZ = min(xz.y - _SwellArea.z, _SwellArea.w - xz.y);
        return saturate(min(inX, inZ) / max(_SwellFade, 0.001));
    }

    float3 LiftedPositionWS(float3 positionOS)
    {
        float3 positionWS = TransformObjectToWorld(positionOS);
        float2 slope;
        float height = SwellAt(positionWS.xz, _Time.y * _SwellSpeed, slope);
        positionWS.y += height * _SwellHeight * SwellLiftMask(positionWS.xz);
        return positionWS;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Blend Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);    SAMPLER(sampler_BumpMap);
            TEXTURE2D(_FoamMap);    SAMPLER(sampler_FoamMap);
            TEXTURE2D(_FoamMask);   SAMPLER(sampler_FoamMask);

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fogFactor : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = LiftedPositionWS(input.positionOS.xyz);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // storm: torn white caps where the crests are high, and thin foam streaks drawn out along the wind (0..1)
            half StormFoam(float2 xz, float swell, float time)
            {
                float angle = radians(_WindAngle);
                float2 wind = float2(cos(angle), sin(angle));
                float2 local = float2(dot(xz, wind), dot(xz, float2(-wind.y, wind.x)));
                float tiling = max(_FoamTiling, 0.001);
                local.x -= time * _SwellSpeed * 1.2;
                half capLace = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, local / (tiling * float2(1.6, 2.6))).r;
                half capPatches = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, local / (tiling * float2(5.0, 9.0))).g;
                half caps = smoothstep(0.75, 1.75, swell + capPatches * 0.9 - 0.35) * saturate((capLace * (0.5 + capPatches) - 0.18) * 3.0);
                half streaks = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, local / (tiling * float2(9.0, 1.3))).r * capPatches;
                return saturate(caps + saturate((streaks - 0.22) * 1.6) * 0.45);
            }

            // one drifting ripple layer as a tangent-space normal (x = world X, y = world Z, z = up)
            half3 Ripple(float2 xz, float4 layer, float time)
            {
                float angle = radians(layer.z);
                float2 drift = float2(cos(angle), sin(angle)) * layer.y * time;
                float2 uv = (xz + drift) / max(layer.x, 0.001);
                return UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), layer.w);
            }

            // distance (m) to the quay wall or the nearest hull at the water line
            float WallDistance(float2 xz)
            {
                float2 maskUV = (xz - _FoamMaskRect.xy) / _FoamMaskRect.zw;
                float hull = (1.0 - SAMPLE_TEXTURE2D(_FoamMask, sampler_FoamMask, maskUV).r) * _FoamMaskRange;
                bool insideMask = all(maskUV >= 0.0) && all(maskUV <= 1.0);
                return min(xz.y - _QuayEdgeZ, insideMask ? hull : _FoamMaskRange);
            }

            // how much of a fire burning inside a hull the water point sees: the light path from the water to the fire
            // enters the hull outline at some height, below the bulwark top the hull hides the fire
            float FireSeenPastHull(float3 positionWS, float3 firePosition, float4 hull, float hullTop)
            {
                if (hull.z <= hull.x)
                {
                    return 1.0;
                }
                float2 span = firePosition.xz - positionWS.xz;
                float2 safeSpan = float2(abs(span.x) < 0.0001 ? 0.0001 : span.x, abs(span.y) < 0.0001 ? 0.0001 : span.y);
                float2 toMin = (hull.xy - positionWS.xz) / safeSpan;
                float2 toMax = (hull.zw - positionWS.xz) / safeSpan;
                float2 entries = min(toMin, toMax);
                float enter = saturate(max(entries.x, entries.y));
                float height = lerp(positionWS.y, firePosition.y, enter);
                return smoothstep(hullTop - 0.4, hullTop + 0.4, height);
            }

            // a fire seen in the water: where the reflected view ray hits the flames (their apparent size over the
            // whole light path camera - water - fire), plus a faint glow round them close to the fire
            half3 FireMirror(float4 fire, float4 hull, float hullTop, float3 positionWS, float3 reflected, float viewDistance, float time)
            {
                float3 toFire = fire.xyz - positionWS;
                float toFireLength = length(toFire);
                float seen = FireSeenPastHull(positionWS, fire.xyz, hull, hullTop);
                float cosAngle = dot(reflected, toFire / max(toFireLength, 0.001));
                float angle = sqrt(max(2.0 * (1.0 - cosAngle), 0.0));
                float apparentSize = _FireSize / max(toFireLength + viewDistance, 0.001);
                float image = 1.0 - smoothstep(apparentSize * 0.6, apparentSize * 1.8, angle);
                float near = toFireLength / max(_FireGlowRange, 0.001);
                float glow = pow(saturate(cosAngle), _FireGlowSharpness) * _FireGlow / (1.0 + near * near);
                float flicker = 0.8 + 0.2 * sin(time * 9.1 + fire.x) * sin(time * 5.3 + fire.z);
                return _FireColor.rgb * fire.w * (image + glow) * flicker * seen;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = _Time.y;
                float3 positionWS = input.positionWS;
                float2 xz = positionWS.xz;

                // normal: swell slope + two ripple layers
                float2 swellSlope;
                float swell = SwellAt(xz, time * _SwellSpeed, swellSlope);
                swellSlope *= _SwellHeight * _SwellNormal;
                half3 rippleA = Ripple(xz, _RippleA, time);
                half3 rippleB = Ripple(xz, _RippleB, time);
                half3 ripple = normalize(half3(rippleA.xy + rippleB.xy, rippleA.z * rippleB.z));
                float3 normalWS = normalize(float3(ripple.x / ripple.z - swellSlope.x, 1.0, ripple.y / ripple.z - swellSlope.y));
                float3 viewWS = GetWorldSpaceNormalizeViewDir(positionWS);

                float wallDistance = max(WallDistance(xz), 0.0);

                // colour: lighter close to walls and hulls, slow large-scale variation
                half variation = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, xz / max(_ColorTiling, 0.001) + time * 0.004).g;
                half3 water = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(wallDistance / max(_ShallowReach, 0.001)));
                water *= 0.85 + 0.3 * variation;

                // foam: a dense strip at the wall, lace further out, reaching further while the swell is high there
                float edge = 1.0 - saturate(wallDistance / max(_FoamReach, 0.001));
                float wash = saturate(1.0 - _FoamWash + _FoamWash * (0.5 + 0.35 * swell));
                float2 foamUV = xz / max(_FoamTiling, 0.001);
                float drift = time * _FoamSpeed / max(_FoamTiling, 0.001);
                half lace = max(SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, foamUV + float2(drift, drift * 0.6)).r,
                                SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, foamUV * 0.63 + float2(-drift * 0.7, drift * 0.4)).r);
                half patches = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, foamUV * 0.19 + float2(drift * 0.2, -drift * 0.3)).g;
                half foamPattern = saturate(lace * (0.55 + 0.7 * patches));
                half foam = saturate((foamPattern - (1.0 - edge * wash)) * 3.0 + edge * edge * edge * wash * 0.9);

                if (0.0 < _CapAmount)
                {
                    foam = max(foam, StormFoam(xz, swell, time) * _CapAmount);
                }

                InputData inputData = (InputData)0;
                inputData.positionWS = positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewWS;
                inputData.shadowCoord = TransformWorldToShadowCoord(positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                // the fires mirrored on the water (stronger at grazing angles, hidden under foam)
                float3 reflected = reflect(-viewWS, normalWS);
                float viewDistance = length(_WorldSpaceCameraPos - positionWS);
                half3 fireLight = FireMirror(_Fire0, _FireHull0, _FireHullTops.x, positionWS, reflected, viewDistance, time)
                                + FireMirror(_Fire1, _FireHull1, _FireHullTops.y, positionWS, reflected, viewDistance, time)
                                + FireMirror(_Fire2, _FireHull2, _FireHullTops.z, positionWS, reflected, viewDistance, time)
                                + FireMirror(_Fire3, _FireHull3, _FireHullTops.w, positionWS, reflected, viewDistance, time);
                half fresnel = 0.2 + 0.8 * pow(1.0 - saturate(dot(normalWS, viewWS)), 4.0);

                // lighting: URP's PBR terms, except that the reflected ray never dips under the horizon (it would show the
                // reflection probe's ground there; on the sea such a ray only meets the next wave)
                half3 albedo = lerp(water, _FoamColor.rgb, foam);
                half smoothness = lerp(_Smoothness, _FoamSmoothness, foam);
                half alpha = 1.0;
                BRDFData brdfData;
                InitializeBRDFData(albedo, 0.0, half3(0, 0, 0), smoothness, alpha, brdfData);
                half3 skyward = half3(reflected.x, abs(reflected.y), reflected.z);
                half3 indirectSpecular = GlossyEnvironmentReflection(skyward, positionWS, brdfData.perceptualRoughness, 1.0, inputData.normalizedScreenSpaceUV);
                half fresnelTerm = Pow4(1.0 - saturate(dot(normalWS, viewWS)));
                half3 color = EnvironmentBRDF(brdfData, inputData.bakedGI, indirectSpecular, fresnelTerm);
                Light mainLight = GetMainLight(inputData.shadowCoord, positionWS, inputData.shadowMask);
                color += LightingPhysicallyBased(brdfData, mainLight, normalWS, viewWS);
            #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
            #if USE_FORWARD_PLUS
                for (uint directionalIndex = 0; directionalIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); directionalIndex++)
                {
                    color += LightingPhysicallyBased(brdfData, GetAdditionalLight(directionalIndex, positionWS, inputData.shadowMask), normalWS, viewWS);
                }
            #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    color += LightingPhysicallyBased(brdfData, GetAdditionalLight(lightIndex, positionWS, inputData.shadowMask), normalWS, viewWS);
                LIGHT_LOOP_END
            #endif
                color += fireLight * fresnel * (1.0 - foam);
                color = MixFog(color, inputData.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 DepthVert(DepthAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(LiftedPositionWS(input.positionOS.xyz));
            }

            half DepthFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
