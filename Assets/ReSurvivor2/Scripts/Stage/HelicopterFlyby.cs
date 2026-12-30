using UnityEngine;

/// <summary>
/// インフィルコード
/// 背景の攻撃ヘリの編隊を、決めた道に沿ってくり返し飛ばす
/// ※霧の向こうから出てきて、ステージの上を通り、また霧の中へ消える。道は routes の順に替わる
/// </summary>
public class HelicopterFlyby : MonoBehaviour
{
	[Tooltip("飛ばすヘリ（先頭から順）")]
	[SerializeField] BackgroundHelicopter[] helicopters;
	[Tooltip("飛ぶ道（上から順に使い、最後まで行ったら最初に戻る）")]
	[SerializeField] HelicopterRoute[] routes;
	[Tooltip("飛ぶ速さ（m/秒）")]
	[SerializeField] float flySpeed = 30.0f;
	[Tooltip("前のヘリとの間かく（m）")]
	[SerializeField] float followDistance = 42.0f;
	[Tooltip("後ろのヘリを、前のヘリの道からどれだけずらすか（m。X = 右、Y = 上、Z = 前）")]
	[SerializeField] Vector3 formationOffset = new Vector3(-13.0f, 3.0f, 0.0f);
	[Tooltip("ステージに入ってから、最初に飛んでくるまでの時間（秒）")]
	[SerializeField] float firstWaitTime = 2.0f;
	[Tooltip("霧の中へ消えてから、次に飛んでくるまでの時間（秒）")]
	[SerializeField] float waitTime = 10.0f;
	[Tooltip("道の始まりと終わりで、音をだんだん変える長さ（m）")]
	[SerializeField] float soundFadeDistance = 70.0f;

	[Tooltip("今飛んでいる道の番号")]
	int routeIndex = 0;
	[Tooltip("先頭のヘリが、道の始まりから進んだ距離（m）")]
	float flyDistance = 0.0f;
	[Tooltip("次に飛び始めるまでの残り時間（秒。0 以下なら飛んでいる）")]
	float waitTimer = 0.0f;

	void Start()
	{
		waitTimer = firstWaitTime;
		HideHelicopters();
	}

	void Update()
	{
		// 待っている間は、時間だけを減らす
		if (0.0f < waitTimer)
		{
			waitTimer -= Time.deltaTime;
			return;
		}

		flyDistance += flySpeed * Time.deltaTime;
		HelicopterRoute route = routes[routeIndex];

		for (int i = 0; i < helicopters.Length; i++)
		{
			MoveHelicopter(route, i);
		}

		// いちばん後ろのヘリが道の終わりまで行ったら、次の道に替えて待つ
		if (route.Length + followDistance * (helicopters.Length - 1) <= flyDistance)
		{
			HideHelicopters();
			routeIndex = (routeIndex + 1) % routes.Length;
			flyDistance = 0.0f;
			waitTimer = waitTime;
		}
	}

	/// <summary>
	/// ヘリ 1 機を、道の上の今の場所へ動かす（道に出ていない間は隠す）
	/// </summary>
	/// <param name="route">飛んでいる道</param>
	/// <param name="order">先頭から何番目か（0 = 先頭）</param>
	void MoveHelicopter(HelicopterRoute route, int order)
	{
		BackgroundHelicopter helicopter = helicopters[order];
		float distance = flyDistance - followDistance * order;
		bool isOnRoute = 0.0f <= distance && distance <= route.Length;
		helicopter.gameObject.SetActive(isOnRoute);

		if (!isOnRoute)
		{
			return;
		}

		// 後ろのヘリほど、道から横と上へずらす（向きに合わせて回してから足す）
		Vector3 direction = route.GetDirection(distance);
		Vector3 offset = Quaternion.LookRotation(direction) * (formationOffset * order);
		helicopter.SetPose(route.GetPosition(distance) + offset, direction, route.GetTurnAngle(distance));

		// 道の端に近いほど、音を小さくする（急に鳴り始めたり、切れたりしないように）
		float edgeDistance = Mathf.Min(distance, route.Length - distance);
		helicopter.SetSoundRate(Mathf.Clamp01(edgeDistance / soundFadeDistance));
	}

	/// <summary>
	/// すべてのヘリを隠す（隠している間は、描く重さも音も無い）
	/// </summary>
	void HideHelicopters()
	{
		foreach (BackgroundHelicopter helicopter in helicopters)
		{
			helicopter.gameObject.SetActive(false);
		}
	}
}
