using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// インフィルコード
/// 照明弾
/// 地面から打ち上がり、上空で点火して、落下傘で揺れながらゆっくり降りてくる間、まわりを照らす
/// プレファブを地面の位置に Instantiate するだけで、打ち上げから消えるまで自動で動く
/// </summary>
public class IlluminationFlare : MonoBehaviour
{
	/// <summary>
	/// 照明弾の状態
	/// </summary>
	enum FlareState
	{
		/// <summary>打ち上げ</summary>
		Rise,
		/// <summary>燃えながら降下</summary>
		Burn,
		/// <summary>燃え尽きる途中</summary>
		BurnOut,
		/// <summary>火が消えた後の降下</summary>
		Fall,
		/// <summary>着地して、落下傘がしぼむ</summary>
		Land,
		/// <summary>地面に沈んで消える</summary>
		Sink,
	}

	[Header("打ち上げ")]
	[Tooltip("点火する高さ（m）")]
	[SerializeField] float riseHeight = 55.0f;
	[Tooltip("点火する高さに着くまでの時間（秒）")]
	[SerializeField] float riseTime = 1.9f;

	[Header("降下")]
	[Tooltip("降りる速さ（m/秒）")]
	[SerializeField] float descendSpeed = 1.0f;
	[Tooltip("風で流される速さ（m/秒）")]
	[SerializeField] Vector3 windVelocity = new Vector3(0.6f, 0.0f, 0.25f);
	[Tooltip("落下傘の揺れの大きさ（度）")]
	[SerializeField] float swingAngle = 9.0f;
	[Tooltip("落下傘が１往復揺れる時間（秒）")]
	[SerializeField] float swingCycleTime = 3.6f;
	[Tooltip("落下傘が開くまでの時間（秒）")]
	[SerializeField] float parachuteOpenTime = 0.6f;

	[Header("燃焼")]
	[Tooltip("点火してから一番明るくなるまでの時間（秒）")]
	[SerializeField] float igniteTime = 0.8f;
	[Tooltip("燃えている時間（秒）")]
	[SerializeField] float burnTime = 40.0f;
	[Tooltip("燃え尽きるまでの時間（秒）")]
	[SerializeField] float burnOutTime = 2.5f;
	[Tooltip("燃えている時のちらつきの大きさ")]
	[SerializeField] float flickerStrength = 0.12f;
	[Tooltip("燃え尽きる時のちらつきの大きさ")]
	[SerializeField] float burnOutFlickerStrength = 0.7f;
	[Tooltip("ちらつきの速さ")]
	[SerializeField] float flickerSpeed = 9.0f;

	[Header("動かすもの")]
	[Tooltip("打ち上げから降下まで動く本体（落下傘の中心）")]
	[SerializeField] Transform body;
	[Tooltip("落下傘と筒の見た目")]
	[SerializeField] Transform parachute;
	[Tooltip("燃える場所（筒の下）")]
	[SerializeField] Transform burnPoint;
	[Tooltip("ステージを照らす光")]
	[SerializeField] IlluminationFlareLight stageLight;
	[Tooltip("明るさに合わせて光らせるもの（落下傘、光のにじみ、煙）")]
	[SerializeField] Renderer[] flareRenderers;
	[Tooltip("カメラのレンズに映る、照明弾の光の筋")]
	[SerializeField] LensFlareComponentSRP lensFlare;

	[Header("パーティクル")]
	[Tooltip("打ち上げの煙と火花")]
	[SerializeField] ParticleSystem launchParticle;
	[Tooltip("打ち上げ中の尾")]
	[SerializeField] ParticleSystem riseParticle;
	[Tooltip("点火の瞬間の破裂")]
	[SerializeField] ParticleSystem burstParticle;
	[Tooltip("燃えている間の煙と火の粉")]
	[SerializeField] ParticleSystem burnParticle;

	[Header("音")]
	[Tooltip("打ち上げの音")]
	[SerializeField] AudioSource launchAudio;
	[Tooltip("点火の音")]
	[SerializeField] AudioSource burstAudio;
	[Tooltip("燃えている間の音（ループ）")]
	[SerializeField] AudioSource burnAudio;

	[Tooltip("今の状態")]
	FlareState state = FlareState.Rise;
	[Tooltip("今の状態になってからの時間")]
	float stateElapsedTime = 0.0f;
	[Tooltip("点火してからの時間")]
	float burnElapsedTime = 0.0f;
	[Tooltip("打ち上げた地面の位置")]
	Vector3 launchPosition = Vector3.zero;
	[Tooltip("燃えている間の音の元の音量")]
	float burnAudioVolume = 0.0f;
	[Tooltip("一番明るく燃えている時のレンズフレアの強さ")]
	float lensFlareIntensity = 0.0f;
	[Tooltip("照明弾ごとに揺れ方とちらつきを変えるための乱数")]
	float randomSeed = 0.0f;
	[Tooltip("着地した地面の高さ")]
	float landHeight = 0.0f;
	[Tooltip("着地した時の傾き")]
	Quaternion landRotation = Quaternion.identity;
	MaterialPropertyBlock propertyBlock;

	static readonly int IntensityId = Shader.PropertyToID("_Intensity");
	static readonly int FlarePositionId = Shader.PropertyToID("_FlarePosition");
	static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

	[Tooltip("落下傘が光に透けて見える色")]
	static readonly Color ParachuteEmissionColor = new Color(1.5f, 1.15f, 0.7f);

	[Tooltip("乱数の最大値")]
	const float RandomSeedMax = 100.0f;
	[Tooltip("円１周（ラジアン）")]
	const float TwoPi = Mathf.PI * 2.0f;
	[Tooltip("打ち上げの減速の強さ（2 = 重力で遅くなる動き）")]
	const float RiseEasePower = 2.0f;
	[Tooltip("点火した瞬間の明るさ")]
	const float IgnitePower = 0.45f;
	[Tooltip("前後の揺れは左右より少し小さく、少し遅くする（円を描くように揺れる）")]
	const float SideSwingRate = 0.6f;
	const float SideSwingCycleRate = 0.83f;
	[Tooltip("揺れが大きくなるまでの時間（秒）")]
	const float SwingStartTime = 3.0f;
	[Tooltip("落下傘が開く前の細さ")]
	const float ClosedParachuteWidth = 0.08f;
	[Tooltip("地面のレイヤー名")]
	const string GroundLayerName = "Ground";
	[Tooltip("筒の下からこの高さだけ上から、地面を探す（m）")]
	const float GroundCheckHeight = 0.5f;
	[Tooltip("地面が見つからないまま、打ち上げた高さよりこれだけ下まで落ちたら消す（m）")]
	const float MaxFallDepth = 10.0f;
	[Tooltip("着地してから落下傘がしぼむまでの時間（秒）")]
	const float LandTime = 1.4f;
	[Tooltip("しぼんだ落下傘の厚さと広さ（1 = 開いている時）")]
	const float FlatParachuteHeight = 0.06f;
	const float FlatParachuteWidth = 1.1f;
	[Tooltip("しぼんだ落下傘が地面に残っている時間（秒）")]
	const float LieTime = 3.0f;
	[Tooltip("地面に沈む時間（秒）と速さ（m/秒）")]
	const float SinkTime = 1.5f;
	const float SinkSpeed = 0.2f;

	void Start()
	{
		propertyBlock = new MaterialPropertyBlock();
		launchPosition = transform.position;
		randomSeed = Random.Range(0.0f, RandomSeedMax);
		burnAudioVolume = burnAudio.volume;
		lensFlareIntensity = lensFlare.intensity;

		parachute.gameObject.SetActive(false);
		ApplyPower(0.0f);
		launchParticle.Play();
		riseParticle.Play();
		launchAudio.Play();
	}

	void Update()
	{
		stateElapsedTime += Time.deltaTime;

		switch (state)
		{
			case FlareState.Rise:
				UpdateRise();
				break;
			case FlareState.Burn:
				UpdateDescend();
				UpdateBurn();
				break;
			case FlareState.BurnOut:
				UpdateDescend();
				UpdateBurnOut();
				break;
			case FlareState.Fall:
				UpdateDescend();
				UpdateFall();
				break;
			case FlareState.Land:
				UpdateLand();
				break;
			case FlareState.Sink:
				UpdateSink();
				break;
		}
	}

	/// <summary>
	/// 状態を切り替える
	/// </summary>
	void ChangeState(FlareState nextState)
	{
		state = nextState;
		stateElapsedTime = 0.0f;
	}

	/// <summary>
	/// 打ち上げ：だんだん遅くなりながら点火する高さまで上がる
	/// </summary>
	void UpdateRise()
	{
		float rate = Mathf.Clamp01(stateElapsedTime / riseTime);
		float heightRate = 1.0f - Mathf.Pow(1.0f - rate, RiseEasePower);
		body.position = launchPosition + Vector3.up * (riseHeight * heightRate);

		if (1.0f <= rate)
		{
			Ignite();
		}
	}

	/// <summary>
	/// 点火：落下傘を出して、ステージを照らし始める
	/// </summary>
	void Ignite()
	{
		ChangeState(FlareState.Burn);
		riseParticle.Stop();
		burstParticle.Play();
		burnParticle.Play();
		burstAudio.Play();
		burnAudio.Play();
		parachute.gameObject.SetActive(true);
		stageLight.BeginBurn();
	}

	/// <summary>
	/// 降下：風に流され、揺れながら降りる
	/// </summary>
	void UpdateDescend()
	{
		burnElapsedTime += Time.deltaTime;
		body.position += (windVelocity + Vector3.down * descendSpeed) * Time.deltaTime;

		float swingPhase = (burnElapsedTime / swingCycleTime) * TwoPi;
		float swing = swingAngle * Mathf.Clamp01(burnElapsedTime / SwingStartTime);
		float swingX = Mathf.Sin(swingPhase) * swing;
		float swingZ = Mathf.Cos(swingPhase * SideSwingCycleRate + randomSeed) * swing * SideSwingRate;
		body.rotation = Quaternion.Euler(swingX, 0.0f, swingZ);

		float openRate = Mathf.SmoothStep(0.0f, 1.0f, burnElapsedTime / parachuteOpenTime);
		float width = Mathf.Lerp(ClosedParachuteWidth, 1.0f, openRate);
		parachute.localScale = new Vector3(width, 1.0f, width);
	}

	/// <summary>
	/// 燃焼：点火してすぐ明るくなり、ちらつきながら燃え続ける
	/// </summary>
	void UpdateBurn()
	{
		float power = Mathf.Lerp(IgnitePower, 1.0f, stateElapsedTime / igniteTime);
		ApplyPower(power * GetFlicker(flickerStrength));

		if (burnTime <= stateElapsedTime)
		{
			ChangeState(FlareState.BurnOut);
			burnParticle.Stop();
		}
	}

	/// <summary>
	/// 燃え尽きる途中：大きくちらつきながら暗くなる
	/// </summary>
	void UpdateBurnOut()
	{
		float rate = Mathf.Clamp01(stateElapsedTime / burnOutTime);
		float flicker = GetFlicker(Mathf.Lerp(flickerStrength, burnOutFlickerStrength, rate));
		ApplyPower((1.0f - rate) * flicker);

		if (1.0f <= rate)
		{
			ChangeState(FlareState.Fall);
			burnAudio.Stop();
			stageLight.EndBurn();
		}
	}

	/// <summary>
	/// 火が消えた後：筒が地面に着いたら着地する
	/// </summary>
	void UpdateFall()
	{
		Vector3 checkPosition = burnPoint.position + Vector3.up * GroundCheckHeight;

		if (Physics.Raycast(checkPosition, Vector3.down, out RaycastHit hit, GroundCheckHeight, LayerMask.GetMask(GroundLayerName), QueryTriggerInteraction.Ignore) == true)
		{
			landHeight = hit.point.y;
			landRotation = body.rotation;
			ChangeState(FlareState.Land);
		}
		else if (burnPoint.position.y <= launchPosition.y - MaxFallDepth)
		{
			Destroy(this.gameObject);
		}
	}

	/// <summary>
	/// 着地：落下傘が風下へ流れながらしぼみ、しばらく地面に残る
	/// </summary>
	void UpdateLand()
	{
		float rate = Mathf.SmoothStep(0.0f, 1.0f, stateElapsedTime / LandTime);
		float height = Mathf.Lerp(1.0f, FlatParachuteHeight, rate);
		float width = Mathf.Lerp(1.0f, FlatParachuteWidth, rate);
		parachute.localScale = new Vector3(width, height, width);
		body.rotation = Quaternion.Slerp(landRotation, Quaternion.identity, rate);

		//しぼんで低くなった分だけ下げて、筒の下がいつも地面に付いているようにする
		Vector3 position = body.position + windVelocity * ((1.0f - rate) * Time.deltaTime);
		position.y = landHeight - burnPoint.localPosition.y * height;
		body.position = position;

		if (LandTime + LieTime <= stateElapsedTime)
		{
			ChangeState(FlareState.Sink);
		}
	}

	/// <summary>
	/// 地面に沈みきったら消す
	/// </summary>
	void UpdateSink()
	{
		body.position += Vector3.down * (SinkSpeed * Time.deltaTime);

		if (SinkTime <= stateElapsedTime)
		{
			Destroy(this.gameObject);
		}
	}

	/// <summary>
	/// ちらつき（1.0 から strength の分だけ暗くなる）
	/// </summary>
	float GetFlicker(float strength)
	{
		return 1.0f - strength * Mathf.PerlinNoise(burnElapsedTime * flickerSpeed, randomSeed);
	}

	/// <summary>
	/// 明るさを、ステージの光・落下傘・光のにじみ・煙・音・レンズフレアに反映する
	/// </summary>
	void ApplyPower(float power)
	{
		stageLight.SetPower(power);
		burnAudio.volume = burnAudioVolume * power;
		lensFlare.intensity = lensFlareIntensity * power;

		propertyBlock.SetFloat(IntensityId, power);
		propertyBlock.SetVector(FlarePositionId, burnPoint.position);
		propertyBlock.SetColor(EmissionColorId, ParachuteEmissionColor * power);

		foreach (Renderer flareRenderer in flareRenderers)
		{
			flareRenderer.SetPropertyBlock(propertyBlock);
		}
	}
}
