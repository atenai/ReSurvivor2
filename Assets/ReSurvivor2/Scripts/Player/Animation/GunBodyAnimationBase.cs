using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 銃本体のアニメーションの親クラス（撃った時のブローバック・弾を撃ち尽くした時のホールドオープン）
/// ※銃のモデルに付けて、銃ごとの専用のアニメーターコントローラーを動かす（部品の動きは、アニメーションクリップで作ってある）
/// ※GunAnimationFacadeが、銃の状態（IReadOnlyGunModel）を見て動かす（銃のクラスからは使わない）
/// </summary>
public abstract class GunBodyAnimationBase : MonoBehaviour
{
	[Tooltip("銃本体のアニメーター")]
	[SerializeField] Animator animator;
	protected Animator Animator => animator;
	[Tooltip("マガジンに入っている弾のモデル（弾を撃ち尽くした時は、開いた排莢口から見えないように隠す）")]
	[SerializeField] Renderer[] magazineCartridgeRenderers;

	[Tooltip("撃ったか？（ブローバックを始めるトリガー）")]
	static readonly int FireTriggerHash = Animator.StringToHash("t_fire");
	[Tooltip("スライドやボルトを後ろで止めておくか？（ホールドオープン）")]
	static readonly int IsHoldOpenHash = Animator.StringToHash("b_isHoldOpen");

	/// <summary>
	/// この銃の種類
	/// </summary>
	protected abstract EnumManager.GunTYPE GunTYPE { get; }

	/// <summary>
	/// 弾の入った新しいマガジンを、腰のポーチから取り出すタイミング（リロードの進み具合。0がリロードの始まり、1が終わり）（ここで、隠していた弾を見せる）
	/// </summary>
	protected abstract float NewMagazineReloadProgress { get; }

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
	/// 銃の状態に合わせて、銃本体のアニメーションと、マガジンの弾の見せ方を決める（銃の更新処理の後に、毎フレーム呼ぶ）
	/// </summary>
	/// <param name="gunState">銃の状態を読むための窓口</param>
	public void UpdateGunBody(IReadOnlyGunModel gunState)
	{
		//表示していない時（しまってある時・手に持っていない時）は、アニメーターが止まっている
		if (animator.isActiveAndEnabled == false)
		{
			return;
		}

		//※弾の数はリロードの終わりに増えるので、リロード中は、リロードの進み具合で決める
		bool isMagazineEmpty = gunState.IsMagazineEmpty(GunTYPE);
		bool isReload = gunState.IsGunReloadTimeActive(GunTYPE);
		bool isNewMagazine = isReload == true && NewMagazineReloadProgress <= gunState.ReloadProgress;
		SetMagazineCartridgesVisible(isMagazineEmpty == false || isNewMagazine == true);
		animator.SetBool(IsHoldOpenHash, IsHoldOpen(isMagazineEmpty, isReload, gunState.ReloadProgress));
		UpdateReload(isReload, gunState.ReloadProgress);
	}

	/// <summary>
	/// スライドやボルトを後ろで止めておくか？（ホールドオープン）
	/// </summary>
	/// <param name="isMagazineEmpty">マガジンが空か？</param>
	/// <param name="isReload">この銃がリロード中か？</param>
	/// <param name="reloadProgress">リロードの進み具合</param>
	/// <returns>後ろで止めておくか？</returns>
	protected abstract bool IsHoldOpen(bool isMagazineEmpty, bool isReload, float reloadProgress);

	/// <summary>
	/// リロード中の、銃本体のアニメーションを動かす（リロードで銃本体を動かさない銃は、何もしない）
	/// </summary>
	/// <param name="isReload">この銃がリロード中か？</param>
	/// <param name="reloadProgress">リロードの進み具合</param>
	protected virtual void UpdateReload(bool isReload, float reloadProgress)
	{
	}

	/// <summary>
	/// マガジンに入っている弾を、見せる・隠す
	/// </summary>
	/// <param name="isVisible">見せるか？</param>
	void SetMagazineCartridgesVisible(bool isVisible)
	{
		foreach (Renderer magazineCartridgeRenderer in magazineCartridgeRenderers)
		{
			magazineCartridgeRenderer.enabled = isVisible;
		}
	}
}
