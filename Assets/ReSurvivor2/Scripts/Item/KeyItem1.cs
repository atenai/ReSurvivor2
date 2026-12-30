using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// キーアイテム1
/// </summary>
public class KeyItem1 : MonoBehaviour
{
	void Start()
	{
		if (InGameManager.SingletonInstance.KeyItem1 == true)
		{
			Destroy(this.gameObject);
		}
	}

	void OnTriggerEnter(Collider collider)
	{
		if (collider.CompareTag("Player"))
		{
			InGameManager.SingletonInstance.KeyItem1 = true;
			ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.ItemOutPutLog.OutputLog("+KeyItem1");
			//アイテムをポーチにしまう音を、プレイヤーの位置で鳴らす（アイテムはこの後で消えるので、プレイヤーから鳴らす）
			SoundManager.SingletonInstance.ItemAcquireSEPool.GetGameObject(PlayerManagerPresenter.SingletonInstance.transform);
			Destroy(this.gameObject);//このオブジェクトを削除            
		}
	}
}
