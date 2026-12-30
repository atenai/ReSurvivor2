using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// インフィルコード
/// コンピューターを使う時のSE（キーボードを打つ音）
/// </summary>
public class ComputerUseSEPool : MonoBehaviour
{
	[Tooltip("音のオブジェクトを使い回すためのプール")]
	ObjectPool<GameObject> objectPool;
	[Tooltip("プールで使い回す、音のプレファブ")]
	[SerializeField] GameObject prefab;
	[Tooltip("最初に作っておく数（画面を閉じるまで次は開けないので、少なくてよい）")]
	const int DefaultCapacity = 2;
	[Tooltip("プールにためておく最大の数")]
	const int MaxCount = 10;

	[Tooltip("キーボードの音が、この距離（m）までは音量が下がらない（プレイヤーはコンピューターのすぐ前にいるので、一番大きく聞こえる）")]
	const float ComputerMinDistance = 5.0f;
	[Tooltip("キーボードの音が、この距離（m）より遠くでは、音量がそれ以上下がらない")]
	const float ComputerMaxDistance = 50.0f;
	[Tooltip("コンピューターを使った時の3Dの設定（鳴った位置から聞こえる）")]
	[SerializeField] SpatialSoundSetting computerSpatialSetting = new SpatialSoundSetting(ComputerMinDistance, ComputerMaxDistance);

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
	/// 外部から呼ぶObj取得関数（コンピューターを使った時：3Dで鳴らす）
	/// </summary>
	public void GetGameObject(Transform transform)
	{
		GameObject gameObject = objectPool.Get();
		gameObject.transform.position = transform.position;
		computerSpatialSetting.Apply3D(gameObject.GetComponent<AudioSource>());
		gameObject.GetComponent<AudioPlayComputerUseSEPool>().PlaySound(transform);
	}

	/// <summary>
	/// 外部から呼ぶObj返却用関数
	/// </summary>
	public void ReleaseGameObject(GameObject gameObject)
	{
		objectPool.Release(gameObject);
	}
}
