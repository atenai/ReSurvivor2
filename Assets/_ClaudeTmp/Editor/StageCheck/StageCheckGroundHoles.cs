using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 地面の穴や割れ目を探す。
/// 歩ける所のまわり 8 m を 5 cm ごとに真上から見て、最初に見える面（地形と、部品の見た目の形。裏の面も数える）の高さを測る。
/// ・まわりの地形の高さ：その点から 1.5 m 以内の地形のいちばん高い所
/// ・低い所：最初に見える面が、まわりの地形より 0.8 m 以上低い所か、何も見えない所
/// 低い所のうち、幅 1.2 m 以上の広い所（塹壕・通路・くぼ地など、わざと低い所）と、歩ける所のすぐ近くを除いた残り
/// = 地面の穴や割れ目（土の壁のつなぎ目や角の裏のすき間など）。
/// </summary>
public static class StageCheckGroundHoles
{
	[Tooltip("真上から見る点の間隔（m）")]
	const float PixelSize = 0.05f;
	[Tooltip("歩ける所から、どこまで離れた所まで調べるか（m）")]
	const float SearchMargin = 8f;
	[Tooltip("まわりの地形の高さを探す半径（m）")]
	const float TerrainLevelRadius = 1.5f;
	[Tooltip("まわりの地形より、これ以上低ければ「低い所」とする（m。地面の起伏や土手の裏の 0.5 m ほどのくぼみは数えない）")]
	const float LowDepth = 0.8f;
	[Tooltip("なめらかな坂とみなす地形の傾き（高さ / 横の長さ）。これより急な所が近くにあれば、切り通しや段差のすき間として穴に数える")]
	const float SlopeLimit = 1.2f;
	[Tooltip("坂かどうかを調べる時の、地形の高さを取る間隔(m)")]
	const float SlopeSampleStep = 0.25f;
	[Tooltip("坂かどうかを調べる時に使う、穴の点の間引き（この数ごとに 1 点）")]
	const int SlopePixelStride = 4;
	[Tooltip("坂かどうかを調べる、点のまわりの半径(m)。段差のすき間（崖の際のすき間）はこの中に崖がある")]
	const float SlopeNearRadius = 0.5f;
	[Tooltip("穴の点のうち、なめらかな坂の点がこの割合以上なら、坂とみなす")]
	const float SlopeShare = 0.85f;
	[Tooltip("この半径の円が入る広い低い所は、わざと低い所として除く（m）")]
	const float OpeningRadius = 0.6f;
	[Tooltip("広い低い所の縁から、これだけ外側までは除く（m）")]
	const float OpeningMargin = 0.25f;
	[Tooltip("歩ける所（プレイヤーが立てる点）から、これだけ近い所は除く（m）")]
	const float WalkwayClearance = 0.5f;
	[Tooltip("真上から見るレイを、まわりの地形のどれだけ上から撃つか（屋根や木の葉より下から見る、m）")]
	const float RayAboveLevel = 2f;
	[Tooltip("真上から見るレイの、まわりの地形より下に届く深さ（m）")]
	const float RayBelowLevel = 50f;
	[Tooltip("この広さより小さい穴は数えない（m²）")]
	const float MinHoleArea = 0.004f;
	[Tooltip("この広さ以上の穴を「大きい穴」として数える（m²）")]
	const float LargeHoleArea = 0.01f;
	[Tooltip("距離の計算（チャンファー距離）の、縦横 1 マスの重み")]
	const int StraightWeight = 3;
	[Tooltip("距離の計算（チャンファー距離）の、斜め 1 マスの重み")]
	const int DiagonalWeight = 4;
	[Tooltip("距離の計算で「とても遠い」を表す数")]
	const int FarDistance = 1000000000;
	[Tooltip("穴のまわりの部品の名前を探す範囲（点の数）")]
	const int NeighborPixels = 6;
	[Tooltip("報告に書く、穴のまわりの部品の数の上限")]
	const int MaxNeighborNames = 6;
	[Tooltip("全体図の 1 画素に入れる点の数（縦横）")]
	const int OverviewScale = 2;
	[Tooltip("全体図で穴を太く描く幅（中心からの画素数）")]
	const int MapMarkRadius = 2;
	[Tooltip("画像を保存する穴の数")]
	const int ImageCount = 16;
	[Tooltip("画像の幅")]
	const int ImageWidth = 640;
	[Tooltip("画像の高さ")]
	const int ImageHeight = 360;
	[Tooltip("画像のカメラの視野角（度）")]
	const float ImageFieldOfView = 60f;
	[Tooltip("画像のカメラと穴の水平距離（m。細いすき間は真上に近い所からしか見えないので、近くする）")]
	const float ImageDistance = 0.6f;
	[Tooltip("画像のカメラの、まわりの地形からの高さ（m）")]
	const float ImageHeightAboveLevel = 2.5f;
	[Tooltip("歩ける所から離れる向きを探す時に、どこまで先を見るか（m）")]
	const float DirectionSearchDistance = 1.7f;
	[Tooltip("画像のカメラの向きを探す時に試す向きの数")]
	const int ImageDirections = 24;
	[Tooltip("画像のカメラの向きを探す時に、歩ける所からの距離を測る点の数")]
	const int ImageDirectionSamples = 5;
	[Tooltip("1 周の角度（度）")]
	const float FullTurnDegrees = 360f;
	[Tooltip("画素の中心（点の左下から半分）")]
	const float PixelCenter = 0.5f;
	[Tooltip("進み具合の表示を更新する間隔（行の数）")]
	const int ProgressInterval = 40;
	[Tooltip("報告に書く穴の数の上限")]
	const int MaxReportedHoles = 300;

	[Tooltip("画像の番号の始まり")]
	const int FirstImageNumber = 1;
	[Tooltip("余白を付ける側の数（左右、または上下）")]
	const int BothSides = 2;
	[Tooltip("向きの良さがまだ決まっていないことを表す値")]
	const int NoScore = -1;

	/// <summary>
	/// 全体図の点の種類（後ろほど大事。1 画素に重なった時は大事な方の色にする）
	/// </summary>
	enum MapKind
	{
		Inactive,
		Ground,
		Walkway,
		Low,
		Hole,
	}

	[Tooltip("全体図の色（MapKind の順：調べていない所・地面・歩ける所の近く・広い低い所・穴）")]
	static readonly Color32[] MapColors =
	{
		new Color32(0, 0, 0, 255),
		new Color32(90, 95, 90, 255),
		new Color32(40, 110, 50, 255),
		new Color32(50, 80, 180, 255),
		new Color32(255, 30, 30, 255),
	};

	[Tooltip("最初に見えた物：地形")]
	const int HitTerrain = -2;
	[Tooltip("最初に見えた物：何もない")]
	const int HitNothing = -3;

	class Hole
	{
		public float Area;
		public List<int> PixelIndices;
		public float Depth;
		public Vector3 Center;
		public Vector2 BoundsMin;
		public Vector2 BoundsMax;
		public float Level;
		public int EmptyPixels;
		[Tooltip("地形が見えている点の数（残りは部品が見えている点）")]
		public int TerrainPixels;
		public string Neighbors;
		[Tooltip("まわりに部品がなく、地形だけでできたくぼみ（地形は切れ目なくつながっているので、透ける穴ではない）")]
		public bool TerrainOnly;
	}

	/// <summary>
	/// 調べる範囲のマス目（25 cm の粗いマス目と、5 cm の細かいマス目）
	/// </summary>
	class Grid
	{
		public int CoarseMinX;
		public int CoarseMinZ;
		public int CoarseWidth;
		public int CoarseHeight;
		public int Scale;
		public int Width;
		public int Height;
		public float OriginX;
		public float OriginZ;

		public int CoarseIndexOfPixel(int i, int j)
		{
			return (j / Scale) * CoarseWidth + i / Scale;
		}

		public Vector3 PixelCenterOf(int i, int j)
		{
			return new Vector3(OriginX + (i + PixelCenter) * PixelSize, 0f, OriginZ + (j + PixelCenter) * PixelSize);
		}
	}

	public static string Run(StageCheckScene stage)
	{
		Grid grid = MakeGrid(stage);
		int coarseCount = grid.CoarseWidth * grid.CoarseHeight;
		bool[] walkableCoarse = new bool[coarseCount];
		for (int cz = 0; cz < grid.CoarseHeight; cz++)
		{
			for (int cx = 0; cx < grid.CoarseWidth; cx++)
			{
				walkableCoarse[cz * grid.CoarseWidth + cx] = stage.Walkable.Contains(new Vector2Int(grid.CoarseMinX + cx, grid.CoarseMinZ + cz));
			}
		}
		// 歩ける所からの距離（粗いマス目）
		int[] walkDistance = Distance(Invert(walkableCoarse), grid.CoarseWidth, grid.CoarseHeight);
		int searchCells = Mathf.CeilToInt(SearchMargin / StageCheckWalkable.CellSize);
		float[] level = TerrainLevel(stage, grid, out bool[] hasLevel);

		int count = grid.Width * grid.Height;
		bool[] active = new bool[count];
		float[] surface = new float[count];
		int[] hitUnit = new int[count];
		bool[] low = new bool[count];
		bool[] nearWalkway = NearWalkway(stage, grid);
		bool backfaces = Physics.queriesHitBackfaces;
		using (StageCheckProxyColliders proxies = new StageCheckProxyColliders())
		{
			for (int unit = 0; unit < stage.Units.Count; unit++)
			{
				foreach (MeshRenderer renderer in stage.Units[unit].Renderers)
				{
					if (StageCheckScene.IsOpaque(renderer))
					{
						proxies.Add(unit, renderer, false);
					}
				}
			}
			proxies.Sync();
			try
			{
				// queriesHitBackfaces：レイがメッシュの裏の面にも当たるようにする（裏から見える所も「見える面」として数える）
				Physics.queriesHitBackfaces = true;
				for (int j = 0; j < grid.Height; j++)
				{
					if (j % ProgressInterval == 0)
					{
						EditorUtility.DisplayProgressBar("ステージ点検：地面の穴", j + " / " + grid.Height, (float)j / grid.Height);
					}
					for (int i = 0; i < grid.Width; i++)
					{
						int k = j * grid.Width + i;
						int coarse = grid.CoarseIndexOfPixel(i, j);
						active[k] = walkDistance[coarse] <= searchCells * StraightWeight;
						if (!active[k])
						{
							continue;
						}
						Vector3 point = grid.PixelCenterOf(i, j);
						float top = (hasLevel[coarse] ? level[coarse] : 0f) + RayAboveLevel;
						bool found = stage.TerrainTop(point.x, point.z, out float y);
						hitUnit[k] = found ? HitTerrain : HitNothing;
						if (proxies.FirstHitBelow(new Vector3(point.x, top, point.z), RayAboveLevel + RayBelowLevel, out float partY, out int unit))
						{
							if (!found || y < partY)
							{
								y = partY;
								hitUnit[k] = unit;
								found = true;
							}
						}
						surface[k] = y;
						low[k] = !found || (hasLevel[coarse] && y < level[coarse] - LowDepth);
					}
				}
			}
			finally
			{
				Physics.queriesHitBackfaces = backfaces;
			}
		}

		// 広い低い所（わざと低い所）を除く：低い所を OpeningRadius だけ削ってから、OpeningRadius + OpeningMargin だけ広げ直す
		int[] lowDistance = Distance(low, grid.Width, grid.Height);
		int openingPixels = Mathf.RoundToInt(OpeningRadius / PixelSize);
		int marginPixels = Mathf.RoundToInt(OpeningMargin / PixelSize);
		bool[] notCore = new bool[count];
		for (int k = 0; k < count; k++)
		{
			notCore[k] = lowDistance[k] <= openingPixels * StraightWeight;
		}
		int[] coreDistance = Distance(notCore, grid.Width, grid.Height);
		// 調べる範囲の外は「低いか」を調べていないので、その境目のそばでは低い所が細切れに見える：境目から（削る半径＋広げる幅）以内は穴に数えない
		int[] activeDistance = Distance(active, grid.Width, grid.Height);
		bool[] hole = new bool[count];
		for (int k = 0; k < count; k++)
		{
			bool wide = coreDistance[k] <= (openingPixels + marginPixels) * StraightWeight;
			bool nearEdge = activeDistance[k] <= (openingPixels + marginPixels) * StraightWeight;
			hole[k] = low[k] && !wide && !nearWalkway[k] && !nearEdge;
		}

		List<Hole> clusters = FindHoles(stage, grid, hole, surface, hitUnit, level, hasLevel);
		List<Hole> holes = clusters.FindAll(h => !h.TerrainOnly);
		List<Hole> dips = clusters.FindAll(h => h.TerrainOnly);
		holes.Sort((a, b) => b.Area.CompareTo(a.Area));
		foreach (Hole dip in dips)
		{
			foreach (int k in dip.PixelIndices)
			{
				hole[k] = false;
			}
		}
		float totalArea = 0f;
		int largeCount = 0;
		foreach (Hole h in holes)
		{
			totalArea += h.Area;
			if (LargeHoleArea <= h.Area)
			{
				largeCount++;
			}
		}
		StringBuilder report = new StringBuilder();
		string headline = "[地面の穴] 穴 " + holes.Count + " か所（合計 " + totalArea.ToString("F2") + " m²、" + LargeHoleArea + " m² 以上は " + largeCount + " か所）。地形だけのくぼみ・なめらかな坂 " + dips.Count + " か所は穴に数えない";
		report.AppendLine(headline);
		report.AppendLine("広さ(m²) 深さ(m) 中心 範囲 何も見えない点の数 まわりの部品");
		for (int i = 0; i < holes.Count && i < MaxReportedHoles; i++)
		{
			Hole h = holes[i];
			report.AppendLine("HOLE " + h.Area.ToString("F3") + " depth " + h.Depth.ToString("F2") + " at " + h.Center.ToString(StageCheckScene.PositionFormat) + " x " + h.BoundsMin.x.ToString("F2") + ".." + h.BoundsMax.x.ToString("F2") + " z " + h.BoundsMin.y.ToString("F2") + ".." + h.BoundsMax.y.ToString("F2") + " empty " + h.EmptyPixels + " terrain " + h.TerrainPixels + "/" + h.PixelIndices.Count + " near " + h.Neighbors);
		}
		SaveOverview(stage, grid, active, nearWalkway, low, hole);
		report.AppendLine("全体図 holes_map.png：赤 = 穴、青 = 広い低い所（塹壕など）、緑 = 歩ける所の近く、灰色 = 調べた地面。上が北（+z）");
		SaveImages(stage, grid, holes, walkDistance, report);
		stage.SaveText("ground_holes.txt", report.ToString());
		return headline;
	}

	/// <summary>
	/// 歩ける範囲のまわり SearchMargin までを、マス目にする
	/// </summary>
	static Grid MakeGrid(StageCheckScene stage)
	{
		int marginCells = Mathf.CeilToInt(SearchMargin / StageCheckWalkable.CellSize);
		Grid grid = new Grid();
		grid.CoarseMinX = stage.Walkable.Min.x - marginCells;
		grid.CoarseMinZ = stage.Walkable.Min.y - marginCells;
		grid.CoarseWidth = stage.Walkable.Max.x - stage.Walkable.Min.x + 1 + marginCells * BothSides;
		grid.CoarseHeight = stage.Walkable.Max.y - stage.Walkable.Min.y + 1 + marginCells * BothSides;
		grid.Scale = Mathf.RoundToInt(StageCheckWalkable.CellSize / PixelSize);
		grid.Width = grid.CoarseWidth * grid.Scale;
		grid.Height = grid.CoarseHeight * grid.Scale;
		// 粗いマス目の中心がマスの番号 × 25 cm なので、マスの左下の角は半マスずれる
		grid.OriginX = (grid.CoarseMinX - PixelCenter) * StageCheckWalkable.CellSize;
		grid.OriginZ = (grid.CoarseMinZ - PixelCenter) * StageCheckWalkable.CellSize;
		return grid;
	}

	/// <summary>
	/// 粗いマス目ごとの「まわりの地形の高さ」（TerrainLevelRadius 以内の地形のいちばん高い所）
	/// </summary>
	static float[] TerrainLevel(StageCheckScene stage, Grid grid, out bool[] hasLevel)
	{
		int width = grid.CoarseWidth;
		int height = grid.CoarseHeight;
		float[] top = new float[width * height];
		bool[] hasTop = new bool[width * height];
		for (int cz = 0; cz < height; cz++)
		{
			for (int cx = 0; cx < width; cx++)
			{
				Vector3 center = StageCheckWalkable.CellCenter(new Vector2Int(grid.CoarseMinX + cx, grid.CoarseMinZ + cz));
				hasTop[cz * width + cx] = stage.TerrainTop(center.x, center.z, out top[cz * width + cx]);
			}
		}
		int radius = Mathf.CeilToInt(TerrainLevelRadius / StageCheckWalkable.CellSize);
		// 横方向、縦方向の順に、まわりのいちばん高い値を取る（四角い範囲のいちばん高い値になる）
		float[] rows = new float[width * height];
		bool[] hasRows = new bool[width * height];
		MaxFilter(top, hasTop, rows, hasRows, width, height, radius, true);
		float[] level = new float[width * height];
		hasLevel = new bool[width * height];
		MaxFilter(rows, hasRows, level, hasLevel, width, height, radius, false);
		return level;
	}

	static void MaxFilter(float[] source, bool[] hasSource, float[] result, bool[] hasResult, int width, int height, int radius, bool horizontal)
	{
		for (int z = 0; z < height; z++)
		{
			for (int x = 0; x < width; x++)
			{
				bool found = false;
				float best = 0f;
				for (int d = -radius; d <= radius; d++)
				{
					int sx = horizontal ? x + d : x;
					int sz = horizontal ? z : z + d;
					if (sx < 0 || sz < 0 || width <= sx || height <= sz)
					{
						continue;
					}
					int s = sz * width + sx;
					if (hasSource[s] && (!found || best < source[s]))
					{
						best = source[s];
						found = true;
					}
				}
				result[z * width + x] = best;
				hasResult[z * width + x] = found;
			}
		}
	}

	/// <summary>
	/// 歩ける所（プレイヤーが立てる点）から WalkwayClearance 以内の点
	/// </summary>
	static bool[] NearWalkway(StageCheckScene stage, Grid grid)
	{
		bool[] near = new bool[grid.Width * grid.Height];
		int radius = Mathf.CeilToInt(WalkwayClearance / PixelSize);
		float radiusSquared = WalkwayClearance * WalkwayClearance;
		foreach (Vector2Int cell in stage.Walkable.Cells)
		{
			Vector3 center = StageCheckWalkable.CellCenter(cell);
			int ci = Mathf.FloorToInt((center.x - grid.OriginX) / PixelSize);
			int cj = Mathf.FloorToInt((center.z - grid.OriginZ) / PixelSize);
			for (int j = cj - radius; j <= cj + radius; j++)
			{
				for (int i = ci - radius; i <= ci + radius; i++)
				{
					if (i < 0 || j < 0 || grid.Width <= i || grid.Height <= j)
					{
						continue;
					}
					Vector3 point = grid.PixelCenterOf(i, j);
					float dx = point.x - center.x;
					float dz = point.z - center.z;
					if (dx * dx + dz * dz <= radiusSquared)
					{
						near[j * grid.Width + i] = true;
					}
				}
			}
		}
		return near;
	}

	static bool[] Invert(bool[] source)
	{
		bool[] result = new bool[source.Length];
		for (int i = 0; i < source.Length; i++)
		{
			result[i] = !source[i];
		}
		return result;
	}

	/// <summary>
	/// source が true の点から、いちばん近い false の点までの距離（チャンファー距離：縦横 1 マス = 3、斜め 1 マス = 4）。
	/// false の点は 0。左上から右下へ、右下から左上への 2 回の走査で求める。
	/// </summary>
	static int[] Distance(bool[] source, int width, int height)
	{
		int[] d = new int[width * height];
		for (int k = 0; k < d.Length; k++)
		{
			d[k] = source[k] ? FarDistance : 0;
		}
		for (int j = 0; j < height; j++)
		{
			for (int i = 0; i < width; i++)
			{
				int k = j * width + i;
				if (d[k] == 0)
				{
					continue;
				}
				int v = d[k];
				if (0 < i)
				{
					v = Math.Min(v, d[k - 1] + StraightWeight);
				}
				if (0 < j)
				{
					v = Math.Min(v, d[k - width] + StraightWeight);
					if (0 < i)
					{
						v = Math.Min(v, d[k - width - 1] + DiagonalWeight);
					}
					if (i < width - 1)
					{
						v = Math.Min(v, d[k - width + 1] + DiagonalWeight);
					}
				}
				d[k] = v;
			}
		}
		for (int j = height - 1; 0 <= j; j--)
		{
			for (int i = width - 1; 0 <= i; i--)
			{
				int k = j * width + i;
				if (d[k] == 0)
				{
					continue;
				}
				int v = d[k];
				if (i < width - 1)
				{
					v = Math.Min(v, d[k + 1] + StraightWeight);
				}
				if (j < height - 1)
				{
					v = Math.Min(v, d[k + width] + StraightWeight);
					if (i < width - 1)
					{
						v = Math.Min(v, d[k + width + 1] + DiagonalWeight);
					}
					if (0 < i)
					{
						v = Math.Min(v, d[k + width - 1] + DiagonalWeight);
					}
				}
				d[k] = v;
			}
		}
		return d;
	}

	/// <summary>
	/// 穴の点をつながり（斜めも含む 8 方向）ごとにまとめる
	/// </summary>
	static List<Hole> FindHoles(StageCheckScene stage, Grid grid, bool[] hole, float[] surface, int[] hitUnit, float[] level, bool[] hasLevel)
	{
		List<Hole> holes = new List<Hole>();
		bool[] visited = new bool[hole.Length];
		Stack<int> stack = new Stack<int>();
		List<int> pixels = new List<int>();
		for (int start = 0; start < hole.Length; start++)
		{
			if (!hole[start] || visited[start])
			{
				continue;
			}
			pixels.Clear();
			visited[start] = true;
			stack.Push(start);
			while (0 < stack.Count)
			{
				int k = stack.Pop();
				pixels.Add(k);
				int i = k % grid.Width;
				int j = k / grid.Width;
				for (int dj = -1; dj <= 1; dj++)
				{
					for (int di = -1; di <= 1; di++)
					{
						int ni = i + di;
						int nj = j + dj;
						if (ni < 0 || nj < 0 || grid.Width <= ni || grid.Height <= nj)
						{
							continue;
						}
						int nk = nj * grid.Width + ni;
						if (hole[nk] && !visited[nk])
						{
							visited[nk] = true;
							stack.Push(nk);
						}
					}
				}
			}
			float area = pixels.Count * PixelSize * PixelSize;
			if (area < MinHoleArea)
			{
				continue;
			}
			holes.Add(Describe(stage, grid, pixels, surface, hitUnit, level, hasLevel, area));
		}
		return holes;
	}

	/// <summary>
	/// 穴の点のほとんど（SlopeShare 以上）で、何かが見えていて、まわり SlopeNearRadius の地形に急な段差がない（低く見えるのはなめらかな坂のせい）か
	/// </summary>
	static bool IsSmoothSlope(StageCheckScene stage, Grid grid, List<int> pixels, int[] hitUnit)
	{
		float limit = SlopeLimit * SlopeSampleStep;
		int tested = 0;
		int smooth = 0;
		for (int n = 0; n < pixels.Count; n += SlopePixelStride)
		{
			Vector3 p = grid.PixelCenterOf(pixels[n] % grid.Width, pixels[n] / grid.Width);
			tested++;
			// 何も見えない点は、なめらかな坂の点に数えない（本当に抜けている）
			bool ok = hitUnit[pixels[n]] != HitNothing;
			for (float dz = -SlopeNearRadius; dz <= SlopeNearRadius && ok; dz += SlopeSampleStep)
			{
				for (float dx = -SlopeNearRadius; dx <= SlopeNearRadius && ok; dx += SlopeSampleStep)
				{
					if (!stage.TerrainTop(p.x + dx, p.z + dz, out float a) || !stage.TerrainTop(p.x + dx + SlopeSampleStep, p.z + dz, out float b) || !stage.TerrainTop(p.x + dx, p.z + dz + SlopeSampleStep, out float c))
					{
						ok = false;
					}
					else if (limit < Mathf.Abs(b - a) || limit < Mathf.Abs(c - a))
					{
						ok = false;
					}
				}
			}
			if (ok)
			{
				smooth++;
			}
		}
		return SlopeShare * tested <= smooth;
	}

	static Hole Describe(StageCheckScene stage, Grid grid, List<int> pixels, float[] surface, int[] hitUnit, float[] level, bool[] hasLevel, float area)
	{
		Hole h = new Hole();
		h.Area = area;
		h.PixelIndices = new List<int>(pixels);
		h.BoundsMin = new Vector2(float.MaxValue, float.MaxValue);
		h.BoundsMax = new Vector2(float.MinValue, float.MinValue);
		float lowest = float.MaxValue;
		Vector3 sum = Vector3.zero;
		int minI = grid.Width;
		int maxI = 0;
		int minJ = grid.Height;
		int maxJ = 0;
		foreach (int k in pixels)
		{
			int i = k % grid.Width;
			int j = k / grid.Width;
			Vector3 point = grid.PixelCenterOf(i, j);
			sum += point;
			h.BoundsMin = Vector2.Min(h.BoundsMin, new Vector2(point.x, point.z));
			h.BoundsMax = Vector2.Max(h.BoundsMax, new Vector2(point.x, point.z));
			minI = Math.Min(minI, i);
			maxI = Math.Max(maxI, i);
			minJ = Math.Min(minJ, j);
			maxJ = Math.Max(maxJ, j);
			if (hitUnit[k] == HitTerrain)
			{
				h.TerrainPixels++;
			}
			if (hitUnit[k] == HitNothing)
			{
				h.EmptyPixels++;
			}
			else
			{
				lowest = Mathf.Min(lowest, surface[k]);
			}
		}
		h.Center = sum / pixels.Count;
		int centerI = Mathf.Clamp(Mathf.FloorToInt((h.Center.x - grid.OriginX) / PixelSize), 0, grid.Width - 1);
		int centerJ = Mathf.Clamp(Mathf.FloorToInt((h.Center.z - grid.OriginZ) / PixelSize), 0, grid.Height - 1);
		int centerCoarse = grid.CoarseIndexOfPixel(centerI, centerJ);
		h.Level = hasLevel[centerCoarse] ? level[centerCoarse] : 0f;
		h.Depth = h.EmptyPixels == pixels.Count ? float.PositiveInfinity : h.Level - lowest;
		h.Center.y = h.Level;
		List<string> names = new List<string>();
		HashSet<int> seen = new HashSet<int>();
		for (int j = Math.Max(0, minJ - NeighborPixels); j <= Math.Min(grid.Height - 1, maxJ + NeighborPixels); j++)
		{
			for (int i = Math.Max(0, minI - NeighborPixels); i <= Math.Min(grid.Width - 1, maxI + NeighborPixels); i++)
			{
				int unit = hitUnit[j * grid.Width + i];
				if (unit < 0 || seen.Contains(unit) || MaxNeighborNames <= names.Count)
				{
					continue;
				}
				seen.Add(unit);
				names.Add(stage.Units[unit].Name);
			}
		}
		// 地形だけが見えていて、まわり TerrainLevelRadius の地形がなめらかな坂なら、低く見えるのは坂のせいで、透ける穴ではない
		h.TerrainOnly = (names.Count == 0 && h.EmptyPixels == 0) || IsSmoothSlope(stage, grid, pixels, hitUnit);
		h.Neighbors = names.Count == 0 ? "（地形だけ）" : string.Join(" ; ", names);
		return h;
	}

	/// <summary>
	/// 全体図（1 画素 = 10 cm）を保存する
	/// </summary>
	static void SaveOverview(StageCheckScene stage, Grid grid, bool[] active, bool[] nearWalkway, bool[] low, bool[] hole)
	{
		int width = grid.Width / OverviewScale;
		int height = grid.Height / OverviewScale;
		Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
		Color32[] pixels = new Color32[width * height];
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				MapKind kind = MapKind.Inactive;
				for (int dy = 0; dy < OverviewScale; dy++)
				{
					for (int dx = 0; dx < OverviewScale; dx++)
					{
						int k = (y * OverviewScale + dy) * grid.Width + x * OverviewScale + dx;
						kind = Stronger(kind, active[k], MapKind.Ground);
						kind = Stronger(kind, nearWalkway[k], MapKind.Walkway);
						kind = Stronger(kind, low[k], MapKind.Low);
						kind = Stronger(kind, hole[k], MapKind.Hole);
					}
				}
				pixels[y * width + x] = MapColors[(int)kind];
			}
		}
		ThickenHoles(pixels, width, height);
		texture.SetPixels32(pixels);
		texture.Apply();
		stage.SavePng("holes_map.png", texture);
		UnityEngine.Object.DestroyImmediate(texture);
	}

	/// <summary>
	/// 全体図の穴は数 cm の細い物が多く、そのままでは見えないので、まわりの画素も穴の色にして太く描く
	/// </summary>
	static void ThickenHoles(Color32[] pixels, int width, int height)
	{
		Color32 holeColor = MapColors[(int)MapKind.Hole];
		bool[] isHole = new bool[pixels.Length];
		for (int i = 0; i < pixels.Length; i++)
		{
			isHole[i] = pixels[i].Equals(holeColor);
		}
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				if (!isHole[y * width + x])
				{
					continue;
				}
				for (int dy = -MapMarkRadius; dy <= MapMarkRadius; dy++)
				{
					for (int dx = -MapMarkRadius; dx <= MapMarkRadius; dx++)
					{
						int nx = x + dx;
						int ny = y + dy;
						if (0 <= nx && nx < width && 0 <= ny && ny < height)
						{
							pixels[ny * width + nx] = holeColor;
						}
					}
				}
			}
		}
	}

	/// <summary>
	/// 全体図の 1 画素に、いちばん大事な色（穴 → 低い所 → 歩ける所 → 地面の順）を選ぶ
	/// </summary>
	static MapKind Stronger(MapKind current, bool flag, MapKind candidate)
	{
		if (flag && current < candidate)
		{
			return candidate;
		}
		return current;
	}

	/// <summary>
	/// 大きい穴を、歩ける所から離れた側の地面の上から見た画像を保存する
	/// </summary>
	static void SaveImages(StageCheckScene stage, Grid grid, List<Hole> holes, int[] walkDistance, StringBuilder report)
	{
		using (StageCheckCamera camera = new StageCheckCamera(ImageWidth, ImageHeight, false))
		{
			camera.Camera.fieldOfView = ImageFieldOfView;
			for (int n = 0; n < holes.Count && n < ImageCount; n++)
			{
				Hole h = holes[n];
				Vector3 direction = AwayFromWalkway(grid, h.Center, walkDistance);
				Vector3 position = h.Center + direction * ImageDistance;
				position.y = h.Level + ImageHeightAboveLevel;
				float bottom = float.IsInfinity(h.Depth) ? h.Level : h.Level - h.Depth;
				Vector3 target = new Vector3(h.Center.x, bottom, h.Center.z);
				camera.RenderLookAt(position, target);
				List<Vector3> points = new List<Vector3>();
				foreach (int k in h.PixelIndices)
				{
					Vector3 point = grid.PixelCenterOf(k % grid.Width, k / grid.Width);
					point.y = bottom;
					points.Add(point);
				}
				camera.MarkPoints(points, StageCheckCamera.MarkColor);
				string fileName = "hole_" + (n + FirstImageNumber).ToString("D2") + ".jpg";
				stage.SaveJpg(fileName, camera.Texture);
				report.AppendLine("画像 " + fileName + "（赤紫 = 穴の底）：穴 " + h.Area.ToString("F3") + " m² at " + h.Center.ToString(StageCheckScene.PositionFormat));
			}
		}
	}

	/// <summary>
	/// 穴から見て、歩ける所からいちばん離れていく向き（カメラを地面の上に置くため）
	/// </summary>
	static Vector3 AwayFromWalkway(Grid grid, Vector3 center, int[] walkDistance)
	{
		Vector3 best = Vector3.right;
		int bestSum = NoScore;
		for (int a = 0; a < ImageDirections; a++)
		{
			float angle = a * FullTurnDegrees / ImageDirections * Mathf.Deg2Rad;
			Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
			int sum = 0;
			for (int s = 1; s <= ImageDirectionSamples; s++)
			{
				Vector3 point = center + direction * (DirectionSearchDistance * s / ImageDirectionSamples);
				int cx = Mathf.FloorToInt((point.x - grid.OriginX) / StageCheckWalkable.CellSize);
				int cz = Mathf.FloorToInt((point.z - grid.OriginZ) / StageCheckWalkable.CellSize);
				if (cx < 0 || cz < 0 || grid.CoarseWidth <= cx || grid.CoarseHeight <= cz)
				{
					continue;
				}
				sum += walkDistance[cz * grid.CoarseWidth + cx];
			}
			if (bestSum < sum)
			{
				bestSum = sum;
				best = direction;
			}
		}
		return best;
	}
}
