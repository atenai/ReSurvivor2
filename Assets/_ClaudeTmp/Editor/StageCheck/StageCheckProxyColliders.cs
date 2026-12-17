using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 部品の見た目どおりの形（LOD0 のメッシュ）のコライダーを、本物のステージから離れた地下に一時的に作る。
/// 本物のコライダー（当たり判定用の箱・プレイヤーを止める壁）に邪魔されずに、見た目の形にだけレイを当てるため。
/// 作った物はシーンに保存されず、Dispose で消える。
/// </summary>
public class StageCheckProxyColliders : IDisposable
{
	[Tooltip("一時コライダーを置く位置のずらし量（本物のステージと重ならない深さ、m）")]
	static readonly Vector3 Offset = new Vector3(0f, -2000f, 0f);
	[Tooltip("一時コライダーのオブジェクト名")]
	const string ProxyName = "__StageCheckProxy";
	[Tooltip("どの部品でもないことを表す番号")]
	public const int NoUnit = -1;
	[Tooltip("1 本のレイ・1 つの球で受け取る当たりの最大数")]
	const int HitBufferSize = 64;

	readonly List<GameObject> objects = new List<GameObject>();
	readonly Dictionary<Collider, int> unitOf = new Dictionary<Collider, int>();
	[Tooltip("網や葉のような、切り抜きの物のコライダー（物を支える地面としては数えない）")]
	readonly HashSet<Collider> cutouts = new HashSet<Collider>();
	readonly RaycastHit[] hitBuffer = new RaycastHit[HitBufferSize];
	readonly Collider[] overlapBuffer = new Collider[HitBufferSize];

	/// <summary>
	/// 部品（番号 unit）のメッシュ 1 つ分のコライダーを作る。
	/// cutout：網や葉のような切り抜きの物（触れているかは調べるが、物を支える地面としては数えない）
	/// </summary>
	public void Add(int unit, MeshRenderer renderer, bool cutout)
	{
		MeshFilter filter = renderer.GetComponent<MeshFilter>();
		GameObject proxy = new GameObject(ProxyName);
		// HideAndDontSave：ヒエラルキーに出さず、シーンにも保存しない
		proxy.hideFlags = HideFlags.HideAndDontSave;
		proxy.transform.SetPositionAndRotation(filter.transform.position + Offset, filter.transform.rotation);
		proxy.transform.localScale = filter.transform.lossyScale;
		MeshCollider collider = proxy.AddComponent<MeshCollider>();
		collider.sharedMesh = filter.sharedMesh;
		objects.Add(proxy);
		unitOf.Add(collider, unit);
		if (cutout)
		{
			cutouts.Add(collider);
		}
	}

	/// <summary>
	/// 作ったコライダーの位置を物理の計算に反映する（レイを撃つ前に 1 回呼ぶ）
	/// </summary>
	public void Sync()
	{
		Physics.SyncTransforms();
	}

	/// <summary>
	/// from から真下へレイを撃ち、部品 ignoreUnit 以外の不透明な物で、いちばん高い当たりの高さを返す
	/// </summary>
	public bool HighestBelow(Vector3 from, float distance, int ignoreUnit, out float y)
	{
		bool found = false;
		y = 0f;
		// RaycastNonAlloc：レイが通り抜ける全部の当たりを、用意した入れ物に入れる（順番はばらばら）
		int count = Physics.RaycastNonAlloc(from + Offset, Vector3.down, hitBuffer, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < count; i++)
		{
			if (!unitOf.TryGetValue(hitBuffer[i].collider, out int unit) || unit == ignoreUnit || cutouts.Contains(hitBuffer[i].collider))
			{
				continue;
			}
			float hitY = hitBuffer[i].point.y - Offset.y;
			if (!found || y < hitY)
			{
				y = hitY;
				found = true;
			}
		}
		return found;
	}

	/// <summary>
	/// from から真下へレイを撃ち、最初に当たった面の高さと部品の番号を返す
	/// </summary>
	public bool FirstHitBelow(Vector3 from, float distance, out float y, out int unit)
	{
		y = 0f;
		unit = NoUnit;
		if (!Physics.Raycast(from + Offset, Vector3.down, out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		if (!unitOf.TryGetValue(hit.collider, out unit))
		{
			unit = NoUnit;
			return false;
		}
		y = hit.point.y - Offset.y;
		return true;
	}

	/// <summary>
	/// point を中心とする半径 radius の球の中に、部品 ignoreUnit 以外の面があるか。
	/// touchesCutout：網や葉のような切り抜きの物に触れているか（戻り値は不透明な物に触れているか）
	/// </summary>
	public bool TouchesSolid(Vector3 point, float radius, int ignoreUnit, out bool touchesCutout)
	{
		touchesCutout = false;
		// OverlapSphereNonAlloc：球に重なったコライダーを、用意した入れ物に入れる
		int count = Physics.OverlapSphereNonAlloc(point + Offset, radius, overlapBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < count; i++)
		{
			if (!unitOf.TryGetValue(overlapBuffer[i], out int unit) || unit == ignoreUnit)
			{
				continue;
			}
			if (!cutouts.Contains(overlapBuffer[i]))
			{
				return true;
			}
			touchesCutout = true;
		}
		return false;
	}

	public void Dispose()
	{
		foreach (GameObject proxy in objects)
		{
			UnityEngine.Object.DestroyImmediate(proxy);
		}
		objects.Clear();
		unitOf.Clear();
		cutouts.Clear();
		Physics.SyncTransforms();
	}
}
