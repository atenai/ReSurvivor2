using UnityEngine;

/// <summary>
/// インフィルコード
/// 迫撃砲の砲弾
/// 上空から着弾地点へまっすぐ落ちて、途中で何かに当たるか、着弾地点に着くと爆発する
/// </summary>
public class MortarShell : MonoBehaviour
{
	[Header("落下")]
	[Tooltip("落ちる速さ（m/秒）")]
	[SerializeField] float fallSpeed = 30.0f;
	[Tooltip("着弾地点")]
	Vector3 targetPosition;
	[Tooltip("弾の後ろに残る煙の筋と火花（爆発した後も、消えるまで空に残す）")]
	[SerializeField] ParticleSystem[] trailParticles;

	[Header("爆発")]
	[Tooltip("爆発エフェクトのプレファブ")]
	[SerializeField] GameObject explosionEffectPrefab;
	[Tooltip("爆発エフェクトの終了時間")]
	[SerializeField] float explosionEffectDestroyTime = 1.0f;

	[Tooltip("爆発のSEプレファブ")]
	[SerializeField] GameObject explosionSePrefab;
	[Tooltip("爆発のSE終了時間")]
	[SerializeField] float explosionSeDestroyTime = 1.0f;

	[Tooltip("爆発のあたり判定プレファブ")]
	[SerializeField] GameObject explosionColliderPrefab;
	[Tooltip("爆発のあたり判定の終了時間")]
	[SerializeField] float explosionColliderDestroyTime = 1.0f;

	/// <summary>
	/// 着弾地点を決めて、砲弾の先をその方向へ向ける
	/// </summary>
	/// <param name="targetPosition">着弾地点</param>
	public void SetTarget(Vector3 targetPosition)
	{
		this.targetPosition = targetPosition;
		this.transform.rotation = Quaternion.LookRotation(targetPosition - this.transform.position);
	}

	/// <summary>
	/// 更新処理
	/// </summary>
	void Update()
	{
		Vector3 currentPosition = this.transform.position;
		Vector3 nextPosition = Vector3.MoveTowards(currentPosition, targetPosition, fallSpeed * Time.deltaTime);

		//落ちるのが速いので、今の位置から次の位置までの間に物があるか？を線で調べる（屋根などに当たったら、そこで爆発する）
		RaycastHit hit;
		if (Physics.Linecast(currentPosition, nextPosition, out hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) == true)
		{
			Explosion(hit.point);
			return;
		}

		this.transform.position = nextPosition;
		if (nextPosition == targetPosition)
		{
			Explosion(targetPosition);
		}
	}

	/// <summary>
	/// 爆発
	/// </summary>
	/// <param name="position">爆発する位置</param>
	void Explosion(Vector3 position)
	{
		//SEオブジェクトを生成する
		GameObject se = Instantiate(explosionSePrefab, position, Quaternion.identity);
		Destroy(se, explosionSeDestroyTime);

		//爆発エフェクトオブジェクトを生成する
		GameObject effect = Instantiate(explosionEffectPrefab, position, Quaternion.identity);
		Destroy(effect, explosionEffectDestroyTime);

		//爆発のあたり判定オブジェクトを生成する
		GameObject explosionCollider = Instantiate(explosionColliderPrefab, position, Quaternion.identity);
		Destroy(explosionCollider, explosionColliderDestroyTime);

		ReleaseTrail();
		Destroy(this.gameObject);
	}

	/// <summary>
	/// 煙の筋を砲弾から切り離して、砲弾が消えた後も空に残す
	/// （新しい粒を止めるだけ。残った粒が全部消えると、パーティクルの Stop Action（Destroy）で自動で消える）
	/// </summary>
	void ReleaseTrail()
	{
		foreach (ParticleSystem trailParticle in trailParticles)
		{
			trailParticle.transform.SetParent(null);
			trailParticle.Stop();
		}
	}
}
