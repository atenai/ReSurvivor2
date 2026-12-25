using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 爆発のレンズフレア
/// 爆発した瞬間に、カメラのレンズいっぱいに光の筋を走らせて、すぐに消す
/// 爆発のプレファブの子に付けておくだけで動く
/// </summary>
[RequireComponent(typeof(LensFlareComponentSRP))]
public class ExplosionLensFlare : MonoBehaviour
{
	[Tooltip("爆発のレンズフレア")]
	[SerializeField] LensFlareComponentSRP lensFlare;
	[Tooltip("爆発してからレンズフレアが消えるまでの時間（秒）")]
	[SerializeField] float flashTime = 0.45f;
	[Tooltip("明るさの変わり方（横：0 = 爆発した瞬間、1 = 消える時。縦：1 = 一番明るい）")]
	[SerializeField] AnimationCurve flashCurve = AnimationCurve.EaseInOut(0.0f, 1.0f, 1.0f, 0.0f);

	[Tooltip("一番明るい時の明るさ")]
	float maxIntensity = 0.0f;
	[Tooltip("爆発してからの時間")]
	float elapsedTime = 0.0f;

	void Awake()
	{
		maxIntensity = lensFlare.intensity;
	}

	void OnEnable()
	{
		elapsedTime = 0.0f;
		lensFlare.enabled = true;
		ApplyIntensity();
	}

	void Update()
	{
		elapsedTime += Time.deltaTime;
		ApplyIntensity();

		if (flashTime <= elapsedTime)
		{
			lensFlare.enabled = false;
		}
	}

	/// <summary>
	/// 爆発してからの時間に合わせて、レンズフレアの明るさを変える
	/// </summary>
	void ApplyIntensity()
	{
		lensFlare.intensity = maxIntensity * flashCurve.Evaluate(elapsedTime / flashTime);
	}
}
