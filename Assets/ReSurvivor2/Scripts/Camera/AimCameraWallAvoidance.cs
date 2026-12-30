using UnityEngine;

/// <summary>
/// インフィルコード
/// 銃を構えている時の肩越しカメラを、壁の手前に置く位置を決めるクラス
/// ※頭の後ろへ下がり、そこから右へずれる、という順に球を飛ばして調べる（L 字の道すじ）。
///   頭からカメラへまっすぐ調べると、壁ぎわで向きを少し変えただけで、急に頭の位置まで近づいてしまうため
/// </summary>
public class AimCameraWallAvoidance
{
	[Tooltip("肩越しカメラを入れておく球の半径（m）。頭のすぐ横に来るカメラなので、ふだんのカメラより小さくして、壁ぎわでもできるだけ横へずれられるようにする")]
	const float CameraRadius = 0.15f;

	[Tooltip("横へこの長さ（m）以上ずれていれば、プレイヤーの頭で画面の中央がふさがらない")]
	const float HeadClearRightDistance = 0.3f;

	[Tooltip("壁が無くなった時に、カメラが元の位置へ戻る速さ（m/秒）。急に戻ると、画面がガクッと動いてしまう")]
	const float ReturnSpeed = 1.5f;

	[Tooltip("後ろへ下がれる長さを、半分ずつせばめながら探す回数（6 回で、0.6 m を約 1 cm の細かさで調べられる）")]
	const int SearchCount = 6;

	[Tooltip("向きを計算できないほど短い距離（m）")]
	const float MinDistance = 0.001f;

	[Tooltip("壁と見なすレイヤー")]
	readonly LayerMask wallLayerMask;

	[Tooltip("今、右へずれてよい長さ（m）。壁があるとすぐ短くなり、壁が無くなると少しずつ伸びる")]
	float allowedRightDistance = float.MaxValue;
	[Tooltip("今、後ろへ下がってよい長さ（m）。壁があるとすぐ短くなり、壁が無くなると少しずつ伸びる")]
	float allowedBackDistance = float.MaxValue;

	/// <summary>
	/// 壁と見なすレイヤーを決める
	/// </summary>
	/// <param name="wallLayerMask">壁と見なすレイヤー</param>
	public AimCameraWallAvoidance(LayerMask wallLayerMask)
	{
		this.wallLayerMask = wallLayerMask;
	}

	/// <summary>
	/// 肩越しカメラを置きたい位置を求める（壁が無くなった時は、少しずつ元の位置へ戻す）
	/// </summary>
	/// <param name="head">プレイヤーの頭の位置</param>
	/// <param name="right">右の向き（長さ1）</param>
	/// <param name="back">後ろの向き（長さ1）</param>
	/// <param name="rightDistance">壁が無い時に、右へずらす長さ（m）</param>
	/// <param name="backDistance">壁が無い時に、後ろへ下げる長さ（m）</param>
	/// <returns>肩越しカメラを置きたい位置</returns>
	public Vector3 GetTargetPosition(Vector3 head, Vector3 right, Vector3 back, float rightDistance, float backDistance)
	{
		//後ろへ下がる長さを決める（壁があればすぐ縮め、無くなれば少しずつ戻す）
		float openBack = GetOpenBackDistance(head, right, back, rightDistance, backDistance);
		allowedBackDistance = UpdateAllowedDistance(allowedBackDistance, openBack, backDistance);
		Vector3 behind = head + back * Mathf.Min(allowedBackDistance, backDistance);

		//下がった所から、右へずれる長さを決める
		float openRight = CameraWallAvoidance.GetOpenDistance(behind, right, rightDistance, CameraRadius, wallLayerMask);
		allowedRightDistance = UpdateAllowedDistance(allowedRightDistance, openRight, rightDistance);
		return behind + right * Mathf.Min(allowedRightDistance, rightDistance);
	}

	/// <summary>
	/// 今のカメラの位置を、壁の手前に収める
	/// </summary>
	/// <param name="head">プレイヤーの頭の位置</param>
	/// <param name="cameraTransform">カメラ（右の向きと、今の位置を使う）</param>
	/// <returns>壁の手前に収めたカメラの位置</returns>
	public Vector3 GetLimitedPosition(Vector3 head, Transform cameraTransform)
	{
		//今の位置を、頭から見て「横へどれだけ」と「後ろへどれだけ」に分ける
		Vector3 toCamera = cameraTransform.position - head;
		float side = Vector3.Dot(toCamera, cameraTransform.right);
		Vector3 behind = toCamera - cameraTransform.right * side;
		//左へずれている時は、左へ向かって調べる
		Vector3 sideDirection = side < 0.0f ? -cameraTransform.right : cameraTransform.right;
		float sideDistance = Mathf.Abs(side);
		float backDistance = behind.magnitude;
		//後ろへ下がっていない時は向きが決まらないので、カメラの後ろ向きを使う
		Vector3 back = backDistance <= MinDistance ? -cameraTransform.forward : behind / backDistance;

		//後ろへ下がれる長さ → そこから横へずれられる長さ、の順に調べて置き直す
		Vector3 limitedBehind = head + back * GetOpenBackDistance(head, sideDirection, back, sideDistance, backDistance);
		return limitedBehind + sideDirection * CameraWallAvoidance.GetOpenDistance(limitedBehind, sideDirection, sideDistance, CameraRadius, wallLayerMask);
	}

	/// <summary>
	/// 後ろへ下がってよい長さを求める（下がった所で横が壁にふさがれて、頭で画面が隠れる時は、下がる長さを短くする）
	/// </summary>
	/// <param name="head">プレイヤーの頭の位置</param>
	/// <param name="side">横へずらす向き（長さ1）</param>
	/// <param name="back">後ろの向き（長さ1）</param>
	/// <param name="sideDistance">横へずらしたい長さ（m）</param>
	/// <param name="backDistance">後ろへ下げたい長さ（m）</param>
	/// <returns>後ろへ下がってよい長さ（m）</returns>
	float GetOpenBackDistance(Vector3 head, Vector3 side, Vector3 back, float sideDistance, float backDistance)
	{
		//後ろの壁までの長さ
		float openBack = CameraWallAvoidance.GetOpenDistance(head, back, backDistance, CameraRadius, wallLayerMask);
		//頭で画面がふさがらないために、横へずらす必要がある長さ
		float neededSide = Mathf.Min(HeadClearRightDistance, sideDistance);
		if (neededSide <= CameraWallAvoidance.GetOpenDistance(head + back * openBack, side, neededSide, CameraRadius, wallLayerMask))
		{
			return openBack;
		}

		//横が足りない時は、足りる所と足りない所の間を半分ずつせばめて、足りる一番後ろを探す
		float enough = 0.0f;
		float notEnough = openBack;
		for (int i = 0; i < SearchCount; i++)
		{
			float middle = (enough + notEnough) / 2.0f;
			if (neededSide <= CameraWallAvoidance.GetOpenDistance(head + back * middle, side, neededSide, CameraRadius, wallLayerMask))
			{
				enough = middle;
			}
			else
			{
				notEnough = middle;
			}
		}
		return enough;
	}

	/// <summary>
	/// 今使ってよい長さを更新する（壁がある時はすぐ縮め、壁が無くなった時は少しずつ伸ばす）
	/// </summary>
	/// <param name="allowedDistance">前の、使ってよい長さ（m）</param>
	/// <param name="openDistance">壁に当たるまでの長さ（m）</param>
	/// <param name="defaultDistance">壁が無い時の長さ（m）</param>
	/// <returns>新しい、使ってよい長さ（m）。元の長さまで戻った時は、制限なし（とても大きい数）</returns>
	float UpdateAllowedDistance(float allowedDistance, float openDistance, float defaultDistance)
	{
		//少しずつ伸ばす（制限が無い時は、とても大きい数のまま変わらない）
		float returnedDistance = allowedDistance + ReturnSpeed * Time.deltaTime;
		//元の長さまで戻ったら、長さの制限をなくす
		if (defaultDistance <= returnedDistance)
		{
			returnedDistance = float.MaxValue;
		}

		//壁がある時は、すぐに壁の手前まで縮める
		if (openDistance < defaultDistance)
		{
			returnedDistance = Mathf.Min(returnedDistance, openDistance);
		}
		return returnedDistance;
	}
}
