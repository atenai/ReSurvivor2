using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// スケルトンコード
/// メール
/// </summary>
public class Mail : MonoBehaviour
{
	[Tooltip("メール1通分の背景（選択中は赤くする）")]
	[SerializeField] Image imageMailBG;
	[Tooltip("クリアしたミッションの封筒の、右上に付けるチェックマーク")]
	[SerializeField] Image imageClearCheckIcon;
	[Tooltip("封筒のアイコン")]
	[SerializeField] Image imageMailIcon;
	[Tooltip("クリアしたミッションの封筒の絵（チェックマークと重ならないように、右上を空けてある）")]
	[SerializeField] Sprite clearedMailIcon;
	[Tooltip("メールの題名")]
	[SerializeField] Text textMissionName;
	[Tooltip("題名の下の文字（目的地のエリア番号と、CLEARED か制限時間）")]
	[SerializeField] TextMeshProUGUI textMissionInfo;

	[Header("色")]
	[Tooltip("選択中の背景の色")]
	[SerializeField] Color selectedBackgroundColor;
	[Tooltip("選択していない時の背景の色")]
	[SerializeField] Color normalBackgroundColor;
	[Tooltip("選択中の文字とアイコンの色")]
	[SerializeField] Color selectedTextColor;
	[Tooltip("選択していない時の、題名と封筒の色")]
	[SerializeField] Color normalTextColor;
	[Tooltip("選択していない時の、題名の下の文字の色")]
	[SerializeField] Color normalInfoColor;
	[Tooltip("選択していない時の、チェックマークの色")]
	[SerializeField] Color normalCheckColor;

	/// <summary>このメールのミッションID</summary>
	int missionID;

	/// <summary>
	/// メール1通分の表示を作る
	/// </summary>
	/// <param name="mission">このメールのミッション</param>
	/// <param name="targetArea">目的地のエリア（マップにないエリアは null）</param>
	public void Initialize(MasterMissionEntity mission, MapUI.AreaNode targetArea)
	{
		this.missionID = mission.MissionID;
		textMissionName.text = mission.MailTitleMessage;
		//題名の下は、先に目的地と制限時間にしておく（クリアしていたら、ClearCheckが CLEARED に書き替える）
		string targetAreaCode = MissionTextFormatter.GetAreaCode(targetArea);
		textMissionInfo.text = targetAreaCode + "   LIMIT " + MissionTextFormatter.GetLimitTime(mission);
		ClearCheck(targetAreaCode);
	}

	/// <summary>
	/// 選択中かどうかで、背景・文字・アイコンの色を切り替える
	/// </summary>
	/// <param name="isSelected">選択中か？</param>
	public void SetSelected(bool isSelected)
	{
		imageMailBG.color = isSelected == true ? selectedBackgroundColor : normalBackgroundColor;
		//赤い背景の上でも読めるように、文字とアイコンの色も変える
		textMissionName.color = isSelected == true ? selectedTextColor : normalTextColor;
		textMissionInfo.color = isSelected == true ? selectedTextColor : normalInfoColor;
		imageMailIcon.color = isSelected == true ? selectedTextColor : normalTextColor;
		imageClearCheckIcon.color = isSelected == true ? selectedTextColor : normalCheckColor;
	}

	/// <summary>
	/// ミッションがクリアされているかどうかの判定をして、チェックマークの表示・非表示を切り替える
	/// </summary>
	/// <param name="targetAreaCode">目的地のエリア番号の文字（例: AREA 11）</param>
	void ClearCheck(string targetAreaCode)
	{
		//ミッションがクリアされているかどうかの判定
		if (MissionManager.SingletonInstance.IsMissionIDClearCheck(this.missionID) == true)
		{
			//クリアされている場合はチェックマークを表示する
			imageClearCheckIcon.gameObject.SetActive(true);
			//封筒は、チェックマークが付く右上を空けた絵に変える
			imageMailIcon.sprite = clearedMailIcon;
			//題名の下の文字を CLEARED にする
			textMissionInfo.text = targetAreaCode + "   CLEARED";
		}
		else
		{
			//クリアされていない場合はチェックマークを非表示にする
			imageClearCheckIcon.gameObject.SetActive(false);
		}
	}
}