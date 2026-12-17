using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 通路へのはみ出しを探す。
/// 歩ける所を真上から 5 cm ごとに、高さ 0.4〜1.9 m の間（プレイヤーの体がある高さ。0.4 m までの低い物はまたいで通る決まり）だけ描き、
/// プレイヤーが立てる点から 0.3 m 以内（プレイヤーの体の中）に見た目が入っている部品を数える。
/// 当たり判定がないのに見た目だけ通路に出ている物（網・棒・土のうなど）は、プレイヤーがすり抜けて見える。
/// ・SOLID：不透明な物（必ず直す）
/// ・SOFT：切り抜きや半透明の物（草・葉・網など。草なら問題ない）
/// </summary>
public static class StageCheckWalkway
{
	[Tooltip("真上から見る点の間隔（m）")]
	const float PixelSize = 0.05f;
	[Tooltip("調べる高さの下（m）。見た目の高さが 0.4 m までの低い物（縁石・板・がれきの端など）は、当たり判定を付けずにまたいで通る決まりなので数えない")]
	const float SlabBottom = 0.4f;
	[Tooltip("調べる高さの上（m）")]
	const float SlabTop = 1.9f;
	[Tooltip("カメラの、いちばん近くに見える距離（m）")]
	const float CameraNear = 0.01f;
	[Tooltip("プレイヤーの体の半径（立てる点からこの距離以内の見た目を数える、m）")]
	const float BodyRadius = 0.3f;
	[Tooltip("1 回に描く絵の大きさの上限（画素）")]
	const int TilePixels = 2048;
	[Tooltip("これ以上の画素が入っている部品を報告する")]
	const int MinUnitPixels = 4;
	[Tooltip("全体図の 1 画素に入れる点の数（縦横）")]
	const int OverviewScale = 2;
	[Tooltip("全体図ではみ出しを太く描く幅（中心からの画素数）")]
	const int MapMarkRadius = 2;
	[Tooltip("画素の中心（点の左下から半分）")]
	const float PixelCenter = 0.5f;
	[Tooltip("報告に書く部品の数の上限")]
	const int MaxReportedUnits = 200;
	[Tooltip("ほかのマスを調べる範囲（となりのマスまで）")]
	const int NeighborCells = 1;
	[Tooltip("真上から見下ろすカメラの向き（度）")]
	const float LookDownDegrees = 90f;
	[Tooltip("半分")]
	const float Half = 0.5f;

	/// <summary>
	/// 全体図の点の種類（後ろほど大事。1 画素に重なった時は大事な方の色にする）
	/// </summary>
	enum MapKind
	{
		Empty,
		Walkway,
		Other,
		Soft,
		Solid,
	}

	[Tooltip("全体図の色（MapKind の順：何もない・歩ける所・体の外の物・はみ出した切り抜きの物・はみ出した不透明な物）")]
	static readonly Color32[] MapColors =
	{
		new Color32(0, 0, 0, 255),
		new Color32(40, 110, 50, 255),
		new Color32(110, 110, 110, 255),
		new Color32(240, 220, 40, 255),
		new Color32(255, 30, 30, 255),
	};

	class Intrusion
	{
		public int Solid;
		public int Soft;
		public Vector3 Sample;
	}

	public static string Run(StageCheckScene stage)
	{
		float margin = BodyRadius + StageCheckWalkable.CellSize;
		Vector3 min = StageCheckWalkable.CellCenter(stage.Walkable.Min);
		Vector3 max = StageCheckWalkable.CellCenter(stage.Walkable.Max);
		float originX = min.x - margin;
		float originZ = min.z - margin;
		int width = Mathf.CeilToInt((max.x + margin - originX) / PixelSize);
		int height = Mathf.CeilToInt((max.z + margin - originZ) / PixelSize);
		int overviewWidth = Mathf.CeilToInt((float)width / OverviewScale);
		int overviewHeight = Mathf.CeilToInt((float)height / OverviewScale);
		MapKind[] overview = new MapKind[overviewWidth * overviewHeight];
		Dictionary<int, Intrusion> intrusions = new Dictionary<int, Intrusion>();
		using (StageCheckDebugView debugView = new StageCheckDebugView(stage, false, true))
		{
			debugView.SetPass(CullMode.Off, StageCheckDebugView.Mode.Id);
			for (int tileZ = 0; tileZ < height; tileZ += TilePixels)
			{
				for (int tileX = 0; tileX < width; tileX += TilePixels)
				{
					EditorUtility.DisplayProgressBar("ステージ点検：通路へのはみ出し", tileX + ", " + tileZ, (float)tileZ / height);
					int tileWidth = Mathf.Min(TilePixels, width - tileX);
					int tileHeight = Mathf.Min(TilePixels, height - tileZ);
					using (StageCheckCamera camera = new StageCheckCamera(tileWidth, tileHeight, true))
					{
						float x0 = originX + tileX * PixelSize;
						float z0 = originZ + tileZ * PixelSize;
						camera.Camera.orthographic = true;
						camera.Camera.orthographicSize = tileHeight * PixelSize * Half;
						camera.Camera.aspect = (float)tileWidth / tileHeight;
						camera.Camera.nearClipPlane = CameraNear;
						camera.Camera.farClipPlane = SlabTop - SlabBottom + CameraNear;
						// 真下を向いたカメラは、絵の上が北（+z）、右が東（+x）になる
						Vector3 position = new Vector3(x0 + tileWidth * PixelSize * Half, SlabTop + CameraNear, z0 + tileHeight * PixelSize * Half);
						camera.Camera.transform.SetPositionAndRotation(position, Quaternion.Euler(LookDownDegrees, 0f, 0f));
						Color32[] pixels = camera.Render();
						for (int j = 0; j < tileHeight; j++)
						{
							for (int i = 0; i < tileWidth; i++)
							{
								float x = x0 + (i + PixelCenter) * PixelSize;
								float z = z0 + (j + PixelCenter) * PixelSize;
								bool body = InBody(stage, x, z);
								int id = StageCheckDebugView.IdOfPixel(pixels[j * tileWidth + i]);
								MapKind kind = body ? MapKind.Walkway : MapKind.Empty;
								if (id != StageCheckDebugView.NoId)
								{
									bool cutout = debugView.IsCutoutId(id);
									kind = MapKind.Other;
									if (body)
									{
										kind = cutout ? MapKind.Soft : MapKind.Solid;
										Count(intrusions, debugView.UnitOfId(id), cutout, new Vector3(x, 0f, z));
									}
								}
								int overviewIndex = ((tileZ + j) / OverviewScale) * overviewWidth + (tileX + i) / OverviewScale;
								if (overview[overviewIndex] < kind)
								{
									overview[overviewIndex] = kind;
								}
							}
						}
					}
				}
			}
		}
		List<KeyValuePair<int, Intrusion>> list = new List<KeyValuePair<int, Intrusion>>();
		foreach (KeyValuePair<int, Intrusion> pair in intrusions)
		{
			// 拾うアイテムなど、トリガーだけの物は通路にあってよい
			bool triggerOnly = 0 <= pair.Key && stage.Units[pair.Key].IsTriggerOnly;
			if (!triggerOnly && MinUnitPixels <= pair.Value.Solid + pair.Value.Soft)
			{
				list.Add(pair);
			}
		}
		// 不透明な物の面積が大きい順。同じなら切り抜きの物の面積が大きい順
		list.Sort((a, b) => b.Value.Solid != a.Value.Solid ? b.Value.Solid.CompareTo(a.Value.Solid) : b.Value.Soft.CompareTo(a.Value.Soft));
		int solidCount = list.FindAll(p => MinUnitPixels <= p.Value.Solid).Count;
		StringBuilder report = new StringBuilder();
		string headline = "[通路へのはみ出し] 歩ける範囲 " + stage.Walkable.Area.ToString("F0") + " m² → はみ出している不透明な物（SOLID）" + solidCount + " 個、切り抜きの物（SOFT、草なら問題なし）" + (list.Count - solidCount) + " 個";
		report.AppendLine(headline);
		report.AppendLine("種類 不透明の面積(m²) 切り抜きの面積(m²) 部品 はみ出している点の例");
		float pixelArea = PixelSize * PixelSize;
		for (int i = 0; i < list.Count && i < MaxReportedUnits; i++)
		{
			Intrusion intrusion = list[i].Value;
			string kind = MinUnitPixels <= intrusion.Solid ? "SOLID" : "SOFT ";
			string name = list[i].Key < 0 ? "（不明）" : stage.Units[list[i].Key].Name;
			report.AppendLine(kind + " " + (intrusion.Solid * pixelArea).ToString("F3") + " " + (intrusion.Soft * pixelArea).ToString("F3") + " " + name + " at " + intrusion.Sample.ToString(StageCheckScene.PositionFormat));
		}
		Texture2D texture = new Texture2D(overviewWidth, overviewHeight, TextureFormat.RGB24, false);
		Color32[] colors = new Color32[overview.Length];
		for (int i = 0; i < overview.Length; i++)
		{
			colors[i] = MapColors[(int)overview[i]];
		}
		// はみ出しは細い物が多く、そのままでは見えないので、まわりの画素もその色にして太く描く
		for (int y = 0; y < overviewHeight; y++)
		{
			for (int x = 0; x < overviewWidth; x++)
			{
				MapKind kind = overview[y * overviewWidth + x];
				if (kind != MapKind.Soft && kind != MapKind.Solid)
				{
					continue;
				}
				for (int dy = -MapMarkRadius; dy <= MapMarkRadius; dy++)
				{
					for (int dx = -MapMarkRadius; dx <= MapMarkRadius; dx++)
					{
						int nx = x + dx;
						int ny = y + dy;
						if (0 <= nx && nx < overviewWidth && 0 <= ny && ny < overviewHeight && overview[ny * overviewWidth + nx] < kind)
						{
							colors[ny * overviewWidth + nx] = MapColors[(int)kind];
						}
					}
				}
			}
		}
		texture.SetPixels32(colors);
		texture.Apply();
		stage.SavePng("walkway_map.png", texture);
		UnityEngine.Object.DestroyImmediate(texture);
		report.AppendLine("全体図 walkway_map.png：赤 = はみ出している不透明な物、黄 = はみ出している切り抜きの物、緑 = 歩ける所、灰色 = 体の外にある物。上が北（+z）");
		stage.SaveText("walkway.txt", report.ToString());
		return headline;
	}

	/// <summary>
	/// (x, z) が、プレイヤーが立てる点から BodyRadius 以内か
	/// </summary>
	static bool InBody(StageCheckScene stage, float x, float z)
	{
		Vector2Int center = StageCheckWalkable.CellOf(x, z);
		for (int dz = -NeighborCells; dz <= NeighborCells; dz++)
		{
			for (int dx = -NeighborCells; dx <= NeighborCells; dx++)
			{
				Vector2Int cell = new Vector2Int(center.x + dx, center.y + dz);
				if (!stage.Walkable.Contains(cell))
				{
					continue;
				}
				Vector3 c = StageCheckWalkable.CellCenter(cell);
				if ((c.x - x) * (c.x - x) + (c.z - z) * (c.z - z) <= BodyRadius * BodyRadius)
				{
					return true;
				}
			}
		}
		return false;
	}

	static void Count(Dictionary<int, Intrusion> intrusions, int unit, bool cutout, Vector3 point)
	{
		if (!intrusions.TryGetValue(unit, out Intrusion intrusion))
		{
			intrusion = new Intrusion();
			intrusion.Sample = point;
			intrusions.Add(unit, intrusion);
		}
		if (cutout)
		{
			intrusion.Soft++;
		}
		else
		{
			intrusion.Solid++;
		}
	}
}
