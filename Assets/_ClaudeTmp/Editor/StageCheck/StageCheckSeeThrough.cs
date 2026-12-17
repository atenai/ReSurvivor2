using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 裏から透ける所を探す。
/// プレイヤーが歩ける所のあちこちに目の高さのカメラを置き、6 方向 × 上向き・下向きで 2 回ずつ描いて比べる。
/// ・A：ふつうに描く（裏の面は描かない）
/// ・B：裏の面も描く
/// B で裏の面が見えていて、A ではそこに何もない（空）か、0.6 m より奥の物が見えている画素 = 裏から透けている所。
/// 透けている画素は、部品の番号を色にした 3 回目の絵で、どの部品かを調べる。
/// （裏の面が見えるだけなら、すぐ後ろに土などがあれば透けて見えないので数えない）
/// </summary>
public static class StageCheckSeeThrough
{
	[Tooltip("調べる絵の幅")]
	const int Width = 640;
	[Tooltip("調べる絵の高さ")]
	const int Height = 360;
	[Tooltip("カメラの視野角（縦、度）")]
	const float FieldOfView = 75f;
	[Tooltip("カメラの、いちばん近くに見える距離（m）")]
	const float NearClip = 0.05f;
	[Tooltip("カメラの、いちばん遠くに見える距離（m）")]
	const float FarClip = 300f;
	[Tooltip("目の高さ（m）")]
	const float EyeHeight = 1.6f;
	[Tooltip("横の向きの数（1 周を分ける）")]
	const int YawCount = 6;
	[Tooltip("1 周の角度（度）")]
	const float FullTurnDegrees = 360f;
	[Tooltip("カメラの上下の向き（度。マイナス = 上を見る、プラス = 下を見る）")]
	static readonly float[] Pitches = { -20f, 15f };
	[Tooltip("カメラを置く間隔（m）")]
	const float ViewSpacing = 2f;
	[Tooltip("カメラを置く場所の数の上限（広いステージでは間隔を広げる）")]
	const int MaxViewpoints = 300;
	[Tooltip("A で見える物が、B の裏の面よりこれ以上奥なら透けているとする（cm）")]
	const int DepthMarginCentimeters = 60;
	[Tooltip("何も描かれていない画素の青の値")]
	const byte EmptyBlue = 0;
	[Tooltip("1 枚の絵でこれ以上透けていたら数える（画素）")]
	const int MinViewPixels = 30;
	[Tooltip("画像を保存する絵の数")]
	const int ImageCount = 12;
	[Tooltip("透けている画素の色を混ぜる強さ（元の色を割る数）")]
	const int OverlayDivisor = 2;
	[Tooltip("透けている画素を赤紫にする時に足す値")]
	const int OverlayAdd = 128;
	[Tooltip("透けている画素の緑を割る数")]
	const int OverlayGreenDivisor = 3;
	[Tooltip("色の値の最大")]
	const int ColorMax = 255;
	[Tooltip("進み具合の表示を更新する間隔（絵の数）")]
	const int ProgressInterval = 20;
	[Tooltip("報告に書く部品の数の上限")]
	const int MaxReportedUnits = 200;
	[Tooltip("カメラを置くマスを間引く時の、いちばん小さい間隔（間引かない）")]
	const int MinStep = 1;
	[Tooltip("画像の番号の始まり")]
	const int FirstImageNumber = 1;

	class View
	{
		public Vector3 Position;
		public Quaternion Rotation;
		public int Pixels;
		public bool[] Mask;
	}

	public static string Run(StageCheckScene stage)
	{
		List<View> views = MakeViews(stage);
		Dictionary<int, int> pixelsOfUnit = new Dictionary<int, int>();
		List<View> worst = new List<View>();
		int seeThroughViews = 0;
		using (StageCheckDebugView debugView = new StageCheckDebugView(stage, true, false))
		using (StageCheckCamera camera = new StageCheckCamera(Width, Height, true))
		{
			camera.Camera.fieldOfView = FieldOfView;
			camera.Camera.nearClipPlane = NearClip;
			camera.Camera.farClipPlane = FarClip;
			for (int v = 0; v < views.Count; v++)
			{
				if (v % ProgressInterval == 0)
				{
					EditorUtility.DisplayProgressBar("ステージ点検：裏から透ける所", v + " / " + views.Count, (float)v / views.Count);
				}
				View view = views[v];
				camera.Camera.transform.SetPositionAndRotation(view.Position, view.Rotation);
				debugView.SetPass(CullMode.Back, StageCheckDebugView.Mode.Distance);
				Color32[] normal = camera.Render();
				debugView.SetPass(CullMode.Off, StageCheckDebugView.Mode.Distance);
				Color32[] bothSides = camera.Render();
				bool[] mask = new bool[normal.Length];
				view.Pixels = Compare(normal, bothSides, mask);
				if (view.Pixels < MinViewPixels)
				{
					continue;
				}
				seeThroughViews++;
				debugView.SetPass(CullMode.Off, StageCheckDebugView.Mode.BackFaceId);
				Color32[] ids = camera.Render();
				for (int i = 0; i < ids.Length; i++)
				{
					if (!mask[i])
					{
						continue;
					}
					int unit = debugView.UnitOfId(StageCheckDebugView.IdOfPixel(ids[i]));
					pixelsOfUnit.TryGetValue(unit, out int count);
					pixelsOfUnit[unit] = count + 1;
				}
				view.Mask = mask;
				KeepWorst(worst, view);
			}
		}
		StringBuilder report = new StringBuilder();
		string headline = "[裏から透ける所] 絵 " + views.Count + " 枚（カメラ " + views.Count / (YawCount * Pitches.Length) + " か所）→ 透けている絵 " + seeThroughViews + " 枚、透けている部品 " + pixelsOfUnit.Count + " 個";
		report.AppendLine(headline);
		report.AppendLine("部品ごとの、透けて見えた画素の合計（多い順）");
		List<KeyValuePair<int, int>> units = new List<KeyValuePair<int, int>>(pixelsOfUnit);
		units.Sort((a, b) => b.Value.CompareTo(a.Value));
		for (int i = 0; i < units.Count && i < MaxReportedUnits; i++)
		{
			report.AppendLine("SEE " + units[i].Value + "px " + UnitName(stage, units[i].Key));
		}
		SaveImages(stage, worst, report);
		stage.SaveText("see_through.txt", report.ToString());
		return headline;
	}

	/// <summary>
	/// 歩ける所に、間隔をあけてカメラを置く
	/// </summary>
	static List<View> MakeViews(StageCheckScene stage)
	{
		List<View> views = new List<View>();
		float spacing = Mathf.Max(ViewSpacing, Mathf.Sqrt(stage.Walkable.Area / MaxViewpoints));
		int every = Mathf.Max(MinStep, Mathf.RoundToInt(spacing / StageCheckWalkable.CellSize));
		foreach (Vector2Int cell in stage.Walkable.Cells)
		{
			if (cell.x % every != 0 || cell.y % every != 0)
			{
				continue;
			}
			Vector3 eye = StageCheckWalkable.CellCenter(cell) + Vector3.up * EyeHeight;
			for (int yaw = 0; yaw < YawCount; yaw++)
			{
				foreach (float pitch in Pitches)
				{
					View view = new View();
					view.Position = eye;
					view.Rotation = Quaternion.Euler(pitch, yaw * FullTurnDegrees / YawCount, 0f);
					views.Add(view);
				}
			}
		}
		return views;
	}

	/// <summary>
	/// A（裏の面を描かない）と B（裏の面も描く）を比べて、透けている画素に印を付ける
	/// </summary>
	static int Compare(Color32[] normal, Color32[] bothSides, bool[] mask)
	{
		int count = 0;
		for (int i = 0; i < bothSides.Length; i++)
		{
			Color32 b = bothSides[i];
			if (b.b < StageCheckDebugView.BackFaceBlue - StageCheckDebugView.BlueTolerance || StageCheckDebugView.BackFaceBlue + StageCheckDebugView.BlueTolerance < b.b)
			{
				continue;
			}
			Color32 a = normal[i];
			int distanceB = b.r * StageCheckDebugView.ColorSteps + b.g;
			int distanceA = a.r * StageCheckDebugView.ColorSteps + a.g;
			if (a.b == EmptyBlue || distanceB + DepthMarginCentimeters < distanceA)
			{
				mask[i] = true;
				count++;
			}
		}
		return count;
	}

	/// <summary>
	/// 透けている画素が多い絵を、ImageCount 枚まで残す（同じカメラの場所からは、いちばん多い 1 枚だけ）
	/// </summary>
	static void KeepWorst(List<View> worst, View view)
	{
		View samePlace = worst.Find(w => w.Position == view.Position);
		if (samePlace != null)
		{
			if (view.Pixels <= samePlace.Pixels)
			{
				return;
			}
			worst.Remove(samePlace);
		}
		worst.Add(view);
		worst.Sort((a, b) => b.Pixels.CompareTo(a.Pixels));
		if (ImageCount < worst.Count)
		{
			worst.RemoveAt(worst.Count - 1);
		}
	}

	static string UnitName(StageCheckScene stage, int unit)
	{
		if (unit == StageCheckDebugView.TerrainUnit)
		{
			return "地形";
		}
		if (unit < 0 || stage.Units.Count <= unit)
		{
			return "（不明）";
		}
		return stage.Units[unit].Name;
	}

	/// <summary>
	/// 透けている画素がいちばん多い絵を、ふつうの見た目で描き直し、透けている所を赤紫にして保存する
	/// </summary>
	static void SaveImages(StageCheckScene stage, List<View> worst, StringBuilder report)
	{
		using (StageCheckCamera camera = new StageCheckCamera(Width, Height, false))
		{
			camera.Camera.fieldOfView = FieldOfView;
			for (int v = 0; v < worst.Count; v++)
			{
				View view = worst[v];
				camera.Camera.transform.SetPositionAndRotation(view.Position, view.Rotation);
				Color32[] pixels = camera.Render();
				for (int i = 0; i < pixels.Length; i++)
				{
					if (!view.Mask[i])
					{
						continue;
					}
					Color32 c = pixels[i];
					pixels[i] = new Color32((byte)Mathf.Min(ColorMax, c.r / OverlayDivisor + OverlayAdd), (byte)(c.g / OverlayGreenDivisor), (byte)Mathf.Min(ColorMax, c.b / OverlayDivisor + OverlayAdd), (byte)ColorMax);
				}
				camera.Texture.SetPixels32(pixels);
				camera.Texture.Apply();
				string fileName = "see_through_" + (v + FirstImageNumber).ToString("D2") + ".jpg";
				stage.SaveJpg(fileName, camera.Texture);
				Vector3 angles = view.Rotation.eulerAngles;
				report.AppendLine("画像 " + fileName + "：透けている画素 " + view.Pixels + "、カメラ " + view.Position.ToString(StageCheckScene.PositionFormat) + " 向き(上下 " + angles.x.ToString("F0") + "、横 " + angles.y.ToString("F0") + ")");
			}
		}
	}
}
