using System.Collections;
using UnityEngine;

/// <summary>
/// インフィルコード
/// ステージの物に弾が当たった時の、着弾エフェクト１つ（再生が終わったら、自分が出てきたプールに戻る）
/// </summary>
public class SurfaceImpactEffect : MonoBehaviour
{
	[Tooltip("着弾エフェクトのパーティクル（子のパーティクルも一緒に再生される）")]
	[SerializeField] ParticleSystem particle;

	[Tooltip("戻る先のプール")]
	SurfaceImpactEffectPool pool;

	/// <summary>
	/// 着弾エフェクトを再生
	/// </summary>
	public void Play(SurfaceImpactEffectPool surfaceImpactEffectPool)
	{
		pool = surfaceImpactEffectPool;
		particle.Play();
		StartCoroutine(WaitAndReturn());
	}

	/// <summary>
	/// 粒が全部消えるのを待って、プールに戻る
	/// </summary>
	IEnumerator WaitAndReturn()
	{
		while (particle.IsAlive(true) == true)
		{
			yield return null;
		}

		pool.ReleaseGameObject(this);
	}
}
