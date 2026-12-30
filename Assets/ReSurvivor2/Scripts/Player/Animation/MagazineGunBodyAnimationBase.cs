using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インフィルコード
/// マガジンを入れ替える銃（ハンドガン・アサルトライフル）の、銃本体のアニメーションの親クラス
/// ※弾を撃ち尽くした時に、開いた排莢口からマガジンの弾が見えないようにする
/// </summary>
public abstract class MagazineGunBodyAnimationBase : GunBodyAnimationBase
{
	[Tooltip("マガジンに入っている弾のモデル（弾を撃ち尽くした時は、開いた排莢口から見えないように隠す）")]
	[SerializeField] Renderer[] magazineCartridgeRenderers;

	/// <summary>
	/// 弾の入った新しいマガジンを、腰のポーチから取り出すタイミング（リロードの進み具合。0がリロードの始まり、1が終わり）（ここで、隠していた弾を見せる）
	/// </summary>
	protected abstract float NewMagazineReloadProgress { get; }

	/// <summary>
	/// マガジンの弾の見せ方を決める
	/// ※弾の数はリロードの終わりに増えるので、リロード中は、リロードの進み具合で決める
	/// </summary>
	/// <param name="gunState">銃の状態を読むための窓口</param>
	/// <param name="isMagazineEmpty">マガジンが空か？</param>
	/// <param name="isReload">この銃がリロード中か？</param>
	protected override void UpdateParts(IReadOnlyGunModel gunState, bool isMagazineEmpty, bool isReload)
	{
		bool isNewMagazine = isReload == true && NewMagazineReloadProgress <= gunState.ReloadProgress;
		bool isVisible = isMagazineEmpty == false || isNewMagazine == true;
		foreach (Renderer magazineCartridgeRenderer in magazineCartridgeRenderers)
		{
			magazineCartridgeRenderer.enabled = isVisible;
		}
	}
}
