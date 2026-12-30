using UnityEngine;

/// <summary>
/// スケルトンコード
/// プレイヤーが触れた時に、演出（カットシーン）を再生するトリガー
/// </summary>
public class TimelineTrigger : MonoBehaviour
{
	[Tooltip("再生する演出")]
	[SerializeField] CutscenePlayer cutscenePlayer;
	[Tooltip("演出の名前（もう再生したかを覚えておくための名前。ほかの演出と同じ名前にしない）")]
	[SerializeField] string cutsceneName = "";
	[Tooltip("1回だけ再生するか？（オフにすると、触れるたびに毎回再生する。演出を何度も見て調整したい時はオフにする）")]
	[SerializeField] bool isPlayOnlyOnce = true;
	[Tooltip("ステージに着いた時だけ再生するか？（オンにすると、後から歩いて触れた時は再生しない）")]
	[SerializeField] bool isPlayOnlyOnArrival = false;

	void OnTriggerEnter(Collider collider)
	{
		if (collider.CompareTag("Player") == false)
		{
			return;
		}

		//ステージのシーンに置いてあるプレイヤーは、読み込んだ直後に消えるまでの一瞬だけ触れてしまうので、無視する（前のステージから来た本物のプレイヤーだけに反応する）
		if (collider.gameObject != PlayerManagerPresenter.SingletonInstance.gameObject)
		{
			return;
		}

		//ほかの演出の再生中は、重ねて再生しない
		if (InGameManager.SingletonInstance.IsCutscenePlaying == true)
		{
			return;
		}

		//ステージに着いた時は、画面が明るくなり終わるまで IsGamePlayReady が false になっている
		if (isPlayOnlyOnArrival == true && InGameManager.SingletonInstance.IsGamePlayReady == true)
		{
			return;
		}

		if (isPlayOnlyOnce == true && InGameManager.SingletonInstance.IsCutscenePlayed(cutsceneName) == true)
		{
			return;
		}

		InGameManager.SingletonInstance.AddPlayedCutscene(cutsceneName);
		cutscenePlayer.Play();
	}
}
