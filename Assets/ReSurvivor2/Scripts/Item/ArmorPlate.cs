using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// アーマープレート
/// </summary>
public class ArmorPlate : MonoBehaviour
{
	void OnTriggerEnter(Collider collider)
	{
		if (collider.CompareTag("Player"))
		{
			if (PlayerManagerPresenter.SingletonInstance.PlayerModel.MaxArmorPlate <= PlayerManagerPresenter.SingletonInstance.PlayerModel.CurrentArmorPlate)
			{
				return;
			}

			PlayerManagerPresenter.SingletonInstance.PlayerModel.AcquireArmorPlate((armorPlate) => PlayerManagerPresenter.SingletonInstance.PlayerUIView.StartTextArmorPlate(armorPlate));

			ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.ItemOutPutLog.OutputLog("+ArmorPlate");
			//アイテムをポーチにしまう音を、プレイヤーの位置で鳴らす（アイテムはこの後で消えるので、プレイヤーから鳴らす）
			SoundManager.SingletonInstance.ItemAcquireSEPool.GetGameObject(PlayerManagerPresenter.SingletonInstance.transform);
			Destroy(this.gameObject);//このオブジェクトを削除            
		}
	}
}
