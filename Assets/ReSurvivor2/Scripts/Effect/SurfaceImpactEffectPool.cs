using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// インフィルコード
/// ステージの物に弾が当たった時の、着弾エフェクトのプール（材質ごとに１つずつ、EffectManager の子に置く）
/// </summary>
public class SurfaceImpactEffectPool : MonoBehaviour
{
	[Tooltip("この材質の着弾エフェクト")]
	[SerializeField] SurfaceImpactEffect prefab;

	ObjectPool<SurfaceImpactEffect> objectPool;

	[Tooltip("最初に作っておく数（足りない時は、その場で作り足す）")]
	const int DefaultCapacity = 24;
	[Tooltip("プールに入れておく数の上限")]
	const int MaxCount = 120;

	/// <summary>
	/// オブジェクトプールの初期化処理
	/// </summary>
	void Start()
	{
		//オブジェクトプールの設定
		objectPool = new ObjectPool<SurfaceImpactEffect>
		(
			OnCreatePoolObject,
			OnTakeFromPool,
			OnReturnedToPool,
			OnDestroyPoolObject,
			true,//必ずtrueにする（二重Releaseが即例外で分かるので、原因特定が一気に楽になります。）
			DefaultCapacity,
			MaxCount
		);

		//オブジェクトプールのゲームオブジェクトを初期生成する
		List<SurfaceImpactEffect> initEffectList = new List<SurfaceImpactEffect>();
		for (int i = 0; i < DefaultCapacity; i++)
		{
			initEffectList.Add(objectPool.Get());
		}

		foreach (SurfaceImpactEffect initEffect in initEffectList)
		{
			objectPool.Release(initEffect);
		}
	}

	/// <summary>
	/// プールに空きが無い時に新たに生成する処理
	/// </summary>
	SurfaceImpactEffect OnCreatePoolObject()
	{
		return Instantiate(prefab, this.transform);
	}

	/// <summary>
	/// プールから取り出す時の処理
	/// </summary>
	void OnTakeFromPool(SurfaceImpactEffect surfaceImpactEffect)
	{
		surfaceImpactEffect.gameObject.SetActive(true);
	}

	/// <summary>
	/// プールに返却する時の処理
	/// </summary>
	void OnReturnedToPool(SurfaceImpactEffect surfaceImpactEffect)
	{
		surfaceImpactEffect.gameObject.SetActive(false);
	}

	/// <summary>
	/// プールの上限より多くなった時に破棄する処理
	/// </summary>
	void OnDestroyPoolObject(SurfaceImpactEffect surfaceImpactEffect)
	{
		Destroy(surfaceImpactEffect.gameObject);
	}

	/// <summary>
	/// 着弾エフェクトを取り出して、再生する
	/// </summary>
	public void GetGameObject(Vector3 position, Quaternion rotation)
	{
		SurfaceImpactEffect surfaceImpactEffect = objectPool.Get();
		surfaceImpactEffect.transform.SetPositionAndRotation(position, rotation);
		surfaceImpactEffect.Play(this);
	}

	/// <summary>
	/// 着弾エフェクトをプールに返却する
	/// </summary>
	public void ReleaseGameObject(SurfaceImpactEffect surfaceImpactEffect)
	{
		objectPool.Release(surfaceImpactEffect);
	}
}
