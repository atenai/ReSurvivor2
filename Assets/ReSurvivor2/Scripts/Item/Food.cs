using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// 食料
/// </summary>
public class Food : MonoBehaviour
{
	void OnTriggerEnter(Collider collider)
	{
		if (collider.CompareTag("Player"))
		{
			if (PlayerManagerPresenter.SingletonInstance.PlayerModel.MaxFood <= PlayerManagerPresenter.SingletonInstance.PlayerModel.CurrentFood)
			{
				return;
			}

			PlayerManagerPresenter.SingletonInstance.PlayerModel.AcquireFood((food) => PlayerManagerPresenter.SingletonInstance.PlayerUIView.SetTextFood(food));

			ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.ItemOutPutLog.OutputLog("+Food");
			//アイテムをポーチにしまう音を、プレイヤーの位置で鳴らす（アイテムはこの後で消えるので、プレイヤーから鳴らす）
			SoundManager.SingletonInstance.ItemAcquireSEPool.GetGameObject(PlayerManagerPresenter.SingletonInstance.transform);
			Destroy(this.gameObject);//このオブジェクトを削除            
		}
	}
}