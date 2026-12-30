using UnityEngine;

/// <summary>
/// インフィルコード
/// 合図の煙（信号弾）
/// 空へ打ち上がり、色つきの煙の筋を残して、遠くの味方に場所や合図を知らせる
/// プレファブを Instantiate すると、上（transform.up）の向きへ打ち上がり、煙が消えるまで自動で動く
/// </summary>
public class SignalSmoke : MonoBehaviour
{
	/// <summary>
	/// 合図の煙の状態
	/// </summary>
	enum SignalSmokeState
	{
		/// <summary>煙を引きながら上がる</summary>
		Rise,
		/// <summary>煙だけが空に残る</summary>
		Linger,
	}

	[Header("合図の色")]
	[Tooltip("煙の色")]
	[SerializeField] Color smokeColor = new Color(0.74f, 0.15f, 0.15f, 1.0f);
	[Tooltip("先端の火の色")]
	[ColorUsage(false, true)]
	[SerializeField] Color fireColor = new Color(2.2f, 0.9f, 0.6f, 1.0f);

	[Header("打ち上げ")]
	[Tooltip("一番高い所までの高さ（m）")]
	[SerializeField] float riseHeight = 75.0f;
	[Tooltip("一番高い所に着くまでの時間（秒）")]
	[SerializeField] float riseTime = 2.8f;
	[Tooltip("一番高い所までに、風下へ曲がる距離（m）")]
	[SerializeField] Vector3 bend = new Vector3(9.0f, 0.0f, 4.0f);
	[Tooltip("一番高い所での煙の太さ（1 = 根元と同じ）")]
	[SerializeField] float topSmokeSize = 0.26f;
	[Tooltip("一番高い所での煙の細かさ（1 = 根元と同じ間隔。細い煙ほど間隔を詰めて、途切れないようにする）")]
	[SerializeField] float topSmokeDensity = 2.6f;

	[Header("動かすもの")]
	[Tooltip("打ち上がる弾（先端の火）")]
	[SerializeField] Transform shell;
	[Tooltip("先端の火の光")]
	[SerializeField] Renderer[] fireRenderers;

	[Header("パーティクル")]
	[Tooltip("撃った瞬間に、まわりへ広がる煙と火花")]
	[SerializeField] ParticleSystem launchParticle;
	[Tooltip("空に残る煙の筋")]
	[SerializeField] ParticleSystem trailParticle;
	[Tooltip("先端からこぼれる火の粉")]
	[SerializeField] ParticleSystem sparkParticle;
	[Tooltip("色を付ける煙")]
	[SerializeField] Renderer[] smokeRenderers;

	[Header("音")]
	[Tooltip("撃った音")]
	[SerializeField] AudioSource launchAudio;
	[Tooltip("煙を噴きながら上がる音（ループ）")]
	[SerializeField] AudioSource riseAudio;

	[Tooltip("今の状態")]
	SignalSmokeState state = SignalSmokeState.Rise;
	[Tooltip("撃ってからの時間")]
	float elapsedTime = 0.0f;
	[Tooltip("撃った位置")]
	Vector3 launchPosition = Vector3.zero;
	[Tooltip("煙の筋の、根元での太さ（最小から最大）")]
	ParticleSystem.MinMaxCurve trailStartSize;
	[Tooltip("煙の筋の、根元での１m あたりの粒の数")]
	float trailStartRate = 0.0f;
	[Tooltip("上がる音の元の音量")]
	float riseAudioVolume = 0.0f;
	MaterialPropertyBlock propertyBlock;

	static readonly int SmokeColorId = Shader.PropertyToID("_SmokeColor");
	static readonly int GroundHeightId = Shader.PropertyToID("_GroundHeight");
	static readonly int GlowPositionId = Shader.PropertyToID("_GlowPosition");
	static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
	static readonly int ColorId = Shader.PropertyToID("_Color");
	static readonly int IntensityId = Shader.PropertyToID("_Intensity");

	[Tooltip("打ち上げの減速の強さ（2 = 重力で遅くなる動き）")]
	const float RiseEasePower = 2.0f;
	[Tooltip("この割合まで上がったら、先端の火が弱まり始める")]
	const float FireFadeStart = 0.7f;

	void Start()
	{
		propertyBlock = new MaterialPropertyBlock();
		launchPosition = transform.position;
		trailStartSize = trailParticle.main.startSize;
		trailStartRate = trailParticle.emission.rateOverDistanceMultiplier;
		riseAudioVolume = riseAudio.volume;

		ApplyFire(1.0f);
		launchParticle.Play();
		trailParticle.Play();
		sparkParticle.Play();
		launchAudio.Play();
		riseAudio.Play();
	}

	void Update()
	{
		elapsedTime += Time.deltaTime;

		switch (state)
		{
			case SignalSmokeState.Rise:
				UpdateRise();
				break;
			case SignalSmokeState.Linger:
				UpdateLinger();
				break;
		}
	}

	/// <summary>
	/// 上昇：だんだん遅くなりながら、風下へ弧を描いて上がる。煙は上へ行くほど細くなる
	/// </summary>
	void UpdateRise()
	{
		float rate = Mathf.Clamp01(elapsedTime / riseTime);
		float heightRate = 1.0f - Mathf.Pow(1.0f - rate, RiseEasePower);
		shell.position = launchPosition + transform.up * (riseHeight * heightRate) + bend * (rate * rate);

		float sizeRate = Mathf.Lerp(1.0f, topSmokeSize, heightRate);
		ParticleSystem.MainModule trail = trailParticle.main;
		trail.startSize = new ParticleSystem.MinMaxCurve(trailStartSize.constantMin * sizeRate, trailStartSize.constantMax * sizeRate);
		ParticleSystem.EmissionModule trailEmission = trailParticle.emission;
		trailEmission.rateOverDistanceMultiplier = trailStartRate * Mathf.Lerp(1.0f, topSmokeDensity, heightRate);

		float fire = 1.0f - Mathf.InverseLerp(FireFadeStart, 1.0f, rate);
		ApplyFire(fire);
		riseAudio.volume = riseAudioVolume * fire;

		if (1.0f <= rate)
		{
			state = SignalSmokeState.Linger;
			trailParticle.Stop();
			sparkParticle.Stop();
			riseAudio.Stop();
		}
	}

	/// <summary>
	/// 残った煙が全部消えたら、自分も消す
	/// </summary>
	void UpdateLinger()
	{
		if (trailParticle.IsAlive() == false && launchParticle.IsAlive() == false)
		{
			Destroy(this.gameObject);
		}
	}

	/// <summary>
	/// 先端の火の明るさ（0 = 消えている、1 = 一番明るい）を、火と煙に反映する
	/// </summary>
	void ApplyFire(float fire)
	{
		propertyBlock.SetColor(SmokeColorId, smokeColor);
		propertyBlock.SetFloat(GroundHeightId, launchPosition.y);
		propertyBlock.SetVector(GlowPositionId, shell.position);
		propertyBlock.SetColor(GlowColorId, fireColor * fire);
		propertyBlock.SetColor(ColorId, fireColor);
		propertyBlock.SetFloat(IntensityId, fire);

		foreach (Renderer smokeRenderer in smokeRenderers)
		{
			smokeRenderer.SetPropertyBlock(propertyBlock);
		}

		foreach (Renderer fireRenderer in fireRenderers)
		{
			fireRenderer.SetPropertyBlock(propertyBlock);
		}
	}
}
