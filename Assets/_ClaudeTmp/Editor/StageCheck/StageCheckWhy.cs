// TEMPORARY (Claude Code session tool, deleted after use): groups the see-through pixels by the back face that shows
// (part type, material, normal and position in Blender coordinates of the part), so the faulty face can be fixed directly.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class StageCheckWhy
{
	const int W = 640, H = 360, Step = 3;

	public static string Run(float cx, float cz, float radius, string typeFilter, int top, int sub = 1)
	{
		Scene scene = SceneManager.GetActiveScene();
		Shader.SetGlobalFloat("HP", 1f);
		StringBuilder sb = new StringBuilder();
		Scene preview = EditorSceneManager.NewPreviewScene();
		try
		{
			using (StageCheckScene stage = new StageCheckScene(scene))
			{
				// colliders (copies) for ray hits on the exact triangle, in a preview scene (the stage scene stays clean)
				Dictionary<MeshRenderer, MeshCollider> col = new Dictionary<MeshRenderer, MeshCollider>();
				foreach (StageCheckScene.Unit u in stage.Units)
				{
					if (typeFilter.Length > 0 && !u.Type.Contains(typeFilter)) continue;
					foreach (MeshRenderer r in u.Renderers)
					{
						MeshFilter mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
						GameObject go = new GameObject("why"); SceneManager.MoveGameObjectToScene(go, preview);
						go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); go.transform.localScale = r.transform.lossyScale;
						MeshCollider mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; col[r] = mc;
					}
				}
				bool oldBack = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
				Dictionary<string, int> count = new Dictionary<string, int>(); Dictionary<string, string> example = new Dictionary<string, string>();
				int views = 0, marked = 0, rays = 0, nohit = 0;
				using (StageCheckDebugView dv = new StageCheckDebugView(stage, true, false))
				using (StageCheckCamera cam = new StageCheckCamera(W, H, true))
				{
					cam.Camera.fieldOfView = 75f; cam.Camera.nearClipPlane = 0.05f; cam.Camera.farClipPlane = 300f;
					int every = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(2f, Mathf.Sqrt(stage.Walkable.Area / 300f)) / StageCheckWalkable.CellSize)) * sub;
					foreach (Vector2Int cell in stage.Walkable.Cells)
					{
						if (cell.x % every != 0 || cell.y % every != 0) continue;
						Vector3 eye = StageCheckWalkable.CellCenter(cell) + Vector3.up * 1.6f;
						if (new Vector2(eye.x - cx, eye.z - cz).magnitude > radius) continue;
						for (int yaw = 0; yaw < 6; yaw++) foreach (float pitch in new float[] { -20f, 15f })
						{
							views++;
							cam.Camera.transform.SetPositionAndRotation(eye, Quaternion.Euler(pitch, yaw * 60f, 0f));
							dv.SetPass(CullMode.Back, StageCheckDebugView.Mode.Distance); Color32[] a = cam.Render();
							dv.SetPass(CullMode.Off, StageCheckDebugView.Mode.Distance); Color32[] b = cam.Render();
							List<int> px = new List<int>();
							for (int i = 0; i < b.Length; i++)
							{
								if (b[i].b < 190 || b[i].b > 210) continue;
								int db = b[i].r * 256 + b[i].g, da = a[i].r * 256 + a[i].g;
								if (a[i].b == 0 || db + 60 < da) px.Add(i);
							}
							if (px.Count < 30) continue;
							marked++;
							dv.SetPass(CullMode.Off, StageCheckDebugView.Mode.BackFaceId); Color32[] ids = cam.Render();
							foreach (int i in px)
							{
								int x = i % W, y = i / W; if (x % Step != 0 || y % Step != 0) continue;
								int unit = dv.UnitOfId(StageCheckDebugView.IdOfPixel(ids[i])); if (unit < 0 || unit >= stage.Units.Count) continue;
								StageCheckScene.Unit u = stage.Units[unit]; if (typeFilter.Length > 0 && !u.Type.Contains(typeFilter)) continue;
								Ray ray = cam.Camera.ViewportPointToRay(new Vector3((x + 0.5f) / W, (y + 0.5f) / H, 0f));
								rays++;
								float best = 1e9f; RaycastHit bh = default(RaycastHit); MeshRenderer br = null;
								foreach (MeshRenderer r in u.Renderers) { if (!col.TryGetValue(r, out MeshCollider mc)) continue; if (mc.Raycast(ray, out RaycastHit h, 300f) && h.distance < best) { best = h.distance; bh = h; br = r; } }
								if (br == null) { nohit++; continue; }
								Mesh m = br.GetComponent<MeshFilter>().sharedMesh; int t = bh.triangleIndex; int[] tri = m.triangles;
								Vector3 v0 = m.vertices[tri[t * 3]], v1 = m.vertices[tri[t * 3 + 1]], v2 = m.vertices[tri[t * 3 + 2]];
								Vector3 ln = Vector3.Cross(v1 - v0, v2 - v0).normalized;
								string mat = "?"; for (int s = 0; s < m.subMeshCount; s++) { SubMeshDescriptor d = m.GetSubMesh(s); if (t * 3 >= d.indexStart && t * 3 < d.indexStart + d.indexCount) { mat = s < br.sharedMaterials.Length && br.sharedMaterials[s] != null ? br.sharedMaterials[s].name : "?"; break; } }
								Vector3 lp = br.transform.InverseTransformPoint(bh.point);
								// Unity model local (x, y, z) = Blender (-x, z, -y)
								Vector3 bp = new Vector3(-lp.x, -lp.z, lp.y), bn = new Vector3(-ln.x, -ln.z, ln.y);
								string key = u.Type + " | " + mat + " | n(" + Mathf.Round(bn.x * 10) / 10 + "," + Mathf.Round(bn.y * 10) / 10 + "," + Mathf.Round(bn.z * 10) / 10 + ") | p(" + Mathf.Round(bp.x * 2) / 2 + "," + Mathf.Round(bp.y * 2) / 2 + "," + Mathf.Round(bp.z * 2) / 2 + ")";
								count.TryGetValue(key, out int c); count[key] = c + 1;
								if (!example.ContainsKey(key)) example[key] = "cam " + eye.ToString("F2") + " pitch " + pitch + " yaw " + yaw * 60 + " px(" + x + "," + (H - 1 - y) + ") exact " + bp.ToString("F3") + " d " + best.ToString("F1");
							}
						}
					}
				}
				Physics.queriesHitBackfaces = oldBack;
				sb.AppendLine("views " + views + " with see-through " + marked + " rays " + rays + " nohit " + nohit + " clusters " + count.Count);
				foreach (var kv in count.OrderByDescending(k => k.Value).Take(top)) sb.AppendLine(kv.Value + "  " + kv.Key + "   e.g. " + example[kv.Key]);
			}
		}
		finally { EditorSceneManager.ClosePreviewScene(preview); }
		return sb.ToString();
	}
}
