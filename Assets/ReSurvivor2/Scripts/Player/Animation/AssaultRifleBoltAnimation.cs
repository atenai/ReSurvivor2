using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// アサルトライフル本体のアニメーション（撃った時のブローバック・弾を撃ち尽くした時のホールドオープン・リロードで引くチャージングハンドル）
/// ※アサルトライフルのモデル（WeaponMK18）に付けて、アサルトライフル専用のアニメーターコントローラー（AssaultRifleAnimationController）を動かす
///   （ボルトとチャージングハンドルの動きは、アニメーションクリップ（AssaultRifleBlowback・AssaultRifleHoldOpen・AssaultRifleReload・AssaultRifleReloadEmpty）で作ってある）
/// </summary>
public class AssaultRifleBoltAnimation : GunBodyAnimationBase
{
	[Tooltip("リロード中か？")]
	static readonly int IsReloadHash = Animator.StringToHash("b_isReload");
	[Tooltip("リロードのアニメーションの再生位置（0がアニメーションの始まり、1が終わり）")]
	static readonly int ReloadTimeHash = Animator.StringToHash("f_reloadTime");

	[Tooltip("弾の入った新しいマガジンを、腰のポーチから取り出すタイミング（リロードの進み具合）（ここで、隠していた弾を見せる）")]
	const float AssaultRifleNewMagazineReloadProgress = 0.36f;

	/// <summary>
	/// この銃の種類
	/// </summary>
	protected override EnumManager.GunTYPE GunTYPE => EnumManager.GunTYPE.AssaultRifle;

	/// <summary>
	/// 弾の入った新しいマガジンを、腰のポーチから取り出すタイミング
	/// </summary>
	protected override float NewMagazineReloadProgress => AssaultRifleNewMagazineReloadProgress;

	/// <summary>
	/// ボルトを後ろで止めておくか？（弾を撃ち尽くしてから、リロードが終わるまで）
	/// ※リロード中にボルトを前へ戻す動きは、弾を撃ち尽くした時のリロードのアニメーションクリップ（AssaultRifleReloadEmpty）に入っている
	/// </summary>
	/// <param name="isMagazineEmpty">マガジンが空か？</param>
	/// <param name="isReload">アサルトライフルがリロード中か？</param>
	/// <param name="reloadProgress">リロードの進み具合</param>
	/// <returns>後ろで止めておくか？</returns>
	protected override bool IsHoldOpen(bool isMagazineEmpty, bool isReload, float reloadProgress)
	{
		return isMagazineEmpty;
	}

	/// <summary>
	/// リロード中の、チャージングハンドルとボルトを動かす（再生位置をリロードの進み具合に合わせて、プレイヤーの左手の動きとそろえる）
	/// ※リロードしていない時は再生位置を変えない（リロードが終わってアニメーションを抜ける間に、部品が急に動かないようにする）
	/// </summary>
	/// <param name="isReload">アサルトライフルがリロード中か？</param>
	/// <param name="reloadProgress">リロードの進み具合</param>
	protected override void UpdateReload(bool isReload, float reloadProgress)
	{
		Animator.SetBool(IsReloadHash, isReload);
		if (isReload == false)
		{
			return;
		}

		Animator.SetFloat(ReloadTimeHash, reloadProgress);
	}
}
