using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using UnityEngine.Events;

/// <summary>
/// スケルトンコード
/// ハンドガンモデル
/// MVPパターンのModel担当
/// </summary>
[Serializable]
public class HandGunModel : GunModelBase
{
	[Header("ハンドガン")]

	[Tooltip("ハンドガンの最大マガジン数")]
	readonly int handGunMagazineCapacity = 7;

	[Tooltip("ハンドガンの初期残弾数")]
	readonly int initCurrentHandGunAmmoDefine = 35;

	[Tooltip("ハンドガンの最大残弾数")]
	readonly int maxHandGunAmmo = 70;//将来的には拡張マガジンポーチを取得すると増える的なものを入れるかも

	[Tooltip("ハンドガンのリロード時間")]
	readonly float handGunReloadTimeDefine = 1.5f;

	[Tooltip("ハンドガンのリロードを始めてから、弾を送り込む動き（左手でスライドを引いて前へ戻す）を始めるまでの時間（秒）")]
	readonly float handGunChamberTimeDefine = 0.86f;

	[Tooltip("ハンドガンのマガジンが空になってから、オートリロードを始めるまでの待ち時間（秒）（ハンドガンは持ち替える銃がないので、すぐにリロードする）")]
	readonly float handGunAutoReloadWaitTimeDefine = 0.0f;

	[Tooltip("ハンドガンを1回撃つごとに、弾が近くをかすめた敵にたまる弾幕の量")]
	readonly float handGunSuppressionPower = 1.5f;

	/// <summary>
	/// リロードにかかる時間（秒）
	/// </summary>
	protected override float ReloadTime => handGunReloadTimeDefine;

	/// <summary>
	/// マガジンが空になってから、オートリロードを始めるまでの待ち時間（秒）
	/// </summary>
	protected override float AutoReloadWaitTime => handGunAutoReloadWaitTimeDefine;

	/// <summary>
	/// 1回撃つごとに、弾が近くをかすめた敵にたまる弾幕の量
	/// </summary>
	protected override float SuppressionPower => handGunSuppressionPower;

	/// <summary>
	/// マガジンに入る弾の数
	/// </summary>
	protected override int MagazineCapacity => handGunMagazineCapacity;

	/// <summary>
	/// コンストラクタ
	/// </summary>
	public HandGunModel()
	{
		this.gunType = EnumManager.GunTYPE.HandGun;
	}

	/// <summary>
	/// セーブ
	/// </summary>
	public override void Save()
	{
		Debug.Log("<color=red>ハンドガンセーブ</color>");
		ES3.Save<int>("HandGunCurrentMagazine", currentMagazine);
		ES3.Save<int>("CurrentHandGunAmmo", currentAmmo);
	}

	/// <summary>
	/// ロード
	/// </summary>
	public override void Load()
	{
		//Debug.Log("<color=red>ハンドガンロード</color>");

		currentMagazine = ES3.Load<int>("HandGunCurrentMagazine", handGunMagazineCapacity);
		//Debug.Log("<color=purple>ハンドガンマガジン : " + currentMagazine + "</color>");

		currentAmmo = ES3.Load<int>("CurrentHandGunAmmo", initCurrentHandGunAmmoDefine);
		//Debug.Log("<color=purple>ハンドガン残弾数 : " + currentAmmo + "</color>");
	}

	/// <summary>
	/// 一連の全ての処理
	/// </summary>
	public override void AllSystem(bool isAim)
	{
		if (IsFireButtonDown() == true)//左クリックまたはEnterを押した場合に中身を実行する
		{
			Shoot(isAim);
		}
		ResetFireCountTimer();
		AutoReloadTrigger();
		if (IsReloadButtonPressed() == true)
		{
			ManualReloadTrigger(handGunMagazineCapacity);
		}
		ReloadSystem();
	}

	/// <summary>
	/// アサルトライフル・ショットガンの弾が切れて、ハンドガンに持ち替えている間の処理
	/// （撃つだけ。左手でメインの銃を持っていて、マガジンを交換できないので、リロードはしない）
	/// </summary>
	/// <param name="isAim">構えているか？</param>
	/// <param name="isFirstShot">ハンドガンを抜き終わった時の1発目か？（持ち替えるきっかけになった、撃つボタンの分を撃つ）</param>
	public void SideArmSystem(bool isAim, bool isFirstShot)
	{
		if (isFirstShot == true || IsFireButtonDown() == true)
		{
			Shoot(isAim);
		}
		ResetFireCountTimer();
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

		//弾を撃ち尽くして、スライドが後ろで止まっている時だけ、スライドを前へ戻して弾を送り込む（弾が残っている時は、スライドは前にあるまま）
		if (currentMagazine == EmptyMagazineCount && IsReloadTimePassed(previousReloadTime, handGunChamberTimeDefine) == true)
		{
			NotifyChambered();
		}

		if (handGunReloadTimeDefine <= reloadCountTimer)//リロードタイムが10以上になったら
		{
			//弾リセット
			int oldMagazine = currentMagazine;
			int localMagazine = handGunMagazineCapacity - currentMagazine;
			int localAmmo = currentAmmo - localMagazine;
			if (localAmmo < 0)
			{
				if (currentAmmo + oldMagazine < handGunMagazineCapacity)
				{
					currentMagazine = currentAmmo + oldMagazine;
					currentAmmo = 0;
				}
				else
				{
					currentMagazine = handGunMagazineCapacity;
					int totalAmmo = currentAmmo + oldMagazine;
					int resultAmmo = totalAmmo - handGunMagazineCapacity;
					currentAmmo = resultAmmo;
				}
			}
			else
			{
				currentMagazine = handGunMagazineCapacity;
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

		//弾が近くをかすめた敵に、制圧の弾幕の量をためる
		SuppressEnemies(PlayerCameraManager.SingletonInstance.transform.forward);

		Ray ray = new Ray(PlayerCameraManager.SingletonInstance.transform.position, PlayerCameraManager.SingletonInstance.transform.forward);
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

				//追跡開始（銃声で敵全員に気づかれる）
				EnemyManager.SingletonInstance.ChaseByGunshot();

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
	}

	/// <summary>
	/// 弾を取得
	/// </summary> 
	/// <param name="amount">追加する弾数</param>
	/// <param name="unityAction">イベント</param>
	public override void AcquireAmmo(int amount = 10, UnityAction unityAction = null)
	{
		if (maxHandGunAmmo <= currentAmmo)
		{
			return;
		}

		currentAmmo = currentAmmo + amount;
		if (maxHandGunAmmo <= currentAmmo)
		{
			currentAmmo = maxHandGunAmmo;
		}

		unityAction?.Invoke();
	}
}
