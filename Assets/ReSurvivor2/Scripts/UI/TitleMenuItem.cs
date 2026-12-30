using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// インフィルコード
/// タイトルメニューの項目1つ分（「START」「CREDITS」など）
/// 選択中は赤いボタン、選択していない時は細い枠のボタンに見た目を切り替える
/// </summary>
public class TitleMenuItem : MonoBehaviour
{
	[Header("UI")]
	[Tooltip("選択中だけ表示する、赤いボタンの画像")]
	[SerializeField] Image imageSelectedPlate;
	[Tooltip("選択していない時だけ表示する、細い枠の画像")]
	[SerializeField] Image imageNormalFrame;
	[Tooltip("項目のアイコン")]
	[SerializeField] Image imageIcon;
	[Tooltip("項目の名前")]
	[SerializeField] TextMeshProUGUI textLabel;

	[Header("アイコンと文字の色")]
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
		imageSelectedPlate.enabled = isSelected;
		imageNormalFrame.enabled = isSelected == false;

		Color color = isSelected == true ? selectedColor : normalColor;
		imageIcon.color = color;
		textLabel.color = color;
	}
}
