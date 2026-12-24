using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ハンドガン本体のアニメーション（撃った時のブローバック・弾を撃ち尽くした時のホールドオープン）
/// ※ハンドガンのモデル（WeaponC1911）に付けて、ハンドガン専用のアニメーターコントローラー（HandGunAnimationController）を動かす
///   （スライドとハンマーの動きは、アニメーションクリップ（HandGunBlowback・HandGunHoldOpen）で作ってある）
/// ※GunAnimationFacadeが、銃の状態（IReadOnlyGunModel）を見て動かす（銃のクラスからは使わない）
/// </summary>
public class HandGunSlideAnimation : MonoBehaviour
{
	[Tooltip("ハンドガンのアニメーター")]
	[SerializeField] Animator animator;
	[Tooltip("マガジンに入っている弾のモデル（弾を撃ち尽くした時は、開いたスライドから見えないように隠す）")]
	[SerializeField] Renderer[] magazineCartridgeRenderers;

	[Tooltip("撃ったか？（ブローバックを始めるトリガー）")]
	static readonly int FireTriggerHash = Animator.StringToHash("t_fire");
	[Tooltip("スライドを後ろで止めておくか？（ホールドオープン）")]
	static readonly int IsHoldOpenHash = Animator.StringToHash("b_isHoldOpen");

	//※タイミングはどちらもリロードの進み具合（0がリロードの始まり、1が終わり）で決める
	[Tooltip("弾の入った新しいマガジンを、腰のポーチから取り出すタイミング（ここで、隠していた弾を見せる）")]
	const float NewMagazineReloadProgress = 0.3f;
	[Tooltip("止めておいたスライドを前へ戻すタイミング（新しいマガジンを差し込んだ後）")]
	const float SlideReleaseReloadProgress = 0.62f;

	/// <summary>
	/// 撃った時のブローバックを始める（スライドが後ろへ下がって、前へ戻る。最後の弾を撃った時は、後ろで止まる）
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
	/// 銃の状態に合わせて、ホールドオープンと、マガジンの弾の見せ方を決める（銃の更新処理の後に、毎フレーム呼ぶ）
	/// </summary>
	/// <param name="gunState">銃の状態を読むための窓口</param>
	public void UpdateHoldOpen(IReadOnlyGunModel gunState)
	{
		//表示していない時（しまってある時・手に持っていない時）は、アニメーターが止まっている
		if (animator.isActiveAndEnabled == false)
		{
			return;
		}

		//※弾の数はリロードの終わりに増えるので、リロード中は、リロードの進み具合で決める
		bool isMagazineEmpty = gunState.IsMagazineEmpty(EnumManager.GunTYPE.HandGun);
		bool isReload = gunState.IsGunReloadTimeActive(EnumManager.GunTYPE.HandGun);
		bool isSlideReleased = isReload == true && SlideReleaseReloadProgress <= gunState.ReloadProgress;
		bool isNewMagazine = isReload == true && NewMagazineReloadProgress <= gunState.ReloadProgress;
		animator.SetBool(IsHoldOpenHash, isMagazineEmpty == true && isSlideReleased == false);
		SetMagazineCartridgesVisible(isMagazineEmpty == false || isNewMagazine == true);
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
