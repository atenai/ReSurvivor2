using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// インフィルコード
/// 爆発のレンズフレア
/// 爆発した瞬間に、カメラのレンズいっぱいに光の筋や丸いボケを出して、だんだん消す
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
	[Tooltip("爆発のたびに、この中から1つを選んで光らせる（空なら、レンズフレアに入っている設定のまま光らせる）")]
	[SerializeField] LensFlareDataSRP[] patterns = new LensFlareDataSRP[0];
	[Tooltip("爆発のプレファブが先に消えても、最後まで光らせるか")]
	[SerializeField] bool isKeepAfterExplosion = false;

	[Tooltip("一番明るい時の明るさ")]
	float maxIntensity = 0.0f;
	[Tooltip("爆発してからの時間")]
	float elapsedTime = 0.0f;

	void Awake()
	{
		maxIntensity = lensFlare.intensity;

		if (0 < patterns.Length)
		{
			lensFlare.lensFlareData = patterns[Random.Range(0, patterns.Length)];
		}
	}

	void OnEnable()
	{
		elapsedTime = 0.0f;
		lensFlare.enabled = true;
		ApplyIntensity();
	}

	void Start()
	{
		if (isKeepAfterExplosion == false)
		{
			return;
		}

		//爆発のプレファブと一緒に消えないように親から離し、光り終わったら自分で消える
		transform.SetParent(null);
		Destroy(gameObject, flashTime);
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
