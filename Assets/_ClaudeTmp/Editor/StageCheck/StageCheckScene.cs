using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// ステージ点検（浮いている物・裏から透ける所・地面の穴・通路へのはみ出し）で共通に使う情報。
/// 調べる部品、地形、プレイヤーが歩ける範囲、結果の保存先をまとめて持つ。
/// シーンは書き換えない（点検の間だけ変えた物は、Dispose で必ず元に戻す）。
/// </summary>
public class StageCheckScene : IDisposable
{
	/// <summary>
	/// 置いた物 1 個（プレハブなら丸ごと 1 個、プレハブでなければメッシュ 1 個）
	/// </summary>
	public class Unit
	{
		public Transform Root;
		public string Name;
		[Tooltip("部品の種類（元のプレハブの名前。プレハブでなければ自分の名前）")]
		public string Type;
		[Tooltip("当たり判定がトリガーだけの物（拾うアイテムなど。高さ 0.5 m に浮かせて置く決まりなので、浮きやはみ出しは調べない）")]
		public bool IsTriggerOnly;
		[Tooltip("LOD0（いちばん細かい見た目）のメッシュだけ")]
		public readonly List<MeshRenderer> Renderers = new List<MeshRenderer>();
	}

	[Tooltip("この描画順より後ろのマテリアルは、切り抜きや半透明の物（葉・網・ガラスなど）として扱う")]
	const int AlphaTestRenderQueue = 2450;
	[Tooltip("面の向きの設定（Cull）を持つマテリアルの変数名")]
	const string CullPropertyName = "_Cull";
	[Tooltip("シェーダーのファイルの拡張子（中身を読んで、面の向きの設定を調べられるもの）")]
	const string ShaderFileExtension = ".shader";
	[Tooltip("ふつうに描くパスの印（URP の前向きのパス）")]
	static readonly Regex ForwardPassTag = new Regex("\"LightMode\"\\s*=\\s*\"UniversalForward\"");
	[Tooltip("パスの始まり")]
	static readonly Regex PassStart = new Regex("\\bPass\\b");
	[Tooltip("シェーダーのプログラムの始まり（ここより前にパスの設定が書いてある）")]
	static readonly Regex ProgramStart = new Regex("\\b(HLSLPROGRAM|CGPROGRAM)\\b");
	[Tooltip("面の向きの設定（Cull Off / Back / Front / [変数名]）")]
	static readonly Regex CullStatement = new Regex("\\bCull\\s+(\\w+|\\[\\w+\\])");
	[Tooltip("両面を描く設定の値")]
	const string CullOffWord = "Off";
	[Tooltip("CullStatement の中で、設定の値（Off / Back など）が入る組の番号")]
	const int CullValueGroup = 1;
	[Tooltip("シェーダーごとの「両面を描くか」の調べた結果")]
	static readonly Dictionary<Shader, bool> twoSidedShaders = new Dictionary<Shader, bool>();
	[Tooltip("UI のレイヤー名（点検では調べない）")]
	const string UILayerName = "UI";
	[Tooltip("キャラクターのレイヤー名（動く物なので点検では調べない）")]
	public static readonly string[] CharacterLayerNames = { "Player", "Enemy", "FlyingEnemy", "GroundEnemy" };
	[Tooltip("地形の上面を探すレイを撃ち始める高さ（m）")]
	const float TerrainRayStartY = 1000f;
	[Tooltip("地形の上面を探すレイの長さ（m）")]
	const float TerrainRayLength = 2000f;
	[Tooltip("部品の名前に入れる、親の階層の数")]
	const int NameParentDepth = 2;
	[Tooltip("いちばん外側のプレハブにこれより多くメッシュがあれば、ステージ全体などの大きなまとまりとみなし、内側のプレハブを 1 個として数える")]
	const int MaxUnitRenderers = 64;
	[Tooltip("結果を保存するフォルダ（プロジェクトの Logs の下。git には入らない）")]
	const string ReportFolderName = "StageCheck";
	[Tooltip("JPG で保存する時の画質")]
	const int JpgQuality = 85;
	[Tooltip("座標を文字にする時の書式")]
	public const string PositionFormat = "F2";

	public readonly Scene Scene;
	public readonly List<Unit> Units = new List<Unit>();
	public readonly List<Terrain> Terrains = new List<Terrain>();
	public readonly StageCheckWalkable Walkable;
	public readonly string ReportFolder;

	readonly List<TerrainCollider> terrainColliders = new List<TerrainCollider>();
	[Tooltip("点検を始める前の、地形ごとの drawInstanced（点検の途中で false になることがあるので、最初に覚えて最後に戻す）")]
	readonly Dictionary<Terrain, bool> originalDrawInstanced = new Dictionary<Terrain, bool>();
	readonly List<Renderer> hiddenRenderers = new List<Renderer>();
	readonly List<Canvas> hiddenCanvases = new List<Canvas>();

	public StageCheckScene(Scene scene)
	{
		Scene = scene;
		// シェーダーのファイルは点検の合間に直されることがあるので、毎回読み直す
		twoSidedShaders.Clear();
		// 歩ける範囲は、ほかの物を何も変えないうちに調べる
		Walkable = new StageCheckWalkable();
		foreach (Terrain terrain in UnityEngine.Object.FindObjectsOfType<Terrain>())
		{
			if (terrain.gameObject.scene != scene)
			{
				continue;
			}
			Terrains.Add(terrain);
			originalDrawInstanced.Add(terrain, terrain.drawInstanced);
			TerrainCollider collider = terrain.GetComponent<TerrainCollider>();
			if (collider != null && collider.enabled)
			{
				terrainColliders.Add(collider);
			}
		}
		CollectUnits();
		HideNonStageObjects();
		string time = DateTime.Now.ToString("yyyyMMdd_HHmmss");
		ReportFolder = Path.Combine(Directory.GetCurrentDirectory(), "Logs", ReportFolderName, scene.name + "_" + time);
		Directory.CreateDirectory(ReportFolder);
	}

	/// <summary>
	/// 点検を始める前の、地形の drawInstanced（地形を一度に描く設定）
	/// </summary>
	public bool OriginalDrawInstanced(Terrain terrain)
	{
		return originalDrawInstanced.TryGetValue(terrain, out bool value) ? value : terrain.drawInstanced;
	}

	public void Dispose()
	{
		foreach (KeyValuePair<Terrain, bool> pair in originalDrawInstanced)
		{
			if (pair.Key != null)
			{
				pair.Key.drawInstanced = pair.Value;
			}
		}
		foreach (Renderer renderer in hiddenRenderers)
		{
			if (renderer != null)
			{
				renderer.enabled = true;
			}
		}
		hiddenRenderers.Clear();
		foreach (Canvas canvas in hiddenCanvases)
		{
			if (canvas != null)
			{
				canvas.enabled = true;
			}
		}
		hiddenCanvases.Clear();
	}

	/// <summary>
	/// マテリアルが全部不透明か（葉・網・ガラスのような、切り抜きや半透明の物でないか）
	/// </summary>
	public static bool IsOpaque(Renderer renderer)
	{
		foreach (Material material in renderer.sharedMaterials)
		{
			if (material == null || AlphaTestRenderQueue <= material.renderQueue)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// 表の面も裏の面も描くマテリアルか（裏から見ても土などが見えるので、透けない）。
	/// マテリアルに Cull の変数があればその値で、なければシェーダーのファイルに書いてある Cull の設定で決める。
	/// </summary>
	/// <summary>
	/// 不透明なマテリアルか（切り抜き・半透明でない）
	/// </summary>
	public static bool IsOpaqueMaterial(Material material)
	{
		return material != null && material.renderQueue < AlphaTestRenderQueue;
	}

	/// <summary>
	/// 不透明なマテリアルが 1 つでもあるか（ガラスの窓がある建物など、混ざった部品）
	/// </summary>
	public static bool HasOpaqueMaterial(Renderer renderer)
	{
		foreach (Material material in renderer.sharedMaterials)
		{
			if (IsOpaqueMaterial(material))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// このマテリアル 1 つが両面を描くか
	/// </summary>
	public static bool IsTwoSidedMaterial(Material material)
	{
		if (material == null)
		{
			return false;
		}
		if (material.HasProperty(CullPropertyName))
		{
			return material.GetFloat(CullPropertyName) == (float)CullMode.Off;
		}
		return ShaderCullsNothing(material.shader);
	}

	public static bool IsTwoSided(Renderer renderer)
	{
		foreach (Material material in renderer.sharedMaterials)
		{
			if (material == null)
			{
				continue;
			}
			if (material.HasProperty(CullPropertyName))
			{
				if (material.GetFloat(CullPropertyName) == (float)CullMode.Off)
				{
					return true;
				}
				continue;
			}
			if (ShaderCullsNothing(material.shader))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// シェーダーのふつうに描くパス（UniversalForward）が「Cull Off」（両面を描く）か。ファイルを読んで調べる
	/// </summary>
	static bool ShaderCullsNothing(Shader shader)
	{
		if (twoSidedShaders.TryGetValue(shader, out bool cached))
		{
			return cached;
		}
		bool twoSided = false;
		string path = AssetDatabase.GetAssetPath(shader);
		if (path.EndsWith(ShaderFileExtension) && File.Exists(path))
		{
			string source = File.ReadAllText(path);
			Match tag = ForwardPassTag.Match(source);
			if (tag.Success)
			{
				// パスの始まり（タグより前の、いちばん近い Pass）から、プログラムの始まりまでに書いてある Cull を探す
				int passStart = 0;
				foreach (Match pass in PassStart.Matches(source))
				{
					if (pass.Index < tag.Index)
					{
						passStart = pass.Index;
					}
				}
				Match program = ProgramStart.Match(source, tag.Index);
				int passEnd = program.Success ? program.Index : source.Length;
				Match cull = CullStatement.Match(source.Substring(passStart, passEnd - passStart));
				twoSided = cull.Success && cull.Groups[CullValueGroup].Value == CullOffWord;
			}
		}
		twoSidedShaders.Add(shader, twoSided);
		return twoSided;
	}

	/// <summary>
	/// (x, z) の真上から見た地形の上面の高さ。地形の穴（Terrain Holes）は通り抜ける。
	/// </summary>
	public bool TerrainTop(float x, float z, out float y)
	{
		bool found = false;
		y = 0f;
		Ray ray = new Ray(new Vector3(x, TerrainRayStartY, z), Vector3.down);
		foreach (TerrainCollider collider in terrainColliders)
		{
			// TerrainCollider.Raycast：その地形だけにレイを当てる（ほかのコライダーは無視する）
			if (collider.Raycast(ray, out RaycastHit hit, TerrainRayLength))
			{
				if (!found || y < hit.point.y)
				{
					y = hit.point.y;
					found = true;
				}
			}
		}
		return found;
	}

	/// <summary>
	/// 部品の LOD0 の頂点を、ワールド座標でまとめて取り出す
	/// </summary>
	public static List<Vector3> WorldVertices(Unit unit)
	{
		List<Vector3> vertices = new List<Vector3>();
		foreach (MeshRenderer renderer in unit.Renderers)
		{
			MeshFilter filter = renderer.GetComponent<MeshFilter>();
			Matrix4x4 matrix = filter.transform.localToWorldMatrix;
			foreach (Vector3 vertex in filter.sharedMesh.vertices)
			{
				vertices.Add(matrix.MultiplyPoint3x4(vertex));
			}
		}
		return vertices;
	}

	/// <summary>
	/// 部品全体を囲む箱
	/// </summary>
	public static Bounds UnitBounds(Unit unit)
	{
		Bounds bounds = unit.Renderers[0].bounds;
		foreach (MeshRenderer renderer in unit.Renderers)
		{
			bounds.Encapsulate(renderer.bounds);
		}
		return bounds;
	}

	public void SaveJpg(string fileName, Texture2D texture)
	{
		File.WriteAllBytes(Path.Combine(ReportFolder, fileName), texture.EncodeToJPG(JpgQuality));
	}

	public void SavePng(string fileName, Texture2D texture)
	{
		File.WriteAllBytes(Path.Combine(ReportFolder, fileName), texture.EncodeToPNG());
	}

	public void SaveText(string fileName, string text)
	{
		File.WriteAllText(Path.Combine(ReportFolder, fileName), text, new UTF8Encoding(true));
	}

	/// <summary>
	/// 調べる部品を集める。
	/// キャラクター・カメラ・UI・デバッグ用の印（MeshOff）・アニメーションで動く物は外す。LOD は LOD0 だけ使う。
	/// </summary>
	void CollectUnits()
	{
		HashSet<int> skipLayers = new HashSet<int>();
		skipLayers.Add(LayerMask.NameToLayer(UILayerName));
		foreach (string name in CharacterLayerNames)
		{
			skipLayers.Add(LayerMask.NameToLayer(name));
		}
		Dictionary<Transform, Unit> unitOfRoot = new Dictionary<Transform, Unit>();
		Dictionary<GameObject, int> rendererCount = new Dictionary<GameObject, int>();
		foreach (MeshRenderer renderer in UnityEngine.Object.FindObjectsOfType<MeshRenderer>())
		{
			if (!renderer.enabled || renderer.gameObject.scene != Scene)
			{
				continue;
			}
			MeshFilter filter = renderer.GetComponent<MeshFilter>();
			if (filter == null || filter.sharedMesh == null)
			{
				continue;
			}
			if (IsOnSkippedLayer(renderer.transform, skipLayers))
			{
				continue;
			}
			if (renderer.GetComponentInParent<Animator>() != null || renderer.GetComponentInParent<MeshOff>() != null || renderer.GetComponentInParent<Camera>() != null)
			{
				continue;
			}
			if (!IsLod0(renderer))
			{
				continue;
			}
			Transform root = UnitRoot(renderer, rendererCount);
			if (!unitOfRoot.TryGetValue(root, out Unit unit))
			{
				unit = new Unit();
				unit.Root = root;
				unit.Name = NameOf(root);
				// GetCorrespondingObjectFromSource：シーンに置いたプレハブの、元のプレハブ
				GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(root.gameObject);
				unit.Type = source != null ? source.name : root.name;
				unit.IsTriggerOnly = IsTriggerOnly(root);
				unitOfRoot.Add(root, unit);
				Units.Add(unit);
			}
			unit.Renderers.Add(renderer);
		}
	}

	/// <summary>
	/// 置いた物 1 個の根元。
	/// ふつうはいちばん外側のプレハブ（シーンに置いたプレハブ）。それが大きすぎる時はいちばん内側のプレハブ。プレハブでなければメッシュ自身。
	/// </summary>
	static Transform UnitRoot(Renderer renderer, Dictionary<GameObject, int> rendererCount)
	{
		// GetOutermostPrefabInstanceRoot / GetNearestPrefabInstanceRoot：その物を含む、いちばん外側 / 内側のプレハブの根元（プレハブでなければ null）
		GameObject outermost = PrefabUtility.GetOutermostPrefabInstanceRoot(renderer.gameObject);
		if (outermost != null)
		{
			if (!rendererCount.TryGetValue(outermost, out int count))
			{
				count = outermost.GetComponentsInChildren<MeshRenderer>().Length;
				rendererCount.Add(outermost, count);
			}
			if (count <= MaxUnitRenderers)
			{
				return outermost.transform;
			}
		}
		GameObject nearest = PrefabUtility.GetNearestPrefabInstanceRoot(renderer.gameObject);
		if (nearest != null && nearest != outermost)
		{
			return nearest.transform;
		}
		return renderer.transform;
	}

	/// <summary>
	/// 当たり判定があり、それが全部トリガー（触れたら反応するだけで、ぶつからない）か
	/// </summary>
	static bool IsTriggerOnly(Transform root)
	{
		Collider[] colliders = root.GetComponentsInChildren<Collider>();
		if (colliders.Length == 0)
		{
			return false;
		}
		foreach (Collider collider in colliders)
		{
			if (!collider.isTrigger)
			{
				return false;
			}
		}
		return true;
	}

	static bool IsOnSkippedLayer(Transform transform, HashSet<int> skipLayers)
	{
		for (Transform t = transform; t != null; t = t.parent)
		{
			if (skipLayers.Contains(t.gameObject.layer))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// LOD0 のメッシュか（LODGroup に入っていない物も含む）
	/// </summary>
	static bool IsLod0(Renderer renderer)
	{
		LODGroup group = renderer.GetComponentInParent<LODGroup>();
		if (group == null)
		{
			return true;
		}
		LOD[] lods = group.GetLODs();
		for (int i = 0; i < lods.Length; i++)
		{
			if (0 <= Array.IndexOf(lods[i].renderers, renderer))
			{
				return i == 0;
			}
		}
		return true;
	}

	/// <summary>
	/// 報告に書く名前（親の名前 / 自分の名前 @ 位置）
	/// </summary>
	static string NameOf(Transform root)
	{
		string name = root.name;
		Transform parent = root.parent;
		for (int i = 0; i < NameParentDepth && parent != null; i++)
		{
			name = parent.name + "/" + name;
			parent = parent.parent;
		}
		return name + " @" + root.position.ToString(PositionFormat);
	}

	/// <summary>
	/// 点検の画像に写さない物を、点検の間だけ隠す。
	/// エディタでだけ見えるデバッグ用の印（巡回地点やリスポーン地点の箱など）、キャラクター、UI（敵の体力バーなど）
	/// </summary>
	void HideNonStageObjects()
	{
		List<Renderer> renderers = new List<Renderer>();
		foreach (MeshOff marker in UnityEngine.Object.FindObjectsOfType<MeshOff>())
		{
			renderers.AddRange(marker.GetComponentsInChildren<Renderer>());
		}
		HashSet<int> characterLayers = new HashSet<int>();
		foreach (string name in CharacterLayerNames)
		{
			characterLayers.Add(LayerMask.NameToLayer(name));
		}
		foreach (Renderer renderer in UnityEngine.Object.FindObjectsOfType<Renderer>())
		{
			if (IsOnSkippedLayer(renderer.transform, characterLayers))
			{
				renderers.Add(renderer);
			}
		}
		foreach (Renderer renderer in renderers)
		{
			if (renderer.enabled)
			{
				renderer.enabled = false;
				hiddenRenderers.Add(renderer);
			}
		}
		foreach (Canvas canvas in UnityEngine.Object.FindObjectsOfType<Canvas>())
		{
			if (canvas.enabled)
			{
				canvas.enabled = false;
				hiddenCanvases.Add(canvas);
			}
		}
	}
}
