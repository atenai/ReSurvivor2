using System.Collections.Generic;

/// <summary>
/// インフィルコード
/// マップで、あるエリアから別のエリアまでの一番短い道順を探す
/// </summary>
public static class MapRouteFinder
{
	/// <summary>道の先にエリアがないことを表すステージ番号</summary>
	const int NoStageNumber = -1;

	/// <summary>
	/// 一番短い道順を探す（近いエリアから順番に広げて調べるので、最初に着いた道順が一番短い）
	/// </summary>
	/// <param name="areaLinks">エリア同士をつなぐ道のリスト</param>
	/// <param name="startStageNumber">出発するステージ番号</param>
	/// <param name="goalStageNumber">着きたいステージ番号</param>
	/// <returns>通るステージ番号のリスト（出発と到着も入る。道がつながっていない時は空のリスト）</returns>
	public static List<int> FindShortestRoute(MapUI.AreaLink[] areaLinks, int startStageNumber, int goalStageNumber)
	{
		//調べたエリアと、そのエリアへ来る1つ前のエリア
		Dictionary<int, int> previousStageNumbers = new Dictionary<int, int>();
		previousStageNumbers.Add(startStageNumber, NoStageNumber);

		Queue<int> stageNumbersToCheck = new Queue<int>();
		stageNumbersToCheck.Enqueue(startStageNumber);

		while (0 < stageNumbersToCheck.Count)
		{
			int stageNumber = stageNumbersToCheck.Dequeue();
			if (stageNumber == goalStageNumber)
			{
				return CreateRoute(previousStageNumbers, goalStageNumber);
			}

			for (int i = 0; i < areaLinks.Length; i++)
			{
				int nextStageNumber = GetOtherSideStageNumber(areaLinks[i], stageNumber);
				if (nextStageNumber == NoStageNumber || previousStageNumbers.ContainsKey(nextStageNumber) == true)
				{
					continue;
				}

				previousStageNumbers.Add(nextStageNumber, stageNumber);
				stageNumbersToCheck.Enqueue(nextStageNumber);
			}
		}

		return new List<int>();
	}

	/// <summary>
	/// 到着から1つ前のエリアへ順番に戻って、出発から到着までのリストを作る
	/// </summary>
	/// <param name="previousStageNumbers">調べたエリアと、その1つ前のエリア</param>
	/// <param name="goalStageNumber">着きたいステージ番号</param>
	/// <returns>通るステージ番号のリスト（出発が先頭）</returns>
	static List<int> CreateRoute(Dictionary<int, int> previousStageNumbers, int goalStageNumber)
	{
		List<int> route = new List<int>();
		int stageNumber = goalStageNumber;
		while (stageNumber != NoStageNumber)
		{
			route.Add(stageNumber);
			stageNumber = previousStageNumbers[stageNumber];
		}

		route.Reverse();
		return route;
	}

	/// <summary>
	/// 道の反対側のステージ番号を返す
	/// </summary>
	/// <param name="areaLink">道</param>
	/// <param name="stageNumber">今いる側のステージ番号</param>
	/// <returns>反対側のステージ番号（今いるエリアにつながっていない道なら NoStageNumber）</returns>
	static int GetOtherSideStageNumber(MapUI.AreaLink areaLink, int stageNumber)
	{
		if (areaLink.stageNumberA == stageNumber)
		{
			return areaLink.stageNumberB;
		}

		if (areaLink.stageNumberB == stageNumber)
		{
			return areaLink.stageNumberA;
		}

		return NoStageNumber;
	}
}
