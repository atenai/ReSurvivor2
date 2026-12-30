using UnityEngine;

/// <summary>
/// インフィルコード
/// 背景を飛ぶ攻撃ヘリ 1 機（羽根を回す、機体をかたむける、羽根の音を鳴らす）
/// ※いつ・どこを飛ぶかは HelicopterFlyby が決める。見た目だけの物で、当たり判定も攻撃も無い
/// </summary>
public class BackgroundHelicopter : MonoBehaviour
{
	[Tooltip("上の大きな羽根（中心で回る）")]
	[SerializeField] Transform mainRotor;
	[Tooltip("尾の小さな羽根（中心で回る）")]
	[SerializeField] Transform tailRotor;
	[Tooltip("羽根の音（くり返し鳴る 3D の音）")]
	[SerializeField] AudioSource rotorSound;
	[Tooltip("上の羽根が 1 秒に回る角度（度）")]
	[SerializeField] float mainRotorSpeed = 1530.0f;
	[Tooltip("尾の羽根が 1 秒に回る角度（度）")]
	[SerializeField] float tailRotorSpeed = 6700.0f;
	[Tooltip("前へ飛ぶ時に、機首を下げる角度（度）")]
	[SerializeField] float noseDownAngle = 6.0f;
	[Tooltip("曲がる時のかたむきの強さ（大きいほど、少しの曲がりでも深くかたむく）")]
	[SerializeField] float bankRate = 1.5f;
	[Tooltip("曲がる時に、機体をかたむける角度の上限（度）")]
	[SerializeField] float maxBankAngle = 32.0f;
	[Tooltip("風でゆれる角度（度）")]
	[SerializeField] float swayAngle = 1.6f;
	[Tooltip("風でゆれる速さ（大きいほど、せわしなくゆれる）")]
	[SerializeField] float swaySpeed = 0.4f;

	[Tooltip("音量の元の大きさ（AudioSource に設定した値）")]
	float baseVolume = 0.0f;
	[Tooltip("ゆれの始まりの位置（2 機が同じ動きにならないようにする）")]
	float swayOffset = 0.0f;

	[Tooltip("ゆれの始まりの位置を選ぶ範囲")]
	const float SwayOffsetRange = 100.0f;
	[Tooltip("PerlinNoise の値（0〜1）を、-0.5〜0.5 に直すために引く数")]
	const float NoiseCenter = 0.5f;
	[Tooltip("-0.5〜0.5 を、-1〜1 に直すためにかける数")]
	const float NoiseScale = 2.0f;

	void Awake()
	{
		baseVolume = rotorSound.volume;
		swayOffset = Random.Range(0.0f, SwayOffsetRange);
	}

	void Update()
	{
		// 羽根を回す（ポーズ中は deltaTime が 0 なので止まる）
		mainRotor.Rotate(Vector3.up, mainRotorSpeed * Time.deltaTime, Space.Self);
		tailRotor.Rotate(Vector3.right, tailRotorSpeed * Time.deltaTime, Space.Self);

		// ポーズ中（timeScale = 0）は、羽根の音も止める
		if (Time.timeScale <= 0.0f)
		{
			rotorSound.Pause();
		}
		else
		{
			rotorSound.UnPause();
		}
	}

	/// <summary>
	/// 機体を、道の上の場所と向きに合わせる
	/// </summary>
	/// <param name="position">場所（ワールド座標）</param>
	/// <param name="direction">飛ぶ向き（長さ 1）</param>
	/// <param name="turnAngle">曲がり具合（度。右へ曲がる時がプラス）</param>
	public void SetPose(Vector3 position, Vector3 direction, float turnAngle)
	{
		// 曲がる側の翼を下げる（Z の回転は、プラスで左が下がる）
		float bankAngle = -Mathf.Clamp(turnAngle * bankRate, -maxBankAngle, maxBankAngle);

		// 風のゆれを足して、機首を少し下げる
		float pitchAngle = noseDownAngle + GetSwayAngle(0.0f);
		float rollAngle = bankAngle + GetSwayAngle(SwayOffsetRange);
		Quaternion lean = Quaternion.Euler(pitchAngle, 0.0f, rollAngle);

		transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction) * lean);
	}

	/// <summary>
	/// 羽根の音の大きさを変える（遠くの霧から出てくる時と、消えていく時に使う）
	/// </summary>
	/// <param name="rate">元の音量に対する割合（0 = 無音、1 = 元の音量）</param>
	public void SetSoundRate(float rate)
	{
		rotorSound.volume = baseVolume * rate;
	}

	/// <summary>
	/// 今の風のゆれの角度
	/// </summary>
	/// <param name="line">ゆれの種類（違う数を入れると、別のゆれ方になる）</param>
	/// <returns>ゆれの角度（度。-swayAngle 〜 swayAngle）</returns>
	float GetSwayAngle(float line)
	{
		// PerlinNoise = なめらかに変わる、でたらめな数（0〜1）
		float noise = Mathf.PerlinNoise(swayOffset + Time.time * swaySpeed, line);
		return (noise - NoiseCenter) * NoiseScale * swayAngle;
	}
}
