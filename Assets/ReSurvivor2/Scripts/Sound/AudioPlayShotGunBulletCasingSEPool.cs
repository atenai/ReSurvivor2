using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// ショットガンの薬莢のSE
/// </summary>
public class AudioPlayShotGunBulletCasingSEPool : MonoBehaviour
{
	[SerializeField] AudioClip audioClip;
	[SerializeField] AudioSource audioSource;
	[Tooltip("撃ってから薬莢の音を鳴らし始めるまでの時間（秒）。薬莢が地面に落ちるまでの時間から、音のファイルの最初の「カラン」までの時間を引いた値にする")]
	[SerializeField] float playDelay = 0.4f;

	private bool isReturned = false;

	private void OnEnable()
	{
		isReturned = false;
		CancelInvoke();
	}

	/// <summary>
	/// 薬莢が地面に落ちる時に「カラン」と聞こえるように、少し待ってからサウンドを再生
	/// </summary>
	/// <remarks>
	/// 
	/// PlaySound()
	///    ↓
	/// CancelInvoke()   ← 前回の予約を必ず消す
	///    ↓
	/// Invoke(PlayCasingSound, playDelay)   ← 薬莢が落ちるのを待ってから鳴らす
	/// Invoke(ReturnToPool, playDelay + audioClip.length)
	///    ↓
	/// （SE再生中）
	///    ↓
	/// ReturnToPool() ← ちょうど鳴り終わった後に1回だけ呼ばれる
	/// 
	/// </remarks>
	public void PlaySound()
	{
		if (audioSource == null || audioClip == null)
		{
			return;
		}

		isReturned = false;

		//このコンポーネントに予約されているInvokeを全部キャンセルするという命令
		CancelInvoke();
		//薬莢が地面に落ちるのを待ってから鳴らす
		Invoke(nameof(PlayCasingSound), playDelay);
		//これは「playDelay + audioClip.length秒後にReturnToPool()を1回だけ呼び出す」というUnityの予約実行
		//つまり「このSEが鳴り終わったら、GameObjectをプールに返す」という意味
		//nameof(ReturnToPool)は「メソッド名変更時にコンパイルエラーになる」「文字列ミスが起きない」「リファクタ耐性が高い」現代Unityの正解書き方
		Invoke(nameof(ReturnToPool), playDelay + audioClip.length);
	}

	/// <summary>
	/// 薬莢の音を鳴らす
	/// </summary>
	void PlayCasingSound()
	{
		audioSource.PlayOneShot(audioClip);
	}

	private void ReturnToPool()
	{
		if (isReturned == true)
		{
			return;
		}

		isReturned = true;
		SoundManager.SingletonInstance.ShotGunBulletCasingSEPool.ReleaseGameObject(gameObject);
	}
}
