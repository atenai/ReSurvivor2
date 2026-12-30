using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// インフィルコード
/// 弾がかすめた方向の、ピザの1切れのような三角形の中だけ画面をぼかす、レンダーパス
/// </summary>
public sealed class BulletGrazeBlurRenderPass : ScriptableRenderPass
{
	private const string PASS_NAME = nameof(BulletGrazeBlurRenderPass);

	/// <summary>BulletGrazeBlur.shaderの、長くぼかすパスの番号</summary>
	private const int LONG_BLUR_PASS = 0;
	/// <summary>BulletGrazeBlur.shaderの、短くぼかして縞を消すパスの番号</summary>
	private const int SHORT_BLUR_PASS = 1;
	/// <summary>BulletGrazeBlur.shaderの、元の画面に重ねるパスの番号</summary>
	private const int OVERLAY_PASS = 2;
	/// <summary>ぼかす画面を、元の画面の何分の1の大きさにするか</summary>
	private const int DOWN_SCALE = 2;
	/// <summary>ぼかす画面の、一番小さい大きさ</summary>
	private const int MIN_SIZE = 1;

	private static readonly int BlurLengthId = Shader.PropertyToID("_BulletGrazeBlurLength");
	private static readonly int BlurStartId = Shader.PropertyToID("_BulletGrazeBlurStart");
	private static readonly int BlurEndId = Shader.PropertyToID("_BulletGrazeBlurEnd");

	private readonly Material _material;

	private RTHandle _cameraColorTarget;
	private RTHandle _longBlurTexture;
	private RTHandle _shortBlurTexture;

	/// <summary>
	/// コンストラクタ
	/// </summary>
	/// <param name="shader">BulletGrazeBlur.shader</param>
	/// <param name="passEvent">画面のどの段階でぼかすか</param>
	/// <param name="blurLength">一番強い時の、ぼかしの長さ（画面の高さに対する割合）</param>
	/// <param name="blurStart">ぼけ始める所（0 = 画面の中心、1 = 画面の上下の縁）</param>
	/// <param name="blurEnd">一番ぼける所（0 = 画面の中心、1 = 画面の上下の縁）</param>
	public BulletGrazeBlurRenderPass(Shader shader, RenderPassEvent passEvent, float blurLength, float blurStart, float blurEnd)
	{
		_material = CoreUtils.CreateEngineMaterial(shader);
		_material.SetFloat(BlurLengthId, blurLength);
		_material.SetFloat(BlurStartId, blurStart);
		_material.SetFloat(BlurEndId, blurEnd);
		renderPassEvent = passEvent;
	}

	public void SetRenderTarget(RTHandle colorHandle)
	{
		_cameraColorTarget = colorHandle;
	}

	/// <summary>
	/// カメラセットアップ時の処理（Unity公式の関数）
	/// </summary>
	/// <param name="cmd"></param>
	/// <param name="renderingData"></param>
	public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
	{
		RenderTextureDescriptor desc = renderingData.cameraData.cameraTargetDescriptor;
		desc.depthBufferBits = 0;
		desc.msaaSamples = 1;
		desc.width = Mathf.Max(MIN_SIZE, desc.width / DOWN_SCALE);
		desc.height = Mathf.Max(MIN_SIZE, desc.height / DOWN_SCALE);
		RenderingUtils.ReAllocateIfNeeded(ref _longBlurTexture, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_BulletGrazeLongBlurTexture");
		RenderingUtils.ReAllocateIfNeeded(ref _shortBlurTexture, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_BulletGrazeShortBlurTexture");
		ConfigureTarget(_cameraColorTarget);
	}

	/// <summary>
	/// レンダーパスの実行（Unity公式の関数）（絶対必須！）
	/// </summary>
	/// <param name="context"></param>
	/// <param name="renderingData"></param>
	public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
	{
		CommandBuffer cmd = CommandBufferPool.Get(PASS_NAME);

		// ① カメラカラー → 半分の大きさの画面（長くぼかす）
		Blitter.BlitCameraTexture(cmd, _cameraColorTarget, _longBlurTexture, _material, LONG_BLUR_PASS);

		// ② もう一度、短くぼかす（縞を消す）
		Blitter.BlitCameraTexture(cmd, _longBlurTexture, _shortBlurTexture, _material, SHORT_BLUR_PASS);

		// ③ ぼけた画面を、ぼける所だけカメラカラーに重ねる
		Blitter.BlitCameraTexture(cmd, _shortBlurTexture, _cameraColorTarget, _material, OVERLAY_PASS);

		context.ExecuteCommandBuffer(cmd);
		CommandBufferPool.Release(cmd);
	}

	/// <summary>
	/// リソースの解放
	/// </summary>
	public void Destroy()
	{
		_longBlurTexture?.Release();
		_longBlurTexture = null;
		_shortBlurTexture?.Release();
		_shortBlurTexture = null;
		CoreUtils.Destroy(_material);
	}
}
