using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// インフィルコード
/// 発煙筒
/// 地面に置かれた筒の先が赤く燃えて、炎・火花・赤い煙を出し、まわりを赤く照らす。カメラのレンズにも赤い光が映る
/// プレファブを地面の位置に Instantiate するだけで、点火から燃え尽きて消えるまで自動で動く（筒の先は、プレファブの前の向き）
/// ステージに置いて使う時は、RoadFlareAlwaysBurning プレファブを使う（isAlwaysBurning がオンなので、始めから燃えていて、ずっと燃え続ける）
/// </summary>
public class RoadFlare : MonoBehaviour
{
	/// <summary>
	/// 発煙筒の状態
	/// </summary>
	enum FlareState
	{
		/// <summary>点火（大きくちらつきながら明るくなる）</summary>
		Ignite,
		/// <summary>燃えている</summary>
		Burn,
		/// <summary>燃え尽きる途中</summary>
		BurnOut,
		/// <summary>火が消えて、細い煙だけが出ている</summary>
		Smolder,
		/// <summary>地面に沈んで消える</summary>
		Sink,
	}

	[Header("ずっと燃え続ける（ステージに置いて使う時）")]
	[Tooltip("ずっと燃え続けるかどうか（オン = 始めから燃えていて、燃え尽きない。オフ = 点火から消えるまで自動で進む）")]
	[SerializeField] bool isAlwaysBurning = false;
	[Tooltip("ずっと燃え続ける時の、燃えた割合（0 = 点火した時、1 = 燃え尽きた時。紙の筒の短さと、灰の跡の濃さが決まる）")]
	[SerializeField] float alwaysBurningBurnRate = 0.4f;

	[Header("時間")]
	[Tooltip("点火してから、いちばん明るくなるまでの時間（秒）")]
	[SerializeField] float igniteTime = 1.0f;
	[Tooltip("燃えている時間（秒）")]
	[SerializeField] float burnTime = 60.0f;
	[Tooltip("火が弱くなって消えるまでの時間（秒）")]
	[SerializeField] float burnOutTime = 3.0f;
	[Tooltip("火が消えてから、筒が地面に残っている時間（秒）")]
	[SerializeField] float smolderTime = 14.0f;

	[Header("ちらつき")]
	[Tooltip("燃えている時のちらつきの大きさ（0 = ちらつかない、1 = 消えそうになるまで暗くなる）")]
	[SerializeField] float flickerStrength = 0.18f;
	[Tooltip("点火した時と、消える時のちらつきの大きさ（0〜1）")]
	[SerializeField] float unstableFlickerStrength = 0.8f;
	[Tooltip("ちらつきの速さ（大きいほど細かくちらつく）")]
	[SerializeField] float flickerSpeed = 11.0f;

	[Header("筒")]
	[Tooltip("中の紙の筒（燃えるにつれて短くなる。根元が原点）")]
	[SerializeField] Transform tube;
	[Tooltip("燃えている先（炎・光・煙・音はすべてこの子にする）")]
	[SerializeField] Transform burnPoint;
	[Tooltip("燃える前の、紙の筒の長さ（m）")]
	[SerializeField] float tubeLength = 0.13f;
	[Tooltip("燃え尽きた時に残る、紙の筒の長さ（元の長さを 1 とする割合）")]
	[SerializeField] float burntTubeRate = 0.15f;

	[Header("明るさに合わせて変えるもの")]
	[Tooltip("炎と、光のにじみ")]
	[SerializeField] Renderer[] fireRenderers;
	[Tooltip("まわりを赤く照らす灯り（NightLight シェーダーの立方体）")]
	[SerializeField] Renderer lampRenderer;
	[Tooltip("いちばん明るい時に、灯りがまわりを照らす強さ")]
	[SerializeField] float lampStrength = 5.0f;
	[Tooltip("空の明るさがこの値以下なら夜とみなし、灯りを上の強さのまま使う")]
	[SerializeField] float nightSkyBrightness = 0.38f;
	[Tooltip("空の明るさがこの値以上なら昼とみなし、灯りをいちばん弱くする（太陽の光に負けて、赤い光が目立たなくなるため）")]
	[SerializeField] float daySkyBrightness = 0.6f;
	[Tooltip("昼の時の、灯りの強さの倍率（夜を 1 とする）")]
	[SerializeField] float dayLampRate = 0.2f;
	[Tooltip("筒の先の燃えかす（熱で赤く光る）")]
	[SerializeField] Renderer tipRenderer;
	[Tooltip("燃えかすが、いちばん熱い時に光る色")]
	[SerializeField, ColorUsage(false, true)] Color tipColor = new Color(4.0f, 1.0f, 0.8f);
	[Tooltip("赤い煙（炎に近い所ほど明るく光る）")]
	[SerializeField] Renderer[] smokeRenderers;
	[Tooltip("炎が、すぐ近くの煙を照らす光の色（煙の赤い色と掛け合わさって見える）")]
	[SerializeField, ColorUsage(false, true)] Color smokeLightColor = new Color(1.9f, 1.1f, 1.2f);
	[Tooltip("太陽の光が無い所（地下など）で、煙が空の光を受ける強さの倍率（太陽がある所を 1 とする。1 のままだと、煙が黒く見える）")]
	[SerializeField] float noSunSmokeAmbientRate = 9.0f;
	[Tooltip("太陽の強さがこの値以上なら、煙は太陽の光だけで十分に明るいので、上の倍率を使わない")]
	[SerializeField] float enoughSunIntensity = 0.6f;
	[Tooltip("カメラのレンズに映る、赤い光の玉と縦の光の筋")]
	[SerializeField] LensFlareComponentSRP lensFlare;
	[Tooltip("カメラのレンズに付いたほこりが、赤い光を受けて浮かび上がる板（LensDust シェーダーの四角い板）")]
	[SerializeField] Renderer lensDustRenderer;
	[Tooltip("昼の時の、レンズに映る光とほこりの強さの倍率（夜を 1 とする）")]
	[SerializeField] float dayLensFlareRate = 0.7f;
	[Tooltip("地面に残る、白い灰とすすの跡")]
	[SerializeField] Renderer ashRenderer;

	[Header("パーティクル")]
	[Tooltip("点火した瞬間の火花と煙")]
	[SerializeField] ParticleSystem igniteParticle;
	[Tooltip("燃えている間の煙と火花")]
	[SerializeField] ParticleSystem burnParticle;
	[Tooltip("火が消えた後の細い煙")]
	[SerializeField] ParticleSystem smolderParticle;

	[Header("音")]
	[Tooltip("点火の音")]
	[SerializeField] AudioSource igniteAudio;
	[Tooltip("燃えている間の、噴き出す音（ループ）")]
	[SerializeField] AudioSource burnAudio;

	[Tooltip("今の状態")]
	FlareState state = FlareState.Ignite;
	[Tooltip("今の状態になってからの時間（秒）")]
	float stateElapsedTime = 0.0f;
	[Tooltip("今のステージの明るさに合わせた、灯りの強さの倍率（夜 = 1）")]
	float stageLampRate = 1.0f;
	[Tooltip("今のステージの太陽の強さに合わせた、煙が空の光を受ける強さの倍率（太陽がある所 = 1）")]
	float smokeAmbientRate = 1.0f;
	[Tooltip("いちばん明るい時の、燃える音の音量")]
	float burnAudioVolume = 0.0f;
	[Tooltip("いちばん明るい時の、レンズフレアの強さ")]
	float lensFlareIntensity = 0.0f;
	[Tooltip("今のステージの明るさに合わせた、レンズに映る光とほこりの強さの倍率（夜 = 1）")]
	float stageLensFlareRate = 1.0f;
	[Tooltip("発煙筒ごとにちらつき方を変えるための乱数")]
	float randomSeed = 0.0f;
	[Tooltip("マテリアルを複製せずに、この発煙筒だけの値をシェーダーへ渡す入れ物")]
	MaterialPropertyBlock propertyBlock;

	/// <summary>シェーダーの値の番号：炎・光のにじみ・レンズのほこりの強さ</summary>
	static readonly int IntensityId = Shader.PropertyToID("_Intensity");
	/// <summary>シェーダーの値の番号：灯りが照らす強さ</summary>
	static readonly int StrengthId = Shader.PropertyToID("_Strength");
	/// <summary>シェーダーの値の番号：物が自分で光る色</summary>
	static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
	/// <summary>シェーダーの値の番号：煙を照らす炎の位置</summary>
	static readonly int GlowPositionId = Shader.PropertyToID("_GlowPosition");
	/// <summary>シェーダーの値の番号：煙を照らす炎の色</summary>
	static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
	/// <summary>シェーダーの値の番号：煙が空の光を受ける強さ</summary>
	static readonly int AmbientRateId = Shader.PropertyToID("_AmbientRate");
	/// <summary>シェーダーの値の番号：煙が薄くなり始める地面の高さ</summary>
	static readonly int GroundHeightId = Shader.PropertyToID("_GroundHeight");
	/// <summary>シェーダーの値の番号：物の色と濃さ</summary>
	static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

	[Tooltip("乱数の最大値")]
	const float RandomSeedMax = 100.0f;
	[Tooltip("細かいちらつきは、大きなちらつきの何倍の速さか")]
	const float FineFlickerSpeedRate = 2.7f;
	[Tooltip("ちらつきのうち、細かいちらつきの割合")]
	const float FineFlickerRate = 0.35f;
	[Tooltip("燃える時間のうち、この割合が過ぎた時に、灰の跡がいちばん濃くなる")]
	const float AshCompleteRate = 0.4f;
	[Tooltip("火が消えた直後の、燃えかすの明るさ（燃えている時を 1 とする）")]
	const float SmolderTipPower = 0.35f;
	[Tooltip("燃えかすが冷めて黒くなるまでの時間（秒）")]
	const float TipCoolTime = 6.0f;
	[Tooltip("地面に沈む時間（秒）")]
	const float SinkTime = 1.5f;
	[Tooltip("地面に沈む速さ（m/秒）")]
	const float SinkSpeed = 0.05f;
	[Tooltip("ずっと燃え続ける時に、始めに進めておく煙の時間（秒）。ステージに入った時から、煙が上まで立ちのぼっているようにする")]
	const float SmokePrewarmTime = 6.0f;

	void Start()
	{
		propertyBlock = new MaterialPropertyBlock();
		randomSeed = Random.Range(0.0f, RandomSeedMax);
		burnAudioVolume = burnAudio.volume;
		lensFlareIntensity = lensFlare.intensity;

		//空の明るさが夜と昼のどちらに近いかで、灯りとレンズフレアの強さを決める。InverseLerp は、夜の値なら 0、昼の値なら 1 を返す
		float dayRate = Mathf.InverseLerp(nightSkyBrightness, daySkyBrightness, RenderSettings.ambientSkyColor.grayscale);
		stageLampRate = Mathf.Lerp(1.0f, dayLampRate, dayRate);
		stageLensFlareRate = Mathf.Lerp(1.0f, dayLensFlareRate, dayRate);

		//太陽が弱いステージほど、煙が受ける空の光を強くする（地下では太陽の光が 0 なので、煙が黒く見えるのを防ぐ）
		float sunIntensity = RenderSettings.sun == null ? 0.0f : RenderSettings.sun.intensity;
		smokeAmbientRate = Mathf.Lerp(noSunSmokeAmbientRate, 1.0f, Mathf.InverseLerp(0.0f, enoughSunIntensity, sunIntensity));

		if (isAlwaysBurning)
		{
			StartAlwaysBurning();
		}
		else
		{
			StartIgnite();
		}
	}

	/// <summary>
	/// 点火から始める：点火する前の見た目にしてから、火花と音を出す
	/// </summary>
	void StartIgnite()
	{
		ApplyBurnRate(0.0f);
		ApplyPower(0.0f);
		igniteParticle.Play();
		burnParticle.Play();
		igniteAudio.Play();
		burnAudio.Play();
	}

	/// <summary>
	/// 燃えている所から始める：点火の火花と音は出さず、煙がもう立ちのぼっている見た目にする
	/// </summary>
	void StartAlwaysBurning()
	{
		ApplyBurnRate(alwaysBurningBurnRate);
		ChangeState(FlareState.Burn);

		//Simulate は、パーティクルの時間を一気に進める。進めた後は止まっているので、Play で続きを動かす
		burnParticle.Simulate(SmokePrewarmTime);
		burnParticle.Play();
		burnAudio.Play();
	}

	void Update()
	{
		stateElapsedTime += Time.deltaTime;

		switch (state)
		{
			case FlareState.Ignite:
				UpdateIgnite();
				break;
			case FlareState.Burn:
				UpdateBurn();
				break;
			case FlareState.BurnOut:
				UpdateBurnOut();
				break;
			case FlareState.Smolder:
				UpdateSmolder();
				break;
			case FlareState.Sink:
				UpdateSink();
				break;
		}
	}

	/// <summary>
	/// 状態を切り替えて、その状態の時間を 0 から数え直す
	/// </summary>
	/// <param name="nextState">次の状態</param>
	void ChangeState(FlareState nextState)
	{
		state = nextState;
		stateElapsedTime = 0.0f;
	}

	/// <summary>
	/// 点火：大きくちらつきながら明るくなり、だんだん落ち着く
	/// </summary>
	void UpdateIgnite()
	{
		//0（点火した瞬間）→ 1（いちばん明るい）。Clamp01 は、値を 0〜1 の間に収める
		float rate = Mathf.Clamp01(stateElapsedTime / igniteTime);
		float flicker = GetFlicker(Mathf.Lerp(unstableFlickerStrength, flickerStrength, rate));
		ApplyPower(rate * flicker);

		if (1.0f <= rate)
		{
			ChangeState(FlareState.Burn);
		}
	}

	/// <summary>
	/// 燃焼：ちらつきながら燃え続け、筒が少しずつ短くなる
	/// </summary>
	void UpdateBurn()
	{
		//ずっと燃え続ける時は、ちらつくだけ。筒は短くならず、燃え尽きる状態へも進まない
		if (isAlwaysBurning)
		{
			ApplyPower(GetFlicker(flickerStrength));
			return;
		}

		ApplyBurnRate(Mathf.Clamp01(stateElapsedTime / burnTime));
		ApplyPower(GetFlicker(flickerStrength));

		if (burnTime <= stateElapsedTime)
		{
			ChangeState(FlareState.BurnOut);
			burnParticle.Stop();
		}
	}

	/// <summary>
	/// 燃え尽きる途中：だんだん大きくちらつきながら暗くなり、最後に細い煙へ替わる
	/// </summary>
	void UpdateBurnOut()
	{
		float rate = Mathf.Clamp01(stateElapsedTime / burnOutTime);
		float flicker = GetFlicker(Mathf.Lerp(flickerStrength, unstableFlickerStrength, rate));
		ApplyPower((1.0f - rate) * flicker);

		if (1.0f <= rate)
		{
			ChangeState(FlareState.Smolder);
			burnAudio.Stop();
			smolderParticle.Play();
		}
	}

	/// <summary>
	/// 火が消えた後：赤く残った燃えかすが、ゆっくり冷めて黒くなる
	/// </summary>
	void UpdateSmolder()
	{
		float coolRate = Mathf.Clamp01(stateElapsedTime / TipCoolTime);
		ApplyTipPower(SmolderTipPower * (1.0f - coolRate));

		if (smolderTime <= stateElapsedTime)
		{
			ChangeState(FlareState.Sink);
		}
	}

	/// <summary>
	/// 地面にゆっくり沈み、見えなくなったら消す
	/// </summary>
	void UpdateSink()
	{
		transform.position += Vector3.down * (SinkSpeed * Time.deltaTime);
		ApplyAshPower(1.0f - Mathf.Clamp01(stateElapsedTime / SinkTime));

		if (SinkTime <= stateElapsedTime)
		{
			Destroy(this.gameObject);
		}
	}

	/// <summary>
	/// 明るさのちらつきを求める
	/// </summary>
	/// <param name="strength">ちらつきの大きさ（0 = ちらつかない、1 = 真っ暗になる時もある）</param>
	/// <returns>明るさにかける倍率（1 - strength 〜 1）</returns>
	float GetFlicker(float strength)
	{
		//PerlinNoise は、なめらかに変わる 0〜1 の乱数を返す。遅い揺れと細かい揺れを混ぜて、炎らしくする
		float slowNoise = Mathf.PerlinNoise(Time.time * flickerSpeed, randomSeed);
		float fineNoise = Mathf.PerlinNoise(randomSeed, Time.time * flickerSpeed * FineFlickerSpeedRate);
		float noise = Mathf.Clamp01(Mathf.Lerp(slowNoise, fineNoise, FineFlickerRate));
		return 1.0f - strength * noise;
	}

	/// <summary>
	/// 燃えた割合に合わせて、紙の筒を短くし、燃える先を根元へ動かし、灰の跡を濃くする
	/// </summary>
	/// <param name="burnRate">燃えた割合（0 = 点火した時、1 = 燃え尽きた時）</param>
	void ApplyBurnRate(float burnRate)
	{
		//筒は長さ方向（Z）だけを縮める。太さは変えない
		float tubeRate = Mathf.Lerp(1.0f, burntTubeRate, burnRate);
		tube.localScale = new Vector3(1.0f, 1.0f, tubeRate);

		Vector3 burnPosition = tube.localPosition;
		burnPosition.z += tubeLength * tubeRate;
		burnPoint.localPosition = burnPosition;

		ApplyAshPower(Mathf.Clamp01(burnRate / AshCompleteRate));
	}

	/// <summary>
	/// 炎の強さを、見た目・まわりの灯り・煙・レンズに映る光・音の全部に伝える
	/// </summary>
	/// <param name="power">炎の強さ（0 = 消えている、1 = いちばん強い）</param>
	void ApplyPower(float power)
	{
		//炎と光のにじみ
		propertyBlock.Clear();
		propertyBlock.SetFloat(IntensityId, power);

		foreach (Renderer fireRenderer in fireRenderers)
		{
			fireRenderer.SetPropertyBlock(propertyBlock);
		}

		//まわりの地面や壁を赤く照らす灯り。消えている時は描かない
		propertyBlock.Clear();
		propertyBlock.SetFloat(StrengthId, lampStrength * stageLampRate * power);
		lampRenderer.SetPropertyBlock(propertyBlock);
		lampRenderer.enabled = 0.0f < power;

		//煙は、炎に近い所ほど明るく光る
		propertyBlock.Clear();
		propertyBlock.SetVector(GlowPositionId, burnPoint.position);
		propertyBlock.SetColor(GlowColorId, smokeLightColor * power);
		propertyBlock.SetFloat(AmbientRateId, smokeAmbientRate);
		propertyBlock.SetFloat(GroundHeightId, transform.position.y);

		foreach (Renderer smokeRenderer in smokeRenderers)
		{
			smokeRenderer.SetPropertyBlock(propertyBlock);
		}

		//カメラのレンズに映る光の玉と、光を受けて浮かび上がるほこり。昼は少し弱くする
		float lensPower = stageLensFlareRate * power;
		lensFlare.intensity = lensFlareIntensity * lensPower;
		propertyBlock.Clear();
		propertyBlock.SetFloat(IntensityId, lensPower);
		lensDustRenderer.SetPropertyBlock(propertyBlock);

		ApplyTipPower(power);
		burnAudio.volume = burnAudioVolume * power;
	}

	/// <summary>
	/// 筒の先の燃えかすを光らせる
	/// </summary>
	/// <param name="power">光の強さ（0 = 冷えて黒い、1 = いちばん熱い）</param>
	void ApplyTipPower(float power)
	{
		propertyBlock.Clear();
		propertyBlock.SetColor(EmissionColorId, tipColor * power);
		tipRenderer.SetPropertyBlock(propertyBlock);
	}

	/// <summary>
	/// 地面の灰とすすの跡の濃さを変える
	/// </summary>
	/// <param name="power">濃さ（0 = 見えない、1 = いちばん濃い）</param>
	void ApplyAshPower(float power)
	{
		propertyBlock.Clear();
		propertyBlock.SetColor(BaseColorId, new Color(1.0f, 1.0f, 1.0f, power));
		ashRenderer.SetPropertyBlock(propertyBlock);
	}
}
