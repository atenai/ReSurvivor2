using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// サウンドを管理するマネージャークラス
/// </summary>
public class SoundManager : MonoBehaviour
{
	/// <summary> シングルトンで作成（ゲーム中に１つのみにする）</summary>
	static SoundManager singletonInstance = null;
	/// <summary>シングルトンのプロパティ</summary>
	public static SoundManager SingletonInstance => singletonInstance;

	[SerializeField] HitSEPool hitSEPool;
	public HitSEPool HitSEPool => hitSEPool;

	[SerializeField] HandGunShootSEPool handGunShootSEPool;
	public HandGunShootSEPool HandGunShootSEPool => handGunShootSEPool;

	[SerializeField] HandGunBulletCasingSEPool handGunBulletCasingSEPool;
	public HandGunBulletCasingSEPool HandGunBulletCasingSEPool => handGunBulletCasingSEPool;

	[SerializeField] HandGunReloadSEPool handGunReloadSEPool;
	public HandGunReloadSEPool HandGunReloadSEPool => handGunReloadSEPool;

	[Tooltip("ハンドガンのスライドのSE（空の銃のリロードで、スライドを前へ戻す時に鳴らす）")]
	[SerializeField] HandGunSlideSEPool handGunSlideSEPool;
	public HandGunSlideSEPool HandGunSlideSEPool => handGunSlideSEPool;

	[SerializeField] AssaultRifleShootSEPool assaultRifleShootSEPool;
	public AssaultRifleShootSEPool AssaultRifleShootSEPool => assaultRifleShootSEPool;

	[SerializeField] AssaultRifleBulletCasingSEPool assaultRifleBulletCasingSEPool;
	public AssaultRifleBulletCasingSEPool AssaultRifleBulletCasingSEPool => assaultRifleBulletCasingSEPool;

	[SerializeField] AssaultRifleReloadSEPool assaultRifleReloadSEPool;
	public AssaultRifleReloadSEPool AssaultRifleReloadSEPool => assaultRifleReloadSEPool;

	[Tooltip("アサルトライフルのボルトのSE（リロードで、チャージングハンドルを引いてボルトを前へ戻す時に鳴らす）")]
	[SerializeField] AssaultRifleBoltSEPool assaultRifleBoltSEPool;
	public AssaultRifleBoltSEPool AssaultRifleBoltSEPool => assaultRifleBoltSEPool;

	[SerializeField] ShotGunShootSEPool shotGunShootSEPool;
	public ShotGunShootSEPool ShotGunShootSEPool => shotGunShootSEPool;

	[SerializeField] ShotGunBulletCasingSEPool shotGunBulletCasingSEPool;
	public ShotGunBulletCasingSEPool ShotGunBulletCasingSEPool => shotGunBulletCasingSEPool;

	[SerializeField] ShotGunReloadSEPool shotGunReloadSEPool;
	public ShotGunReloadSEPool ShotGunReloadSEPool => shotGunReloadSEPool;

	[Tooltip("ショットガンの弾込めのSE（弾を1発込めるたびに鳴らす）")]
	[SerializeField] ShotGunShellInsertSEPool shotGunShellInsertSEPool;
	public ShotGunShellInsertSEPool ShotGunShellInsertSEPool => shotGunShellInsertSEPool;

	[Tooltip("弾がかすめた時の風切り音")]
	[SerializeField] BulletFlybySEPool bulletFlybySEPool;
	public BulletFlybySEPool BulletFlybySEPool => bulletFlybySEPool;

	[Tooltip("エネミーの弾がプレイヤーの近くに着弾した時の着弾音")]
	[SerializeField] BulletImpactSEPool bulletImpactSEPool;
	public BulletImpactSEPool BulletImpactSEPool => bulletImpactSEPool;

	[Tooltip("アーマー回復のSE（アーマープレートを使って回復した時に鳴らす）")]
	[SerializeField] ArmorHealSEPool armorHealSEPool;
	/// <summary>アーマー回復のSE（アーマープレートを使って回復した時に鳴らす）</summary>
	public ArmorHealSEPool ArmorHealSEPool => armorHealSEPool;

	[Tooltip("スタミナ回復のSE（食料を食べて回復した時に鳴らす）")]
	[SerializeField] StaminaHealSEPool staminaHealSEPool;
	/// <summary>スタミナ回復のSE（食料を食べて回復した時に鳴らす）</summary>
	public StaminaHealSEPool StaminaHealSEPool => staminaHealSEPool;

	[Tooltip("アイテム取得のSE（アイテムを拾った時に鳴らす）")]
	[SerializeField] ItemAcquireSEPool itemAcquireSEPool;
	/// <summary>アイテム取得のSE（アイテムを拾った時に鳴らす）</summary>
	public ItemAcquireSEPool ItemAcquireSEPool => itemAcquireSEPool;

	[Tooltip("銃を構えた時のSE（プレイヤーが銃を構えた瞬間に鳴らす）")]
	[SerializeField] AimSEPool aimSEPool;
	/// <summary>銃を構えた時のSE（プレイヤーが銃を構えた瞬間に鳴らす）</summary>
	public AimSEPool AimSEPool => aimSEPool;

	[Tooltip("コンピューターを使う時のSE（コンピューターの画面が開いた時に鳴らす）")]
	[SerializeField] ComputerUseSEPool computerUseSEPool;
	/// <summary>コンピューターを使う時のSE（コンピューターの画面が開いた時に鳴らす）</summary>
	public ComputerUseSEPool ComputerUseSEPool => computerUseSEPool;

	[Tooltip("地雷を置いた時のSE（地雷を地面に置いた瞬間に鳴らす）")]
	[SerializeField] MinePlaceSEPool minePlaceSEPool;
	/// <summary>地雷を置いた時のSE（地雷を地面に置いた瞬間に鳴らす）</summary>
	public MinePlaceSEPool MinePlaceSEPool => minePlaceSEPool;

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
	}
}
