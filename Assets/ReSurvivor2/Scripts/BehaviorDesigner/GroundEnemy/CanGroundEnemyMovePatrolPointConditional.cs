using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// エネミーがパトロールする為にプレイヤーを追跡中では無いか？を判別するタスク
/// </summary>
[TaskCategory("GroundEnemy")]
public class CanGroundEnemyMovePatrolPointConditional : Conditional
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
		if (groundEnemy.IsGrounded == false)
		{
			//地面に接触していない
			return TaskStatus.Failure;
		}

		//地面に接触している
		return TaskStatus.Success;
	}
}