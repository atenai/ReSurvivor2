using UnityEngine;
using Cinemachine;

/// <summary>
/// インフィルコード
/// カメラが建物や壁をすり抜けないように、1 台のカメラを壁の手前まで近づけるクラス
/// ※プレイヤーの頭からカメラへ向かって球を飛ばして（スフィアキャスト）、途中で壁に当たったら、その手前にカメラを置く。
///   カメラからプレイヤーへ向かって調べると、カメラが先に建物の中へ入った時に、その建物に当たらず気づけない
///   （レイキャストは、コライダーの中から外へ出る時は当たらないため）
/// </summary>
public class CameraWallAvoidance
{
	[Tooltip("カメラを入れておく球の半径（m）。壁とカメラの間を、いつもこの距離だけあける")]
	const float CameraRadius = 0.2f;

	[Tooltip("球が壁に触れる少し手前で止めるすき間（m）。ぴったり触れた所から次の球を飛ばすと、触れている壁に当たらず、すり抜けてしまうため")]
	const float WallGap = 0.02f;

	[Tooltip("壁が無くなった時に、カメラが元の位置へ戻る速さ（m/秒）。近づく時は、壁の向こうが見えないようにすぐ近づける")]
	const float ReturnSpeed = 6.0f;

	[Tooltip("水平の幅が両方ともこの長さ（m）より細い物は、壁と見なさない（柱や木の横を通るたびに、カメラが前後に動かないようにするため）")]
	const float ThinObjectWidth = 0.6f;

	[Tooltip("頭からカメラまでがこの距離（m）より近い時は、頭で画面がふさがらないように、カメラを肩の横へずらし始める")]
	const float ShoulderStartDistance = 1.2f;
	[Tooltip("頭からカメラまでがこの距離（m）以下の時は、カメラを肩の横まで完全にずらす")]
	const float ShoulderEndDistance = 0.6f;
	[Tooltip("カメラを肩の横へずらす長さ（m）")]
	const float ShoulderOffset = 0.5f;

	[Tooltip("カメラのまわりのこの距離（m）以内に壁がある時は、近くまで映す（手前の映らない所が壁にかかると、壁の向こうが見えてしまうため）")]
	const float NearWallDistance = 0.5f;
	[Tooltip("壁が近くにある時に、カメラが映し始める距離（m）")]
	const float NearWallClipPlane = 0.1f;

	[Tooltip("向きを計算できないほど短い距離（m）")]
	const float MinDistance = 0.001f;

	[Tooltip("スフィアキャストの当たりを入れておく配列の大きさ（足りない時は、全部の当たりを取り直す）")]
	const int HitBufferSize = 16;
	[Tooltip("スフィアキャストの当たりを入れておく配列（毎回新しい配列を作らないように使い回す）")]
	static readonly RaycastHit[] hitBuffer = new RaycastHit[HitBufferSize];

	[Tooltip("壁の手前に置くカメラ")]
	readonly CinemachineVirtualCamera virtualCamera;
	[Tooltip("壁と見なすレイヤー")]
	readonly LayerMask wallLayerMask;
	[Tooltip("壁が無い時の、親から見たカメラの位置")]
	readonly Vector3 defaultLocalPosition;
	[Tooltip("壁が近くに無い時に、カメラが映し始める距離（m）")]
	readonly float defaultNearClipPlane;

	[Tooltip("頭からカメラまでの、今使ってよい長さ（m）。壁に当たるとすぐ短くなり、壁が無くなると少しずつ伸びる")]
	float allowedDistance = float.MaxValue;
	[Tooltip("前に使ってよい長さを伸ばした時刻（秒）。同じ物理の更新の中で 2 回呼ばれても、2 回分は伸ばさないために使う")]
	float lastUpdateTime = 0.0f;

	/// <summary>
	/// 壁の手前に置くカメラを決める
	/// </summary>
	/// <param name="virtualCamera">壁の手前に置くカメラ</param>
	/// <param name="wallLayerMask">壁と見なすレイヤー</param>
	public CameraWallAvoidance(CinemachineVirtualCamera virtualCamera, LayerMask wallLayerMask)
	{
		//動かすカメラと、壁と見なすレイヤーを覚えておく
		this.virtualCamera = virtualCamera;
		this.wallLayerMask = wallLayerMask;
		//壁が無い時に戻せるように、元の位置と、元の映し始める距離を覚えておく
		defaultLocalPosition = virtualCamera.transform.localPosition;
		defaultNearClipPlane = virtualCamera.m_Lens.NearClipPlane;
	}

	/// <summary>
	/// カメラを、壁にさえぎられない位置に置く
	/// </summary>
	/// <param name="head">プレイヤーの頭の位置</param>
	public void PlaceCamera(Vector3 head)
	{
		//壁が無い時にカメラを置きたい位置
		Transform parent = virtualCamera.transform.parent;
		Vector3 defaultPosition = parent.TransformPoint(defaultLocalPosition);

		//頭からカメラへの向きと長さ
		Vector3 toCamera = defaultPosition - head;
		float defaultDistance = toCamera.magnitude;
		if (defaultDistance <= MinDistance)
		{
			virtualCamera.transform.position = defaultPosition;
			return;
		}
		Vector3 direction = toCamera / defaultDistance;

		//壁までの長さに合わせて、頭からカメラまでの長さを決める
		float distance = UpdateAllowedDistance(GetOpenDistance(head, direction, defaultDistance, CameraRadius, wallLayerMask), defaultDistance);

		//壁が近すぎる時は、頭で画面がふさがらないように、カメラを肩の横へずらす
		Vector3 start = head;
		if (distance < defaultDistance && distance < ShoulderStartDistance)
		{
			float shoulderOffset = ShoulderOffset * Mathf.InverseLerp(ShoulderStartDistance, ShoulderEndDistance, distance);
			start += parent.right * GetOpenDistance(head, parent.right, shoulderOffset, CameraRadius, wallLayerMask);
			distance = GetOpenDistance(start, direction, distance, CameraRadius, wallLayerMask);
		}

		//決めた長さの所にカメラを置く
		virtualCamera.transform.position = start + direction * distance;

		UpdateNearClipPlane();
	}

	/// <summary>
	/// カメラを元の位置に戻す（構えている時など、親のほうを壁の手前に置いた時に使う）
	/// </summary>
	public void ResetCamera()
	{
		virtualCamera.transform.localPosition = defaultLocalPosition;
		//次に壁を調べる時は、長さの制限なしから始める
		allowedDistance = float.MaxValue;
		UpdateNearClipPlane();
	}

	/// <summary>
	/// カメラが映し始める距離を、近くに壁があるかどうかで切り替える
	/// </summary>
	void UpdateNearClipPlane()
	{
		//壁が近くにある時だけ、近くまで映す
		bool isNearWall = Physics.CheckSphere(virtualCamera.transform.position, NearWallDistance, wallLayerMask, QueryTriggerInteraction.Ignore);
		virtualCamera.m_Lens.NearClipPlane = isNearWall == true ? NearWallClipPlane : defaultNearClipPlane;
	}

	/// <summary>
	/// 頭からカメラまでの、今使ってよい長さを更新する
	/// </summary>
	/// <param name="openDistance">壁に当たるまでの長さ（m）</param>
	/// <param name="defaultDistance">壁が無い時の長さ（m）</param>
	/// <returns>頭からカメラまでの長さ（m）</returns>
	float UpdateAllowedDistance(float openDistance, float defaultDistance)
	{
		//壁が無くなった時は、少しずつ元の長さへ戻す
		if (allowedDistance < defaultDistance)
		{
			allowedDistance += ReturnSpeed * (Time.fixedTime - lastUpdateTime);
		}
		lastUpdateTime = Time.fixedTime;

		//元の長さまで戻ったら、長さの制限をなくす（構えをやめてカメラが後ろへ下がる時などに、遅れないようにするため）
		if (defaultDistance <= allowedDistance)
		{
			allowedDistance = float.MaxValue;
		}

		//壁がある時は、すぐに壁の手前まで縮める
		if (openDistance < defaultDistance)
		{
			allowedDistance = Mathf.Min(allowedDistance, openDistance);
		}

		//元の長さより遠くへは下げない
		return Mathf.Min(allowedDistance, defaultDistance);
	}

	/// <summary>
	/// カメラを入れた球を飛ばして、壁に当たるまでに進める長さを求める
	/// </summary>
	/// <param name="start">飛ばし始める位置</param>
	/// <param name="direction">飛ばす向き（長さ1）</param>
	/// <param name="maxDistance">飛ばす長さ（m）</param>
	/// <param name="radius">カメラを入れておく球の半径（m）</param>
	/// <param name="wallLayerMask">壁と見なすレイヤー</param>
	/// <returns>壁に当たるまでに進める長さ（m）。何にも当たらない時は maxDistance</returns>
	public static float GetOpenDistance(Vector3 start, Vector3 direction, float maxDistance, float radius, LayerMask wallLayerMask)
	{
		int count = Physics.SphereCastNonAlloc(start, radius, direction, hitBuffer, maxDistance, wallLayerMask, QueryTriggerInteraction.Ignore);
		RaycastHit[] hits = hitBuffer;
		//配列がいっぱいの時は、一番近い壁が入っていない可能性があるので、全部取り直す
		if (HitBufferSize <= count)
		{
			hits = Physics.SphereCastAll(start, radius, direction, maxDistance, wallLayerMask, QueryTriggerInteraction.Ignore);
			count = hits.Length;
		}

		//一番近い壁までの長さを探す
		float openDistance = maxDistance;
		for (int i = 0; i < count; i++)
		{
			if (IsWall(hits[i]) == true && hits[i].distance < openDistance)
			{
				openDistance = Mathf.Max(0.0f, hits[i].distance - WallGap);
			}
		}
		return openDistance;
	}

	/// <summary>
	/// 当たった物は、カメラをさえぎる壁か？
	/// </summary>
	/// <param name="hit">当たった物の情報</param>
	/// <returns>壁ならtrue</returns>
	static bool IsWall(RaycastHit hit)
	{
		//始めから球に重なっていた物は、当たった位置がわからないので数えない
		if (hit.distance <= 0.0f)
		{
			return false;
		}

		//物理で動く物（落ちた薬莢など）は、壁と見なさない
		if (hit.rigidbody != null && hit.rigidbody.isKinematic == false)
		{
			return false;
		}

		//柱や木のような細い物は、壁と見なさない
		Vector3 size = hit.collider.bounds.size;
		return ThinObjectWidth <= Mathf.Max(size.x, size.z);
	}
}
