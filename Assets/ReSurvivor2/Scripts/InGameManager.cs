using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// インゲーム全体のマネージャークラス
/// </summary> 
public class InGameManager : MonoBehaviour
{
	/// <summary> シングルトンで作成（ゲーム中に１つのみにする）</summary>
	static InGameManager singletonInstance = null;
	/// <summary>シングルトンのプロパティ</summary>
	public static InGameManager SingletonInstance => singletonInstance;

	[Tooltip("初回ロードかどうか：なぜなら毎度ステージが切り替わる度にセーブデータをロードしてしまうと不具合が起きるため")]
	static bool isFirstLoad = true;
	public static bool IsFirstLoad
	{
		get { return isFirstLoad; }
		set { isFirstLoad = value; }
	}

	[Tooltip("エディターで実行ロード時にマウスの座標が入力されてカメラが動いてしまう問題やキー入力でプレイヤーが移動してしまう問題の対処用")]
	bool isGamePlayReady = false;
	public bool IsGamePlayReady
	{
		get { return isGamePlayReady; }
		set { isGamePlayReady = value; }
	}

	/// <summary> ポーズ中か？</summary>
	bool isPause = false;
	public bool IsPause
	{
		get { return isPause; }
		set { isPause = value; }
	}

	/// <summary> 演出（カットシーン）の再生中か？（再生中は、プレイヤーの操作を止めて、ダメージも受けないようにする）</summary>
	bool isCutscenePlaying = false;
	public bool IsCutscenePlaying
	{
		get { return isCutscenePlaying; }
		set { isCutscenePlaying = value; }
	}

	/// <summary> もう再生した演出の名前（同じ演出を何度も再生しないため）</summary>
	List<string> playedCutsceneNames = new List<string>();

	[Header("キーアイテム")]

	[Tooltip("キーアイテム1がアクティブか？どうか")]
	[SerializeField] bool keyItem1 = false;
	public bool KeyItem1
	{
		get { return keyItem1; }
		set { keyItem1 = value; }
	}

	void Awake()
	{
		//staticな変数instanceはメモリ領域は確保されていますが、初回では中身が入っていないので、中身を入れます。
		if (singletonInstance == null)
		{
			singletonInstance = this;//thisというのは自分自身のインスタンスという意味になります。この場合、Playerのインスタンスという意味になります。
			DontDestroyOnLoad(this.gameObject);//シーンを切り替えた時に破棄しない
		}
		else
		{
			Destroy(this.gameObject);//中身がすでに入っていた場合、自身のインスタンスがくっついているゲームオブジェクトを破棄します。
		}

		Load();
	}

	/// <summary>
	/// セーブ
	/// </summary>
	public void Save()
	{
		Debug.Log("<color=cyan>インゲームマネージャーセーブ</color>");
		ES3.Save<bool>("KeyItem1", keyItem1);
		ES3.Save<List<string>>("PlayedCutsceneNames", playedCutsceneNames);
	}

	/// <summary>
	/// ロード
	/// </summary>
	void Load()
	{
		if (isFirstLoad == false)
		{
			return;
		}
		isFirstLoad = false;

		//Debug.Log("<color=purple>インゲームマネージャーロード</color>");
		keyItem1 = ES3.Load<bool>("KeyItem1", false);
		//Debug.Log("<color=purple>キーアイテム1 : " + keyItem1 + "</color>");
		playedCutsceneNames = ES3.Load<List<string>>("PlayedCutsceneNames", new List<string>());
	}

	/// <summary>
	/// この演出をもう再生したか？
	/// </summary>
	/// <param name="cutsceneName">演出の名前</param>
	/// <returns>もう再生していたらtrue</returns>
	public bool IsCutscenePlayed(string cutsceneName)
	{
		return playedCutsceneNames.Contains(cutsceneName);
	}

	/// <summary>
	/// この演出を再生したことを覚えておく（セーブすると、次に遊ぶ時も覚えている）
	/// </summary>
	/// <param name="cutsceneName">演出の名前</param>
	public void AddPlayedCutscene(string cutsceneName)
	{
		if (IsCutscenePlayed(cutsceneName) == true)
		{
			return;
		}

		playedCutsceneNames.Add(cutsceneName);
	}

	void Update()
	{
		//ゲームクリアーシーンとゲームオーバーシーンに切り替えたら切り上げる
		if (ChangeSceneManager.SingletonInstance.IsGameClearAndGameOverSceneSwitched == true)
		{
			return;
		}

		//ゲームクリアーとゲームオーバーをトリガーのどちらかが起動したら切り上げる
		if (ChangeSceneManager.SingletonInstance.IsGameClearTriggered == true || ChangeSceneManager.SingletonInstance.IsGameOverTriggered == true)
		{
			return;
		}

		//↑ロード中に動かせる処理
		if (InGameManager.SingletonInstance.IsGamePlayReady == false)
		{
			PlayerManagerPresenter.SingletonInstance.ResetMove();
			return;
		}
		//↓ロード中に動かせない処理

		if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P) || Input.GetButtonDown("XInput Start"))
		{
			isPause = isPause ? false : true;
			ScreenUIManagerPresenter.SingletonInstance.InputUpdate(isPause);
		}

		ScreenUIManagerPresenter.SingletonInstance.BeforeUpdate1();

		//ポーズ中は切り上げる
		if (isPause == true)
		{
			return;
		}

		//演出の再生中は切り上げる（プレイヤーをその場で止めておく。ミッションの残り時間も減らさない）
		if (isCutscenePlaying == true)
		{
			PlayerManagerPresenter.SingletonInstance.ResetMove();
			return;
		}

		ComputerMenuPresenter.SingletonInstance.BeforeUpdate();//10

		//コンピュータを使用中は切り上げる
		if (ComputerMenuPresenter.SingletonInstance.ComputerMenuModel.IsComputerMenuActive == true)
		{
			PlayerManagerPresenter.SingletonInstance.ResetMove();
			return;
		}

		PlayerManagerPresenter.SingletonInstance.AfterUpdate();
		PlayerCameraManager.SingletonInstance.AfterUpdate();
		//銃の状態に合わせて、プレイヤーのリロードのアニメーションを動かす（銃はPlayerCameraManagerが更新するので、その後に呼ぶ）
		PlayerManagerPresenter.SingletonInstance.AfterGunUpdate();
		TimerManager.SingletonInstance.AfterUpdate();
		ScreenUIManagerPresenter.SingletonInstance.AfterUpdate();
	}

	void FixedUpdate()
	{
		//ゲームクリアーシーンとゲームオーバーシーンに切り替えたら切り上げる
		if (ChangeSceneManager.SingletonInstance.IsGameClearAndGameOverSceneSwitched == true)
		{
			return;
		}

		//ゲームクリアーとゲームオーバーをトリガーのどちらかが起動したら切り上げる
		if (ChangeSceneManager.SingletonInstance.IsGameClearTriggered == true || ChangeSceneManager.SingletonInstance.IsGameOverTriggered == true)
		{
			return;
		}

		PlayerCameraManager.SingletonInstance.AlwaysFixedUpdate();

		//↑ロード中に動かせる処理
		if (InGameManager.SingletonInstance.IsGamePlayReady == false)
		{
			return;
		}
		//↓ロード中に動かせない処理

		//演出の再生中は切り上げる（カメラの回転とプレイヤーの移動を止める）
		if (isCutscenePlaying == true)
		{
			return;
		}

		PlayerCameraManager.SingletonInstance.AfterFixedUpdate();
		PlayerManagerPresenter.SingletonInstance.AfterFixedUpdate();
	}
}
