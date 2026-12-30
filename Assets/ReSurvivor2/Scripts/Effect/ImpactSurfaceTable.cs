using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インフィルコード
/// 地面の材質（地面に塗ってあるテレインレイヤー１つ分）
/// </summary>
[Serializable]
public class ImpactTerrainSurface
{
	[Tooltip("テレインレイヤーの名前")]
	public string terrainLayerName;
	[Tooltip("材質")]
	public ImpactSurface surface;
}

/// <summary>
/// インフィルコード
/// 部品の中で、同じ材質が見えているマス目の集まり
/// </summary>
[Serializable]
public class ImpactSurfaceCells
{
	[Tooltip("材質")]
	public ImpactSurface surface;
	[Tooltip("その材質が見えているマス目の番号（小さい順）")]
	public int[] cells;
}

/// <summary>
/// インフィルコード
/// ステージの部品（建物・車・木など）１つ分の材質
/// </summary>
[Serializable]
public class ImpactModelSurface
{
	[Tooltip("部品のゲームオブジェクトの名前（後ろの「 (1)」などの番号は除く）")]
	public string modelName;
	[Tooltip("一番広く見えている材質")]
	public ImpactSurface mainSurface;
	[Tooltip("部品を囲む箱の、一番小さいマス目の位置")]
	public Vector3Int minCell;
	[Tooltip("部品を囲む箱に入る、マス目の数")]
	public Vector3Int cellCount;
	[Tooltip("一番広い材質とは違う材質が見えている場所（窓ガラス、木のドアなど）")]
	public ImpactSurfaceCells[] otherSurfaces;
}

/// <summary>
/// インフィルコード
/// 弾が当たった場所の材質を調べるための表
/// </summary>
/// <remarks>
///
/// 弾が当たる（RaycastHit）
///    ↓
/// 地面（Terrain）→ その場所に一番濃く塗ってあるテレインレイヤーの名前で、terrainSurfaces を引く
/// 部品（建物・車・木など）→ 部品の名前で modelSurfaces を引く
///    ↓
/// 部品を 40cm のマス目に区切って考えて、当たったマス目が窓ガラスなどに入っていればその材質、入っていなければ一番広い材質
///
/// </remarks>
[CreateAssetMenu(fileName = "ImpactSurfaceTable", menuName = "ReSurvivor2/ImpactSurfaceTable")]
public class ImpactSurfaceTable : ScriptableObject
{
	[Tooltip("地面の材質")]
	[SerializeField] ImpactTerrainSurface[] terrainSurfaces;
	[Tooltip("ステージの部品の材質")]
	[SerializeField] ImpactModelSurface[] modelSurfaces;

	[Tooltip("テレインレイヤーの名前から、材質を引く辞書")]
	Dictionary<string, ImpactSurface> terrainSurfaceDictionary;
	[Tooltip("部品の名前から、部品の材質を引く辞書")]
	Dictionary<string, ImpactModelSurface> modelSurfaceDictionary;

	[Tooltip("マス目の大きさ（m）")]
	const float CellSize = 0.4f;
	[Tooltip("当たり判定の表面から、どれだけ内側の点で調べるか（m）。表面がちょうどマス目の境目にある時に、隣のマス目を引かないようにする")]
	const float SurfaceDepth = 0.05f;
	[Tooltip("部品の名前の後ろに付く番号の、始まりの文字")]
	const string NumberStart = " (";

	/// <summary>
	/// 弾が当たった場所の材質を調べる
	/// </summary>
	public ImpactSurface FindSurface(RaycastHit hit)
	{
		if (terrainSurfaceDictionary == null)
		{
			CreateDictionary();
		}

		Terrain terrain = hit.collider.GetComponent<Terrain>();
		if (terrain != null)
		{
			return FindTerrainSurface(terrain, hit.point);
		}

		return FindModelSurface(hit);
	}

	/// <summary>
	/// 名前からすぐに引けるように、辞書を作る（最初に弾が当たった時に、１回だけ）
	/// </summary>
	void CreateDictionary()
	{
		terrainSurfaceDictionary = new Dictionary<string, ImpactSurface>();
		foreach (ImpactTerrainSurface terrainSurface in terrainSurfaces)
		{
			terrainSurfaceDictionary[terrainSurface.terrainLayerName] = terrainSurface.surface;
		}

		modelSurfaceDictionary = new Dictionary<string, ImpactModelSurface>();
		foreach (ImpactModelSurface modelSurface in modelSurfaces)
		{
			modelSurfaceDictionary[modelSurface.modelName] = modelSurface;
		}
	}

	/// <summary>
	/// 地面の、その場所に一番濃く塗ってある材質を調べる
	/// </summary>
	ImpactSurface FindTerrainSurface(Terrain terrain, Vector3 position)
	{
		TerrainData terrainData = terrain.terrainData;
		Vector3 localPosition = position - terrain.transform.position;
		int x = Mathf.Clamp((int)(localPosition.x / terrainData.size.x * terrainData.alphamapWidth), 0, terrainData.alphamapWidth - 1);
		int y = Mathf.Clamp((int)(localPosition.z / terrainData.size.z * terrainData.alphamapHeight), 0, terrainData.alphamapHeight - 1);

		//その場所の、テレインレイヤーごとの塗りの濃さ
		float[,,] weights = terrainData.GetAlphamaps(x, y, 1, 1);
		int strongest = 0;
		for (int i = 1; i < terrainData.alphamapLayers; i++)
		{
			if (weights[0, 0, strongest] < weights[0, 0, i])
			{
				strongest = i;
			}
		}

		ImpactSurface surface;
		if (terrainSurfaceDictionary.TryGetValue(terrainData.terrainLayers[strongest].name, out surface) == true)
		{
			return surface;
		}
		return ImpactSurface.Soil;
	}

	/// <summary>
	/// ステージの部品の、弾が当たったマス目に見えている材質を調べる
	/// </summary>
	ImpactSurface FindModelSurface(RaycastHit hit)
	{
		Transform part = FindPart(hit.collider);
		ImpactModelSurface modelSurface;
		if (modelSurfaceDictionary.TryGetValue(FindPartName(part), out modelSurface) == false)
		{
			//表に無い部品
			return hit.collider.CompareTag("Ground") == true ? ImpactSurface.Soil : ImpactSurface.Rock;
		}

		//部品から見た位置を、マス目の位置に直す
		Vector3 localPosition = part.InverseTransformPoint(hit.point - hit.normal * SurfaceDepth);
		Vector3Int cell = Vector3Int.FloorToInt(localPosition / CellSize) - modelSurface.minCell;
		Vector3Int cellCount = modelSurface.cellCount;
		if (cell.x < 0 || cell.y < 0 || cell.z < 0 || cellCount.x <= cell.x || cellCount.y <= cell.y || cellCount.z <= cell.z)
		{
			return modelSurface.mainSurface;
		}

		int cellNumber = cell.x + (cell.y + cell.z * cellCount.y) * cellCount.x;
		foreach (ImpactSurfaceCells otherSurface in modelSurface.otherSurfaces)
		{
			//見つからない時は、マイナスの数が返ってくる
			if (0 <= Array.BinarySearch(otherSurface.cells, cellNumber))
			{
				return otherSurface.surface;
			}
		}
		return modelSurface.mainSurface;
	}

	/// <summary>
	/// 当たり判定が付いている部品の、一番上の親を探す（見た目と当たり判定は、どちらも LODGroup が付いた親の下にある）
	/// </summary>
	Transform FindPart(Collider collider)
	{
		LODGroup lodGroup = collider.GetComponentInParent<LODGroup>();
		if (lodGroup != null)
		{
			return lodGroup.transform;
		}
		return collider.transform;
	}

	/// <summary>
	/// 表を引くための、部品の名前を調べる（同じ部品をいくつも置いた時に後ろに付く「 (1)」などの番号は、取り除く）
	/// </summary>
	string FindPartName(Transform part)
	{
		string partName = part.name;
		int numberIndex = partName.IndexOf(NumberStart, StringComparison.Ordinal);
		if (numberIndex < 0)
		{
			return partName;
		}
		return partName.Substring(0, numberIndex);
	}
}
