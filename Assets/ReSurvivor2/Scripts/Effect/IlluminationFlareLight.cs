using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インフィルコード
/// 照明弾がステージを照らす光
/// URPで影を落とせる太陽（ディレクショナルライト）は１つだけなので、燃えている間はステージの太陽（月）と交代する
/// 照明弾からプレイヤーへ向かう光にするので、照明弾が揺れながら降りると、地面の影も一緒に動く
/// 照明弾が２発以上ある時は、１つの光にまとめて照らす
/// </summary>
public class IlluminationFlareLight : MonoBehaviour
{
	[Tooltip("ステージを照らすディレクショナルライト（影あり）")]
	[SerializeField] Light flareLight;
	[Tooltip("一番明るく燃えている時の光の強さ")]
	[SerializeField] float maxIntensity = 1.9f;
	[Tooltip("何発も重なった時に、１発の何倍の明るさまで上げるか")]
	[SerializeField] float maxTotalPower = 1.5f;
	[Tooltip("燃え尽きた後に、ステージの太陽（月）が元の明るさへ戻るまでの時間")]
	[SerializeField] float stageSunRestoreTime = 2.5f;
	[Tooltip("ステージの太陽がこの明るさ以上なら昼間とみなし、太陽と交代しない（空に照明弾が見えるだけにする）")]
	[SerializeField] float daySunIntensity = 1.5f;

	[Tooltip("今燃えている照明弾の光（先頭の１つが、まとめてステージを照らす）")]
	static readonly List<IlluminationFlareLight> burningLights = new List<IlluminationFlareLight>();
	[Tooltip("燃え尽きた後、ステージの太陽を元の明るさへ戻している途中の光")]
	static IlluminationFlareLight restoringLight = null;
	[Tooltip("ステージの太陽（月）")]
	static Light stageSun = null;
	[Tooltip("ステージの太陽の元の明るさ")]
	static float stageSunIntensity = 0.0f;

	[Tooltip("今の明るさ（0 = 消えている、1 = 一番明るい）")]
	float power = 0.0f;
	[Tooltip("ステージの太陽を戻し始めてからの時間")]
	float restoreElapsedTime = 0.0f;

	[Tooltip("リストの先頭")]
	const int FirstIndex = 0;
	[Tooltip("光の向きを計算できる最小の長さ")]
	const float MinDirectionLength = 0.01f;

	void Awake()
	{
		flareLight.enabled = false;
	}

	/// <summary>
	/// 燃え始め：ステージの太陽と交代する
	/// </summary>
	public void BeginBurn()
	{
		if (burningLights.Contains(this) == true)
		{
			return;
		}

		if (burningLights.Count == 0)
		{
			TakeOverStageSun();
		}

		burningLights.Add(this);
	}

	/// <summary>
	/// 今の明るさを決める（毎フレーム IlluminationFlare から呼ぶ）
	/// </summary>
	public void SetPower(float power)
	{
		this.power = power;
	}

	/// <summary>
	/// 燃え尽き：最後の１発なら、ステージの太陽をゆっくり元に戻す
	/// </summary>
	public void EndBurn()
	{
		if (burningLights.Remove(this) == false)
		{
			return;
		}

		flareLight.enabled = false;

		if (burningLights.Count == 0)
		{
			restoringLight = this;
			restoreElapsedTime = 0.0f;
			ReturnStageSun(0.0f);
		}
	}

	void LateUpdate()
	{
		if (restoringLight == this)
		{
			restoreElapsedTime += Time.deltaTime;
			float rate = Mathf.Clamp01(restoreElapsedTime / stageSunRestoreTime);
			ReturnStageSun(rate);

			if (1.0f <= rate)
			{
				restoringLight = null;
			}
		}

		if (burningLights.Count == 0)
		{
			return;
		}

		if (burningLights[FirstIndex] == this)
		{
			LightStage();
		}
		else
		{
			flareLight.enabled = false;
		}
	}

	void OnDisable()
	{
		EndBurn();

		//元に戻している途中で消される時は、すぐに元の明るさへ戻す
		if (restoringLight == this)
		{
			ReturnStageSun(1.0f);
			restoringLight = null;
		}
	}

	/// <summary>
	/// 燃えている全ての照明弾を１つの光にまとめて、プレイヤーのまわりを照らす
	/// </summary>
	void LightStage()
	{
		float totalPower = 0.0f;
		Vector3 weightedPosition = Vector3.zero;

		foreach (IlluminationFlareLight burningLight in burningLights)
		{
			totalPower += burningLight.power;
			weightedPosition += burningLight.transform.position * burningLight.power;
		}

		//明るい昼間は、照明弾で照らすと太陽の光が消えて不自然になるので交代しない
		bool isVisible = 0.0f < totalPower && IsDaytime() == false;
		flareLight.enabled = isVisible;

		if (isVisible == false)
		{
			return;
		}

		//影を落とす太陽を自分にする（先に燃えていた照明弾が消えて、先頭が入れ替わった時もここで引き継ぐ）
		RenderSettings.sun = flareLight;

		Vector3 flarePosition = weightedPosition / totalPower;
		Vector3 targetPosition = GetTargetPosition(flarePosition);
		Vector3 direction = targetPosition - flarePosition;

		if (direction.magnitude < MinDirectionLength)
		{
			direction = Vector3.down;
		}

		//クッキー（光の届く範囲の模様）の中心が、照明弾の真下の地面に来るように置く
		Vector3 groundPosition = new Vector3(flarePosition.x, targetPosition.y, flarePosition.z);
		flareLight.transform.SetPositionAndRotation(groundPosition, Quaternion.LookRotation(direction, Vector3.forward));
		flareLight.intensity = maxIntensity * Mathf.Min(totalPower, maxTotalPower);
	}

	/// <summary>
	/// 光を向ける場所（プレイヤーの足元。プレイヤーがいない時は照明弾の真下）
	/// </summary>
	Vector3 GetTargetPosition(Vector3 flarePosition)
	{
		if (PlayerManagerPresenter.SingletonInstance != null)
		{
			return PlayerManagerPresenter.SingletonInstance.transform.position;
		}

		return new Vector3(flarePosition.x, 0.0f, flarePosition.z);
	}

	/// <summary>
	/// 太陽が明るい昼間のステージか？
	/// </summary>
	bool IsDaytime()
	{
		return stageSun != null && daySunIntensity <= stageSunIntensity;
	}

	/// <summary>
	/// ステージの太陽を消して、照明弾の光を太陽にする
	/// </summary>
	void TakeOverStageSun()
	{
		if (restoringLight != null)
		{
			//前の照明弾が太陽を戻している途中なら、覚えてある元の明るさをそのまま使う
			restoringLight = null;
		}
		else
		{
			stageSun = RenderSettings.sun;
			stageSunIntensity = stageSun != null ? stageSun.intensity : 0.0f;
		}

		if (IsDaytime() == true)
		{
			return;
		}

		if (stageSun != null)
		{
			stageSun.enabled = false;
		}
	}

	/// <summary>
	/// ステージの太陽を元に戻す（rate：0 = 真っ暗、1 = 元の明るさ）
	/// </summary>
	void ReturnStageSun(float rate)
	{
		//ステージが切り替わって太陽が無くなった時は、新しいステージの太陽に触らない
		if (stageSun == null || IsDaytime() == true)
		{
			return;
		}

		stageSun.enabled = true;
		stageSun.intensity = stageSunIntensity * rate;
		RenderSettings.sun = stageSun;
	}
}
