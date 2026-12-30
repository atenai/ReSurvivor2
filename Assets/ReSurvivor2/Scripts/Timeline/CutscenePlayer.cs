using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using Cinemachine;

/// <summary>
/// インフィルコード
/// 演出（カットシーン）を再生するクラス
/// ・カメラの動き・爆発・音・文字は、全部タイムラインの方で作る（このクラスは、始める・飛ばす・終わる だけを受け持つ）
/// ・再生中は InGameManager.IsCutscenePlaying を true にして、プレイヤーの操作とダメージを止める
/// ・カメラがゲームのカメラへつながり始めたら、タイムラインの印（シグナル）で操作を渡す（演出の終わりを待たずに動けるので、途切れない）
/// </summary>
public class CutscenePlayer : MonoBehaviour
{
	[Tooltip("タイムラインを再生するコンポーネント")]
	[SerializeField] PlayableDirector playableDirector;
	[Tooltip("演出の間だけ出す物（カメラ・爆発・音）の親")]
	[SerializeField] GameObject cutsceneObjects;
	[Tooltip("演出のUI（黒い帯・エリア名・スキップ）")]
	[SerializeField] CutsceneUIView cutsceneUIView;
	[Tooltip("演出が終わった時に、プレイヤーとカメラが見ている方向（このオブジェクトの前（青い矢印）の向き）")]
	[SerializeField] Transform endDirection;
	[Tooltip("演出の間、カメラに映すレイヤー（敵のHPバーやアイテムの目印などのUIは映さない）")]
	[SerializeField] LayerMask cutsceneCullingMask;

	[Tooltip("このステージのメインカメラ（ステージごとに別の物なので、再生する時に取得する）")]
	Camera mainCamera;
	[Tooltip("演出の前に、メインカメラに映していたレイヤー（演出が終わったら、これに戻す）")]
	int gameCullingMask = 0;

	[Tooltip("スキップするまでに、ボタンを押し続ける時間（秒）（間違えて押しただけでは飛ばないようにする）")]
	const float SkipHoldTime = 0.7f;
	[Tooltip("スキップのボタンを押している時間（秒）")]
	float skipHoldTimer = 0.0f;

	[Tooltip("再生中か？")]
	bool isPlaying = false;
	[Tooltip("スキップしている途中か？（画面を暗くして、演出を終わらせている間）")]
	bool isSkipping = false;
	[Tooltip("もう操作をプレイヤーに渡したか？（渡した後も、カメラがつながり終わるまで演出は続く）")]
	bool isControlHandedOver = false;

	[Tooltip("ゲームのUIを、少しずつ出すのにかける時間（秒）")]
	const float GameUIFadeTime = 0.6f;
	[Tooltip("ゲームのUIを隠している時のアルファ値")]
	const float HideAlpha = 0.0f;
	[Tooltip("ゲームのUIを出している時のアルファ値")]
	const float ShowAlpha = 1.0f;
	[Tooltip("ゲームのUIの、今のアルファ値")]
	float gameUIAlpha = ShowAlpha;

	void Awake()
	{
		cutsceneObjects.SetActive(false);
		cutsceneUIView.Hide();
	}

	/// <summary>
	/// 演出を再生する
	/// </summary>
	public void Play()
	{
		if (isPlaying == true)
		{
			return;
		}

		isPlaying = true;
		isSkipping = false;
		isControlHandedOver = false;
		skipHoldTimer = 0.0f;

		InGameManager.SingletonInstance.IsCutscenePlaying = true;
		SetGameUIAlpha(HideAlpha);
		ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.HideCrosshairAndMap();
		mainCamera = Camera.main;
		gameCullingMask = mainCamera.cullingMask;
		mainCamera.cullingMask = cutsceneCullingMask;
		PlayerManagerPresenter.SingletonInstance.LookInDirection(endDirection.forward);

		cutsceneObjects.SetActive(true);
		cutsceneUIView.Show();

		BindCinemachineBrain();
		playableDirector.stopped += OnTimelineStopped;
		playableDirector.Play();
	}

	/// <summary>
	/// タイムラインのカメラのトラックに、このステージのメインカメラをつなぐ
	/// </summary>
	void BindCinemachineBrain()
	{
		CinemachineBrain cinemachineBrain = mainCamera.GetComponent<CinemachineBrain>();
		//outputs は、タイムラインの全部のトラックの「つなぐ物の種類」の一覧
		foreach (PlayableBinding playableBinding in playableDirector.playableAsset.outputs)
		{
			if (playableBinding.outputTargetType == typeof(CinemachineBrain))
			{
				playableDirector.SetGenericBinding(playableBinding.sourceObject, cinemachineBrain);
			}
		}
	}

	void Update()
	{
		if (isPlaying == false)
		{
			return;
		}

		UpdatePause();

		//操作を渡した後は、スキップを受け付けない（Space と A ボタンは、もうゲームの操作に使う）
		if (isControlHandedOver == true)
		{
			return;
		}

		//画面が明るくなり終わるまでと、ポーズ中は、スキップを受け付けない
		if (InGameManager.SingletonInstance.IsGamePlayReady == false || InGameManager.SingletonInstance.IsPause == true)
		{
			return;
		}

		UpdateSkip();
	}

	/// <summary>
	/// ポーズに合わせて、タイムラインを一時停止・再開する（ポーズ中に、音だけが進まないようにする）
	/// </summary>
	void UpdatePause()
	{
		if (InGameManager.SingletonInstance.IsPause == true && playableDirector.state == PlayState.Playing)
		{
			playableDirector.Pause();
		}
		else if (InGameManager.SingletonInstance.IsPause == false && playableDirector.state == PlayState.Paused)
		{
			playableDirector.Resume();
		}
	}

	/// <summary>
	/// スキップのボタンを押し続けている時間を数えて、時間が来たらスキップする
	/// </summary>
	void UpdateSkip()
	{
		if (isSkipping == true)
		{
			return;
		}

		if (Input.GetKey(KeyCode.Space) || Input.GetButton("XInput A"))
		{
			skipHoldTimer = skipHoldTimer + Time.deltaTime;
		}
		else
		{
			skipHoldTimer = 0.0f;
		}

		cutsceneUIView.SetSkipFillAmount(skipHoldTimer / SkipHoldTime);

		if (SkipHoldTime <= skipHoldTimer)
		{
			StartCoroutine(Skip());
		}
	}

	/// <summary>
	/// スキップする（画面を暗くしてから演出を終わらせて、ゲームの画面へ明るく戻す）
	/// </summary>
	IEnumerator Skip()
	{
		isSkipping = true;
		yield return StartCoroutine(cutsceneUIView.FadeOut());

		//止めると、OnTimelineStoppedが呼ばれる
		playableDirector.Stop();

		yield return StartCoroutine(cutsceneUIView.FadeIn());
	}

	/// <summary>
	/// 操作をプレイヤーに渡す（タイムラインの「操作を渡す」の印から呼ばれる。スキップした時は、演出を終わらせる時に呼ぶ）
	/// </summary>
	public void HandOverControl()
	{
		if (isPlaying == false || isControlHandedOver == true)
		{
			return;
		}

		isControlHandedOver = true;
		mainCamera.cullingMask = gameCullingMask;
		InGameManager.SingletonInstance.IsCutscenePlaying = false;
		StartCoroutine(FadeInGameUI());
	}

	/// <summary>
	/// タイムラインが止まった時の処理（最後まで再生した時も、スキップした時も呼ばれる）
	/// </summary>
	void OnTimelineStopped(PlayableDirector stoppedDirector)
	{
		Finish();
	}

	/// <summary>
	/// 演出を終わらせて、ゲームに戻す
	/// </summary>
	void Finish()
	{
		if (isPlaying == false)
		{
			return;
		}

		HandOverControl();

		isPlaying = false;
		playableDirector.stopped -= OnTimelineStopped;

		cutsceneObjects.SetActive(false);
		cutsceneUIView.Hide();
	}

	/// <summary>
	/// ゲームのUIを、少しずつ出す（急に出て、演出とゲームの境目が目立たないようにする）
	/// </summary>
	IEnumerator FadeInGameUI()
	{
		while (gameUIAlpha < ShowAlpha)
		{
			//MoveTowardsは、目標を行き過ぎずに、最後は目標と同じ値になる
			SetGameUIAlpha(Mathf.MoveTowards(gameUIAlpha, ShowAlpha, Time.deltaTime / GameUIFadeTime));
			yield return null;
		}
	}

	/// <summary>
	/// ゲームのUI（HUDと、プレイヤーの横の3DのUI）のアルファ値を、まとめて決める
	/// </summary>
	/// <param name="alpha">アルファ値</param>
	void SetGameUIAlpha(float alpha)
	{
		gameUIAlpha = alpha;
		ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.SetHudAlpha(alpha);
		PlayerManagerPresenter.SingletonInstance.PlayerUIView.SetCanvasAlpha(alpha);
	}

	void OnDestroy()
	{
		if (InGameManager.SingletonInstance == null || ScreenUIManagerPresenter.SingletonInstance == null || PlayerManagerPresenter.SingletonInstance == null)
		{
			return;
		}

		//ゲームのUIを出している途中でステージが切り替わった時に、薄いままにならないようにする
		if (gameUIAlpha < ShowAlpha)
		{
			SetGameUIAlpha(ShowAlpha);
		}

		//再生中にステージが切り替わった時に、操作できないままにならないようにする
		if (isPlaying == true)
		{
			playableDirector.stopped -= OnTimelineStopped;
			InGameManager.SingletonInstance.IsCutscenePlaying = false;
		}
	}
}
