using System;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ステージ点検のメニュー（ReSurvivor2 → ステージ点検）。
/// 開いているステージのシーンを調べて、結果をプロジェクトの Logs/StageCheck/＜シーン名_日時＞/ に保存する。
/// シーンは書き換えない（点検の間だけ見た目を変えた物は、最後に元に戻す）。
/// コマンドから呼ぶ時は StageCheckMenu.Run("all") や Run("floating,holes") を使う。
/// </summary>
public static class StageCheckMenu
{
	const string MenuRoot = "ReSurvivor2/ステージ点検/";
	[Tooltip("体力が少ない時に画面を灰色にする仕組みが読む値の名前。点検中は満タンにして灰色にしない")]
	const string HealthShaderValueName = "HP";
	[Tooltip("点検中の体力の値（満タン）")]
	const float FullHealth = 1f;

	const string Floating = "floating";
	const string SeeThrough = "seethrough";
	const string Holes = "holes";
	const string Walkway = "walkway";
	const string All = "all";

	[MenuItem(MenuRoot + "すべて調べる")]
	static void RunAllMenu()
	{
		RunFromMenu(All);
	}

	[MenuItem(MenuRoot + "浮いている物")]
	static void RunFloatingMenu()
	{
		RunFromMenu(Floating);
	}

	[MenuItem(MenuRoot + "裏から透ける所")]
	static void RunSeeThroughMenu()
	{
		RunFromMenu(SeeThrough);
	}

	[MenuItem(MenuRoot + "地面の穴")]
	static void RunHolesMenu()
	{
		RunFromMenu(Holes);
	}

	[MenuItem(MenuRoot + "通路へのはみ出し")]
	static void RunWalkwayMenu()
	{
		RunFromMenu(Walkway);
	}

	static void RunFromMenu(string checks)
	{
		string summary = Run(checks);
		Debug.Log(summary);
		EditorUtility.DisplayDialog("ステージ点検", summary, "OK");
	}

	/// <summary>
	/// 点検を実行して、結果のまとめを返す。
	/// checks：all、または floating / seethrough / holes / walkway をカンマでつないだもの
	/// </summary>
	public static string Run(string checks)
	{
		Scene scene = SceneManager.GetActiveScene();
		bool wasDirty = scene.isDirty;
		float health = Shader.GetGlobalFloat(HealthShaderValueName);
		StringBuilder summary = new StringBuilder();
		StageCheckScene stage = null;
		try
		{
			Shader.SetGlobalFloat(HealthShaderValueName, FullHealth);
			stage = new StageCheckScene(scene);
			summary.AppendLine("ステージ点検：" + scene.path);
			summary.AppendLine("結果の保存先：" + stage.ReportFolder);
			summary.AppendLine("調べた物 " + stage.Units.Count + " 個、地形 " + stage.Terrains.Count + " 個");
			if (!stage.Walkable.Found)
			{
				summary.AppendLine("リスポーン地点が見つからないか、そのまわりに歩ける所がないので、歩ける範囲を使う点検（透ける所・地面の穴・はみ出し）はできません");
			}
			else
			{
				summary.AppendLine("歩ける範囲 " + stage.Walkable.Area.ToString("F0") + " m²（リスポーン地点 " + stage.Walkable.Start.ToString(StageCheckScene.PositionFormat) + " から）");
			}
			if (Wants(checks, Floating))
			{
				summary.AppendLine(StageCheckFloating.Run(stage));
			}
			if (stage.Walkable.Found && Wants(checks, SeeThrough))
			{
				summary.AppendLine(StageCheckSeeThrough.Run(stage));
			}
			if (stage.Walkable.Found && Wants(checks, Holes))
			{
				summary.AppendLine(StageCheckGroundHoles.Run(stage));
			}
			if (stage.Walkable.Found && Wants(checks, Walkway))
			{
				summary.AppendLine(StageCheckWalkway.Run(stage));
			}
		}
		catch (Exception exception)
		{
			summary.AppendLine("エラーで止まりました：" + exception);
		}
		finally
		{
			EditorUtility.ClearProgressBar();
			Shader.SetGlobalFloat(HealthShaderValueName, health);
			if (stage != null)
			{
				stage.Dispose();
			}
		}
		if (!wasDirty && scene.isDirty)
		{
			summary.AppendLine("注意：点検でシーンに「変更あり」の印が付きました（中身は元に戻しています）。保存しなくても大丈夫です");
		}
		if (stage != null)
		{
			stage.SaveText("summary.txt", summary.ToString());
		}
		return summary.ToString();
	}

	static bool Wants(string checks, string name)
	{
		foreach (string part in checks.Split(','))
		{
			string trimmed = part.Trim();
			if (trimmed == All || trimmed == name)
			{
				return true;
			}
		}
		return false;
	}
}
