using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// インフィルコード
/// 銃を構えた時のSE（銃を持ち上げて、しっかり握る音。銃の種類ごとに音が違う）
/// </summary>
public class AimSEPool : MonoBehaviour
{
	[Tooltip("音のオブジェクトを使い回すためのプール")]
	ObjectPool<GameObject> objectPool;
	[Tooltip("プールで使い回す、音のプレファブ")]
	[SerializeField] GameObject prefab;
	[Tooltip("最初に作っておく数（構えるボタンを続けて押しても足りる数）")]
	const int DefaultCapacity = 4;
	[Tooltip("プールにためておく最大の数")]
	const int MaxCount = 10;

	[Tooltip("構える音が、この距離（m）までは音量が下がらない（カメラはプレイヤーの近くにあるので、自分が構えた音は一番大きく聞こえる）")]
	const float PlayerMinDistance = 5.0f;
	[Tooltip("構える音が、この距離（m）より遠くでは、音量がそれ以上下がらない")]
	const float PlayerMaxDistance = 50.0f;
	[Tooltip("プレイヤーが鳴らす時の3Dの設定（鳴った位置から聞こえる）")]
	[SerializeField] SpatialSoundSetting playerSpatialSetting = new SpatialSoundSetting(PlayerMinDistance, PlayerMaxDistance);

	/// <summary>
	/// オブジェクトプールの初期化処理
	/// </summary>
	void Start()
	{
		//オブジェクトプールの設定
		objectPool = new ObjectPool<GameObject>
		(
			OnCreatePoolObject,
			OnTakeFromPool,
			OnReturnedToPool,
			OnDestroyPoolObject,
			true,//必ずtrueにする（二重Releaseが即例外で分かるので、原因特定が一気に楽になります。）
			DefaultCapacity,
			MaxCount
		);

		List<GameObject> initGameObjectList = new List<GameObject>();

		//オブジェクトプールのゲームオブジェクトを初期生成する
		//必ずコンポーネントのインスペクターにあるPlay On Awakeのチェックを外してOFFにしておくこと！
		for (int i = 0; i < DefaultCapacity; i++)
		{
			GameObject initGameObject = objectPool.Get();
			initGameObject.transform.position = transform.position;
			initGameObjectList.Add(initGameObject);
		}

		foreach (GameObject initGameObject in initGameObjectList)
		{
			ReleaseGameObject(initGameObject);
		}

		initGameObjectList.Clear();
	}

	/// <summary>
	/// ObjectPoolコンストラクタ1つ目の引数の関数
	/// プールに空きが無い時に新たに生成する処理
	/// objectPool.Get()が呼ばれる
	/// </summary>
	GameObject OnCreatePoolObject()
	{
		GameObject gameObject = Instantiate(prefab, this.transform);
		return gameObject;
	}

	/// <summary>
	/// ObjectPoolコンストラクタ2つ目の引数の関数
	/// プールに空きがあった際の処理
	/// objectPool.Get()が呼ばれる
	/// </summary>
	void OnTakeFromPool(GameObject gameObject)
	{
		gameObject.SetActive(true);
	}

	/// <summary>
	/// ObjectPoolコンストラクタ3つ目の引数の関数
	/// プールに返却するときの処理
	/// </summary>
	void OnReturnedToPool(GameObject gameObject)
	{
		gameObject.SetActive(false);
	}

	/// <summary>
	/// ObjectPoolコンストラクタ4つ目の引数の関数
	/// プールのMaxサイズより多くなった際に自動で破棄する
	/// </summary>
	void OnDestroyPoolObject(GameObject gameObject)
	{
		Destroy(gameObject);
	}

	/// <summary>
	/// 外部から呼ぶObj取得関数（プレイヤーが鳴らす時：3Dで鳴らす）
	/// </summary>
	/// <param name="transform">音を鳴らす位置（プレイヤー）</param>
	/// <param name="gunTYPE">構えた銃の種類</param>
	public void GetGameObject(Transform transform, EnumManager.GunTYPE gunTYPE)
	{
		GameObject gameObject = objectPool.Get();
		gameObject.transform.position = transform.position;
		playerSpatialSetting.Apply3D(gameObject.GetComponent<AudioSource>());
		gameObject.GetComponent<AudioPlayAimSEPool>().PlaySound(transform, gunTYPE);
	}

	/// <summary>
	/// 外部から呼ぶObj返却用関数
	/// </summary>
	public void ReleaseGameObject(GameObject gameObject)
	{
		objectPool.Release(gameObject);
	}
}
