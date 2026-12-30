using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インフィルコード
/// ハンドガン本体のアニメーション（撃った時のブローバック・弾を撃ち尽くした時のホールドオープン）
/// ※ハンドガンのモデル（WeaponC1911）に付けて、ハンドガン専用のアニメーターコントローラー（HandGunAnimationController）を動かす
///   （スライドとハンマーの動きは、アニメーションクリップ（HandGunBlowback・HandGunHoldOpen）で作ってある）
/// </summary>
public class HandGunSlideAnimation : MagazineGunBodyAnimationBase
{
	//※タイミングはどちらもリロードの進み具合（0がリロードの始まり、1が終わり）で決める
	[Tooltip("弾の入った新しいマガジンを、腰のポーチから取り出すタイミング（ここで、隠していた弾を見せる）")]
	const float HandGunNewMagazineReloadProgress = 0.3f;
	[Tooltip("止めておいたスライドを前へ戻すタイミング（新しいマガジンを差し込んだ後）")]
	const float SlideReleaseReloadProgress = 0.62f;

	/// <summary>
	/// この銃の種類
	/// </summary>
	protected override EnumManager.GunTYPE GunTYPE => EnumManager.GunTYPE.HandGun;

	/// <summary>
	/// 弾の入った新しいマガジンを、腰のポーチから取り出すタイミング
	/// </summary>
	protected override float NewMagazineReloadProgress => HandGunNewMagazineReloadProgress;

	/// <summary>
	/// スライドを後ろで止めておくか？（弾を撃ち尽くしてから、リロードで左手がスライドを引くまで）
	/// </summary>
	/// <param name="gunState">銃の状態を読むための窓口</param>
	/// <param name="isMagazineEmpty">マガジンが空か？</param>
	/// <param name="isReload">ハンドガンがリロード中か？</param>
	/// <returns>後ろで止めておくか？</returns>
	protected override bool IsHoldOpen(IReadOnlyGunModel gunState, bool isMagazineEmpty, bool isReload)
	{
		bool isSlideReleased = isReload == true && SlideReleaseReloadProgress <= gunState.ReloadProgress;
		return isMagazineEmpty == true && isSlideReleased == false;
	}
}
