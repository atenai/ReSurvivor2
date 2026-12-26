// 弾がかすめた方向の、ピザの1切れのような三角形の中だけ、画面をぼかす（モーションブラー）
// - 1切れごとの強さは BulletGrazeBlur.cs、ぼかしの長さなどは BulletGrazeBlurRendererFeature.cs が渡す
// - 半分の大きさの画面で2回ぼかしてから、元の画面に重ねる（少ない回数で、なめらかにぼかすため）
Shader "Hidden/BulletGrazeBlur"
{
	HLSLINCLUDE
	#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
	#include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

	// 画面を分ける数（BulletGrazeBlur.csのSectorCountと同じ数にする）
	#define SECTOR_COUNT 8
	// 1回ぼかすために、画面の色を読む回数（多いほどなめらかで、重い）
	#define SAMPLE_COUNT 8
	// となりの1切れとの境目をなじませる幅（画面の高さの半分に対する割合）
	#define BORDER_WIDTH 0.006
	// ぼかしの長さがこれより短い所は、元のくっきりした画面を残す（ピクセル）
	#define MIN_BLUR_PIXELS 6.0

	// 1切れごとのぼかしの強さ（0番 = 画面の上、そこから右回り。0〜1）
	float _BulletGrazeBlurPowers[SECTOR_COUNT];
	// 一番強い時の、ぼかしの長さ（画面の高さに対する割合）
	float _BulletGrazeBlurLength;
	// ぼけ始める所と、一番ぼける所（0 = 画面の中心、1 = 画面の上下の縁）
	float _BulletGrazeBlurStart;
	float _BulletGrazeBlurEnd;

	// 何番目の1切れかを渡すと、ぼかしの強さを返す（-1番は7番、8番は0番と同じ）
	float GetPower(float sector)
	{
		return _BulletGrazeBlurPowers[(uint)(sector + SECTOR_COUNT) % SECTOR_COUNT];
	}

	// 画面のその場所の、ぼかしの向きと長さ（画面の高さに対する割合）
	float2 GetBlur(float2 uv)
	{
		// 画面の中心を0、上下の縁を1とした位置
		float2 position = (uv * 2.0 - 1.0) * float2(_ScreenParams.x / _ScreenParams.y, 1.0);
		float radius = max(length(position), 0.0001);

		// 上を0番として、右回りに何切れ目か（小さな数は、ちょうど中心で計算できなくなるのを防ぐ）
		float slice = atan2(position.x, position.y + 0.00001) / TWO_PI * SECTOR_COUNT;
		float sector = round(slice);

		// 境目に近い所だけ、となりの1切れの強さと混ぜる
		float fromCenter = slice - sector;
		float toBorder = (0.5 - abs(fromCenter)) * TWO_PI / SECTOR_COUNT * radius;
		float power = lerp(GetPower(sector + sign(fromCenter)), GetPower(sector), saturate(0.5 + toBorder / BORDER_WIDTH));

		// 弾が飛んできた向きにそってぼかす（画面の中心はねらう所なので、ぼかさない）
		float angle = sector * TWO_PI / SECTOR_COUNT;
		float2 direction = float2(sin(angle), cos(angle));
		return direction * power * smoothstep(_BulletGrazeBlurStart, _BulletGrazeBlurEnd, radius) * _BulletGrazeBlurLength;
	}

	// 弾が飛んできた向きにそって、少しずつずらした色を平均する
	half4 Blur(float2 uv, float lengthRate)
	{
		float2 blur = GetBlur(uv);
		half3 color = 0.0;

		if (dot(blur, blur) <= 0.0)
		{
			// ぼけない所は、元の色をそのまま使う（色を何度も読まないので軽い）
			color = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
		}
		else
		{
			float2 blurUV = blur * lengthRate * float2(_ScreenParams.y / _ScreenParams.x, 1.0);

			for (int i = 0; i < SAMPLE_COUNT; i++)
			{
				float2 offset = blurUV * ((i + 0.5) / SAMPLE_COUNT - 0.5);
				color += SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv + offset, 0).rgb / SAMPLE_COUNT;
			}
		}

		return half4(color, 1.0);
	}

	// 1回目：長くぼかす（色を読む間隔があくので、まだ少し縞になる）
	half4 FragLongBlur(Varyings input) : SV_Target
	{
		return Blur(input.texcoord, 1.0);
	}

	// 2回目：あいた間隔の分だけ短くぼかして、縞を消す
	half4 FragShortBlur(Varyings input) : SV_Target
	{
		return Blur(input.texcoord, 1.0 / SAMPLE_COUNT);
	}

	// 3回目：ぼかした画面を、ぼける所だけ元の画面に重ねる
	half4 FragOverlay(Varyings input) : SV_Target
	{
		half alpha = saturate(length(GetBlur(input.texcoord)) * _ScreenParams.y / MIN_BLUR_PIXELS);
		return half4(SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord, 0).rgb, alpha);
	}
	ENDHLSL

	SubShader
	{
		Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
		Cull Off
		ZWrite Off
		ZTest Always

		Pass
		{
			Name "BulletGrazeLongBlur"

			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment FragLongBlur
			ENDHLSL
		}

		Pass
		{
			Name "BulletGrazeShortBlur"

			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment FragShortBlur
			ENDHLSL
		}

		Pass
		{
			Name "BulletGrazeOverlay"
			Blend SrcAlpha OneMinusSrcAlpha, Zero One

			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment FragOverlay
			ENDHLSL
		}
	}
}
