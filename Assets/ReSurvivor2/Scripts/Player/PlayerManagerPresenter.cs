using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;

/// <summary>
/// スケルトンコード
/// プレイヤーを管理するマネージャープレゼンタークラス
/// MVPパターンのPresenter担当
/// </summary>
public class PlayerManagerPresenter : MonoBehaviour
{
	/// <summary> シングルトンで作成（ゲーム中に１つのみにする）</summary>
	static PlayerManagerPresenter singletonInstance = null;
	/// <summary>シングルトンのプロパティ</summary>
	public static PlayerManagerPresenter SingletonInstance => singletonInstance;

	[Tooltip("初回ロードかどうか：なぜなら毎度ステージが切り替わる度にセーブデータをロードしてしまうと不具合が起きるため")]
	static bool isFirstLoad = true;
	public static bool IsFirstLoad
	{
		get { return isFirstLoad; }
		set { isFirstLoad = value; }
	}

	[Header("プレイヤーMVPパターン")]
	/// <summary>プレイヤーモデル</summary>
	PlayerModel playerModel = new PlayerModel();
	public PlayerModel PlayerModel => playerModel;

	[Tooltip("プレイヤーキャラクタービュー")]
	[SerializeField] PlayerCharacterView playerCharacterView;

	[Tooltip("プレイヤーUIビュー")]
	[SerializeField] PlayerUIView playerUIView;
	public PlayerUIView PlayerUIView => playerUIView;

	[Tooltip("リジッドボディ")]
	[SerializeField] Rigidbody rb;

	[Tooltip("カメラの揺れ")]
	[SerializeField] CinemachineImpulseSource cinemachineImpulseSource;

	[Tooltip("弾がかすめた方向だけ画面をぼかす")]
	[SerializeField] BulletGrazeBlur bulletGrazeBlur = new BulletGrazeBlur();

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
		Debug.Log("<color=cyan>プレイヤーセーブ</color>");
		playerModel.Save();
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

		//Debug.Log("<color=purple>プレイヤーロード</color>");
		playerModel.Load();
	}

	void Start()
	{
		//プレイヤーのアニメーションは、銃の状態を見て動かすので、銃の状態を読むための窓口を渡しておく
		playerCharacterView.Initialize(PlayerCameraManager.SingletonInstance.GunModelFacade, PlayerCameraManager.SingletonInstance.transform);

		Bind();

		InitHP();
		InitStamina();
		InitMine();
		InitRespawnPos();

		playerUIView.InitHP(playerModel.HP.CurrentHp);
		playerUIView.InitStamina(playerModel.Stamina.CurrentStamina);
		playerUIView.StartTextArmorPlate(playerModel.CurrentArmorPlate);
		playerUIView.StartTextFood(playerModel.CurrentFood);
		playerUIView.SetTextMagazine(PlayerCameraManager.SingletonInstance.GunModelFacade.GunModelBase.CurrentMagazine, PlayerCameraManager.SingletonInstance.GunModelFacade.GunModelBase.IsMagazineLow);
		playerUIView.SetTextAmmo(PlayerCameraManager.SingletonInstance.GunModelFacade.GunModelBase.CurrentAmmo, PlayerCameraManager.SingletonInstance.GunModelFacade.GunModelBase.IsAmmoLow);
		playerUIView.UpdateUITransform(playerModel.IsAim);
	}

	/// <summary>
	/// 銃のイベントをつなぐ
	/// </summary>
	void Bind()
	{
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnGunTYPEChanged += playerCharacterView.GunViewFacade.SwitchWeaponModel;
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnGunFired += playerCharacterView.GunViewFacade.Fire;
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnGunFired += playerCharacterView.PlayFireAnimation;
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnGunReloadStarted += playerCharacterView.GunViewFacade.ReloadStartSE;
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnShotGunShellInserted += playerCharacterView.GunViewFacade.ShotGunView.ShotGunShellInsertSE;
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnGunChambered += playerCharacterView.GunViewFacade.ChamberSE;
		playerCharacterView.GunViewFacade.SwitchWeaponModel(PlayerCameraManager.SingletonInstance.GunModelFacade.GetGunTYPE);
	}


	void OnDestroy()
	{
		bulletGrazeBlur.Stop();
		Unbind();
	}

	/// <summary>
	/// 銃のイベントを外す
	/// </summary>
	void Unbind()
	{
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnGunTYPEChanged -= playerCharacterView.GunViewFacade.SwitchWeaponModel;
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnGunFired -= playerCharacterView.GunViewFacade.Fire;
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnGunFired -= playerCharacterView.PlayFireAnimation;
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnGunReloadStarted -= playerCharacterView.GunViewFacade.ReloadStartSE;
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnShotGunShellInserted -= playerCharacterView.GunViewFacade.ShotGunView.ShotGunShellInsertSE;
		PlayerCameraManager.SingletonInstance.GunModelFacade.OnGunChambered -= playerCharacterView.GunViewFacade.ChamberSE;
	}

	public void ResetMove()
	{
		rb.velocity = Vector3.zero;
		playerModel.ResetMove();
		//ハンドガンに持ち替えている時は、メインの銃を持っている状態に戻す（持ち替えたまま次のステージに移らないようにする）
		PlayerCameraManager.SingletonInstance.GunModelFacade.CancelSideArm();
		//武器を切り替えている時は、切り替える先の銃を持っている状態にする（銃をしまう途中のまま次のステージに移らないようにする）
		PlayerCameraManager.SingletonInstance.GunModelFacade.CancelWeaponSwitch();
		playerCharacterView.ResetMoveAnimation();
		playerUIView.SetMinePlacingFillAmount(0.0f);
	}

	/// <summary>
	/// プレイヤーとカメラを、同じ方向へ向ける（演出が終わった時に、進む方向を見ているようにする）
	/// </summary>
	/// <param name="direction">向ける方向</param>
	public void LookInDirection(Vector3 direction)
	{
		//上下の向きは使わない（プレイヤーが傾かないようにする）
		Quaternion rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up));
		this.transform.rotation = rotation;
		PlayerCameraManager.SingletonInstance.SetNormalCamera(rotation);
	}

	/// <summary>
	/// HPの初期化処理
	/// </summary>
	void InitHP()
	{
		//シーン切り替え中と演出の再生中は無敵にする（シーンの切り替え中や、操作できない間に死亡しないようにする）
		playerModel.HP.Initialize(DamageEffect, ChangeSceneManager.SingletonInstance.GameOver, () => playerModel.UseArmorPlate((armorPlate) => playerUIView.StartTextArmorPlate(armorPlate)), HealEffect, () => SceneLoadManager.IsChangingScene == true || InGameManager.SingletonInstance.IsCutscenePlaying == true);
		//シェーダーへ値を渡す（これだけでOK）
		Shader.SetGlobalFloat("HP", PlayerModel.HP.CurrentHp / HitPoint.Max_Hp);
	}

	/// <summary>
	/// スタミナの初期化処理
	/// </summary>
	void InitStamina()
	{
		playerModel.Stamina.Initialize(ConsumeStaminaEffect, () => playerModel.UseFood((food) => playerUIView.SetTextFood(food)), RestoresStaminaEffect);
	}

	/// <summary>
	/// 地雷の初期化
	/// </summary> 
	void InitMine()
	{
		playerModel.MineSpawnCount = 0.0f;
		playerUIView.TextMine.text = playerModel.CurrentMine.ToString();
	}

	/// <summary>
	/// リスポーン座標
	/// </summary>
	void InitRespawnPos()
	{
		this.transform.position = playerModel.RespawnPosition;
		this.transform.rotation = playerModel.RespawnRotation;
	}

	public void AfterUpdate()
	{
		//構えた瞬間を見つけるために、入力を調べる前の構えの状態を覚えておく
		bool wasAim = playerModel.IsAim;
		playerModel.AfterUpdate();
		PlayAimSound(wasAim);

		if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.E) || Input.GetButtonDown("XInput RB"))
		{
			playerModel.Heal();
		}

		if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Q) || Input.GetButtonDown("XInput LB"))
		{
			playerModel.RestoresStamina();
		}

		Mine();

		NormalMoveAnimation();
		playerUIView.UpdateImageReload(PlayerCameraManager.SingletonInstance.GunModelFacade.GunModelBase.IsReloadTimeActive);
		playerUIView.UpdateImageSideArm(PlayerCameraManager.SingletonInstance.GunModelFacade.IsSideArmDrawWindowOpen);
		playerUIView.SetTextMagazine(PlayerCameraManager.SingletonInstance.GunModelFacade.GunModelBase.CurrentMagazine, PlayerCameraManager.SingletonInstance.GunModelFacade.GunModelBase.IsMagazineLow);
		playerUIView.SetTextAmmo(PlayerCameraManager.SingletonInstance.GunModelFacade.GunModelBase.CurrentAmmo, PlayerCameraManager.SingletonInstance.GunModelFacade.GunModelBase.IsAmmoLow);
	}


	/// <summary>
	/// 銃を構えた瞬間に、持っている銃の「構える音」を1回鳴らす（構え続けている間は鳴らさない）
	/// </summary>
	/// <param name="wasAim">入力を調べる前に、もう構えていたか？</param>
	void PlayAimSound(bool wasAim)
	{
		//もう構えていた時と、構えていない時は鳴らさない
		if (wasAim == true || playerModel.IsAim == false)
		{
			return;
		}

		//武器を切り替えている間に構えた時は、これから持つ銃の音を鳴らす
		SoundManager.SingletonInstance.AimSEPool.GetGameObject(this.transform, PlayerCameraManager.SingletonInstance.GunModelFacade.SelectedGunTYPE);
	}

	/// <summary>
	/// 移動アニメーション（プレイヤーの状態を、プレイヤーキャラクタービューに渡す）
	/// </summary>
	void NormalMoveAnimation()
	{
		//移動のアニメーションには、移動の向きと速さの割合を渡す（移動スティックを少しだけ倒した時は、歩くアニメーションになる）
		Vector2 move = playerModel.MoveInputDirection * playerModel.MoveRate;
		playerCharacterView.UpdateMoveAnimation(move.x, move.y, playerModel.IsDash, playerModel.IsPlacingMine);
		//※敵のマネージャーがないシーンでは、警戒体制の敵はいないことにする
		bool isEnemyAlert = EnemyManager.SingletonInstance != null && EnemyManager.SingletonInstance.IsAnyEnemyAlert() == true;
		playerCharacterView.UpdateAimAnimation(playerModel.IsAim, isEnemyAlert, PlayerCameraManager.SingletonInstance.IsEnemyClose);
		//地雷を置く時は、ボタンを押している間しゃがんで左手を地面へ下ろし、置いた後（置くのをやめた後）に立ち上がる
		playerCharacterView.UpdatePlaceMineAnimation(playerModel.MinePlacePhase, playerModel.MineSpawnCount / PlayerModel.Mine_Hold_Time, playerModel.MineStandUpCount / PlayerModel.Mine_Stand_Up_Time);
	}

	/// <summary>
	/// 銃を更新した後の処理（銃の状態に合わせて、プレイヤーのリロード・武器の切り替えのアニメーションを動かす）
	/// ※InGameManagerが、銃の更新（PlayerCameraManager.AfterUpdate）の後に呼ぶ
	/// </summary>
	public void AfterGunUpdate()
	{
		playerCharacterView.UpdateGunAnimation();
	}

	/// <summary>
	/// 地雷の設置（ボタンを押している間しゃがんでいき、設置にかかる時間が終わったら、ボタンを離さなくても自動で地雷を置く）
	/// </summary>
	void Mine()
	{
		//押しているかを判定
		if (Input.GetKey(KeyCode.Alpha4) || Input.GetKey(KeyCode.G) || XInputManager.SingletonInstance.XInputDPadHandler.UpHold)
		{
			PlacingMine();
		}
		else
		{
			//ボタンを離している間の処理（ポーズ中に離した時も、ポーズが終わった後にここを通る）
			ReleaseMineButton();
		}

		StandUpFromMine();
	}

	/// <summary>
	/// 地雷を設置中（ボタンを押している間、しゃがんで左手を地面へ下ろしていき、設置にかかる時間が終わったら地雷を置く）
	/// </summary>
	void PlacingMine()
	{
		//地雷を置いた後は、ボタンを一度離すまで、次の地雷を置き始めない（押したままでも、続けて置いてしまわないようにする）
		if (playerModel.IsMineButtonReleaseWait == true)
		{
			return;
		}

		//地雷を置いた後（置くのをやめた後）に立ち上がっている間は、次の地雷を置き始めない
		if (playerModel.MinePlacePhase == EnumManager.MinePlacePhaseTYPE.StandUp || playerModel.MinePlacePhase == EnumManager.MinePlacePhaseTYPE.Cancel)
		{
			return;
		}

		//リロード中は、地雷を置き始めない（しゃがんでいる途中でリロードが始まった時は、この後のStandUpFromMineで、置くのをやめる）
		GunModelFacade gunModelFacade = PlayerCameraManager.SingletonInstance.GunModelFacade;
		if (gunModelFacade.GunModelBase.IsReloadTimeActive == true)
		{
			return;
		}

		//地雷を持っていない時と、ハンドガンに持ち替えている間と、武器を切り替えている間は、地雷を置き始めない
		//（リロードやハンドガンの持ち替えや武器の切り替えの上半身の動きと、しゃがむ動きが重ならないようにする）
		if (playerModel.MinePlacePhase == EnumManager.MinePlacePhaseTYPE.None)
		{
			if (playerModel.CurrentMine <= 0 || gunModelFacade.IsSideArmActive == true || gunModelFacade.IsWeaponSwitching == true)
			{
				return;
			}
		}

		playerModel.MinePlacePhase = EnumManager.MinePlacePhaseTYPE.Crouch;
		playerModel.MineSpawnCount = playerModel.MineSpawnCount + Time.deltaTime;

		//設置にかかる時間が終わったら、ボタンを押したままでも、自動で地雷を置く
		if (PlayerModel.Mine_Hold_Time <= playerModel.MineSpawnCount)
		{
			PlacedMine();
			return;
		}

		playerUIView.SetMinePlacingFillAmount(playerModel.MineSpawnCount / PlayerModel.Mine_Hold_Time);
		Debug.Log("押しているフレーム数 : " + playerModel.MineSpawnCount);
	}

	/// <summary>
	/// 地雷を設置した（設置にかかる時間が終わった）
	/// </summary>
	void PlacedMine()
	{
		Debug.Log("長押し");
		CreateMine();
		//地雷を置いたので、立ち上がる
		playerModel.MineSpawnCount = 0.0f;
		playerModel.MineStandUpCount = 0.0f;
		playerModel.MinePlacePhase = EnumManager.MinePlacePhaseTYPE.StandUp;
		//ボタンはまだ押したままなので、一度離すまで、次の地雷を置き始めないようにする
		playerModel.IsMineButtonReleaseWait = true;
		playerUIView.SetMinePlacingFillAmount(0.0f);
	}

	/// <summary>
	/// 地雷を置くボタンを離している間の処理（しゃがんでいる途中で離した時は、地雷を置くのをやめる）
	/// </summary>
	void ReleaseMineButton()
	{
		//ボタンを離したので、次に押した時は、また地雷を置けるようにする
		playerModel.IsMineButtonReleaseWait = false;

		if (playerModel.MinePlacePhase != EnumManager.MinePlacePhaseTYPE.Crouch)
		{
			return;
		}

		//設置にかかる時間が終わる前に離したので、地雷を置くのをやめて、しゃがんだ分だけ戻す（押していた時間を、同じ速さで0まで戻す）
		playerModel.MinePlacePhase = EnumManager.MinePlacePhaseTYPE.Cancel;
		playerUIView.SetMinePlacingFillAmount(0.0f);
	}

	/// <summary>
	/// 地雷を置いた後（置くのをやめた後）に立ち上がる
	/// </summary>
	void StandUpFromMine()
	{
		switch (playerModel.MinePlacePhase)
		{
			case EnumManager.MinePlacePhaseTYPE.Crouch:
				//しゃがんでいる途中でリロードが始まった時は、地雷を置くのをやめる
				if (PlayerCameraManager.SingletonInstance.GunModelFacade.GunModelBase.IsReloadTimeActive == true)
				{
					playerModel.MinePlacePhase = EnumManager.MinePlacePhaseTYPE.Cancel;
					playerUIView.SetMinePlacingFillAmount(0.0f);
				}
				break;
			case EnumManager.MinePlacePhaseTYPE.StandUp:
				playerModel.MineStandUpCount = playerModel.MineStandUpCount + Time.deltaTime;
				if (PlayerModel.Mine_Stand_Up_Time <= playerModel.MineStandUpCount)
				{
					playerModel.MinePlacePhase = EnumManager.MinePlacePhaseTYPE.None;
				}
				break;
			case EnumManager.MinePlacePhaseTYPE.Cancel:
				playerModel.MineSpawnCount = playerModel.MineSpawnCount - Time.deltaTime;
				if (playerModel.MineSpawnCount <= 0.0f)
				{
					playerModel.MineSpawnCount = 0.0f;
					playerModel.MinePlacePhase = EnumManager.MinePlacePhaseTYPE.None;
				}
				break;
		}
	}

	/// <summary>
	/// 地雷を生成
	/// </summary>
	void CreateMine()
	{
		if (playerModel.CurrentMine <= 0)
		{
			return;
		}

		playerModel.CurrentMine = playerModel.CurrentMine - 1;
		playerUIView.TextMine.text = playerModel.CurrentMine.ToString();

		Vector3 localPosition = new Vector3(this.transform.position.x, 0.0f, this.transform.position.z);
		// キャラクターの前方にオブジェクトを生成
		Vector3 spawnPosition = localPosition + (this.transform.forward * playerModel.MineSpawnDistance);
		GameObject localGameObject = UnityEngine.Object.Instantiate(playerCharacterView.MinePrefab, spawnPosition, this.transform.rotation);
		//地面に置いて、スイッチを入れる音を、置いた地雷の位置で鳴らす
		SoundManager.SingletonInstance.MinePlaceSEPool.GetGameObject(localGameObject.transform);
	}

	/// <summary>
	/// 地雷を取得
	/// </summary> 
	public void AcquireMine()
	{
		if (playerModel.MaxMine <= playerModel.CurrentMine)
		{
			return;
		}

		playerModel.CurrentMine = playerModel.CurrentMine + 1;
		playerUIView.TextMine.text = playerModel.CurrentMine.ToString();
	}

	public void AfterFixedUpdate()
	{
		playerModel.ChangeMoveSpeed();
		NormalMove();
		AimMove();
	}

	/// <summary>
	/// 通常状態移動
	/// </summary>
	void NormalMove()
	{
		//地雷を置いている間は、その場で止まる
		if (playerModel.IsPlacingMine == true)
		{
			rb.velocity = new Vector3(0, rb.velocity.y, 0);
			return;
		}

		if (playerModel.IsAim == true)
		{
			return;
		}

		//カメラの方向から、XとZのベクトルを取得 0,0,1 * 1,0,1 = 1,0,1;
		playerModel.CameraForward = Vector3.Scale(Camera.main.transform.forward, new Vector3(1, 0, 1)).normalized;

		//方向キーの入力値とカメラの向きから、移動方向のベクトルを算出する
		playerModel.MoveForward = playerModel.CameraForward * playerModel.InputVertical + Camera.main.transform.right * playerModel.InputHorizontal;
		//移動方向のベクトルを正規化
		playerModel.MoveForward.Normalize();

		//移動方向にスピードを掛ける。ジャンプや落下がある場合は、別途Y軸方向の速度ベクトルを足す。
		//（移動スティックを少しだけ倒した時は、歩く速さにする）
		rb.velocity = playerModel.MoveForward * playerModel.NormalMoveSpeed * playerModel.MoveRate + new Vector3(0, rb.velocity.y, 0);

		//キャラクターの向きをキャラクターの進行方向にする
		if (playerModel.MoveForward != Vector3.zero)//向きベクトルがある場合は中身を実行する
		{
			this.transform.rotation = Quaternion.LookRotation(playerModel.MoveForward);
		}

		if (playerModel.IsDash == true)
		{
			if (playerModel.InputVertical <= -0.1f || 0.1f <= playerModel.InputVertical)//前後移動入力
			{
				//スタミナ消費
				playerModel.Stamina.ConsumeStamina(2.0f);
			}
			else if (playerModel.InputHorizontal <= -0.1f || 0.1f <= playerModel.InputHorizontal)//左右移動入力
			{
				//スタミナ消費
				playerModel.Stamina.ConsumeStamina(2.0f);
			}
			else
			{
				playerModel.IsDash = false;
			}
		}


#if UNITY_EDITOR
		VectorVisualizer();
#endif
	}

	/// <summary>
	/// 構えた状態移動
	/// </summary>
	void AimMove()
	{
		if (playerModel.IsAim == false)
		{
			return;
		}

		//※カメラの向きは、描画するカメラ（Camera.main）ではなく、カメラを回している土台（PlayerCameraManager）から取る
		//  （描画するカメラは、Cinemachineがフレームの最後に土台の向きを写すので、ここではまだ回す前の向きのまま。
		//    それに合わせると、カメラを回している間、プレイヤーが描画するカメラより遅れたり追いついたりして、ガクガクする）
		Transform cameraTransform = PlayerCameraManager.SingletonInstance.transform;

		//カメラの方向から、XとZのベクトルを取得 0,0,1 * 1,0,1 = 1,0,1;
		playerModel.CameraForward = Vector3.Scale(cameraTransform.forward, new Vector3(1, 0, 1)).normalized;

		//方向キーの入力値とカメラの向きから、移動方向のベクトルを算出する
		playerModel.MoveForward = playerModel.CameraForward * playerModel.InputVertical + cameraTransform.right * playerModel.InputHorizontal;
		//移動方向のベクトルを正規化
		playerModel.MoveForward.Normalize();

		//移動方向にスピードを掛ける。ジャンプや落下がある場合は、別途Y軸方向の速度ベクトルを足す。
		//（移動スティックを少しだけ倒した時は、歩く速さにする）
		rb.velocity = playerModel.MoveForward * playerModel.WeaponMoveSpeed * playerModel.MoveRate + new Vector3(0, rb.velocity.y, 0);

		//キャラクターの向きをカメラの前方にする
		if (playerModel.CameraForward != Vector3.zero)//向きベクトルがある場合は中身を実行する
		{
			this.transform.rotation = Quaternion.LookRotation(playerModel.CameraForward);
		}
	}

	/// <summary>
	/// ベクトルの可視化
	/// </summary>
	void VectorVisualizer()
	{
		Ray debugRayVelocity = new Ray(this.transform.position, rb.velocity);
		Debug.DrawRay(debugRayVelocity.origin, debugRayVelocity.direction, Color.magenta);
	}

	void LateUpdate()
	{
		//ボーンを曲げる際は必ずLateUpdateに書く必要がある！（これいつかメモする！）
		playerCharacterView.UpdateAimBones(playerModel.IsAim);
		//描画するカメラの向きが決まった後に、3DのUIの向きを合わせる
		playerUIView.UpdateUITransform(playerModel.IsAim);
		bulletGrazeBlur.Update(PlayerCameraManager.SingletonInstance.transform);
	}

	void OnCollisionEnter(Collision collision)
	{
		// 	Debug.Log("<color=red>当たった！ : " + collision.gameObject.name + "</color>");

		// if (collision.collider.tag == "Enemy" || collision.collider.tag == "FlyingEnemy" || collision.collider.tag == "GroundEnemy")
		// {
		// 	hp.Damage(10.0f);
		// 	CameraShaker();
		// }
	}

	/// <summary>
	/// カメラを揺さぶる
	/// </summary>
	void CameraShaker()
	{
		cinemachineImpulseSource.GenerateImpulse();
	}

	/// <summary>
	/// 弾がかすめた時に、弾が飛んできた方向の画面をぼかす
	/// </summary>
	/// <param name="fromDirection">プレイヤーから見た、弾が飛んできた方向（ワールド座標）</param>
	public void BlurBulletDirection(Vector3 fromDirection)
	{
		bulletGrazeBlur.Add(fromDirection);
	}

	/// <summary>
	/// ダメージエフェクト
	/// </summary>
	public void DamageEffect()
	{
		playerUIView.SliderHp.value = (float)playerModel.HP.CurrentHp / (float)HitPoint.Max_Hp;
		//シェーダーへ値を渡す（これだけでOK）
		Shader.SetGlobalFloat("HP", playerModel.HP.CurrentHp / HitPoint.Max_Hp);
		playerModel.IsDamage = true;
	}

	/// <summary>
	/// 回復エフェクト
	/// </summary>
	public void HealEffect()
	{
		playerUIView.SliderHp.value = (float)playerModel.HP.CurrentHp / (float)HitPoint.Max_Hp;
		//シェーダーへ値を渡す（これだけでOK）
		Shader.SetGlobalFloat("HP", playerModel.HP.CurrentHp / HitPoint.Max_Hp);
		playerModel.IsHpHeal = true;
		//ベストのジッパーを閉めて、上からたたく音を、プレイヤーの位置で鳴らす
		SoundManager.SingletonInstance.ArmorHealSEPool.GetGameObject(this.transform);
	}

	/// <summary>
	/// スタミナを消費エフェクト
	/// </summary> 
	void ConsumeStaminaEffect()
	{
		playerUIView.SliderStamina.value = (float)playerModel.Stamina.CurrentStamina / (float)Stamina.Max_Stamina;
	}

	/// <summary>
	/// スタミナを回復エフェクト
	/// </summary>
	void RestoresStaminaEffect()
	{
		playerUIView.SliderStamina.value = (float)playerModel.Stamina.CurrentStamina / (float)Stamina.Max_Stamina;
		playerModel.IsStaminaHeal = true;
		//食料を食べる音を、プレイヤーの位置で鳴らす
		SoundManager.SingletonInstance.StaminaHealSEPool.GetGameObject(this.transform);
	}

	void OnGUI()
	{
#if UNITY_EDITOR//Unityエディター上での処理

		GUIStyle styleGreen = new GUIStyle();
		styleGreen.fontSize = 30;
		GUIStyleState styleStateGreen = new GUIStyleState();
		styleStateGreen.textColor = Color.green;
		styleGreen.normal = styleStateGreen;

		GUIStyle styleRed = new GUIStyle();
		styleRed.fontSize = 30;
		GUIStyleState styleStateRed = new GUIStyleState();
		styleStateRed.textColor = Color.red;
		styleRed.normal = styleStateRed;

		GUIStyle styleBlack = new GUIStyle();
		styleBlack.fontSize = 30;
		GUIStyleState styleStateBlack = new GUIStyleState();
		styleStateBlack.textColor = Color.black;
		styleBlack.normal = styleStateBlack;

		GUIStyle styleYellow = new GUIStyle();
		styleYellow.fontSize = 30;
		GUIStyleState styleStateYellow = new GUIStyleState();
		styleStateYellow.textColor = Color.yellow;
		styleYellow.normal = styleStateYellow;

		int lineHeight = 50;

		GUI.Box(new Rect(10, 0 * lineHeight, 100, 50), "inputHorizontal", styleGreen);
		GUI.Box(new Rect(350, 0 * lineHeight, 100, 50), playerModel.InputHorizontal.ToString(), styleGreen);
		GUI.Box(new Rect(10, 1 * lineHeight, 100, 50), "inputVertical", styleGreen);
		GUI.Box(new Rect(350, 1 * lineHeight, 100, 50), playerModel.InputVertical.ToString(), styleGreen);
		GUI.Box(new Rect(10, 2 * lineHeight, 100, 50), "normalMoveSpeed", styleGreen);
		GUI.Box(new Rect(350, 2 * lineHeight, 100, 50), playerModel.NormalMoveSpeed.ToString(), styleGreen);
		GUI.Box(new Rect(10, 3 * lineHeight, 100, 50), "weaponMoveSpeed", styleGreen);
		GUI.Box(new Rect(350, 3 * lineHeight, 100, 50), playerModel.WeaponMoveSpeed.ToString(), styleGreen);
		GUI.Box(new Rect(10, 4 * lineHeight, 100, 50), "isDash", styleGreen);
		GUI.Box(new Rect(350, 4 * lineHeight, 100, 50), playerModel.IsDash.ToString(), styleGreen);
		GUI.Box(new Rect(10, 5 * lineHeight, 100, 50), "rb.velocity", styleGreen);
		GUI.Box(new Rect(350, 5 * lineHeight, 100, 50), rb.velocity.ToString(), styleGreen);
		GUI.Box(new Rect(10, 6 * lineHeight, 100, 50), "moveForward", styleGreen);
		GUI.Box(new Rect(350, 6 * lineHeight, 100, 50), playerModel.MoveForward.ToString(), styleGreen);
		GUI.Box(new Rect(10, 7 * lineHeight, 100, 50), "cameraForward", styleGreen);
		GUI.Box(new Rect(350, 7 * lineHeight, 100, 50), playerModel.CameraForward.ToString(), styleGreen);
		GUI.Box(new Rect(10, 8 * lineHeight, 100, 50), "isAim", styleGreen);
		GUI.Box(new Rect(350, 8 * lineHeight, 100, 50), playerModel.IsAim.ToString(), styleGreen);
		GUI.Box(new Rect(10, 9 * lineHeight, 100, 50), "spine_03.eulerAngles", styleGreen);
#endif //終了  
	}
}
