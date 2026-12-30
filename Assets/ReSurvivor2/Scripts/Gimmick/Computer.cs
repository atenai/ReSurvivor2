using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// コンピューター
/// </summary>
/// <remarks>
/// Computer.cs ⇒ InGameManager.cs ⇒ UI.cs
/// </remarks>
public class Computer : MonoBehaviour
{
	readonly string TAG_PLAYER = "Player";

	[Tooltip("このコンピューターの名前")]
	[SerializeField] EnumManager.StageTYPE thisComputerStageNumber;

	/// <summary>
	/// プレイヤーがコンピューターにヒットしているかどうか
	/// </summary>
	bool isPlayerHit = false;

	void OnTriggerEnter(Collider collider)
	{
		if (collider.gameObject.CompareTag(TAG_PLAYER))
		{
			//Debug.Log("<color=yellow>プレイヤーがコンピューターに近づいた</color>");
			isPlayerHit = true;
		}
		else
		{
			Debug.Log("<color=red>プレイヤーじゃない</color>");
		}
	}

	void OnTriggerExit(Collider collider)
	{
		if (collider.gameObject.CompareTag(TAG_PLAYER))
		{
			//Debug.Log("<color=yellow>プレイヤーがコンピューターから離れた</color>");
			isPlayerHit = false;
		}
	}

	void Update()
	{
		//↑ロード中に動かせる処理
		if (InGameManager.SingletonInstance.IsGamePlayReady == false)
		{
			return;
		}
		//↓ロード中に動かせない処理

		//ポーズ中は切り上げる
		if (InGameManager.SingletonInstance.IsPause == true)
		{
			return;
		}

		//コンピュータを使用中は切り上げる
		if (ComputerMenuPresenter.SingletonInstance.ComputerMenuModel.IsComputerMenuActive == true)
		{
			return;
		}

		if (isPlayerHit == true)
		{
			if (Input.GetKeyDown(KeyCode.F) || Input.GetButtonDown("XInput Y"))
			{
				//Debug.Log("<color=green>Fキー</color>");
				MissionManager.SingletonInstance.Mission(thisComputerStageNumber, this.transform);//7
			}
		}
	}
}
