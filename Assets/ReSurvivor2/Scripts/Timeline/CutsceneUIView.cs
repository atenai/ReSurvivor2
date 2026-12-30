using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// インフィルコード
/// 演出（カットシーン）のUI
/// ・上下の黒い帯とエリア名の動きは、タイムラインで作る
/// ・スキップの表示と、スキップする時の暗転は、このクラスで動かす
/// </summary>
public class CutsceneUIView : MonoBehaviour
{
	[Tooltip("演出の間だけ出すUI（黒い帯・エリア名・スキップの表示）の親")]
	[SerializeField] GameObject cutsceneUI;

	[Header("エリア名")]
	[Tooltip("エリア名を出すステージ（名前は、マップUIのものを使う）")]
	[SerializeField] EnumManager.StageTYPE areaStage;
	[Tooltip("エリア番号と英語のエリア名")]
	[SerializeField] TextMeshProUGUI textAreaCode;
	[Tooltip("日本語のエリア名")]
	[SerializeField] Text textAreaName;

	[Header("スキップ")]
	[Tooltip("スキップのボタンを押している間、少しずつ埋まる輪")]
	[SerializeField] Image imageSkipGauge;

	[Header("暗転")]
	[Tooltip("スキップする時に、画面全体を暗くする画像")]
	[SerializeField] Image imageFade;
	[Tooltip("画面を暗くする・明るくするのにかける時間（秒）")]
	const float FadeTime = 0.3f;
	[Tooltip("画面全体が見えている時の、暗転の画像のアルファ値")]
	const float ClearAlpha = 0.0f;
	[Tooltip("画面全体が真っ暗な時の、暗転の画像のアルファ値")]
	const float BlackAlpha = 1.0f;

	/// <summary>
	/// 演出のUIを出す
	/// </summary>
	public void Show()
	{
		MapUI.AreaNode area = ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.MapUI.GetAreaNode((int)areaStage);
		textAreaCode.text = area.areaCode + " : " + area.areaName;
		textAreaName.text = area.areaNameJapanese;

		SetSkipFillAmount(0.0f);
		SetFadeAlpha(ClearAlpha);
		cutsceneUI.SetActive(true);
	}

	/// <summary>
	/// 演出のUIを隠す（スキップの暗転は、明るく戻す途中かもしれないので、ここでは変えない）
	/// </summary>
	public void Hide()
	{
		cutsceneUI.SetActive(false);
	}

	/// <summary>
	/// スキップの輪の埋まり具合を決める
	/// </summary>
	/// <param name="fillAmount">埋まり具合（0〜1）</param>
	public void SetSkipFillAmount(float fillAmount)
	{
		imageSkipGauge.fillAmount = fillAmount;
	}

	/// <summary>
	/// 画面を暗くする
	/// </summary>
	public IEnumerator FadeOut()
	{
		yield return StartCoroutine(Fade(BlackAlpha));
	}

	/// <summary>
	/// 画面を明るく戻す
	/// </summary>
	public IEnumerator FadeIn()
	{
		yield return StartCoroutine(Fade(ClearAlpha));
	}

	/// <summary>
	/// 暗転の画像のアルファ値を、少しずつ目標の値へ動かす
	/// </summary>
	/// <param name="targetAlpha">目標のアルファ値</param>
	IEnumerator Fade(float targetAlpha)
	{
		while (imageFade.color.a != targetAlpha)
		{
			//MoveTowardsは、目標を行き過ぎずに、最後は目標と同じ値になる
			SetFadeAlpha(Mathf.MoveTowards(imageFade.color.a, targetAlpha, Time.deltaTime / FadeTime));
			yield return null;
		}
	}

	/// <summary>
	/// 暗転の画像のアルファ値を決める
	/// </summary>
	/// <param name="alpha">アルファ値</param>
	void SetFadeAlpha(float alpha)
	{
		imageFade.color = new Color(imageFade.color.r, imageFade.color.g, imageFade.color.b, alpha);
	}
}
