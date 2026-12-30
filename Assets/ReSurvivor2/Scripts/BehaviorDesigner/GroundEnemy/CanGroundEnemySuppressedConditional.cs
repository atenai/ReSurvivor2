using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

/// <summary>
/// インフィルコード
/// エネミーが制圧中か？を調べるタスク
/// </summary>
[TaskCategory("GroundEnemy")]
public class CanGroundEnemySuppressedConditional : Conditional
{
	[UnityEngine.Tooltip("このタスクを動かしている地上敵")]
	GroundEnemyPresenter groundEnemy;

	/// <summary>
	/// タスクが処理される直前に呼ばれる（調べる地上敵を取得する）
	/// </summary>
	public override void OnStart()
	{
		groundEnemy = this.GetComponent<GroundEnemyPresenter>();
	}

	/// <summary>
	/// 更新時に呼ばれる（制圧中か？を調べる）
	/// </summary>
	/// <returns>制圧中ならSuccess（次の制圧中のタスクへ進む）、制圧中でなければFailure（追跡や見回りへ進む）</returns>
	public override TaskStatus OnUpdate()
	{
		if (groundEnemy.GroundEnemyModel.Suppression.IsSuppressed == true)
		{
			return TaskStatus.Success;
		}

		return TaskStatus.Failure;
	}
}
