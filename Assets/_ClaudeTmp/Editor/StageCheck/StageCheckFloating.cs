using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 浮いている物を探す。
/// 置いた物ごとに、いちばん下の 6 cm の帯の頂点を取り出し、真下の地面（地形と、ほかの部品の見た目の形）までのすき間を測る。
/// 高さは物そのものの上向きで測る（坂に合わせて傾けた物も、底全体を調べられる）。
/// ・FLOAT：いちばん小さいすき間も 3 cm より大きい（物全体が浮いている）
/// ・END：細長い物の片方の端が 3 cm より浮いている（棒や丸太の端が宙に浮いている）
/// ・ATTACHED：FLOAT だが、横や上でほかの物に触れている（壁に掛けた物・つるした物など。わざとの場合が多いので目で確かめる）
/// 少しだけ（0.5 m 以下）浮いている物ほど置き間違いの見込みが高いので、報告の前の方に並べる。
/// 拾うアイテムなど、当たり判定がトリガーだけの物は調べない（高さ 0.5 m に浮かせて置く決まり）。
/// </summary>
public static class StageCheckFloating
{
	[Tooltip("いちばん下の帯の厚さ（m）")]
	const float BaseBand = 0.06f;
	[Tooltip("1 個の物で測る点の数の上限")]
	const int MaxSamples = 200;
	[Tooltip("真下を調べるレイを、点のどれだけ上から撃つか（m）")]
	const float RayStartAbove = 0.3f;
	[Tooltip("真下を調べる深さ（m）")]
	const float RayDepth = 4f;
	[Tooltip("地面が見つからない時のすき間（m）")]
	const float NoGroundGap = 99f;
	[Tooltip("これより大きいすき間を「浮いている」とする（m）")]
	const float FloatGap = 0.03f;
	[Tooltip("これより小さいすき間を「地面に付いている」とする（m）")]
	const float SupportGap = 0.05f;
	[Tooltip("端として調べる、長さに対する割合（両端からこの割合まで）")]
	const float EndFraction = 0.2f;
	[Tooltip("これより短い物は、端の浮きを調べない（m）")]
	const float MinEndLength = 0.5f;
	[Tooltip("長い向きを探す時に試す向きの数（180 度を分ける）")]
	const int AxisSteps = 18;
	[Tooltip("ほかの物に触れているかを調べる球の半径（m）")]
	const float AttachRadius = 0.03f;
	[Tooltip("ほかの物に触れているかを調べる点の数の上限")]
	const int MaxAttachSamples = 150;
	[Tooltip("画像を保存する物の数")]
	const int ImageCount = 12;
	[Tooltip("画像の幅")]
	const int ImageWidth = 640;
	[Tooltip("画像の高さ")]
	const int ImageHeight = 360;
	[Tooltip("画像のカメラの視野角（度）")]
	const float ImageFieldOfView = 50f;
	[Tooltip("画像のカメラと物の距離の、物の大きさに対する倍率")]
	const float ImageDistanceScale = 1.5f;
	[Tooltip("画像のカメラと物の距離の最小（m）")]
	const float ImageMinDistance = 1.2f;
	[Tooltip("画像のカメラと物の距離の最大（m）")]
	const float ImageMaxDistance = 6f;
	[Tooltip("画像のカメラを、見る点よりどれだけ上に置くか（m）")]
	const float ImageCameraRise = 0.4f;
	[Tooltip("画像のカメラが地面に埋まらないように、地面から離す高さ（m）")]
	const float ImageCameraAboveGround = 0.3f;
	[Tooltip("進み具合の表示を更新する間隔（物の数）")]
	const int ProgressInterval = 50;
	[Tooltip("半円の角度（度）")]
	const float HalfTurnDegrees = 180f;
	[Tooltip("点を間引く時の、いちばん小さい間隔（間引かない）")]
	const int MinStep = 1;
	[Tooltip("長さ全体を 1 とした時の、反対側の端")]
	const float FullLength = 1f;

	/// <summary>
	/// 浮き方の種類（KindNames と同じ順）
	/// </summary>
	enum Kind
	{
		Float,
		End,
		Attached,
	}

	[Tooltip("報告に書く、浮き方の種類の名前（Kind と同じ順）")]
	static readonly string[] KindNames = { "FLOAT", "END", "ATTACHED" };

	/// <summary>
	/// 報告の組（GroupTitles と同じ順。前の組ほど置き間違いの見込みが高い）
	/// </summary>
	enum Group
	{
		NearFloat,
		NearEnd,
		NearCutout,
		FarFloat,
		FarEnd,
		FarCutout,
		Attached,
	}

	[Tooltip("報告の組の見出し（Group と同じ順）")]
	static readonly string[] GroupTitles =
	{
		"【1】少しだけ（3 cm〜0.5 m）浮いている物：置き間違いの見込みが高い。直す",
		"【2】端が少しだけ（3 cm〜0.5 m）浮いている細長い物：棒・丸太・鉄条網の端など。直す",
		"【3】切り抜きのマテリアルだけの物（木・網など）で、少しだけ浮いているか端が浮いている物：倒木などは直す。網の端はわざとのことが多い",
		"【4】大きく（0.5 m より）浮いている物：つるした物・宙に張った物など、わざとのことが多い。目で確かめる",
		"【5】端が大きく浮いている細長い物：塹壕や穴をまたぐ丸太・屋根の丸太など、わざとのことが多い。目で確かめる",
		"【6】切り抜きのマテリアルだけの物か、網や葉にだけ触れて、大きく浮いている物：網の枠など、わざとのことが多い",
		"【7】横や上でほかの物に付いて、大きく浮いている物：壁に掛けた物・つるした物など、わざとのことが多い",
	};
	[Tooltip("報告の組の短い名前（Group と同じ順、まとめの行に使う）")]
	static readonly string[] GroupShortNames = { "少し浮いている", "端が少し浮いている", "切り抜きの物が少し浮いている", "大きく浮いている", "端が大きく浮いている", "網や葉", "ほかの物に付いている" };
	[Tooltip("この組までは、直す見込みの高い物として画像を保存する")]
	const Group LastImageGroup = Group.NearCutout;
	[Tooltip("これ以下のすき間なら「少しだけ浮いている」（置き間違いの見込みが高い、m）")]
	const float NearMissGap = 0.5f;

	class Result
	{
		public StageCheckScene.Unit Unit;
		public Kind Kind;
		public Group Group;
		[Tooltip("網や葉のような切り抜きのメッシュだけでできた物")]
		public bool AllCutout;
		public float MinGap;
		public float MaxGap;
		public float Support;
		public float EndGap;
		public float Length;
		public Vector3 WorstPoint;
		public Vector3 Axis;
		[Tooltip("網や葉のような切り抜きの物に触れている（網の枠の棒など、わざとの場合がある）")]
		public bool TouchesCutout;
		[Tooltip("底の点のうち、浮いている点（画像に印を付ける）")]
		public readonly List<Vector3> HoverPoints = new List<Vector3>();
	}

	public static string Run(StageCheckScene stage)
	{
		List<Result> results = new List<Result>();
		using (StageCheckProxyColliders proxies = new StageCheckProxyColliders())
		{
			for (int unit = 0; unit < stage.Units.Count; unit++)
			{
				foreach (MeshRenderer renderer in stage.Units[unit].Renderers)
				{
					proxies.Add(unit, renderer, !StageCheckScene.IsOpaque(renderer));
				}
			}
			proxies.Sync();
			for (int unit = 0; unit < stage.Units.Count; unit++)
			{
				if (unit % ProgressInterval == 0)
				{
					EditorUtility.DisplayProgressBar("ステージ点検：浮いている物", stage.Units[unit].Name, (float)unit / stage.Units.Count);
				}
				Result result = Measure(stage, proxies, unit);
				if (result != null)
				{
					results.Add(result);
				}
			}
		}
		foreach (Result result in results)
		{
			result.Group = GroupOf(result);
		}
		results.Sort(Compare);
		int[] groupCounts = new int[GroupTitles.Length];
		foreach (Result result in results)
		{
			groupCounts[(int)result.Group]++;
		}
		List<string> parts = new List<string>();
		for (int g = 0; g < GroupTitles.Length; g++)
		{
			parts.Add(GroupShortNames[g] + " " + groupCounts[g] + " 個");
		}
		int triggerOnly = stage.Units.FindAll(u => u.IsTriggerOnly).Count;
		StringBuilder report = new StringBuilder();
		string headline = "[浮いている物] 調べた物 " + (stage.Units.Count - triggerOnly) + " 個（拾うアイテムなどトリガーだけの物 " + triggerOnly + " 個は除く）→ " + string.Join("、", parts) + "（前の 3 つは直す見込みが高い、残りはわざとのことが多いので目で確かめる）";
		report.AppendLine(headline);
		report.AppendLine("部品の種類ごとの数（FLOAT / END / ATTACHED）。同じ種類がたくさん出ている時は、網の枠やつるした物など、わざとの置き方のことが多い");
		Dictionary<string, int[]> byType = new Dictionary<string, int[]>();
		foreach (Result r in results)
		{
			if (!byType.TryGetValue(r.Unit.Type, out int[] counts))
			{
				counts = new int[KindNames.Length];
				byType.Add(r.Unit.Type, counts);
			}
			counts[(int)r.Kind]++;
		}
		foreach (KeyValuePair<string, int[]> pair in byType)
		{
			report.AppendLine("  " + pair.Key + "：" + string.Join(" / ", pair.Value));
		}
		report.AppendLine("各行：種類 名前 すき間の最小/最大(m) 底が地面に付いている割合 端のすき間(m) 長さ(m) いちばん浮いている点");
		bool hasPrevious = false;
		Group previous = Group.NearFloat;
		foreach (Result r in results)
		{
			if (!hasPrevious || previous != r.Group)
			{
				report.AppendLine(GroupTitles[(int)r.Group]);
			}
			hasPrevious = true;
			previous = r.Group;
			string note = r.TouchesCutout ? " （網や葉にだけ触れている）" : "";
			report.AppendLine(KindNames[(int)r.Kind] + " " + r.Unit.Name + " gap " + r.MinGap.ToString("F2") + "/" + r.MaxGap.ToString("F2") + " support " + r.Support.ToString("F2") + " end " + r.EndGap.ToString("F2") + " len " + r.Length.ToString("F1") + " at " + r.WorstPoint.ToString(StageCheckScene.PositionFormat) + note);
		}
		SaveImages(stage, results, report);
		stage.SaveText("floating.txt", report.ToString());
		return headline;
	}

	/// <summary>
	/// 報告の組を決める。少しだけ浮いている物ほど置き間違いの見込みが高い（大きく浮いている物は、つるした物などわざとのことが多い）
	/// </summary>
	static Group GroupOf(Result result)
	{
		bool near = Gap(result) <= NearMissGap;
		if (result.AllCutout)
		{
			return near ? Group.NearCutout : Group.FarCutout;
		}
		if (result.Kind == Kind.End)
		{
			return near ? Group.NearEnd : Group.FarEnd;
		}
		// 少しだけ浮いている物は、ほかの物や網に触れていても置き間違いとして扱う（網は物を支えられず、横に触れているだけでは浮いて見える）
		if (near)
		{
			return Group.NearFloat;
		}
		if (result.Kind == Kind.Attached)
		{
			return Group.Attached;
		}
		return result.TouchesCutout ? Group.FarCutout : Group.FarFloat;
	}

	/// <summary>
	/// 並べる順：組の順。同じ組の中では、すき間が大きい物が先
	/// </summary>
	static int Compare(Result a, Result b)
	{
		if (a.Group != b.Group)
		{
			return a.Group.CompareTo(b.Group);
		}
		return Gap(b).CompareTo(Gap(a));
	}

	static float Gap(Result result)
	{
		return result.Kind == Kind.End ? result.EndGap : result.MinGap;
	}

	/// <summary>
	/// 1 個の物の底と地面のすき間を測る。問題がなければ null
	/// </summary>
	static Result Measure(StageCheckScene stage, StageCheckProxyColliders proxies, int unitIndex)
	{
		StageCheckScene.Unit unit = stage.Units[unitIndex];
		if (unit.IsTriggerOnly)
		{
			return null;
		}
		List<Vector3> vertices = StageCheckScene.WorldVertices(unit);
		if (vertices.Count == 0)
		{
			return null;
		}
		Vector3 up = unit.Root.up;
		Vector3 origin = unit.Root.position;
		float minHeight = float.MaxValue;
		foreach (Vector3 vertex in vertices)
		{
			minHeight = Mathf.Min(minHeight, Vector3.Dot(vertex - origin, up));
		}
		List<Vector3> band = new List<Vector3>();
		foreach (Vector3 vertex in vertices)
		{
			if (Vector3.Dot(vertex - origin, up) <= minHeight + BaseBand)
			{
				band.Add(vertex);
			}
		}
		int step = Mathf.Max(MinStep, band.Count / MaxSamples);
		List<Vector3> points = new List<Vector3>();
		List<float> gaps = new List<float>();
		for (int i = 0; i < band.Count; i += step)
		{
			points.Add(band[i]);
			gaps.Add(GapBelow(stage, proxies, unitIndex, band[i]));
		}
		Result result = new Result();
		result.Unit = unit;
		result.AllCutout = !unit.Renderers.Exists(r => StageCheckScene.IsOpaque(r));
		result.MinGap = float.MaxValue;
		result.MaxGap = float.MinValue;
		int supported = 0;
		for (int i = 0; i < gaps.Count; i++)
		{
			if (gaps[i] < result.MinGap)
			{
				result.MinGap = gaps[i];
			}
			if (result.MaxGap < gaps[i])
			{
				result.MaxGap = gaps[i];
				result.WorstPoint = points[i];
			}
			if (gaps[i] < SupportGap)
			{
				supported++;
			}
			if (FloatGap < gaps[i])
			{
				result.HoverPoints.Add(points[i]);
			}
		}
		result.Support = (float)supported / gaps.Count;
		result.EndGap = EndGap(points, gaps, out result.Length, out result.Axis);
		if (FloatGap < result.MinGap)
		{
			result.Kind = IsAttached(stage, proxies, unitIndex, vertices, out result.TouchesCutout) ? Kind.Attached : Kind.Float;
			return result;
		}
		if (MinEndLength <= result.Length && FloatGap < result.EndGap)
		{
			result.Kind = Kind.End;
			return result;
		}
		return null;
	}

	/// <summary>
	/// 点の真下の地面（地形か、ほかの部品の面のうち高い方）までのすき間。地面より下に埋まっていればマイナス
	/// </summary>
	static float GapBelow(StageCheckScene stage, StageCheckProxyColliders proxies, int unitIndex, Vector3 point)
	{
		bool found = stage.TerrainTop(point.x, point.z, out float groundY);
		Vector3 from = point + Vector3.up * RayStartAbove;
		if (proxies.HighestBelow(from, RayStartAbove + RayDepth, unitIndex, out float partY))
		{
			if (!found || groundY < partY)
			{
				groundY = partY;
				found = true;
			}
		}
		if (!found)
		{
			return NoGroundGap;
		}
		return point.y - groundY;
	}

	/// <summary>
	/// 細長い物の、両端のうち浮いている方のすき間（端の中のいちばん小さいすき間）
	/// </summary>
	static float EndGap(List<Vector3> points, List<float> gaps, out float length, out Vector3 axis)
	{
		length = 0f;
		axis = Vector3.right;
		for (int i = 0; i < AxisSteps; i++)
		{
			float angle = i * HalfTurnDegrees / AxisSteps * Mathf.Deg2Rad;
			Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
			float low = float.MaxValue;
			float high = float.MinValue;
			foreach (Vector3 point in points)
			{
				float along = Vector3.Dot(point, direction);
				low = Mathf.Min(low, along);
				high = Mathf.Max(high, along);
			}
			if (length < high - low)
			{
				length = high - low;
				axis = direction;
			}
		}
		if (length < MinEndLength)
		{
			return 0f;
		}
		float start = float.MaxValue;
		foreach (Vector3 point in points)
		{
			start = Mathf.Min(start, Vector3.Dot(point, axis));
		}
		float endA = float.MaxValue;
		float endB = float.MaxValue;
		for (int i = 0; i < points.Count; i++)
		{
			float t = (Vector3.Dot(points[i], axis) - start) / length;
			if (t <= EndFraction)
			{
				endA = Mathf.Min(endA, gaps[i]);
			}
			if (FullLength - EndFraction <= t)
			{
				endB = Mathf.Min(endB, gaps[i]);
			}
		}
		return Mathf.Max(endA, endB);
	}

	/// <summary>
	/// 物のどこかが、ほかの不透明な物や地形に触れているか（網や葉に触れているだけなら false で、touchesCutout が true）
	/// </summary>
	static bool IsAttached(StageCheckScene stage, StageCheckProxyColliders proxies, int unitIndex, List<Vector3> vertices, out bool touchesCutout)
	{
		touchesCutout = false;
		int step = Mathf.Max(MinStep, vertices.Count / MaxAttachSamples);
		for (int i = 0; i < vertices.Count; i += step)
		{
			Vector3 vertex = vertices[i];
			if (proxies.TouchesSolid(vertex, AttachRadius, unitIndex, out bool cutout))
			{
				return true;
			}
			touchesCutout = touchesCutout || cutout;
			if (stage.TerrainTop(vertex.x, vertex.z, out float terrainY) && vertex.y - terrainY <= AttachRadius)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// 浮いている物（FLOAT と END）の近くからの画像を保存する
	/// </summary>
	static void SaveImages(StageCheckScene stage, List<Result> results, StringBuilder report)
	{
		int saved = 0;
		using (StageCheckCamera camera = new StageCheckCamera(ImageWidth, ImageHeight, false))
		{
			camera.Camera.fieldOfView = ImageFieldOfView;
			foreach (Result result in results)
			{
				if (ImageCount <= saved)
				{
					break;
				}
				if (LastImageGroup < result.Group)
				{
					break;
				}
				Bounds bounds = StageCheckScene.UnitBounds(result.Unit);
				float distance = Mathf.Clamp(bounds.extents.magnitude * ImageDistanceScale, ImageMinDistance, ImageMaxDistance);
				Vector3 side = Vector3.Cross(Vector3.up, result.Axis).normalized;
				Vector3 position = result.WorstPoint + side * distance + Vector3.up * ImageCameraRise;
				if (stage.TerrainTop(position.x, position.z, out float groundY) && position.y < groundY + ImageCameraAboveGround)
				{
					position.y = groundY + ImageCameraAboveGround;
				}
				camera.RenderLookAt(position, result.WorstPoint);
				camera.MarkPoints(result.HoverPoints, StageCheckCamera.MarkColor);
				saved++;
				string fileName = "floating_" + saved.ToString("D2") + ".jpg";
				stage.SaveJpg(fileName, camera.Texture);
				report.AppendLine("画像 " + fileName + "（赤紫 = 浮いている底の点）：" + KindNames[(int)result.Kind] + " " + result.Unit.Name);
			}
		}
	}
}
