using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インフィルコード
/// 背景のヘリが飛ぶ道（子オブジェクトを上から順になめらかな線でつないだもの）
/// ※道を変えたい時は、子オブジェクトの点を動かすだけでよい（選ぶと、シーンビューに線が出る）
/// </summary>
public class HelicopterRoute : MonoBehaviour
{
	[Tooltip("道の上に並べた点（SampleSpacing m ごとに 1 つ）")]
	List<Vector3> pathPoints = new List<Vector3>();

	[Tooltip("道の上に並べる点の間かく（m）")]
	const float SampleSpacing = 1.0f;
	[Tooltip("子オブジェクトの点と点の間を、何回に分けて計算するか")]
	const int StepsPerSegment = 200;
	[Tooltip("曲線を作るのに要る、子オブジェクトの点の最少の数")]
	const int MinPointCount = 2;
	[Tooltip("飛ぶ向きを決めるために、前と後ろの何 m の点を見るか")]
	const float DirectionSpan = 5.0f;
	[Tooltip("曲がり具合を決めるために、前と後ろの何 m の向きを見るか")]
	const float TurnSpan = 15.0f;
	[Tooltip("曲線の向きを決める点を、どれだけ離して置くか（1/6 にすると、となりの区間と折れずにつながる）")]
	const float HandleRate = 1.0f / 6.0f;

	/// <summary>
	/// 道の長さ（m）
	/// </summary>
	public float Length
	{
		get { return Mathf.Max(0, pathPoints.Count - 1) * SampleSpacing; }
	}

	void Awake()
	{
		pathPoints = CreatePathPoints();
	}

	/// <summary>
	/// 道の始まりから distance m 進んだ場所
	/// </summary>
	/// <param name="distance">道の始まりからの距離（m）</param>
	/// <returns>ワールド座標の場所（道からはみ出す距離なら、道の端）</returns>
	public Vector3 GetPosition(float distance)
	{
		// 点は同じ間かくで並んでいるので、距離を割るだけで何番目の点かが分かる
		int lastIndex = pathPoints.Count - 1;
		float pointIndex = Mathf.Clamp(distance / SampleSpacing, 0.0f, lastIndex);
		int index = Mathf.FloorToInt(pointIndex);
		int nextIndex = Mathf.Min(index + 1, lastIndex);

		// 2 つの点の間を、残りの割合でつなぐ
		return Vector3.Lerp(pathPoints[index], pathPoints[nextIndex], pointIndex - index);
	}

	/// <summary>
	/// 道の始まりから distance m 進んだ場所での、飛ぶ向き
	/// </summary>
	/// <param name="distance">道の始まりからの距離（m）</param>
	/// <returns>長さ 1 の向き</returns>
	public Vector3 GetDirection(float distance)
	{
		// 道の端では、前か後ろの点が無くなるので、端から少し内側の向きを使う
		float center = Mathf.Clamp(distance, DirectionSpan, Length - DirectionSpan);
		return (GetPosition(center + DirectionSpan) - GetPosition(center - DirectionSpan)).normalized;
	}

	/// <summary>
	/// 道の始まりから distance m 進んだ場所での、曲がり具合
	/// </summary>
	/// <param name="distance">道の始まりからの距離（m）</param>
	/// <returns>少し後ろと少し前の向きの差（度。右へ曲がる時がプラス、左がマイナス）</returns>
	public float GetTurnAngle(float distance)
	{
		// SignedAngle = 2 つの向きの間の角度（上から見て時計回りがプラス）
		return Vector3.SignedAngle(GetDirection(distance - TurnSpan), GetDirection(distance + TurnSpan), Vector3.up);
	}

	/// <summary>
	/// 子オブジェクトの点をなめらかにつなぎ、同じ間かくの点の並びにする
	/// </summary>
	/// <returns>道の上の点の並び（子オブジェクトが足りない時は空）</returns>
	List<Vector3> CreatePathPoints()
	{
		List<Vector3> points = new List<Vector3>();
		int childCount = transform.childCount;

		if (childCount < MinPointCount)
		{
			return points;
		}

		Vector3 lastPoint = transform.GetChild(0).position;
		points.Add(lastPoint);

		for (int segment = 0; segment < childCount - 1; segment++)
		{
			for (int step = 1; step <= StepsPerSegment; step++)
			{
				Vector3 curvePoint = GetCurvePoint(segment, (float)step / StepsPerSegment);

				// 前の点から SampleSpacing m 離れるたびに、点を 1 つ置く
				while (SampleSpacing <= Vector3.Distance(lastPoint, curvePoint))
				{
					lastPoint = Vector3.MoveTowards(lastPoint, curvePoint, SampleSpacing);
					points.Add(lastPoint);
				}
			}
		}

		return points;
	}

	/// <summary>
	/// 子オブジェクトの点 segment と、その次の点の間の場所（すべての点を必ず通る、なめらかな曲線）
	/// </summary>
	/// <param name="segment">何番目の点から始まる区間か</param>
	/// <param name="rate">区間の中の割合（0 = 始まりの点、1 = 次の点）</param>
	/// <returns>ワールド座標の場所</returns>
	Vector3 GetCurvePoint(int segment, float rate)
	{
		// 両どなりの点も使うと、点の所で折れ曲がらない
		int lastIndex = transform.childCount - 1;
		Vector3 before = transform.GetChild(Mathf.Max(segment - 1, 0)).position;
		Vector3 start = transform.GetChild(segment).position;
		Vector3 end = transform.GetChild(segment + 1).position;
		Vector3 after = transform.GetChild(Mathf.Min(segment + 2, lastIndex)).position;

		// 曲線の向きを決める点（となり同士の点を結んだ向きに置く）
		Vector3 startHandle = start + (end - before) * HandleRate;
		Vector3 endHandle = end - (after - start) * HandleRate;

		// 4 つの点の間を、割合でつなぐことを 3 回くり返す（ベジェ曲線）
		Vector3 first = Vector3.Lerp(start, startHandle, rate);
		Vector3 middle = Vector3.Lerp(startHandle, endHandle, rate);
		Vector3 last = Vector3.Lerp(endHandle, end, rate);
		return Vector3.Lerp(Vector3.Lerp(first, middle, rate), Vector3.Lerp(middle, last, rate), rate);
	}

	/// <summary>
	/// エディターで選んだ時に、飛ぶ道を線で見せる（ゲームには出ない）
	/// </summary>
	void OnDrawGizmosSelected()
	{
		List<Vector3> points = CreatePathPoints();
		Gizmos.color = Color.cyan;

		for (int i = 1; i < points.Count; i++)
		{
			Gizmos.DrawLine(points[i - 1], points[i]);
		}
	}
}
