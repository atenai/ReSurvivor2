using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// エネミーがターゲットから特定の距離範囲外か？を調べるクラス
/// ターゲットが離れすぎた際は距離を詰める
/// </summary>
[TaskCategory("GroundEnemy")]
public class CanGroundEnemyAwayFromTheTargetConditional : Conditional
{
	GroundEnemyPresenter groundEnemy;

	// Taskが処理される直前に呼ばれる
	public override void OnStart()
	{
		groundEnemy = this.GetComponent<GroundEnemyPresenter>();
	}

	// 更新時に呼ばれる
	public override TaskStatus OnUpdate()
	{
		// groundEnemy が破棄されている可能性をチェック
		if (groundEnemy == null)
		{
			return TaskStatus.Failure;
		}

		//ゲームクリアーおよびゲームオーバーシーンに遷移した際に必要となる処理
		if (groundEnemy.TargetPlayer == null)
		{
			Debug.Log("<color=red>プレイヤーが破棄されています</color>");
			return TaskStatus.Failure;
		}

		//距離を求める
		float sqrCurrentDistance = Vector3.SqrMagnitude(groundEnemy.TargetPlayer.transform.position - groundEnemy.transform.position);
		//Debug.Log("<color=red>sqrCurrentDistance : " + sqrCurrentDistance + "</color>");

		//↑の値が特定の範囲以上だとtrue、範囲以内だとfalse
		if (sqrCurrentDistance < groundEnemy.GroundEnemyModel.EngagementDistance * groundEnemy.GroundEnemyModel.EngagementDistance)
		{
			//範囲以内
			return TaskStatus.Failure;
		}

		//範囲以上
		return TaskStatus.Success;
	}
}