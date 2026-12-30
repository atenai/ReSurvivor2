using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// エネミーが死んだか？判別するタスク
/// </summary>
[TaskCategory("GroundEnemy")]
public class CanGroundEnemyDeadConditional : Conditional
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
		if (groundEnemy.GroundEnemyModel.HP.IsDead == true)
		{
			return TaskStatus.Success;
		}
		else
		{
			return TaskStatus.Failure;
		}
	}
}