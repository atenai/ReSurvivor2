using UnityEngine;

/// <summary>
/// インフィルコード
/// 撃たれると爆発するドラム缶
/// （地雷と同じやり方で、弾が当たった銃が Explosion() を呼ぶ。触れただけでは爆発しない）
/// </summary>
public class ExplosiveDrum : MonoBehaviour
{
	[Header("爆発の見た目")]
	[Tooltip("爆発エフェクトのプレファブ")]
	[SerializeField] GameObject explosionEffectPrefab = null;
	[Tooltip("爆発エフェクトを消すまでの時間（秒）。大きいほど長く残る")]
	[SerializeField] float explosionEffectDestroyTime = 1.0f;

	[Header("爆発の音")]
	[Tooltip("爆発の音（SE）のプレファブ")]
	[SerializeField] GameObject explosionSePrefab = null;
	[Tooltip("爆発の音（SE）を消すまでの時間（秒）。音の長さより短いと、途中で切れる")]
	[SerializeField] float explosionSeDestroyTime = 1.0f;

	[Header("爆発の当たり判定")]
	[Tooltip("爆発の当たり判定のプレファブ。ダメージと爆発の広さは、このプレファブの側で決める")]
	[SerializeField] GameObject explosionColliderPrefab = null;
	[Tooltip("爆発の当たり判定を消すまでの時間（秒）")]
	[SerializeField] float explosionColliderDestroyTime = 1.0f;
	[Tooltip("爆発の中心の高さ（m）。ドラム缶の底から測る。0.44 でドラム缶の真ん中")]
	[SerializeField] float explosionHeight = 0.44f;

	[Tooltip("もう爆発したか？（ショットガンの弾が同時に何発も当たっても、1回だけ爆発させるための目印）")]
	bool isExploded = false;

	/// <summary>
	/// 爆発
	/// </summary>
	public void Explosion()
	{
		//もう爆発していたら何もしない（Destroy で消えるのはフレームの最後なので、同じ瞬間に何度も呼ばれることがある）
		if (isExploded == true)
		{
			return;
		}
		isExploded = true;

		//爆発の中心の位置（ドラム缶の底から、傾きに合わせて上へずらす）
		Vector3 explosionPosition = this.transform.position + (this.transform.up * explosionHeight);

		if (explosionSePrefab != null)
		{
			//爆発の音を生成し、時間がたったら消す
			GameObject se = Instantiate(explosionSePrefab, explosionPosition, Quaternion.identity);
			Destroy(se, explosionSeDestroyTime);
		}

		if (explosionEffectPrefab != null)
		{
			//爆発エフェクトを生成し、時間がたったら消す
			GameObject effect = Instantiate(explosionEffectPrefab, explosionPosition, Quaternion.identity);
			Destroy(effect, explosionEffectDestroyTime);
		}

		if (explosionColliderPrefab != null)
		{
			//爆発の当たり判定を生成する（この中にいる敵とプレイヤーがダメージを受ける）
			GameObject explosionCollider = Instantiate(explosionColliderPrefab, explosionPosition, Quaternion.identity);
			//ドラム缶を爆発させるのはプレイヤーの銃だけなので、プレイヤーの攻撃による爆発にする
			explosionCollider.GetComponent<MineExplosionCollider>().SetPlayerAttack();
			Destroy(explosionCollider, explosionColliderDestroyTime);
		}

		//ドラム缶を消す
		Destroy(this.gameObject);
	}
}
