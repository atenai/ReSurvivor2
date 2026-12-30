using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Unity.VisualScripting;

/// <summary>
/// スケルトンコード
/// アウトゲームのベース
/// </summary>
public class OutGameBase : MonoBehaviour
{
	ShaderVariantCollection shaderVariantCollection;
	/// <summary>
	/// シェーダーロード用スライダー
	/// </summary>
	[SerializeField] protected Slider sliderShaderLoading;
	/// <summary>
	/// シーンロード用スライダー
	/// </summary>
	[SerializeField] protected Slider sliderSceneLoading;
	/// <summary>
	/// 次にロードするシーン名
	/// </summary>
	[SerializeField] protected string nextSceneName;
	[Tooltip("ロード中だけ表示する「LOADING」の文字（文字を出さない画面は空のままにする）")]
	[SerializeField] GameObject loadingText;
	[Tooltip("シーンロードのバーが端まで伸びるのにかける最低の秒数（読み込みが一瞬で終わっても、伸びる所が見えるようにする。0の時は待たない）")]
	[SerializeField] float minSceneLoadingBarTime = 0.0f;
	bool isLoadOnce = false;

	protected void Start()
	{
		//インゲームのマネージャークラスを必ずデストロイする

		if (InGameManager.SingletonInstance != null)
		{
			Destroy(InGameManager.SingletonInstance.gameObject);
		}

		if (ChangeSceneManager.SingletonInstance != null)
		{
			Destroy(ChangeSceneManager.SingletonInstance.gameObject);
		}

		if (PlayerManagerPresenter.SingletonInstance != null)
		{
			Destroy(PlayerManagerPresenter.SingletonInstance.gameObject);
		}

		if (PlayerCameraManager.SingletonInstance != null)
		{
			Destroy(PlayerCameraManager.SingletonInstance.gameObject);
		}

		if (ScreenUIManagerPresenter.SingletonInstance != null)
		{
			Destroy(ScreenUIManagerPresenter.SingletonInstance.gameObject);
		}

		if (MissionManager.SingletonInstance != null)
		{
			Destroy(MissionManager.SingletonInstance.gameObject);
		}

		if (TimerManager.SingletonInstance != null)
		{
			Destroy(TimerManager.SingletonInstance.gameObject);
		}

		if (EffectManager.SingletonInstance != null)
		{
			Destroy(EffectManager.SingletonInstance.gameObject);
		}

		if (SoundManager.SingletonInstance != null)
		{
			Destroy(SoundManager.SingletonInstance.gameObject);
		}

		if (EnemyManager.SingletonInstance != null)
		{
			Destroy(EnemyManager.SingletonInstance.gameObject);
		}

		if (SceneLoadManager.SingletonInstance != null)
		{
			Destroy(SceneLoadManager.SingletonInstance.gameObject);
		}

		//シェーダーをロード
		ShaderLoad();
	}

	protected void Update()
	{
		sliderShaderLoading.value = GetShaderWarmupProgressRate();

		if (Input.GetKeyDown(KeyCode.Return) || Input.GetButtonDown("XInput A"))
		{
			Load(nextSceneName);
		}
	}

	/// <summary>
	/// ロード
	/// </summary>
	/// <param name="nextSceneName">次にロードするシーン名</param>
	protected void Load(string nextSceneName)
	{
		if (isLoadOnce == false)
		{
			isLoadOnce = true;
			StartCoroutine(SceneLoad(nextSceneName));
		}
	}

	/// シーンをロードする
	/// （SceneLoadManager はインゲームのマネージャーなので Start で破棄している。アウトゲームではここでロードする）
	/// </summary>
	/// <param name="nextSceneName">次にロードするシーン名</param>
	IEnumerator SceneLoad(string nextSceneName)
	{
		//スライダーの値を最低にする
		sliderSceneLoading.value = float.MinValue;

		if (loadingText != null)
		{
			loadingText.SetActive(true);
		}

		//シーンをロード
		AsyncOperation asyncOperation = SceneManager.LoadSceneAsync(nextSceneName);
		//シーンが勝手に切り替わらないようにする
		asyncOperation.allowSceneActivation = false;

		//allowSceneActivation が false の時、読み込みが終わると progress はこの値で止まる（ここから先はシーンを切り替えると進む）
		const float ActivationReadyProgress = 0.9f;
		float loadingTime = 0.0f;
		//ロード数値が0.9になる かつ シェーダーロードが終わる かつ バーを見せる最低の秒数がたつ まで待つ（必ずすべての条件が揃ってから切り替える）
		while (asyncOperation.progress < ActivationReadyProgress || IsShaderWarmupCompleted() == false || loadingTime < minSceneLoadingBarTime)
		{
			//ロード数値をスライダーに反映
			sliderSceneLoading.value = GetSceneLoadingBarValue(asyncOperation.progress / ActivationReadyProgress, loadingTime);
			yield return null;
			loadingTime += Time.unscaledDeltaTime;
		}

		//スライダーを満タンにして1フレーム表示する
		sliderSceneLoading.value = float.MaxValue;
		yield return null;

		//シーンを切り替える
		asyncOperation.allowSceneActivation = true;
	}

	/// <summary>
	/// シーンロードのバーの長さを返す
	/// （読み込みの進み具合と、最低の秒数に対してたった時間の、短い方に合わせる）
	/// </summary>
	/// <param name="progressRate">読み込みの進み具合(0～1)</param>
	/// <param name="loadingTime">読み込みを始めてからたった秒数</param>
	/// <returns>バーの長さ(0～1)</returns>
	float GetSceneLoadingBarValue(float progressRate, float loadingTime)
	{
		if (minSceneLoadingBarTime <= 0.0f)
		{
			return progressRate;
		}

		return Mathf.Min(progressRate, loadingTime / minSceneLoadingBarTime);
	}

	/// <summary>
	/// シェーダーのウォームアップが終わったか？
	/// </summary>
	bool IsShaderWarmupCompleted()
	{
		return 1.0f <= GetShaderWarmupProgressRate();
	}

	/// <summary>
	/// シェーダーをロード
	/// </summary>
	void ShaderLoad()
	{
		//スライダーの値を最低にする
		sliderShaderLoading.value = float.MinValue;

		shaderVariantCollection = Resources.Load<ShaderVariantCollection>("ReSurvivor2ShaderVariants");

		if (shaderVariantCollection != null)
		{
			Debug.Log("シェーダーウォームアップ開始");
			shaderVariantCollection.WarmUp();
			Debug.Log("シェーダーウォームアップ完了");
		}
		else
		{
			Debug.LogWarning("Shader Variant Collection が見つかりません");
		}
	}

	/// <summary>
	/// シェーダーウォームアップの進捗を返す
	/// </summary>
	/// <returns>進捗(0～1)</returns>
	protected float GetShaderWarmupProgressRate()
	{
		int variantCount = shaderVariantCollection.variantCount;            // variantの総数
		int warmedUpCount = shaderVariantCollection.warmedUpVariantCount;   // Warmup済みのvariant数
		return (float)warmedUpCount / (float)variantCount;
	}
}
