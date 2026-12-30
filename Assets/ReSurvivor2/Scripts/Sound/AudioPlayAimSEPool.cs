using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インフィルコード
/// 銃を構えた時のSE（銃を持ち上げて、しっかり握る音。銃の種類ごとに音が違う）
/// </summary>
public class AudioPlayAimSEPool : MonoBehaviour
{
	[Tooltip("ハンドガンを構える音（この中から、毎回ランダムに1つ鳴らす）")]
	[SerializeField] AudioClip[] handGunAudioClips;
	[Tooltip("アサルトライフルを構える音（この中から、毎回ランダムに1つ鳴らす）")]
	[SerializeField] AudioClip[] assaultRifleAudioClips;
	[Tooltip("ショットガンを構える音（この中から、毎回ランダムに1つ鳴らす）")]
	[SerializeField] AudioClip[] shotGunAudioClips;
	[Tooltip("音を鳴らす部品")]
	[SerializeField] AudioSource audioSource;

	[Tooltip("もうプールに返したか？（二重に返さないようにする）")]
	private bool isReturned = false;
	[Tooltip("鳴っている間についていく位置（プレイヤー。歩きながら構えても、音がその場に置いていかれないようにする）")]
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
	/// 鳴っている間、ついていく位置（プレイヤー）に合わせて動かす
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
	/// <param name="followTarget">鳴っている間についていく位置（プレイヤー）</param>
	/// <param name="gunTYPE">構えた銃の種類</param>
	public void PlaySound(Transform followTarget, EnumManager.GunTYPE gunTYPE)
	{
		//構えた銃の音の中から、ランダムに1つ選ぶ（何度構えても、同じ音ばかりにならないようにする）
		AudioClip[] audioClips = GetAudioClips(gunTYPE);
		if (audioSource == null || audioClips == null || audioClips.Length == 0)
		{
			//鳴らす音がない時は、すぐにプールへ返す
			ReturnToPool();
			return;
		}
		AudioClip audioClip = audioClips[Random.Range(0, audioClips.Length)];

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
	/// 銃の種類に合った、構える音を返す
	/// </summary>
	/// <param name="gunTYPE">構えた銃の種類</param>
	AudioClip[] GetAudioClips(EnumManager.GunTYPE gunTYPE)
	{
		switch (gunTYPE)
		{
			case EnumManager.GunTYPE.HandGun:
				return handGunAudioClips;
			case EnumManager.GunTYPE.AssaultRifle:
				return assaultRifleAudioClips;
			case EnumManager.GunTYPE.ShotGun:
				return shotGunAudioClips;
		}
		return null;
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
		SoundManager.SingletonInstance.AimSEPool.ReleaseGameObject(this.gameObject);
	}
}
