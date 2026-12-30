/// <summary>
/// インフィルコード
/// コンピューターのメール画面に出す、ミッションの文字を作るクラス
/// メールの一覧・目的地のカード・確認ダイアログで、同じ書き方にするためにここへまとめる
/// </summary>
public static class MissionTextFormatter
{
	/// <summary>マップにないエリアの時に出すエリア番号</summary>
	const string UnknownAreaCode = "AREA --";
	/// <summary>分と秒を、いつも2けたで出すための書き方（5 → 05）</summary>
	const string TwoDigitFormat = "00";

	/// <summary>
	/// エリア番号の文字を作る（例: AREA 11）
	/// </summary>
	/// <param name="area">エリア（マップにないエリアは null）</param>
	/// <returns>エリア番号の文字</returns>
	public static string GetAreaCode(MapUI.AreaNode area)
	{
		return area != null ? area.areaCode : UnknownAreaCode;
	}

	/// <summary>
	/// エリア番号と英語のエリア名をつなげた文字を作る（例: AREA 00 : HOME BASE）
	/// </summary>
	/// <param name="area">エリア（マップにないエリアは null）</param>
	/// <returns>エリア番号と英語のエリア名</returns>
	public static string GetAreaTitle(MapUI.AreaNode area)
	{
		return area != null ? area.areaCode + " : " + area.areaName : UnknownAreaCode;
	}

	/// <summary>
	/// 日本語のエリア名を取り出す（例: 製鉄所の港）
	/// </summary>
	/// <param name="area">エリア（マップにないエリアは null）</param>
	/// <returns>日本語のエリア名（マップにないエリアは空の文字）</returns>
	public static string GetAreaNameJapanese(MapUI.AreaNode area)
	{
		return area != null ? area.areaNameJapanese : string.Empty;
	}

	/// <summary>
	/// ミッションの制限時間の文字を作る（例: 15:00）
	/// </summary>
	/// <param name="mission">ミッション</param>
	/// <returns>「分:秒」の文字</returns>
	public static string GetLimitTime(MasterMissionEntity mission)
	{
		return mission.Minute.ToString(TwoDigitFormat) + ":" + mission.Seconds.ToString(TwoDigitFormat);
	}
}
