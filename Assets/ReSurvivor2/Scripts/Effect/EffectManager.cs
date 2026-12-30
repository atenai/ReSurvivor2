using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// エフェクトを管理するマネージャークラス
/// </summary>
public class EffectManager : MonoBehaviour
{
	/// <summary> シングルトンで作成（ゲーム中に１つのみにする）</summary>
	static EffectManager singletonInstance = null;
	/// <summary>シングルトンのプロパティ</summary>
	public static EffectManager SingletonInstance => singletonInstance;


	[Header("着弾エフェクト")]
	//パス(Assets/Knife/PRO Effects FPS Muzzle flashes & Impacts/Particles/Prefabs/Impacts)

	[Tooltip("血の着弾エフェクト")]
	[SerializeField] BloodImpactEffectPool bloodImpactEffectPool;
	public BloodImpactEffectPool BloodImpactEffectPool => bloodImpactEffectPool;

	[Tooltip("鉄の着弾エフェクト")]
	[SerializeField] MetalImpactEffectPool metalImpactEffectPool;
	public MetalImpactEffectPool MetalImpactEffectPool => metalImpactEffectPool;
	[Tooltip("地面の着弾エフェクト")]
	[SerializeField] GroundImpactEffectPool groundImpactEffectPool;
	public GroundImpactEffectPool GroundImpactEffectPool => groundImpactEffectPool;
	[Tooltip("岩の着弾エフェクト")]
	[SerializeField] RockImpactEffectPool rockImpactEffectPool;
	public RockImpactEffectPool RockImpactEffectPool => rockImpactEffectPool;
	[Tooltip("コンクリートの着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool concreteImpactEffectPool;
	[Tooltip("鉄（ステージの物）の着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool steelImpactEffectPool;
	[Tooltip("レンガの着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool brickImpactEffectPool;
	[Tooltip("アスファルトの着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool asphaltImpactEffectPool;
	[Tooltip("タイルの着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool tileImpactEffectPool;
	[Tooltip("ガラスの着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool glassImpactEffectPool;
	[Tooltip("木の着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool woodImpactEffectPool;
	[Tooltip("薄い板（合板・段ボール）の着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool plywoodImpactEffectPool;
	[Tooltip("ぬかるみの着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool mudImpactEffectPool;
	[Tooltip("砂の着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool sandImpactEffectPool;
	[Tooltip("雪の着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool snowImpactEffectPool;
	[Tooltip("水しぶき（川・海・水たまり）の着弾エフェクト")]
	[SerializeField] SurfaceImpactEffectPool waterImpactEffectPool;

	[Tooltip("弾が当たった場所の材質を調べるための表")]
	[SerializeField] ImpactSurfaceTable impactSurfaceTable;

	[Header("弾道")]
	[Tooltip("エネミーの弾（弾道処理と弾道エフェクト）")]
	[SerializeField] EnemyBulletPool enemyBulletPool;
	public EnemyBulletPool EnemyBulletPool => enemyBulletPool;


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

	/// <summary>
	/// プレイヤーの弾の着弾エフェクト（プレイヤーの弾は、カメラの位置からまっすぐ飛ぶ）
	/// </summary> 
	public void ImpactEffect(RaycastHit hit)
	{
		ImpactEffect(hit, PlayerCameraManager.SingletonInstance.transform.position);
	}

	/// <summary>
	/// 着弾エフェクト（当たった物に合わせて出し分ける）
	/// </summary>
	/// <param name="hit">弾が当たった場所</param>
	/// <param name="startPosition">弾の通り道の始まり（プレイヤーの弾はカメラの位置、敵の弾は銃口の位置）</param>
	public void ImpactEffect(RaycastHit hit, Vector3 startPosition)
	{
		//敵の兵士に当たった時は、血を出す（プレイヤーに当たった時は、下の else に進んで砂ぼこりを出す）
		if (hit.collider.gameObject.CompareTag("Enemy") || hit.collider.gameObject.CompareTag("GroundEnemy"))//※間違ってオブジェクトの設定にレイヤーとタグを間違えるなよおれｗ
		{
			//bloodImpactEffect
			//GameObject impactGameObject = Instantiate(bloodImpactEffect, hit.point, Quaternion.LookRotation(hit.normal));
			//Destroy(impactGameObject, 2.0f);
			bloodImpactEffectPool.GetGameObject(hit.point, Quaternion.LookRotation(hit.normal));
		}
		else if (hit.collider.gameObject.CompareTag("FlyingEnemy"))
		{
			//metal2ImpactEffect
			//GameObject impactGameObject = Instantiate(metal2ImpactEffect, hit.point, Quaternion.LookRotation(hit.normal));
			//Destroy(impactGameObject, 2.0f);
			metalImpactEffectPool.GetGameObject(hit.point, Quaternion.LookRotation(hit.normal));
		}
		else
		{
			PlayStageImpactEffect(hit, startPosition);
		}
	}

	/// <summary>
	/// ステージの物に当たった時の着弾エフェクト
	/// </summary>
	/// <param name="hit">弾が当たった場所</param>
	/// <param name="startPosition">弾の通り道の始まり</param>
	void PlayStageImpactEffect(RaycastHit hit, Vector3 startPosition)
	{
		//水の底に当たった時は、底の材質ではなく、水面に水しぶきを上げる
		if (PlayWaterImpactEffect(startPosition, hit.point) == true)
		{
			return;
		}

		//弾が当たった場所の材質に合わせる
		PlaySurfaceImpactEffect(impactSurfaceTable.FindSurface(hit), hit.point, Quaternion.LookRotation(hit.normal));
	}

	/// <summary>
	/// 弾の通り道が水面に入っていれば、入った場所に水しぶきを上げる
	/// （水には当たり判定が無く、川には底も無い。何にも当たらなかった弾も、ここで調べる）
	/// </summary>
	/// <param name="startPosition">弾の通り道の始まり</param>
	/// <param name="endPosition">弾の通り道の終わり</param>
	/// <returns>水しぶきを上げたか？</returns>
	public bool PlayWaterImpactEffect(Vector3 startPosition, Vector3 endPosition)
	{
		Vector3 entryPoint;
		if (WaterSurface.FindEntryPoint(startPosition, endPosition, out entryPoint) == false)
		{
			return false;
		}

		waterImpactEffectPool.GetGameObject(entryPoint, Quaternion.LookRotation(Vector3.up));
		return true;
	}

	/// <summary>
	/// 材質に合わせた着弾エフェクト
	/// </summary>
	void PlaySurfaceImpactEffect(ImpactSurface surface, Vector3 position, Quaternion rotation)
	{
		switch (surface)
		{
			case ImpactSurface.Rock:
				rockImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Metal:
				steelImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Soil:
				groundImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Concrete:
				concreteImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Brick:
				brickImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Asphalt:
				asphaltImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Tile:
				tileImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Glass:
				glassImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Wood:
				woodImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Plywood:
				plywoodImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Mud:
				mudImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Sand:
				sandImpactEffectPool.GetGameObject(position, rotation);
				break;
			case ImpactSurface.Snow:
				snowImpactEffectPool.GetGameObject(position, rotation);
				break;
		}
	}
}
