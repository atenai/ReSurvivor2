using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// エネミーの残弾数が残っていないか？を調べるクラス
/// </summary>
[TaskCategory("GroundEnemy")]
public class CanGroundEnemyReloadConditional : Conditional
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
        if (groundEnemy.GroundEnemyModel.CurrentMagazine <= 0)
        {
            return TaskStatus.Success;
        }

        return TaskStatus.Failure;
    }
}