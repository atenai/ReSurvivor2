using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インフィルコード
/// 水面（川・海・水たまり）。水には当たり判定が無いので、弾が水に入った場所を調べるために、水の部品に付ける
/// </summary>
public class WaterSurface : MonoBehaviour
{
	[Tooltip("水面の高さ（m、部品の原点から。大きさを変えた部品では、その倍率も掛かる）")]
	[SerializeField] float surfaceHeight;
	[Tooltip("丸い水たまりの半径（m、部品の原点から。大きさを変えた部品では、その倍率も掛かる）。0 なら丸くない水面で、部品を囲む四角の中をすべて水にする")]
	[SerializeField] float roundRadius;

	[Tooltip("今のステージにある水面")]
	static readonly List<WaterSurface> waterSurfaces = new List<WaterSurface>();
	[Tooltip("水面の範囲")]
	Bounds bounds;

	void OnEnable()
	{
		bounds = GetComponentInChildren<MeshRenderer>().bounds;
		waterSurfaces.Add(this);
	}

	void OnDisable()
	{
		waterSurfaces.Remove(this);
	}

	/// <summary>
	/// 弾の通り道の途中に水面があれば、水面に入った場所を求める
	/// </summary>
	/// <param name="startPosition">弾の通り道の始まり</param>
	/// <param name="endPosition">弾の通り道の終わり（当たった場所。何にも当たらなければ射程の終わり）</param>
	/// <param name="entryPoint">水面に入った場所</param>
	public static bool FindEntryPoint(Vector3 startPosition, Vector3 endPosition, out Vector3 entryPoint)
	{
		foreach (WaterSurface waterSurface in waterSurfaces)
		{
			if (waterSurface.FindOwnEntryPoint(startPosition, endPosition, out entryPoint) == true)
			{
				return true;
			}
		}

		entryPoint = endPosition;
		return false;
	}

	/// <summary>
	/// この水面に入った場所を求める
	/// </summary>
	bool FindOwnEntryPoint(Vector3 startPosition, Vector3 endPosition, out Vector3 entryPoint)
	{
		float height = this.transform.TransformPoint(Vector3.up * surfaceHeight).y;
		entryPoint = endPosition;
		//通り道の終わりが水面より上、または始まりが水面より下にある
		if (height <= endPosition.y || startPosition.y <= height)
		{
			return false;
		}

		entryPoint = Vector3.Lerp(startPosition, endPosition, (startPosition.y - height) / (startPosition.y - endPosition.y));
		//丸い水たまりは、四角ではなく丸い範囲で調べる
		if (0.0f < roundRadius)
		{
			return IsInRoundWater(entryPoint);
		}
		return bounds.min.x <= entryPoint.x && entryPoint.x <= bounds.max.x && bounds.min.z <= entryPoint.z && entryPoint.z <= bounds.max.z;
	}

	/// <summary>
	/// 丸い水たまりの水の中か？（水たまりの部品は、まわりに土の縁があるので、四角の範囲で調べると土も水になってしまう）
	/// </summary>
	/// <param name="position">調べる場所</param>
	bool IsInRoundWater(Vector3 position)
	{
		//部品から見た場所に直して、原点からの水平な距離を半径と比べる（部品の向きと大きさは、ここで合わせてくれる）
		Vector3 localPosition = this.transform.InverseTransformPoint(position);
		localPosition.y = 0.0f;
		return localPosition.magnitude <= roundRadius;
	}
}
