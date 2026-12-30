using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// スケルトンコード
/// 銃のモデルベース
/// MVPパターンのModel担当
/// </summary>
public abstract class GunModelBase
{
	[Header("銃のモデルベース")]
	protected EnumManager.GunTYPE gunType;
	public EnumManager.GunTYPE GetGunType => gunType;

	[Tooltip("銃のダメージ")]
	[SerializeField] protected float damage = 10.0f;
	[Tooltip("着弾した物体を後ろに押す力")]
	[SerializeField] protected float impactForce = 30.0f;
	[Tooltip("何秒間隔で撃つか")]
	[SerializeField] protected float fireRate = 0.1f;
	[Tooltip("射撃間隔時間用のカウントタイマー")]
	protected float fireCountTimer = 0.0f;
	[Tooltip("現在のマガジンの弾数")]
	protected int currentMagazine;
	public int CurrentMagazine => currentMagazine;
	[Tooltip("現在の残弾数")]
	protected int currentAmmo = 40;
	public int CurrentAmmo => currentAmmo;

	[Tooltip("リロードのオン・オフ")]
	protected bool isReloadTimeActive = false;
	public bool IsReloadTimeActive => isReloadTimeActive;

	[Tooltip("リロード時間用のカウントタイマー")]
	protected float reloadCountTimer = 0.0f;

	[Tooltip("弾が1発も入っていない時のマガジンの弾数")]
	protected const int EmptyMagazineCount = 0;

	[Tooltip("マガジンが空になってから経った時間（秒）（オートリロードを始めるまでの待ち時間を数える）")]
	protected float emptyMagazineTimer = 0.0f;

	/// <summary>
	/// リロードにかかる時間（秒）
	/// </summary>
	protected abstract float ReloadTime { get; }

	/// <summary>
	/// マガジンが空になってから、オートリロードを始めるまでの待ち時間（秒）
	/// （アサルトライフル・ショットガンは、この間に撃つボタンを押し直すと、ハンドガンに持ち替えて撃てる）
	/// </summary>
	protected abstract float AutoReloadWaitTime { get; }

	/// <summary>
	/// 1回撃つごとに、弾が近くをかすめた敵にたまる弾幕の量（決まった量までたまると、敵が制圧中になって動けなくなる）
	/// </summary>
	protected abstract float SuppressionPower { get; }

	/// <summary>
	/// リロードの進み具合（0がリロードの始まり、1が終わり）
	/// </summary>
	public float ReloadProgress => Mathf.Clamp01(reloadCountTimer / ReloadTime);

	/// <summary>
	/// マガジンに入る弾の数
	/// </summary>
	protected abstract int MagazineCapacity { get; }

	[Tooltip("マガジンの弾が少ないとみなす、マガジンに入る弾の数に対する割合（この割合以下になると、プレイヤーUIのマガジンの弾数を赤くする）")]
	const float LowMagazineRate = 0.3f;

	/// <summary>
	/// マガジンの弾が少ないか？（マガジンに入る弾の数の3割以下）
	/// </summary>
	public bool IsMagazineLow => currentMagazine <= MagazineCapacity * LowMagazineRate;

	/// <summary>
	/// 予備の弾が少ないか？（マガジン1本分以下）
	/// </summary>
	public bool IsAmmoLow => currentAmmo <= MagazineCapacity;

	//※銃は、撃った・リロードを始めたことを知らせるだけで、マズルフラッシュや音などの見た目は、知らせを受け取った側が出す
	//  （銃の側は、プレイヤーの見た目やアニメーションの側を知らない）
	/// <summary>
	/// 弾を撃った時の知らせ
	/// </summary>
	public event UnityAction OnFired;

	/// <summary>
	/// リロードを始めた時の知らせ
	/// </summary>
	public event UnityAction OnReloadStarted;

	/// <summary>
	/// リロードで弾を送り込む時の知らせ（スライドやボルトを前へ戻す動きを始めた時）
	/// </summary>
	public event UnityAction OnChambered;

	/// <summary>
	/// 弾を撃ったことを知らせる
	/// </summary>
	protected void NotifyFired()
	{
		OnFired?.Invoke();
	}

	/// <summary>
	/// リロードを始めたことを知らせる
	/// </summary>
	protected void NotifyReloadStarted()
	{
		OnReloadStarted?.Invoke();
	}

	/// <summary>
	/// リロードで弾を送り込むことを知らせる
	/// </summary>
	protected void NotifyChambered()
	{
		OnChambered?.Invoke();
	}

	/// <summary>
	/// このフレームで、リロードの時間が、指定した時間を過ぎたか？
	/// </summary>
	/// <param name="previousReloadTime">このフレームで進める前の、リロードの時間（秒）</param>
	/// <param name="time">過ぎたかを調べる時間（リロードを始めてからの秒数）</param>
	/// <returns>過ぎたか？（過ぎたフレームだけtrue）</returns>
	protected bool IsReloadTimePassed(float previousReloadTime, float time)
	{
		return previousReloadTime < time && time <= reloadCountTimer;
	}

	/// <summary>
	/// セーブ
	/// </summary>
	public abstract void Save();

	/// <summary>
	/// ロード
	/// </summary>
	public abstract void Load();

	/// <summary>
	/// 一連の全ての処理
	/// </summary>
	public abstract void AllSystem(bool isAim);

	/// <summary>
	/// 射撃
	/// </summary> 
	protected void Shoot(bool isAim)
	{
		if (isAim == false)
		{
			return;
		}

		if (currentMagazine == 0)
		{
			return;
		}

		if (isReloadTimeActive == true)
		{
			return;
		}

		if (fireCountTimer <= 0.0f)//カウントタイマーが0以下の場合は中身を実行する
		{
			currentMagazine = currentMagazine - 1;//現在のマガジンの弾数を-1する
			Fire();
			fireCountTimer = fireRate;//カウントタイマーに射撃を待つ時間を入れる
		}
	}

	/// <summary>
	/// 射撃カウントタイマーリセット
	/// </summary>
	protected void ResetFireCountTimer()
	{
		//カウントタイマーが0以上なら中身を実行する
		if (0.0f < fireCountTimer)
		{
			//カウントタイマーを減らす
			fireCountTimer = fireCountTimer - Time.deltaTime;
		}
	}

	/// <summary>
	/// オートリロード（マガジンが空になってから、待ち時間が経ったらリロードを始める）
	/// </summary>
	protected void AutoReloadTrigger()
	{
		//弾が0以下なら切り上げ
		if (currentAmmo <= 0)
		{
			return;
		}

		//マガジンに弾が残っている間は、待ち時間を数えない
		if (0 < currentMagazine)
		{
			emptyMagazineTimer = 0.0f;
			return;
		}

		emptyMagazineTimer = emptyMagazineTimer + Time.deltaTime;
		if (AutoReloadWaitTime <= emptyMagazineTimer)
		{
			emptyMagazineTimer = 0.0f;
			isReloadTimeActive = true;//リロードのオン
		}
	}

	/// <summary>
	/// オートリロードの待ち時間を飛ばす（ハンドガンからメインの銃に持ち直した時は、すぐにリロードを始める）
	/// </summary>
	public void SkipAutoReloadWait()
	{
		emptyMagazineTimer = AutoReloadWaitTime;
	}

	/// <summary>
	/// 撃つボタンを押した瞬間か？（左クリック・Enter・コントローラーのRT）
	/// </summary>
	public static bool IsFireButtonDown()
	{
		return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || XInputManager.SingletonInstance.XInputTriggerHandler.DownRT;
	}

	/// <summary>
	/// リロードボタンを押しているか？（Rキー・コントローラーのX）
	/// </summary>
	public static bool IsReloadButtonPressed()
	{
		return Input.GetKey(KeyCode.R) || Input.GetButtonDown("XInput X");
	}

	/// <summary>
	/// 手動リロード
	/// </summary>
	/// <param name="magazineCapacity">銃の最大残弾数</param>
	protected void ManualReloadTrigger(int magazineCapacity)
	{
		//残弾数が満タンなら切り上げ
		if (currentMagazine == magazineCapacity)
		{
			return;
		}

		//弾が0以下なら切り上げ
		if (currentAmmo <= 0)
		{
			return;
		}

		isReloadTimeActive = true;//リロードのオン
	}

	/// <summary>
	/// リロード
	/// </summary> 
	protected abstract void ReloadSystem();

	/// <summary>
	/// 弾を発射
	/// </summary> 
	protected abstract void Fire();

	/// <summary>
	/// 弾が近くをかすめた敵に、制圧の弾幕の量をためる
	/// </summary>
	/// <param name="direction">弾を撃った向き（長さ1）</param>
	protected void SuppressEnemies(Vector3 direction)
	{
		//弾が通る線の始まり（プレイヤーの銃は、カメラの位置から弾を飛ばしている）
		Vector3 start = PlayerCameraManager.SingletonInstance.transform.position;
		//弾が届く距離（m）
		float range = PlayerCameraManager.SingletonInstance.RaycastRange;
		//弾が通る線の終わり（何にも当たらない時は、弾が届く一番遠い位置）
		Vector3 end = start + direction * range;
		//弾が当たった物の情報（Raycastは、線が何かに当たるとtrueを返し、当たった位置などをここに入れる。BulletLayerMaskに入っていない、プレイヤー自身には当たらない）
		RaycastHit hit;
		if (Physics.Raycast(start, direction, out hit, range, PlayerCameraManager.SingletonInstance.BulletLayerMask) == true)
		{
			//何かに当たった弾は、その先へは飛ばない
			end = hit.point;
		}

		//弾が通った線を敵全員に知らせる（近くにいた敵にだけ、弾幕の量がたまる）
		EnemyManager.SingletonInstance.SuppressByBullet(start, end, SuppressionPower);
	}

	/// <summary>
	/// 弾を取得
	/// </summary>
	/// <param name="amount">追加する弾数</param>
	/// <param name="unityAction">イベント</param>
	public abstract void AcquireAmmo(int amount = 10, UnityAction unityAction = null);
}
