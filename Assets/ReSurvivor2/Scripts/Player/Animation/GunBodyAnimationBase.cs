using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インフィルコード
/// 銃本体のアニメーションの親クラス（撃った時のブローバック・弾を撃ち尽くした時のホールドオープン）
/// ※銃のモデルに付けて、銃ごとの専用のアニメーターコントローラーを動かす（部品の動きは、アニメーションクリップで作ってある）
/// ※GunAnimationFacadeが、銃の状態（IReadOnlyGunModel）を見て動かす（銃のクラスからは使わない）
/// </summary>
public abstract class GunBodyAnimationBase : MonoBehaviour
{
	[Tooltip("銃本体のアニメーター")]
	[SerializeField] Animator animator;
	protected Animator Animator => animator;

	[Tooltip("撃ったか？（ブローバックを始めるトリガー）")]
	static readonly int FireTriggerHash = Animator.StringToHash("t_fire");
	[Tooltip("スライドやボルトを後ろで止めておくか？（ホールドオープン）")]
	static readonly int IsHoldOpenHash = Animator.StringToHash("b_isHoldOpen");
	[Tooltip("止まっている時のステート（スライドやボルトが前にある）")]
	static readonly int IdleStateHash = Animator.StringToHash("Idle");
	[Tooltip("ホールドオープンのステート（スライドやボルトを後ろで止めておく）")]
	static readonly int HoldOpenStateHash = Animator.StringToHash("HoldOpen");
	[Tooltip("銃本体のアニメーターのレイヤー")]
	const int BaseLayerIndex = 0;
	[Tooltip("アニメーションの終わり（ステートの進み具合）")]
	const float StateEndTime = 1.0f;
	[Tooltip("時間を進めずに、アニメーターの今の形だけを銃に反映する時の経過時間")]
	const float NoElapsedTime = 0.0f;

	[Tooltip("前のフレームで、銃を表示していたか？")]
	bool isShownBefore = false;

	/// <summary>
	/// この銃の種類
	/// </summary>
	protected abstract EnumManager.GunTYPE GunTYPE { get; }

	/// <summary>
	/// 撃った時のブローバックを始める（スライドやボルトが後ろへ下がって、前へ戻る。最後の弾を撃った時は、後ろで止まる）
	/// </summary>
	public void PlayFire()
	{
		if (animator.isActiveAndEnabled == false)
		{
			return;
		}

		animator.SetTrigger(FireTriggerHash);
	}

	/// <summary>
	/// 銃の状態に合わせて、銃本体のアニメーションを動かす（銃の更新処理の後に、毎フレーム呼ぶ）
	/// </summary>
	/// <param name="gunState">銃の状態を読むための窓口</param>
	public void UpdateGunBody(IReadOnlyGunModel gunState)
	{
		//表示していない時（しまってある時・手に持っていない時）は、アニメーターが止まっている
		if (animator.isActiveAndEnabled == false)
		{
			isShownBefore = false;
			return;
		}

		bool isMagazineEmpty = gunState.IsMagazineEmpty(GunTYPE);
		bool isReload = gunState.IsGunReloadTimeActive(GunTYPE);
		bool isHoldOpen = IsHoldOpen(gunState, isMagazineEmpty, isReload);
		animator.SetBool(IsHoldOpenHash, isHoldOpen);
		if (isShownBefore == false)
		{
			//表示した瞬間は、スライドやボルトが動く途中を見せずに、今の銃の状態に合った形から始める
			animator.Play(isHoldOpen == true ? HoldOpenStateHash : IdleStateHash, BaseLayerIndex, StateEndTime);
			animator.Update(NoElapsedTime);
			isShownBefore = true;
		}
		UpdateParts(gunState, isMagazineEmpty, isReload);
	}

	/// <summary>
	/// スライドやボルトを後ろで止めておくか？（ホールドオープン）
	/// </summary>
	/// <param name="gunState">銃の状態を読むための窓口</param>
	/// <param name="isMagazineEmpty">マガジンが空か？</param>
	/// <param name="isReload">この銃がリロード中か？</param>
	/// <returns>後ろで止めておくか？</returns>
	protected abstract bool IsHoldOpen(IReadOnlyGunModel gunState, bool isMagazineEmpty, bool isReload);

	/// <summary>
	/// スライドやボルトのほかの部品を動かす・見せ方を決める（ほかに動かす部品がない銃は、何もしない）
	/// </summary>
	/// <param name="gunState">銃の状態を読むための窓口</param>
	/// <param name="isMagazineEmpty">マガジンが空か？</param>
	/// <param name="isReload">この銃がリロード中か？</param>
	protected virtual void UpdateParts(IReadOnlyGunModel gunState, bool isMagazineEmpty, bool isReload)
	{
	}
}
