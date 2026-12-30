using UnityEngine;

/// <summary>
/// インフィルコード
/// 敵発見の合図の打ち上げ役
/// 敵がプレイヤーを見つけると、打ち上げ場所から合図の弾を打ち上げる
/// 夜のステージでは照明弾であたりを照らし、昼のステージでは煙の弾で位置を知らせる
/// 警戒体制が続いている間は、前の弾が消えたころに次の弾を打ち上げる
/// </summary>
public class AlertSignalLauncher : MonoBehaviour
{
	[Tooltip("打ち上げる弾のプレハブ（夜は照明弾、昼は煙の弾）")]
	[SerializeField] GameObject signalPrefab;
	[Tooltip("打ち上げ場所（地面の高さに置く）")]
	[SerializeField] Transform[] launchPoints;
	[Tooltip("敵がプレイヤーを見つけてから、打ち上げるまでの時間（秒）")]
	[SerializeField] float launchDelay = 1.5f;
	[Tooltip("打ち上げてから、次の弾を打ち上げられるようになるまでの時間（秒）")]
	[SerializeField] float launchInterval = 50.0f;
	[Tooltip("プレイヤーから打ち上げ場所までの、ちょうどよい距離（m）。照明弾は近すぎると真上からの光になり、影がほとんど出ない。煙の弾は近すぎると、煙の筋が画面に収まらない")]
	[SerializeField] float idealDistance = 35.0f;

	[Tooltip("警戒体制が続いている時間")]
	float alertElapsedTime = 0.0f;
	[Tooltip("次の弾を打ち上げられるようになるまでの残り時間")]
	float launchIntervalCount = 0.0f;

	void Update()
	{
		if (0.0f < launchIntervalCount)
		{
			launchIntervalCount -= Time.deltaTime;
			return;
		}

		if (EnemyManager.SingletonInstance == null || EnemyManager.SingletonInstance.IsAnyEnemyAlert() == false)
		{
			alertElapsedTime = 0.0f;
			return;
		}

		alertElapsedTime += Time.deltaTime;

		if (launchDelay <= alertElapsedTime)
		{
			Launch();
		}
	}

	/// <summary>
	/// 合図の弾を打ち上げる
	/// </summary>
	void Launch()
	{
		Transform launchPoint = FindLaunchPoint();
		//ステージが切り替わる時に弾も一緒に消えるように、自分の子にする
		Instantiate(signalPrefab, launchPoint.position, Quaternion.identity, this.transform);
		launchIntervalCount = launchInterval;
		alertElapsedTime = 0.0f;
	}

	/// <summary>
	/// プレイヤーからの距離が、ちょうどよい距離に一番近い打ち上げ場所を探す
	/// </summary>
	Transform FindLaunchPoint()
	{
		Vector3 playerPosition = PlayerManagerPresenter.SingletonInstance.transform.position;
		Transform bestPoint = null;
		float bestDifference = float.MaxValue;

		foreach (Transform launchPoint in launchPoints)
		{
			float distance = Vector3.Distance(launchPoint.position, playerPosition);
			float difference = Mathf.Abs(distance - idealDistance);

			if (difference < bestDifference)
			{
				bestDifference = difference;
				bestPoint = launchPoint;
			}
		}

		return bestPoint;
	}
}
