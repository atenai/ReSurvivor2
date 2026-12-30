using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// インフィルコード
/// ポーズメニューの項目1つ分（「RESUME」「QUIT GAME」など）
/// 選択中の項目のチェック欄に、赤いチェックを書く
/// </summary>
public class PauseMenuItem : MonoBehaviour
{
	[Header("UI")]
	[Tooltip("チェック欄に書く赤いチェック（ImageのImage TypeはFilledにする。左から右へ書かれていく）")]
	[SerializeField] Image imageCheckMark;

	[Header("動き")]
	[Tooltip("チェックを書く速さ（1秒間に書き進む割合）")]
	[SerializeField] float drawSpeed;

	[Tooltip("チェックを書いた割合（まだ書いていない）")]
	const float NotDrawnRate = 0.0f;
	[Tooltip("チェックを書いた割合（書き終わった）")]
	const float DrawnRate = 1.0f;

	/// <summary>今のチェックを書いた割合（0＝書いていない、1＝書き終わった。書いている途中は間の値になる）</summary>
	float drawnRate = NotDrawnRate;

	/// <summary>
	/// チェックをすぐに消す（メニューを開いた時に使う）
	/// </summary>
	public void ClearCheckMark()
	{
		drawnRate = NotDrawnRate;
		ApplyCheckMark();
	}

	/// <summary>
	/// 選択中ならチェックを書き進め、選択中でなければ消していく（毎フレーム呼ぶ）
	/// </summary>
	/// <param name="isSelected">選択中か？</param>
	/// <param name="unscaledDeltaTime">前のフレームからの時間（ポーズ中も進む時間）</param>
	public void UpdateCheckMark(bool isSelected, float unscaledDeltaTime)
	{
		float targetRate = isSelected == true ? DrawnRate : NotDrawnRate;
		drawnRate = Mathf.MoveTowards(drawnRate, targetRate, drawSpeed * unscaledDeltaTime);
		ApplyCheckMark();
	}

	/// <summary>
	/// チェックを書いた割合を、画像に反映する（fillAmountは、画像の左から何割までを表示するか）
	/// </summary>
	void ApplyCheckMark()
	{
		imageCheckMark.fillAmount = drawnRate;
	}
}
