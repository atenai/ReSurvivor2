using System;
using UnityEngine;

/// <summary>
/// インフィルコード
/// 弾がプレイヤーをかすめた方向だけ画面をぼかすために、ぼかしの強さを計算して、シェーダーへ渡すクラス
/// ・画面を、切ったピザのように中心から8つに分けて、弾が飛んできた方向の1切れだけをぼかす
/// ・何発も続けてかすめるほど、その1切れのぼかしが強くなる
/// </summary>
/// <remarks>
/// 実際に画面をぼかすのは、BulletGrazeBlurRendererFeature と BulletGrazeBlur.shader
/// </remarks>
[Serializable]
public class BulletGrazeBlur
{
	/// <summary>画面を分ける数（BulletGrazeBlur.shaderのSECTOR_COUNTと同じ数にする）</summary>
	const int SectorCount = 8;
	/// <summary>1周の角度</summary>
	const float FullAngle = 360.0f;
	/// <summary>1切れの角度</summary>
	const float SectorAngle = FullAngle / SectorCount;
	/// <summary>一番強いぼかしの強さ</summary>
	const float MaxPower = 1.0f;
	/// <summary>覚えておく弾の数（いっぱいになったら、一番古い弾と入れ替える）</summary>
	const int GrazeCount = 32;

	/// <summary>シェーダーへ渡す、1切れごとのぼかしの強さ（0番 = 画面の上、そこから右回り）</summary>
	static readonly int PowersId = Shader.PropertyToID("_BulletGrazeBlurPowers");
	/// <summary>シェーダーへ渡す、一番強い1切れの強さ（0 = どこもぼかさない）</summary>
	public static readonly int StrongestPowerId = Shader.PropertyToID("_BulletGrazeBlurStrongestPower");

	[Tooltip("弾が1発かすめた時に、増えるぼかしの強さ（1 = 一番強い）")]
	[SerializeField, Range(0.0f, 1.0f)] float grazePower = 0.3f;
	[Tooltip("1発分のぼかしが、だんだん弱くなって消えるまでの時間（秒）")]
	[SerializeField, Min(0.01f)] float fadeTime = 2.0f;
	[Tooltip("ぼかしの強さが、0から一番強くなるまでの時間（秒）（急に切り替わって、ちらつかないようにする）")]
	[SerializeField, Min(0.01f)] float changeTime = 0.15f;

	/// <summary>プレイヤーから見た、弾が飛んできた方向（ワールド座標）</summary>
	Vector3[] fromDirections = new Vector3[GrazeCount];
	/// <summary>1発分のぼかしが消えるまでの、残り時間</summary>
	float[] remainingTimes = new float[GrazeCount];
	/// <summary>次の弾を入れる場所</summary>
	int nextIndex = 0;
	/// <summary>1切れごとの、目標のぼかしの強さ（その方向からかすめた弾の、強さの合計）</summary>
	float[] targetPowers = new float[SectorCount];
	/// <summary>1切れごとの、今のぼかしの強さ</summary>
	float[] powers = new float[SectorCount];
	/// <summary>ぼかしている途中か？</summary>
	bool isBlurring = false;

	/// <summary>
	/// かすめた弾を1発加える
	/// </summary>
	/// <param name="fromDirection">プレイヤーから見た、弾が飛んできた方向（ワールド座標）</param>
	public void Add(Vector3 fromDirection)
	{
		fromDirections[nextIndex] = fromDirection;
		remainingTimes[nextIndex] = fadeTime;
		nextIndex = (nextIndex + 1) % GrazeCount;
		isBlurring = true;
	}

	/// <summary>
	/// ぼかしの強さを更新する（毎フレーム呼ぶ）
	/// </summary>
	/// <param name="cameraTransform">プレイヤーのカメラ（振り向いた時に、ぼかす場所も変える）</param>
	public void Update(Transform cameraTransform)
	{
		if (isBlurring == false || Time.deltaTime <= 0.0f)
		{
			return;
		}

		//同じ方向からかすめた弾の強さを合計する（かすめる回数が多いほど、強くなる）
		Array.Clear(targetPowers, 0, SectorCount);
		for (int i = 0; i < GrazeCount; i++)
		{
			if (remainingTimes[i] <= 0.0f)
			{
				continue;
			}

			remainingTimes[i] = Mathf.Max(0.0f, remainingTimes[i] - Time.deltaTime);
			targetPowers[GetSector(fromDirections[i], cameraTransform)] += grazePower * remainingTimes[i] / fadeTime;
		}

		float strongestPower = 0.0f;
		for (int i = 0; i < SectorCount; i++)
		{
			powers[i] = Mathf.MoveTowards(powers[i], Mathf.Min(MaxPower, targetPowers[i]), Time.deltaTime / changeTime);
			strongestPower = Mathf.Max(strongestPower, powers[i]);
		}

		Shader.SetGlobalFloatArray(PowersId, powers);
		Shader.SetGlobalFloat(StrongestPowerId, strongestPower);
		isBlurring = 0.0f < strongestPower;
	}

	/// <summary>
	/// 弾が飛んできた方向が、画面の何番目の1切れになるか調べる
	/// </summary>
	/// <returns>0 = 画面の上（正面から）、2 = 右（右から）、4 = 下（後ろから）、6 = 左（左から）、間の番号 = ななめ</returns>
	int GetSector(Vector3 fromDirection, Transform cameraTransform)
	{
		//カメラが上や下を向いていても、水平な向きだけで考える
		Vector3 cameraForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
		Vector3 from = Vector3.ProjectOnPlane(fromDirection, Vector3.up);
		//カメラの正面から、右回りに何度か（0〜360）
		float angle = Mathf.Repeat(Vector3.SignedAngle(cameraForward, from, Vector3.up), FullAngle);
		return Mathf.RoundToInt(angle / SectorAngle) % SectorCount;
	}

	/// <summary>
	/// ぼかしをすぐに止める（プレイヤーがいなくなった後に、ぼけたまま残らないようにする）
	/// </summary>
	public void Stop()
	{
		Array.Clear(remainingTimes, 0, GrazeCount);
		Array.Clear(powers, 0, SectorCount);
		Shader.SetGlobalFloat(StrongestPowerId, 0.0f);
		isBlurring = false;
	}
}
