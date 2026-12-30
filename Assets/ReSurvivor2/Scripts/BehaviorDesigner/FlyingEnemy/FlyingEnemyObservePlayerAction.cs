using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

/// <summary>
/// インフィルコード
/// フライングエネミーがプレイヤーに近づきすぎず、距離を取って観測するタスク（偵察ドローン用）
/// </summary>
[TaskCategory("FlyingEnemy")]
public class FlyingEnemyObservePlayerAction : Action
{
	FlyingEnemyPresenter flyingEnemy;

	[Header("距離")]
	[UnityEngine.Tooltip("プレイヤーがこの距離（m）より近いと離れる")]
	[SerializeField] float minDistance = 8.0f;
	[UnityEngine.Tooltip("プレイヤーがこの距離（m）より遠いと近づく")]
	[SerializeField] float maxDistance = 14.0f;

	[Header("移動")]
	[UnityEngine.Tooltip("エネミーの移動スピード")]
	[SerializeField] float moveSpeed = 3.0f;
	[UnityEngine.Tooltip("プレイヤーの方を向く速さ")]
	const float RotateSpeed = 5.0f;

	[Header("障害物")]
	[UnityEngine.Tooltip("進む先に障害物があるか？を調べる球の半径（m）")]
	const float ObstacleCheckRadius = 0.7f;
	[UnityEngine.Tooltip("進む先に障害物があるか？を調べる距離（m）")]
	const float ObstacleCheckDistance = 1.5f;

	[Header("時間")]
	[UnityEngine.Tooltip("このタスクを続ける時間（秒）（終わると、ビヘイビアツリーが追跡範囲内か？から調べ直す）")]
	const float ObserveTime = 1.0f;
	float countTime = 0.0f;

	// Taskが処理される直前に呼ばれる
	public override void OnStart()
	{
		flyingEnemy = this.GetComponent<FlyingEnemyPresenter>();
		countTime = 0.0f;
	}

	// 更新時に呼ばれる
	public override TaskStatus OnUpdate()
	{
		//ゲームクリアーおよびゲームオーバーシーンに遷移した際に必要となる処理
		if (flyingEnemy.TargetPlayer == null)
		{
			return TaskStatus.Failure;
		}

		countTime = countTime + Time.deltaTime;
		if (ObserveTime <= countTime)
		{
			return TaskStatus.Success;
		}

		//観測中
		return TaskStatus.Running;
	}

	public override void OnFixedUpdate()
	{
		//ゲームクリアーおよびゲームオーバーシーンに遷移した際に必要となる処理
		if (flyingEnemy.TargetPlayer == null)
		{
			return;
		}

		//プレイヤーへの向きベクトル（高さは変えないので、水平方向だけにする）
		Vector3 playerDirection = flyingEnemy.TargetPlayer.transform.position - flyingEnemy.transform.position;
		playerDirection.y = 0.0f;
		//プレイヤーの真上にいる時は、向きが決まらないので動かさない
		if (playerDirection == Vector3.zero)
		{
			return;
		}

		RotateToDirectionPlayer(playerDirection);
		KeepDistance(playerDirection);
	}

	/// <summary>
	/// プレイヤーの方を向く
	/// </summary>
	/// <param name="playerDirection">プレイヤーへの向きベクトル</param>
	void RotateToDirectionPlayer(Vector3 playerDirection)
	{
		Quaternion lookRotation = Quaternion.LookRotation(playerDirection, Vector3.up);
		flyingEnemy.transform.rotation = Quaternion.Lerp(flyingEnemy.transform.rotation, lookRotation, Time.deltaTime * RotateSpeed);
	}

	/// <summary>
	/// プレイヤーとの距離を保つ
	/// </summary>
	/// <param name="playerDirection">プレイヤーへの向きベクトル</param>
	void KeepDistance(Vector3 playerDirection)
	{
		float distance = playerDirection.magnitude;
		Vector3 moveDirection = Vector3.zero;

		if (distance < minDistance)
		{
			//近すぎるので離れる
			moveDirection = -playerDirection.normalized;
		}
		else if (maxDistance < distance || flyingEnemy.FlyingEnemyModel.IsObserving == false)
		{
			//遠すぎる時と、プレイヤーが見えていない時は近づく
			moveDirection = playerDirection.normalized;
		}

		//進む先に障害物がある時は、その場で止まる
		if (IsObstacle(moveDirection) == true)
		{
			moveDirection = Vector3.zero;
		}

		flyingEnemy.Rigidbody.velocity = moveDirection * moveSpeed;
	}

	/// <summary>
	/// 進む先に障害物があるか？
	/// </summary>
	/// <param name="moveDirection">進む方向</param>
	bool IsObstacle(Vector3 moveDirection)
	{
		RaycastHit hit;
		return Physics.SphereCast(flyingEnemy.transform.position, ObstacleCheckRadius, moveDirection, out hit, ObstacleCheckDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
	}
}
