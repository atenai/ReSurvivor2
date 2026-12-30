using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// インフィルコード
/// 弾がかすめた方向の、ピザの1切れのような三角形の中だけ画面をぼかす、レンダラー機能
/// </summary>
/// <remarks>
/// Universal Renderer Data（URPAsset_my_Renderer）に追加して使う
/// 1切れごとのぼかしの強さは、BulletGrazeBlur.csがシェーダーへ渡している
/// </remarks>
[DisallowMultipleRendererFeature]
public sealed class BulletGrazeBlurRendererFeature : ScriptableRendererFeature
{
	[Tooltip("シェーダーのセット")]
	[SerializeField] private Shader _shader;
	[Tooltip("レンダーパスのイベント設定（画面のどの段階でぼかすか）")]
	[SerializeField] private RenderPassEvent _renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
	[Tooltip("一番強い時の、ぼかしの長さ（画面の高さに対する割合）")]
	[SerializeField, Range(0.0f, 0.5f)] private float _blurLength = 0.2f;
	[Tooltip("ぼけ始める所（0 = 画面の中心、1 = 画面の上下の縁）")]
	[SerializeField, Range(0.0f, 1.0f)] private float _blurStart = 0.1f;
	[Tooltip("一番ぼける所（0 = 画面の中心、1 = 画面の上下の縁）")]
	[SerializeField, Range(0.0f, 2.0f)] private float _blurEnd = 0.7f;

	/// <summary>
	/// レンダーパス
	/// </summary>
	private BulletGrazeBlurRenderPass _renderPass;

	/// <summary>
	/// シェーダーとレンダーパスの初期化（Unity公式の関数）（絶対必須！）
	/// </summary>
	public override void Create()
	{
		// シェーダーが設定されていない場合はレンダーパスを作成せず終了
		if (_shader == null)
		{
			_renderPass = null;
			return;
		}

		_renderPass = new BulletGrazeBlurRenderPass(_shader, _renderPassEvent, _blurLength, _blurStart, _blurEnd);
	}

	/// <summary>
	/// レンダーパスの追加（Unity公式の関数）（絶対必須！）
	/// </summary>
	/// <param name="renderer"></param>
	/// <param name="renderingData"></param>
	public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
	{
		if (_renderPass == null || renderingData.cameraData.cameraType != CameraType.Game)
		{
			return;
		}

		// 弾がかすめていない間は、何もしない（画面のコピーもしない）
		if (Shader.GetGlobalFloat(BulletGrazeBlur.StrongestPowerId) <= 0.0f)
		{
			return;
		}

		renderer.EnqueuePass(_renderPass);
	}

	/// <summary>
	/// レンダーパスのセットアップ（Unity公式の関数）
	/// </summary>
	/// <param name="renderer"></param>
	/// <param name="renderingData"></param>
	public override void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData)
	{
		_renderPass?.SetRenderTarget(renderer.cameraColorTargetHandle);
	}

	/// <summary>
	/// レンダーパスの破棄（Unity公式の関数）（絶対必須！）
	/// </summary>
	/// <param name="disposing"></param>
	protected override void Dispose(bool disposing)
	{
		_renderPass?.Destroy();
		_renderPass = null;
	}
}
