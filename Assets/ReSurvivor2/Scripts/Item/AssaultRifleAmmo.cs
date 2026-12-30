using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// アサルトライフルの弾薬
/// </summary>
public class AssaultRifleAmmo : MonoBehaviour
{
	[Tooltip("弾薬の追加数")]
	[SerializeField] int amount = 10;

	void OnTriggerEnter(Collider collider)
	{
		if (collider.CompareTag("Player"))
		{
			PlayerCameraManager.SingletonInstance.GunModelFacade.AcquireAmmo(EnumManager.GunTYPE.AssaultRifle, amount, DestroySelf);
		}
	}

	/// <summary>
	/// このゲームオブジェクトを削除する
	/// </summary>
	void DestroySelf()
	{
		ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.ItemOutPutLog.OutputLog("+AssaultRifleAmmo");
		//アイテムをポーチにしまう音を、プレイヤーの位置で鳴らす（アイテムはこの後で消えるので、プレイヤーから鳴らす）
		SoundManager.SingletonInstance.ItemAcquireSEPool.GetGameObject(PlayerManagerPresenter.SingletonInstance.transform);
		Destroy(this.gameObject);
	}
}
