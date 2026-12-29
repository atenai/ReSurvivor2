// A far lightning bolt on a card. It adds light and ignores the fog: with the storm fog a bolt 200 m away would be hidden (98 %).
// Mesh: one card, TEXCOORD0 = the bolt's column in the picture (4 bolts side by side), bottom = ground, top = clouds.
Shader "ReSurvivor2/StageLightningBolt"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Bolts, alpha = brightness (4 side by side)", 2D) = "black" {}
        [HDR] _BoltColor("Colour of the bolt", Color) = (2.6, 3, 4, 1)
        [HDR] _GlowColor("Colour of the glow in the clouds", Color) = (0.22, 0.27, 0.36, 1)
        _CloudFade("Part of the bolt inside the clouds (top)", Range(0.01, 0.5)) = 0.16
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }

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
                half4 _BoltColor;
                half4 _GlowColor;
                float _CloudFade;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            static const float BOLTS = 4.0;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half bolt = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a;
                bolt *= bolt; // a thin core with a weak halo
                bolt *= smoothstep(1.0, 1.0 - _CloudFade, input.uv.y) * smoothstep(0.0, 0.05, input.uv.y);
                // a soft light in the clouds around the top of the bolt; it reaches 0 at every edge of the card
                float across = frac(input.uv.x * BOLTS) * 2.0 - 1.0;
                float up = (input.uv.y - 0.66) / 0.34;
                half glow = saturate(1.0 - across * across - up * up);
                return half4(bolt * _BoltColor.rgb + glow * glow * _GlowColor.rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
