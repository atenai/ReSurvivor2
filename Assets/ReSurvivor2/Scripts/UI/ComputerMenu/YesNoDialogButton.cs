using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// インフィルコード
/// 「ミッションを開始しますか？」のボタン1つ分（NO か YES）
/// 選択中は赤いボタン、選択していない時は細い枠のボタンに見た目を切り替える
/// </summary>
public class YesNoDialogButton : MonoBehaviour
{
	[Header("UI")]
	[Tooltip("選択中だけ表示する、赤いボタンの画像")]
	[SerializeField] Image imageSelectedPlate;
	[Tooltip("選択していない時だけ表示する、細い枠の画像")]
	[SerializeField] Image imageNormalFrame;
	[Tooltip("ボタンの文字（NO か YES）")]
	[SerializeField] TextMeshProUGUI textLabel;

	[Header("文字の色")]
	[Tooltip("選択中の色")]
	[SerializeField] Color selectedColor;
	[Tooltip("選択していない時の色")]
	[SerializeField] Color normalColor;

	/// <summary>
	/// 選択中かどうかで、見た目を切り替える
	/// </summary>
	/// <param name="isSelected">選択中か？</param>
	public void SetSelected(bool isSelected)
	{
		//赤いボタンと細い枠は、どちらか片方だけを出す
		imageSelectedPlate.enabled = isSelected;
		imageNormalFrame.enabled = isSelected == false;

		//赤いボタンの上でも読めるように、文字の色も変える
		textLabel.color = isSelected == true ? selectedColor : normalColor;
	}
}
