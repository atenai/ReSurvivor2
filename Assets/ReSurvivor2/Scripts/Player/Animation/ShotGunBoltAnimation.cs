using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インフィルコード
/// ショットガン本体のアニメーション（撃った時のブローバック・弾を撃ち尽くした時のホールドオープン）
/// ※ショットガンのモデル（WeaponM4）に付けて、ショットガン専用のアニメーターコントローラー（ShotGunAnimationController）を動かす
///   （ボルトの動きは、アニメーションクリップ（ShotGunBlowback・ShotGunHoldOpen）で作ってある）
/// </summary>
public class ShotGunBoltAnimation : GunBodyAnimationBase
{
	[Tooltip("止めておいたボルトを前へ戻すタイミング（最後の弾を込めてから元の構えに戻るまでの進み具合。0が最後の弾を込めた時、1が終わり）（弾を送り込む音（ShotGunReloadSE）の、ボルトが閉まる音に合わせる）")]
	const float BoltReleaseReloadEndProgress = 0.57f;

	/// <summary>
	/// この銃の種類
	/// </summary>
	protected override EnumManager.GunTYPE GunTYPE => EnumManager.GunTYPE.ShotGun;

	/// <summary>
	/// ボルトを後ろで止めておくか？（弾を撃ち尽くしてから、リロードで最後の弾を込めて、弾を送り込むまで）
	/// ※ショットガンは弾を1発ずつ込めるので、リロード中は、マガジンに弾が入った後も止めておく
	/// </summary>
	/// <param name="gunState">銃の状態を読むための窓口</param>
	/// <param name="isMagazineEmpty">マガジンが空か？</param>
	/// <param name="isReload">ショットガンがリロード中か？</param>
	/// <returns>後ろで止めておくか？</returns>
	protected override bool IsHoldOpen(IReadOnlyGunModel gunState, bool isMagazineEmpty, bool isReload)
	{
		if (isReload == false)
		{
			return isMagazineEmpty;
		}

		if (gunState.IsShotGunEmptyAtReloadStart == false)
		{
			return false;
		}

		float phaseProgress;
		EnumManager.ShotGunReloadPhaseTYPE phase = gunState.GetShotGunReloadPhase(out phaseProgress);
		return phase != EnumManager.ShotGunReloadPhaseTYPE.End || phaseProgress < BoltReleaseReloadEndProgress;
	}
}
