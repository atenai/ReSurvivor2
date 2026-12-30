using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

/// <summary>
/// インフィルコード
/// 制圧中のタスク（その場で身をかがめて、移動・射撃・リロード・グレネードを何もできなくする）
/// </summary>
[TaskCategory("GroundEnemy")]
public class GroundEnemySuppressedAction : Action
{
	[UnityEngine.Tooltip("このタスクを動かしている地上敵")]
	GroundEnemyPresenter groundEnemy;

	/// <summary>
	/// タスクが処理される直前に呼ばれる（リロードを止めて、身をかがめる）
	/// </summary>
	public override void OnStart()
	{
		groundEnemy = this.GetComponent<GroundEnemyPresenter>();

		//途中だったリロードは止める（弾は増えていないので、制圧中が終わった後に最初からやり直す）
		groundEnemy.GroundEnemyModel.IsReloadTimeActive = false;

		//射撃などのアニメーションを全部止めてから、身をかがめるアニメーションにする
		groundEnemy.GroundEnemyCharacterView.InitAnimation();
		groundEnemy.GroundEnemyCharacterView.PlaySuppressedAnimation();
		//見た目に合わせて、弾の当たる範囲も低くする
		groundEnemy.SetCrouchCollider(true);
	}

	/// <summary>
	/// 毎フレーム呼ばれる（制圧中が終わるまで、このタスクを続ける）
	/// </summary>
	/// <returns>制圧中ならRunning（続ける）、終わったらSuccess（元の行動に戻る）</returns>
	public override TaskStatus OnUpdate()
	{
		if (groundEnemy.GroundEnemyModel.Suppression.IsSuppressed == true)
		{
			//制圧中
			return TaskStatus.Running;
		}

		//制圧中が終わった
		return TaskStatus.Success;
	}

	/// <summary>
	/// 物理の更新のたびに呼ばれる（その場から動かないようにする）
	/// </summary>
	public override void OnFixedUpdate()
	{
		//その場から動かないようにする（落下は止めないように、上下の速度は残す）
		groundEnemy.Rigidbody.velocity = new Vector3(0.0f, groundEnemy.Rigidbody.velocity.y, 0.0f);
	}

	/// <summary>
	/// タスクが終了した時に呼ばれる（死亡などで途中で中断された時も呼ばれる）
	/// </summary>
	public override void OnEnd()
	{
		//アニメーションとコライダーの高さを、立っている時に戻す
		groundEnemy.GroundEnemyCharacterView.InitAnimation();
		groundEnemy.SetCrouchCollider(false);
	}
}
