using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// インフィルコード
/// タイトル画面の、件名の欄に出る縦の棒（文字を打つ場所を表すカーソル）
/// 今見えている最後の文字のすぐ右に付いていき、文字が動いていない間は点滅する
/// （文字の動きは TitleLogoAnimation が作る。ここでは文字を読むだけで、変えない）
/// </summary>
public class TitleCaret : MonoBehaviour
{
	[Header("UI")]
	[Tooltip("「Runner」から「Re」に変わる文字")]
	[SerializeField] TextMeshProUGUI mainTitleText;
	[Tooltip("1文字ずつ出てくる「:Survivor2」の文字")]
	[SerializeField] TextMeshProUGUI subTitleText;
	[Tooltip("縦の棒の画像（Pivotの X は0にする）")]
	[SerializeField] Image imageCaret;

	[Header("動き")]
	[Tooltip("最後の文字と縦の棒の間の長さ")]
	[SerializeField] float gap;
	[Tooltip("点滅で、出ている時間（秒）。消えている時間も同じ長さになる")]
	[SerializeField] float blinkInterval;

	[Tooltip("点滅1回分は、「出ている時間」と「消えている時間」の2つ")]
	const float BlinkPhaseCount = 2.0f;

	/// <summary>最後に縦の棒が動いてからの時間（秒）</summary>
	float elapsedTimeFromMove = 0.0f;

	/// <summary>
	/// 文字の動き（DOTween）は Update で進むので、その後の LateUpdate で文字の位置を読む
	/// </summary>
	void LateUpdate()
	{
		RectTransform caretTransform = imageCaret.rectTransform;
		Vector3 position = caretTransform.position;
		float textEndPositionX = GetTextEndPositionX();

		if (Mathf.Approximately(position.x, textEndPositionX) == true)
		{
			elapsedTimeFromMove += Time.deltaTime;
		}
		else
		{
			//動いた時は、点滅を最初（出ている状態）からやり直す
			elapsedTimeFromMove = 0.0f;
			caretTransform.position = new Vector3(textEndPositionX, position.y, position.z);
		}

		float blinkTime = Mathf.Repeat(elapsedTimeFromMove, blinkInterval * BlinkPhaseCount);
		imageCaret.enabled = blinkTime < blinkInterval;
	}

	/// <summary>
	/// 今見えている最後の文字の、すぐ右の位置を返す
	/// </summary>
	/// <returns>縦の棒を置く位置（ワールド座標の X）</returns>
	float GetTextEndPositionX()
	{
		//「:Survivor2」が1文字でも出ていれば、その最後の文字の右
		int visibleCharacterCount = Mathf.Min(subTitleText.maxVisibleCharacters, subTitleText.textInfo.characterCount);
		if (0 < visibleCharacterCount)
		{
			TMP_CharacterInfo lastCharacter = subTitleText.textInfo.characterInfo[visibleCharacterCount - 1];
			return ToCaretPositionX(subTitleText, lastCharacter.xAdvance);
		}

		//まだ出ていなければ、「Runner」の消えていない最後の文字の右
		TMP_TextInfo mainTextInfo = mainTitleText.textInfo;
		for (int i = mainTextInfo.characterCount - 1; 0 <= i; i--)
		{
			TMP_CharacterInfo character = mainTextInfo.characterInfo[i];
			TMP_MeshInfo meshInfo = mainTextInfo.meshInfo[character.materialReferenceIndex];
			if (meshInfo.colors32[character.vertexIndex].a <= 0)
			{
				//透明になった文字は飛ばす
				continue;
			}

			//「e」が左へ動いた分（今の頂点の位置と、元の位置の差）を足す
			float movedX = meshInfo.vertices[character.vertexIndex].x - character.vertex_BL.position.x;
			return ToCaretPositionX(mainTitleText, character.xAdvance + movedX);
		}

		return imageCaret.rectTransform.position.x;
	}

	/// <summary>
	/// 文字の中の位置を、縦の棒を置く位置に直す
	/// </summary>
	/// <param name="text">文字</param>
	/// <param name="textEndX">最後の文字の右端（文字の Transform から見た X）</param>
	/// <returns>縦の棒を置く位置（ワールド座標の X）</returns>
	float ToCaretPositionX(TextMeshProUGUI text, float textEndX)
	{
		return text.rectTransform.TransformPoint(new Vector3(textEndX + gap, 0.0f, 0.0f)).x;
	}
}
