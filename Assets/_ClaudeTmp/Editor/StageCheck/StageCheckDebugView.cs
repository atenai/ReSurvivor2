using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 点検用の描き方に切り替える。使い終わったら Dispose で必ず元に戻す。
/// ・部品のメッシュ → 点検用シェーダー（距離や部品の番号を色にする）
/// ・それ以外（キャラクター・エフェクト・デバッグ用の印など）→ 描かない
/// ・地形 → 点検用シェーダー（地形の穴の部分は描かない）か、描かない
/// 部品の番号は色で表す（赤 = 番号 % 256、緑 = 番号 / 256、青 = 200）。0 は「何もない」。
/// </summary>
public class StageCheckDebugView : IDisposable
{
	/// <summary>
	/// 点検用シェーダーの描き方（シェーダーの _Mode の値と同じ番号）
	/// </summary>
	public enum Mode
	{
		/// <summary>カメラからの距離を色にする（青 = 表の面 60 / 裏の面 200）</summary>
		Distance = 0,
		/// <summary>裏の面だけ部品の番号の色にする</summary>
		BackFaceId = 1,
		/// <summary>表も裏も部品の番号の色にする</summary>
		Id = 2,
	}

	[Tooltip("点検用シェーダーのファイル")]
	const string ShaderAssetPath = "Assets/_ClaudeTmp/Editor/StageCheck/StageCheckDebug.shader";
	const string IdColorName = "_IdColor";
	const string IsTerrainName = "_IsTerrain";
	const string CullName = "_Cull";
	const string ModeName = "_Mode";
	[Tooltip("色 1 つ（赤・緑）で表せる数")]
	public const int ColorSteps = 256;
	[Tooltip("色の値の最大")]
	const float ColorMax = 255f;
	[Tooltip("色の不透明度（不透明）")]
	const float OpaqueAlpha = 1f;
	[Tooltip("部品の番号の色の青の値（表の面の 60 と区別する）")]
	public const byte IdBlue = 200;
	[Tooltip("裏の面の青の値（距離の色の時）")]
	public const byte BackFaceBlue = 200;
	[Tooltip("色から読む時の青の値の許容幅")]
	public const int BlueTolerance = 10;
	[Tooltip("地形の時に _IsTerrain に入れる値")]
	const float TerrainFlag = 1f;
	[Tooltip("地形を表す部品の番号")]
	public const int TerrainUnit = -2;
	[Tooltip("何もないことを表す部品の番号（色の番号 0）")]
	public const int NoId = 0;

	class SavedTerrain
	{
		public Terrain Terrain;
		public Material Material;
		public bool DrawInstanced;
		public bool DrawHeightmap;
		public bool DrawTreesAndFoliage;
	}

	readonly Material oneSided;
	readonly Material twoSided;
	readonly Material skip;
	readonly List<LODGroup> forcedLods = new List<LODGroup>();
	readonly List<Material> terrainMaterials = new List<Material>();
	readonly Dictionary<Renderer, Material[]> savedMaterials = new Dictionary<Renderer, Material[]>();
	readonly Dictionary<Renderer, MaterialPropertyBlock> savedBlocks = new Dictionary<Renderer, MaterialPropertyBlock>();
	readonly List<Renderer> hidden = new List<Renderer>();
	readonly List<SavedTerrain> savedTerrains = new List<SavedTerrain>();
	[Tooltip("色の番号 → 部品の番号（何もない 0 番は NoUnit）")]
	readonly List<int> unitOfId = new List<int>();
	[Tooltip("色の番号 → 切り抜きや半透明のメッシュか")]
	readonly List<bool> cutoutOfId = new List<bool>();

	/// <param name="drawTerrains">地形も点検用シェーダーで描くか（false なら地形を描かない）</param>
	/// <param name="includeCutout">切り抜きや半透明のメッシュ（葉・網など）も描くか（false なら描かない）</param>
	public StageCheckDebugView(StageCheckScene stage, bool drawTerrains, bool includeCutout)
	{
		Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderAssetPath);
		oneSided = new Material(shader);
		twoSided = new Material(shader);
		twoSided.SetFloat(CullName, (float)CullMode.Off);
		skip = new Material(shader);
		skip.SetFloat("_Skip", 1f);
		// 点検は LOD0 のメッシュで調べる（ほかの段は隠す）ので、カメラが遠くても LOD0 を描かせる
		foreach (LODGroup group in UnityEngine.Object.FindObjectsOfType<LODGroup>())
		{
			group.ForceLOD(0);
			forcedLods.Add(group);
		}
		unitOfId.Add(StageCheckProxyColliders.NoUnit);
		cutoutOfId.Add(false);
		HashSet<Renderer> used = new HashSet<Renderer>();
		for (int unit = 0; unit < stage.Units.Count; unit++)
		{
			foreach (MeshRenderer renderer in stage.Units[unit].Renderers)
			{
				bool opaque = StageCheckScene.IsOpaque(renderer);
				bool mixed = !opaque && !includeCutout && StageCheckScene.HasOpaqueMaterial(renderer);
				if (!opaque && !includeCutout && !mixed)
				{
					continue;
				}
				int id = AddId(unit, !opaque && !mixed);
				Material material = StageCheckScene.IsTwoSided(renderer) ? twoSided : oneSided;
				Material[] materials = new Material[renderer.sharedMaterials.Length];
				for (int i = 0; i < materials.Length; i++)
				{
					if (mixed)
					{
						// ガラスの窓がある建物など：不透明な枠だけ、その枠のマテリアルの表裏の設定で描く。透ける枠は描かない
						Material own = renderer.sharedMaterials[i];
						materials[i] = !StageCheckScene.IsOpaqueMaterial(own) ? skip : (StageCheckScene.IsTwoSidedMaterial(own) ? twoSided : oneSided);
						continue;
					}
					materials[i] = material;
				}
				savedMaterials.Add(renderer, renderer.sharedMaterials);
				if (renderer.HasPropertyBlock())
				{
					MaterialPropertyBlock original = new MaterialPropertyBlock();
					renderer.GetPropertyBlock(original);
					savedBlocks.Add(renderer, original);
				}
				renderer.sharedMaterials = materials;
				// MaterialPropertyBlock：マテリアルを作らずに、このメッシュだけ色を変える
				MaterialPropertyBlock block = new MaterialPropertyBlock();
				block.SetColor(IdColorName, IdToColor(id));
				renderer.SetPropertyBlock(block);
				used.Add(renderer);
			}
		}
		foreach (Renderer renderer in UnityEngine.Object.FindObjectsOfType<Renderer>())
		{
			if (renderer.enabled && !used.Contains(renderer))
			{
				renderer.enabled = false;
				hidden.Add(renderer);
			}
		}
		foreach (Terrain terrain in stage.Terrains)
		{
			SavedTerrain saved = new SavedTerrain();
			saved.Terrain = terrain;
			saved.Material = terrain.materialTemplate;
			saved.DrawInstanced = stage.OriginalDrawInstanced(terrain);
			saved.DrawHeightmap = terrain.drawHeightmap;
			saved.DrawTreesAndFoliage = terrain.drawTreesAndFoliage;
			savedTerrains.Add(saved);
			terrain.drawTreesAndFoliage = false;
			if (!drawTerrains)
			{
				terrain.drawHeightmap = false;
				continue;
			}
			int id = AddId(TerrainUnit, false);
			Material material = new Material(shader);
			material.SetColor(IdColorName, IdToColor(id));
			material.SetFloat(IsTerrainName, TerrainFlag);
			terrainMaterials.Add(material);
			// drawInstanced を切らないと、地形が自分のシェーダーで描かれて、穴の情報が渡らない
			terrain.drawInstanced = false;
			terrain.materialTemplate = material;
		}
	}

	/// <summary>
	/// 面の向きの設定と描き方を切り替える（両面を描くマテリアルは、いつも両面のまま）
	/// </summary>
	public void SetPass(CullMode cull, Mode mode)
	{
		oneSided.SetFloat(CullName, (float)cull);
		oneSided.SetFloat(ModeName, (float)mode);
		twoSided.SetFloat(ModeName, (float)mode);
		foreach (Material material in terrainMaterials)
		{
			material.SetFloat(CullName, (float)cull);
			material.SetFloat(ModeName, (float)mode);
		}
	}

	/// <summary>
	/// 画素の色から、部品の色の番号を読む（部品の色でなければ NoId）
	/// </summary>
	public static int IdOfPixel(Color32 pixel)
	{
		if (pixel.b < IdBlue - BlueTolerance || IdBlue + BlueTolerance < pixel.b)
		{
			return NoId;
		}
		return pixel.r + pixel.g * ColorSteps;
	}

	/// <summary>
	/// 色の番号 → 部品の番号（地形は TerrainUnit、何もなければ NoUnit）
	/// </summary>
	public int UnitOfId(int id)
	{
		if (id < 0 || unitOfId.Count <= id)
		{
			return StageCheckProxyColliders.NoUnit;
		}
		return unitOfId[id];
	}

	/// <summary>
	/// 色の番号のメッシュが、切り抜きや半透明の物（葉・網など）か
	/// </summary>
	public bool IsCutoutId(int id)
	{
		return 0 <= id && id < cutoutOfId.Count && cutoutOfId[id];
	}

	public void Dispose()
	{
		foreach (KeyValuePair<Renderer, Material[]> pair in savedMaterials)
		{
			if (pair.Key == null)
			{
				continue;
			}
			pair.Key.sharedMaterials = pair.Value;
			pair.Key.SetPropertyBlock(savedBlocks.TryGetValue(pair.Key, out MaterialPropertyBlock block) ? block : null);
		}
		savedMaterials.Clear();
		foreach (Renderer renderer in hidden)
		{
			if (renderer != null)
			{
				renderer.enabled = true;
			}
		}
		hidden.Clear();
		foreach (SavedTerrain saved in savedTerrains)
		{
			saved.Terrain.materialTemplate = saved.Material;
			saved.Terrain.drawHeightmap = saved.DrawHeightmap;
			saved.Terrain.drawTreesAndFoliage = saved.DrawTreesAndFoliage;
		}
		foreach (Material material in terrainMaterials)
		{
			UnityEngine.Object.DestroyImmediate(material);
		}
		// drawInstanced は、点検用のマテリアルを消した後で、点検を始める前の値に戻す
		foreach (SavedTerrain saved in savedTerrains)
		{
			saved.Terrain.drawInstanced = saved.DrawInstanced;
		}
		savedTerrains.Clear();
		UnityEngine.Object.DestroyImmediate(oneSided);
		UnityEngine.Object.DestroyImmediate(twoSided);
		UnityEngine.Object.DestroyImmediate(skip);
		foreach (LODGroup group in forcedLods)
		{
			if (group != null)
			{
				group.ForceLOD(-1);
			}
		}
		forcedLods.Clear();
	}

	int AddId(int unit, bool cutout)
	{
		unitOfId.Add(unit);
		cutoutOfId.Add(cutout);
		return unitOfId.Count - 1;
	}

	static Color IdToColor(int id)
	{
		return new Color((id % ColorSteps) / ColorMax, (id / ColorSteps) / ColorMax, IdBlue / ColorMax, OpaqueAlpha);
	}
}
