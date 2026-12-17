using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// プレイヤーが歩ける範囲。
/// リスポーン地点から、プレイヤーの当たり判定（カプセル）が入れるマスを 25 cm ごとに広げて調べる（塗りつぶし）。
/// プレイヤーは高さが固定（歩く地面 = 高さ 0）なので、平らなマス目で表せる。
/// </summary>
public class StageCheckWalkable
{
	[Tooltip("マスの大きさ（m）")]
	public const float CellSize = 0.25f;
	[Tooltip("プレイヤーのカプセルの半径（m）")]
	const float CapsuleRadius = 0.48f;
	[Tooltip("プレイヤーのカプセルの下の球の中心の高さ（m）")]
	const float CapsuleBottomCenterY = 0.62f;
	[Tooltip("プレイヤーのカプセルの上の球の中心の高さ（m）")]
	const float CapsuleTopCenterY = 1.3f;
	[Tooltip("出口（次のステージへ進む箱）にこれより近いマスは、歩ける範囲に入れない（m）")]
	const float ExitClearance = 0.75f;
	[Tooltip("出口との距離を測る高さ（m）")]
	const float ExitCheckY = 0.5f;
	[Tooltip("リスポーン地点のまわりで、歩き始められるマスを探す範囲（マス数）")]
	const int StartSearchCells = 12;
	[Tooltip("調べる範囲の広さの上限（原点からの距離、m）")]
	const float MaxExtent = 250f;
	[Tooltip("歩けるマスの数の上限（これを超えたら打ち切る）")]
	const int MaxCells = 600000;
	[Tooltip("CurrentStageManager の、リスポーン地点の変数名")]
	const string RespawnFieldName = "playerRespawnPoint";
	[Tooltip("リスポーン地点のオブジェクト名（変数が空の時に探す）")]
	const string RespawnObjectName = "RespawnPoint";
	[Tooltip("レイヤーの数")]
	const int LayerCount = 32;

	static readonly Vector2Int[] Neighbors = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

	readonly HashSet<Vector2Int> cells = new HashSet<Vector2Int>();

	[Tooltip("リスポーン地点が見つかり、歩き始められたか")]
	public readonly bool Found;
	[Tooltip("リスポーン地点")]
	public readonly Vector3 Start;
	[Tooltip("歩けるマスの番号の、いちばん小さい値")]
	public Vector2Int Min;
	[Tooltip("歩けるマスの番号の、いちばん大きい値")]
	public Vector2Int Max;

	public float Area => cells.Count * CellSize * CellSize;
	public IEnumerable<Vector2Int> Cells => cells;

	public bool Contains(Vector2Int cell)
	{
		return cells.Contains(cell);
	}

	public static Vector3 CellCenter(Vector2Int cell)
	{
		return new Vector3(cell.x * CellSize, 0f, cell.y * CellSize);
	}

	public static Vector2Int CellOf(float x, float z)
	{
		return new Vector2Int(Mathf.RoundToInt(x / CellSize), Mathf.RoundToInt(z / CellSize));
	}

	public StageCheckWalkable()
	{
		Physics.SyncTransforms();
		Found = FindRespawn(out Start);
		if (!Found)
		{
			return;
		}
		int mask = BlockingLayerMask();
		List<BoxCollider> exits = new List<BoxCollider>();
		foreach (LoadingNextStageScene exit in UnityEngine.Object.FindObjectsOfType<LoadingNextStageScene>())
		{
			BoxCollider box = exit.GetComponent<BoxCollider>();
			if (box != null)
			{
				exits.Add(box);
			}
		}
		Found = FindStartCell(CellOf(Start.x, Start.z), mask, exits, out Vector2Int first);
		if (!Found)
		{
			return;
		}
		Min = first;
		Max = first;
		Queue<Vector2Int> queue = new Queue<Vector2Int>();
		cells.Add(first);
		queue.Enqueue(first);
		float maxIndex = MaxExtent / CellSize;
		while (0 < queue.Count && cells.Count < MaxCells)
		{
			Vector2Int cell = queue.Dequeue();
			foreach (Vector2Int step in Neighbors)
			{
				Vector2Int next = cell + step;
				if (maxIndex < Mathf.Abs(next.x) || maxIndex < Mathf.Abs(next.y) || cells.Contains(next))
				{
					continue;
				}
				if (!IsFree(next, mask, exits))
				{
					continue;
				}
				cells.Add(next);
				queue.Enqueue(next);
				Min = Vector2Int.Min(Min, next);
				Max = Vector2Int.Max(Max, next);
			}
		}
	}

	/// <summary>
	/// リスポーン地点のまわりで、いちばん近い歩けるマスを探す
	/// </summary>
	bool FindStartCell(Vector2Int center, int mask, List<BoxCollider> exits, out Vector2Int first)
	{
		for (int ring = 0; ring <= StartSearchCells; ring++)
		{
			for (int dx = -ring; dx <= ring; dx++)
			{
				for (int dz = -ring; dz <= ring; dz++)
				{
					Vector2Int cell = new Vector2Int(center.x + dx, center.y + dz);
					if (IsFree(cell, mask, exits))
					{
						first = cell;
						return true;
					}
				}
			}
		}
		first = center;
		return false;
	}

	/// <summary>
	/// そのマスにプレイヤーのカプセルが入れるか（当たり判定に触れず、出口にも近すぎない）
	/// </summary>
	static bool IsFree(Vector2Int cell, int mask, List<BoxCollider> exits)
	{
		Vector3 center = CellCenter(cell);
		Vector3 bottom = new Vector3(center.x, CapsuleBottomCenterY, center.z);
		Vector3 top = new Vector3(center.x, CapsuleTopCenterY, center.z);
		// CheckCapsule：その形の範囲に、コライダーが 1 つでも重なっていれば true（トリガーは数えない）
		if (Physics.CheckCapsule(bottom, top, CapsuleRadius, mask, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		Vector3 point = new Vector3(center.x, ExitCheckY, center.z);
		foreach (BoxCollider exit in exits)
		{
			Vector3 closest = exit.ClosestPoint(point);
			closest.y = ExitCheckY;
			if ((closest - point).sqrMagnitude < ExitClearance * ExitClearance)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// プレイヤーの動きを止める当たり判定のレイヤー（キャラクターのレイヤー以外の、名前のある全レイヤー）
	/// </summary>
	static int BlockingLayerMask()
	{
		List<string> names = new List<string>();
		for (int layer = 0; layer < LayerCount; layer++)
		{
			string name = LayerMask.LayerToName(layer);
			if (string.IsNullOrEmpty(name) || 0 <= Array.IndexOf(StageCheckScene.CharacterLayerNames, name))
			{
				continue;
			}
			names.Add(name);
		}
		return LayerMask.GetMask(names.ToArray());
	}

	/// <summary>
	/// リスポーン地点（CurrentStageManager に設定された物。なければ RespawnPoint という名前の物）
	/// </summary>
	static bool FindRespawn(out Vector3 position)
	{
		CurrentStageManager manager = UnityEngine.Object.FindObjectOfType<CurrentStageManager>();
		if (manager != null)
		{
			// SerializedObject：インスペクターに出ている private な変数も読める
			SerializedProperty property = new SerializedObject(manager).FindProperty(RespawnFieldName);
			if (property != null && property.objectReferenceValue is Transform respawn)
			{
				position = respawn.position;
				return true;
			}
		}
		foreach (Transform transform in UnityEngine.Object.FindObjectsOfType<Transform>())
		{
			if (transform.name == RespawnObjectName)
			{
				position = transform.position;
				return true;
			}
		}
		position = Vector3.zero;
		return false;
	}
}
