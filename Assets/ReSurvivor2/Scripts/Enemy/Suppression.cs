using System;
using UnityEngine;

/// <summary>
/// インフィルコード
/// 制圧（弾幕を浴びせられた敵が、身をかがめて動けなくなる状態）
/// 弾が近くをかすめるたびに弾幕の量がたまり、決まった量までたまると制圧中になる
/// </summary>
[Serializable]
public class Suppression
{
	[Tooltip("制圧中になるのに必要な弾幕の量（アサルトライフルの弾1発で1たまる）")]
	[SerializeField] float suppressAmount = 8.0f;
	[Tooltip("最後の弾がかすめてから、たまった弾幕の量が減り始めるまでの時間（秒）")]
	[SerializeField] float keepTime = 1.0f;
	[Tooltip("弾幕の量が1秒間に減る量")]
	[SerializeField] float decreaseSpeed = 4.0f;
	[Tooltip("最後の弾がかすめてから、制圧中が終わるまでの時間（秒）")]
	[SerializeField] float suppressedTime = 4.0f;

	[Tooltip("弾幕の量が何もたまっていない時の値")]
	const float EmptyAmount = 0.0f;
	[Tooltip("制圧中が終わった時の、残り時間（秒）")]
	const float EndTime = 0.0f;

	/// <summary>今たまっている弾幕の量</summary>
	float currentAmount = 0.0f;
	/// <summary>最後の弾がかすめてから経った時間（秒）</summary>
	float noBulletTime = 0.0f;
	/// <summary>制圧中の残り時間（秒）</summary>
	float remainingTime = 0.0f;

	/// <summary>制圧中か？</summary>
	public bool IsSuppressed => EndTime < remainingTime;

	/// <summary>
	/// 初期化処理
	/// </summary>
	public void Initialize()
	{
		//たまった量も時間も、何も起きていない時の値に戻す
		currentAmount = EmptyAmount;
		noBulletTime = 0.0f;
		remainingTime = EndTime;
	}

	/// <summary>
	/// 弾が近くをかすめた時の処理
	/// </summary>
	/// <param name="power">たまる弾幕の量</param>
	public void AddBullet(float power)
	{
		//弾がかすめたので、弾が来ていない時間を数え直す
		noBulletTime = 0.0f;

		//制圧中に撃ち続けられている間は、制圧中が終わらない
		if (IsSuppressed == true)
		{
			remainingTime = suppressedTime;
			return;
		}

		//弾幕の量をためて、決まった量までたまったら制圧中にする
		currentAmount = currentAmount + power;
		if (suppressAmount <= currentAmount)
		{
			remainingTime = suppressedTime;
			//制圧中が終わった後は、また最初からためる
			currentAmount = EmptyAmount;
		}
	}

	/// <summary>
	/// 時間を進める（毎フレーム呼ぶ）
	/// </summary>
	/// <param name="deltaTime">前のフレームから経った時間（秒）</param>
	public void UpdateTime(float deltaTime)
	{
		//制圧中は、残り時間を減らす（0になったら制圧中が終わる）
		if (IsSuppressed == true)
		{
			remainingTime = remainingTime - deltaTime;
			return;
		}

		//しばらく弾が来なければ、たまった弾幕の量を少しずつ減らす（まばらに撃たれただけでは制圧されない）
		noBulletTime = noBulletTime + deltaTime;
		if (keepTime <= noBulletTime)
		{
			//MoveTowardsは、今の値から目標の値へ、第3引数の量だけ近づけた値を返す（目標を通り越さない）
			currentAmount = Mathf.MoveTowards(currentAmount, EmptyAmount, decreaseSpeed * deltaTime);
		}
	}
}
