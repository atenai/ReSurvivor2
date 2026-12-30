using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using UnityEngine.Events;

/// <summary>
/// スケルトンコード
/// アサルトライフルモデル
/// MVPパターンのModel担当
/// </summary>
[Serializable]
public class AssaultRifleModel : GunModelBase
{
	[Header("アサルトライフル")]

	[Tooltip("アサルトライフルの散乱角度")]
	[SerializeField] float assaultRifleRandomAngle = 1.0f;

	[Tooltip("アサルトライフルの最大マガジン数")]
	readonly int assaultRifleMagazineCapacity = 30;

	[Tooltip("アサルトライフルの初期残弾数")]
	readonly int initCurrentAssaultRifleAmmoDefine = 150;

	[Tooltip("アサルトライフルの最大残弾数")]
	readonly int maxAssaultRifleAmmo = 300;//将来的には拡張マガジンポーチを取得すると増える的なものを入れるかも

	[Tooltip("アサルトライフルのリロード時間")]
	readonly float assaultRifleReloadTimeDefine = 1.5f;

	[Tooltip("アサルトライフルのリロードを始めてから、弾を送り込む動き（左手でチャージングハンドルを引いて前へ戻す）を始めるまでの時間（秒）")]
	readonly float assaultRifleChamberTimeDefine = 1.02f;

	[Tooltip("アサルトライフルのマガジンが空になってから、オートリロードを始めるまでの待ち時間（秒）（この間に撃つボタンを押し直すと、ハンドガンに持ち替えて撃てる）（フルオートで撃ち続けてマガジンが空になった時は、撃つボタンを一度離してから押し直すので、ショットガンより長くする）")]
	readonly float assaultRifleAutoReloadWaitTimeDefine = 1.0f;

	[Tooltip("アサルトライフルを1回撃つごとに、弾が近くをかすめた敵にたまる弾幕の量")]
	readonly float assaultRifleSuppressionPower = 1.0f;

	/// <summary>
	/// リロードにかかる時間（秒）
	/// </summary>
	protected override float ReloadTime => assaultRifleReloadTimeDefine;

	/// <summary>
	/// マガジンが空になってから、オートリロードを始めるまでの待ち時間（秒）
	/// </summary>
	protected override float AutoReloadWaitTime => assaultRifleAutoReloadWaitTimeDefine;

	/// <summary>
	/// 1回撃つごとに、弾が近くをかすめた敵にたまる弾幕の量
	/// </summary>
	protected override float SuppressionPower => assaultRifleSuppressionPower;

	/// <summary>
	/// マガジンに入る弾の数
	/// </summary>
	protected override int MagazineCapacity => assaultRifleMagazineCapacity;

	/// <summary>
	/// コンストラクタ
	/// </summary>
	public AssaultRifleModel()
	{
		this.gunType = EnumManager.GunTYPE.AssaultRifle;
	}

	/// <summary>
	/// セーブ
	/// </summary>
	public override void Save()
	{
		Debug.Log("<color=blue>アサルトライフルセーブ</color>");
		ES3.Save<int>("AssaultRifleCurrentMagazine", currentMagazine);
		ES3.Save<int>("CurrentAssaultRifleAmmo", currentAmmo);
	}

	/// <summary>
	/// ロード
	/// </summary>
	public override void Load()
	{
		//Debug.Log("<color=blue>アサルトライフルロード</color>");

		currentMagazine = ES3.Load<int>("AssaultRifleCurrentMagazine", assaultRifleMagazineCapacity);
		//Debug.Log("<color=purple>アサルトライフルマガジン : " + currentMagazine + "</color>");

		currentAmmo = ES3.Load<int>("CurrentAssaultRifleAmmo", initCurrentAssaultRifleAmmoDefine);
		//Debug.Log("<color=purple>アサルトライフル残弾数 : " + currentAmmo + "</color>");
	}

	/// <summary>
	/// 一連の全ての処理
	/// </summary>
	public override void AllSystem(bool isAim)
	{
		if (Input.GetMouseButton(0) || Input.GetKey(KeyCode.Return) || XInputManager.SingletonInstance.XInputTriggerHandler.IsPressedRT)//左クリックまたはEnterを押している場合に中身を実行する
		{
			Shoot(isAim);
		}
		ResetFireCountTimer();
		AutoReloadTrigger();
		if (IsReloadButtonPressed() == true)
		{
			ManualReloadTrigger(assaultRifleMagazineCapacity);
		}
		ReloadSystem();
	}

	/// <summary>
	/// リロード
	/// </summary> 
	protected override void ReloadSystem()
	{
		if (isReloadTimeActive == false)
		{
			return;
		}

		if (reloadCountTimer == 0)
		{
			NotifyReloadStarted();
		}

		//リロード中画像
		float previousReloadTime = reloadCountTimer;
		reloadCountTimer += Time.deltaTime;//リロードタイムをプラス

		//チャージングハンドルは、弾が残っている時のリロードでも引く
		if (IsReloadTimePassed(previousReloadTime, assaultRifleChamberTimeDefine) == true)
		{
			NotifyChambered();
		}

		if (assaultRifleReloadTimeDefine <= reloadCountTimer)//リロードタイムが10以上になったら
		{
			//弾リセット
			int oldMagazine = currentMagazine;
			int localMagazine = assaultRifleMagazineCapacity - currentMagazine;
			int localAmmo = currentAmmo - localMagazine;
			if (localAmmo < 0)
			{
				if (currentAmmo + oldMagazine < assaultRifleMagazineCapacity)
				{
					currentMagazine = currentAmmo + oldMagazine;
					currentAmmo = 0;
				}
				else
				{
					currentMagazine = assaultRifleMagazineCapacity;
					int totalAmmo = currentAmmo + oldMagazine;
					int resultAmmo = totalAmmo - assaultRifleMagazineCapacity;
					currentAmmo = resultAmmo;
				}
			}
			else
			{
				currentMagazine = assaultRifleMagazineCapacity;
				currentAmmo = localAmmo;
			}

			reloadCountTimer = 0.0f;//リロードタイムをリセット
			isReloadTimeActive = false;//リロードのオフ
		}
	}

	/// <summary>
	/// 弾を発射
	/// </summary> 
	protected override void Fire()
	{
		//撃ったことを知らせる（マズルフラッシュ・硝煙・射撃音・薬莢の音は、知らせを受け取った見た目の側が出す）
		NotifyFired();

		Vector3 direction = PlayerCameraManager.SingletonInstance.transform.forward;
		direction = Quaternion.AngleAxis(UnityEngine.Random.Range(-assaultRifleRandomAngle, assaultRifleRandomAngle), PlayerCameraManager.SingletonInstance.transform.up) * direction;
		direction = Quaternion.AngleAxis(UnityEngine.Random.Range(-assaultRifleRandomAngle, assaultRifleRandomAngle), PlayerCameraManager.SingletonInstance.transform.right) * direction;

		//弾が近くをかすめた敵に、制圧の弾幕の量をためる
		SuppressEnemies(direction);

		Ray ray = new Ray(PlayerCameraManager.SingletonInstance.transform.position, direction);
		Debug.DrawRay(ray.origin, ray.direction * PlayerCameraManager.SingletonInstance.RaycastRange, Color.red, 10.0f);
		RaycastHit hit;
		if (Physics.Raycast(ray, out hit, PlayerCameraManager.SingletonInstance.RaycastRange, PlayerCameraManager.SingletonInstance.BulletLayerMask) == true) // もしRayを投射して何らかのコライダーに衝突したら（BulletLayerMaskに入っていない、プレイヤー自身には当たらない）
		{
#if UNITY_EDITOR//Unityエディター上での処理
			PlayerCameraManager.SingletonInstance.HitName = hit.collider.gameObject.name; // 衝突した相手オブジェクトの名前を取得
#endif //終了 
			if (hit.collider.gameObject.CompareTag("Enemy") || hit.collider.gameObject.CompareTag("FlyingEnemy") || hit.collider.gameObject.CompareTag("GroundEnemy") || hit.collider.gameObject.CompareTag("Mine") || hit.collider.gameObject.CompareTag("Grenade") || hit.collider.gameObject.CompareTag("ExplosiveDrum"))//※間違ってオブジェクトの設定にレイヤーとタグを間違えるなよおれｗ
			{
				//ダメージ
				IEnemy enemy = hit.transform.GetComponent<IEnemy>();
				if (enemy != null)
				{
					bool isKill = enemy.GetHitPoint().Damage(damage);
					if (isKill == true)
					{
						//敵を倒した瞬間に画面のフチを光らせる
						ScreenUIManagerPresenter.SingletonInstance.ShowKillFlash();
					}
				}

				//着弾した物体を後ろに押す
				if (hit.rigidbody != null)
				{
					if (hit.collider.gameObject.CompareTag("FlyingEnemy") == false && hit.collider.gameObject.CompareTag("GroundEnemy") == false)
					{
						hit.rigidbody.AddForce(-hit.normal * impactForce);
					}
				}

				//ヒットレティクルを表示
				ScreenUIManagerPresenter.SingletonInstance.ScreenUIModel.IsHitReticule = true;

				//ヒット音を再生
				SoundManager.SingletonInstance.HitSEPool.GetGameObject(PlayerCameraManager.SingletonInstance.transform);

				//地雷を爆破
				Mine mine = hit.transform.GetComponent<Mine>();
				if (mine != null)
				{
					mine.Explosion();
				}

				//グレネードを爆破
				Grenade grenade = hit.transform.GetComponent<Grenade>();
				if (grenade != null)
				{
					grenade.Explosion();
				}

				//ドラム缶を爆破（弾が当たった物にドラム缶の部品が付いていれば、爆発させる）
				ExplosiveDrum explosiveDrum = hit.transform.GetComponent<ExplosiveDrum>();
				if (explosiveDrum != null)
				{
					explosiveDrum.Explosion();
				}
			}

			EffectManager.SingletonInstance.ImpactEffect(hit);
		}
		else
		{
			//何にも当たらなかった弾が水面に入っていれば、水しぶきを上げる
			EffectManager.SingletonInstance.PlayWaterImpactEffect(ray.origin, ray.GetPoint(PlayerCameraManager.SingletonInstance.RaycastRange));
		}

		//追跡開始（銃声で敵全員に気づかれる）
		EnemyManager.SingletonInstance.ChaseByGunshot();
	}

	/// <summary>
	/// 弾を取得
	/// </summary> 
	/// <param name="amount">追加する弾数</param>
	/// <param name="unityAction">イベント</param>
	public override void AcquireAmmo(int amount = 10, UnityAction unityAction = null)
	{
		if (maxAssaultRifleAmmo <= currentAmmo)
		{
			return;
		}

		currentAmmo = currentAmmo + amount;
		if (maxAssaultRifleAmmo <= currentAmmo)
		{
			currentAmmo = maxAssaultRifleAmmo;
		}

		unityAction?.Invoke();
	}
}
