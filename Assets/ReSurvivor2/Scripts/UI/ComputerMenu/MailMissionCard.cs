using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// インフィルコード
/// メールの右側に出すカード
/// ミッションの目的地の写真・エリア名と、制限時間を表示する
/// </summary>
public class MailMissionCard : MonoBehaviour
{
	[Header("目的地")]
	[Tooltip("目的地の写真を出す画像")]
	[SerializeField] Image imageTargetPhoto;
	[Tooltip("目的地のエリア番号（例: TARGET  AREA 11）")]
	[SerializeField] TextMeshProUGUI textTargetAreaCode;
	[Tooltip("目的地の日本語のエリア名")]
	[SerializeField] Text textTargetAreaName;
	[Tooltip("エリアの写真のリスト（要素番号 = ステージ番号。写真がないエリアは空にする）")]
	[SerializeField] Sprite[] areaPhotos;

	[Header("制限時間")]
	[Tooltip("制限時間（例: 15:00）")]
	[SerializeField] TextMeshProUGUI textLimitTime;

	/// <summary>
	/// ミッションの目的地と制限時間を表示する
	/// </summary>
	/// <param name="mission">表示するミッション</param>
	/// <param name="targetArea">目的地のエリア（マップにないエリアは null）</param>
	public void Show(MasterMissionEntity mission, MapUI.AreaNode targetArea)
	{
		//写真がないエリアの時は画像を隠して、後ろの灰色の板だけにする
		Sprite photo = GetAreaPhoto((int)mission.EndComputerStageNumber);
		imageTargetPhoto.sprite = photo;
		imageTargetPhoto.enabled = photo != null;

		//目的地の名前と制限時間
		textTargetAreaCode.text = "TARGET  " + MissionTextFormatter.GetAreaCode(targetArea);
		textTargetAreaName.text = MissionTextFormatter.GetAreaNameJapanese(targetArea);
		textLimitTime.text = MissionTextFormatter.GetLimitTime(mission);
	}

	/// <summary>
	/// ステージ番号に合う写真を取り出す
	/// </summary>
	/// <param name="stageNumber">ステージ番号</param>
	/// <returns>エリアの写真（リストにない時は null）</returns>
	Sprite GetAreaPhoto(int stageNumber)
	{
		//リストの範囲から外れた番号の時は、写真なしにする（エラーで画面が止まらないようにする）
		if (stageNumber < 0 || areaPhotos.Length <= stageNumber)
		{
			return null;
		}

		return areaPhotos[stageNumber];
	}
}
