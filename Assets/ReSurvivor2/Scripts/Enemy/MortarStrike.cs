using UnityEngine;

/// <summary>
/// インフィルコード
/// 迫撃砲の支援射撃
/// 偵察ドローンに付ける。ドローンがプレイヤーを観測している間、プレイヤーを狙った砲弾を、ステージの上空から一定の間隔で落とす
/// </summary>
public class MortarStrike : MonoBehaviour
{
	[Tooltip("プレイヤーを観測する空中敵")]
	[SerializeField] FlyingEnemyPresenter flyingEnemyPresenter;
	[Tooltip("砲弾のプレファブ")]
	[SerializeField] MortarShell mortarShellPrefab;

	[Header("間隔")]
	[Tooltip("観測を始めてから、最初の砲弾が落ち始めるまでの時間（秒）")]
	[SerializeField] float firstShellTime = 2.0f;
	[Tooltip("次の砲弾が落ち始めるまでの間隔（秒）")]
	[SerializeField] float shellIntervalTime = 3.0f;
	[Tooltip("次の砲弾が落ち始めるまでの残り時間（秒）")]
	float shellCountTime = 0.0f;

	[Header("位置")]
	[Tooltip("砲弾が落ち始める高さ（プレイヤーからの高さ、m）")]
	[SerializeField] float shellStartHeight = 60.0f;
	[Tooltip("砲弾が落ち始める位置を、プレイヤーの真上からドローンの方へずらす距離（m）（真上だとプレイヤーから見えないので、斜めに落とす）")]
	[SerializeField] float shellStartDistance = 12.0f;
	[Tooltip("着弾地点のばらつき（プレイヤーからこの距離（m）以内に落ちる）")]
	[SerializeField] float scatterRadius = 2.0f;

	/// <summary>
	/// 初期化処理
	/// </summary>
	void Start()
	{
		shellCountTime = firstShellTime;
	}

	/// <summary>
	/// 更新処理
	/// </summary>
	void Update()
	{
		//プレイヤーを見失ったら、次に見つけた時に最初から数え直す
		if (flyingEnemyPresenter.FlyingEnemyModel.IsObserving == false)
		{
			shellCountTime = firstShellTime;
			return;
		}

		//ゲームクリアーおよびゲームオーバーシーンに遷移した際に必要となる処理
		if (flyingEnemyPresenter.TargetPlayer == null)
		{
			return;
		}

		shellCountTime = shellCountTime - Time.deltaTime;
		const float endCountTime = 0.0f;
		if (shellCountTime <= endCountTime)
		{
			shellCountTime = shellIntervalTime;
			DropShell();
		}
	}

	/// <summary>
	/// 今のプレイヤーの位置を狙って、上空から砲弾を落とす
	/// </summary>
	void DropShell()
	{
		Vector3 playerPosition = flyingEnemyPresenter.TargetPlayer.transform.position;

		//半径1の円の中のランダムな位置を使って、着弾地点をばらつかせる
		Vector2 scatter = Random.insideUnitCircle * scatterRadius;
		Vector3 targetPosition = playerPosition + new Vector3(scatter.x, 0.0f, scatter.y);

		//プレイヤーから見たドローンの方向（水平方向だけ）
		Vector3 droneDirection = this.transform.position - playerPosition;
		droneDirection.y = 0.0f;
		droneDirection.Normalize();

		Vector3 startPosition = targetPosition + Vector3.up * shellStartHeight + droneDirection * shellStartDistance;
		MortarShell mortarShell = Instantiate(mortarShellPrefab, startPosition, Quaternion.identity);
		mortarShell.SetTarget(targetPosition);
	}
}
