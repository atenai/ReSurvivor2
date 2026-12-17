using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 点検用の一時カメラ。画像に描いて、画素を読み出す。Dispose で消える。
/// ・調べる用（forCheck = true）：後処理・影・アンチエイリアスなし。色を数値として正確に読むため
/// ・見る用（forCheck = false）：ゲームと同じ見た目（後処理あり）
/// </summary>
public class StageCheckCamera : IDisposable
{
	[Tooltip("一時カメラのオブジェクト名")]
	const string CameraName = "__StageCheckCamera";
	[Tooltip("深度バッファのビット数")]
	const int DepthBits = 24;
	[Tooltip("見る用のカメラの、いちばん遠くに見える距離（m）")]
	const float ViewFarClip = 1200f;
	[Tooltip("見る用のカメラの、いちばん近くに見える距離（m）")]
	const float ViewNearClip = 0.05f;
	[Tooltip("描く絵のアンチエイリアス（MSAA）のサンプル数（1 = なし。色を数値として読むため）")]
	const int NoMultiSampling = 1;
	[Tooltip("印の大きさ（中心からの画素数）")]
	const int MarkRadius = 1;
	[Tooltip("問題の場所に付ける印の色（赤紫）")]
	public static readonly Color32 MarkColor = new Color32(255, 0, 255, 255);

	public readonly Camera Camera;
	public readonly int Width;
	public readonly int Height;
	public readonly Texture2D Texture;
	readonly RenderTexture target;

	public StageCheckCamera(int width, int height, bool forCheck)
	{
		Width = width;
		Height = height;
		GameObject cameraObject = new GameObject(CameraName);
		cameraObject.hideFlags = HideFlags.HideAndDontSave;
		Camera = cameraObject.AddComponent<Camera>();
		// GetUniversalAdditionalCameraData：URP 用のカメラ設定（後処理・アンチエイリアスなど）
		UniversalAdditionalCameraData data = Camera.GetUniversalAdditionalCameraData();
		Camera.enabled = false;
		if (forCheck)
		{
			data.renderPostProcessing = false;
			data.antialiasing = AntialiasingMode.None;
			data.renderShadows = false;
			Camera.clearFlags = CameraClearFlags.SolidColor;
			Camera.backgroundColor = Color.black;
			Camera.allowHDR = false;
			Camera.allowMSAA = false;
			// Linear：色を変換せずにそのまま書き込む（色に入れた数値がずれないように）
			target = new RenderTexture(width, height, DepthBits, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
			Texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
		}
		else
		{
			data.renderPostProcessing = true;
			data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
			Camera.clearFlags = CameraClearFlags.Skybox;
			Camera.nearClipPlane = ViewNearClip;
			Camera.farClipPlane = ViewFarClip;
			target = new RenderTexture(width, height, DepthBits, RenderTextureFormat.ARGB32);
			Texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
		}
		target.antiAliasing = NoMultiSampling;
		target.Create();
		Camera.targetTexture = target;
	}

	/// <summary>
	/// 今のカメラの位置で描いて、画素を返す（Texture にも入る）
	/// </summary>
	public Color32[] Render()
	{
		Camera.Render();
		RenderTexture previous = RenderTexture.active;
		RenderTexture.active = target;
		Texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
		Texture.Apply();
		RenderTexture.active = previous;
		return Texture.GetPixels32();
	}

	/// <summary>
	/// position から target を見て描く
	/// </summary>
	public Color32[] RenderLookAt(Vector3 position, Vector3 lookAt)
	{
		Camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position, Vector3.up));
		return Render();
	}

	/// <summary>
	/// 描いた絵（Texture）の、ワールドの点が写る所に印を付ける（物の陰になって見えない点にも付く）
	/// </summary>
	public void MarkPoints(IEnumerable<Vector3> points, Color32 color)
	{
		Color32[] pixels = Texture.GetPixels32();
		foreach (Vector3 point in points)
		{
			// WorldToScreenPoint：ワールドの点が、絵のどの画素に写るか（z はカメラからの奥行き）
			Vector3 screen = Camera.WorldToScreenPoint(point);
			if (screen.z <= 0f)
			{
				continue;
			}
			int cx = Mathf.RoundToInt(screen.x);
			int cy = Mathf.RoundToInt(screen.y);
			for (int y = cy - MarkRadius; y <= cy + MarkRadius; y++)
			{
				for (int x = cx - MarkRadius; x <= cx + MarkRadius; x++)
				{
					if (0 <= x && x < Width && 0 <= y && y < Height)
					{
						pixels[y * Width + x] = color;
					}
				}
			}
		}
		Texture.SetPixels32(pixels);
		Texture.Apply();
	}

	public void Dispose()
	{
		Camera.targetTexture = null;
		target.Release();
		UnityEngine.Object.DestroyImmediate(target);
		UnityEngine.Object.DestroyImmediate(Texture);
		UnityEngine.Object.DestroyImmediate(Camera.gameObject);
	}
}
