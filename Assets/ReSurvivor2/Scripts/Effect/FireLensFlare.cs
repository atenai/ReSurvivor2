using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// インフィルコード
/// 炎のレンズフレア
/// 炎のゆらぎに合わせて、カメラのレンズに映る光の筋をちらつかせる
/// 炎のプレファブの子に付けておくだけで動く
/// </summary>
[RequireComponent(typeof(LensFlareComponentSRP))]
public class FireLensFlare : MonoBehaviour
{
	[Tooltip("炎のレンズフレア")]
	[SerializeField] LensFlareComponentSRP lensFlare;
	[Tooltip("ちらつきの大きさ（0 = ちらつかない、1 = 消えるまで暗くなる）")]
	[SerializeField] float flickerStrength = 0.6f;
	[Tooltip("ちらつきの速さ")]
	[SerializeField] float flickerSpeed = 5.0f;
	[Tooltip("大きな炎でも、レンズフレアをこの倍率より大きくしない")]
	[SerializeField] float maxFireScale = 1.5f;

	[Tooltip("ちらつきで暗くなっていない時の明るさ")]
	float maxIntensity = 0.0f;
	[Tooltip("炎ごとにちらつき方を変えるための乱数")]
	float randomSeed = 0.0f;

	[Tooltip("乱数の最大値")]
	const float RandomSeedMax = 100.0f;

	void Awake()
	{
		randomSeed = Random.Range(0.0f, RandomSeedMax);

		//小さな炎は弱く、大きな炎は強く光らせる
		float fireScale = Mathf.Min(transform.lossyScale.y, maxFireScale);
		lensFlare.scale *= fireScale;
		maxIntensity = lensFlare.intensity * fireScale;
	}

	void Update()
	{
		float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, randomSeed);
		lensFlare.intensity = maxIntensity * (1.0f - flickerStrength * noise);
	}
}
