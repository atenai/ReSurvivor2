using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インフィルコード
/// 地雷を置いた時のSE（地面に置いて、スイッチを入れる音）
/// </summary>
public class AudioPlayMinePlaceSEPool : MonoBehaviour
{
	[Tooltip("鳴らす音")]
	[SerializeField] AudioClip audioClip;
	[Tooltip("音を鳴らす部品")]
	[SerializeField] AudioSource audioSource;

	[Tooltip("もうプールに返したか？（二重に返さないようにする）")]
	private bool isReturned = false;
	[Tooltip("鳴っている間についていく位置（置いた地雷。地雷が先に爆発してなくなった時は、その場で鳴り続ける）")]
	Transform followTarget = null;

	/// <summary>
	/// プールから取り出された時の初期化処理
	/// </summary>
	private void OnEnable()
	{
		isReturned = false;
		followTarget = null;
		CancelInvoke();
	}

	/// <summary>
	/// 鳴っている間、ついていく位置（置いた地雷）に合わせて動かす
	/// </summary>
	private void LateUpdate()
	{
		if (followTarget == null)
		{
			return;
		}

		transform.position = followTarget.position;
	}

	/// <summary>
	/// サウンドを再生
	/// </summary>
	/// <remarks>
	/// 
	/// PlaySound()
	///    ↓
	/// CancelInvoke()   ← 前回の予約を必ず消す
	///    ↓
	/// Invoke(ReturnToPool, audioClip.length)
	///    ↓
	/// （SE再生中）
	///    ↓
	/// ReturnToPool() ← ちょうど鳴り終わった後に1回だけ呼ばれる
	/// 
	/// </remarks>
	/// <param name="followTarget">鳴っている間についていく位置（置いた地雷）</param>
	public void PlaySound(Transform followTarget)
	{
		if (audioSource == null || audioClip == null)
		{
			return;
		}

		isReturned = false;
		this.followTarget = followTarget;

		audioSource.PlayOneShot(audioClip);

		//このコンポーネントに予約されているInvokeを全部キャンセルするという命令
		CancelInvoke();
		//これは「audioClip.length秒後にReturnToPool()を1回だけ呼び出す」というUnityの予約実行
		//つまり「このSEが鳴り終わったら、GameObjectをプールに返す」という意味
		//nameof(ReturnToPool)は「メソッド名変更時にコンパイルエラーになる」「文字列ミスが起きない」「リファクタ耐性が高い」現代Unityの正解書き方
		Invoke(nameof(ReturnToPool), audioClip.length);
	}

	/// <summary>
	/// 鳴り終わったので、プールに返す
	/// </summary>
	private void ReturnToPool()
	{
		if (isReturned == true)
		{
			return;
		}

		isReturned = true;
		SoundManager.SingletonInstance.MinePlaceSEPool.ReleaseGameObject(this.gameObject);
	}
}
