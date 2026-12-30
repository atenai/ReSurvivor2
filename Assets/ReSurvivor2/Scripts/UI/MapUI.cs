using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// スケルトンコード
/// マップUIの管理（白い作戦地図）
/// エリア（ステージ）を丸いノード、エリア同士のつながりを線で表示する
/// 現在地は赤鉛筆の丸で囲み、ミッション終了のコンピューターがあるエリアには赤い×と TARGET を付ける
/// 現在地から目的地までの一番短い道順を赤い点線でなぞり、右下に目的地の写真を出す
/// </summary>
public class MapUI : MonoBehaviour
{
	/// <summary>
	/// インフィルコード
	/// マップ上の1エリア
	/// </summary>
	[System.Serializable]
	public class AreaNode
	{
		[Tooltip("エリア番号の表示（例: AREA 03）")]
		public string areaCode;
		[Tooltip("英語のエリア名（ノードの横に表示）")]
		public string areaName;
		[Tooltip("日本語のエリア名（現在地として画面左上に表示）")]
		public string areaNameJapanese;
		[Tooltip("ノードの親（マップ上の位置）")]
		public RectTransform root;
		[Tooltip("ノードの塗り")]
		public Image fill;
		[Tooltip("ノードのアイコン")]
		public Image icon;
		[Tooltip("ノードの横のエリア名ラベル")]
		public TextMeshProUGUI label;
		[Tooltip("目的地になった時に、右下に出す写真（空の時は写真を出さない）")]
		public Sprite photo;
	}

	/// <summary>
	/// インフィルコード
	/// エリア同士をつなぐ道
	/// </summary>
	[System.Serializable]
	public class AreaLink
	{
		[Tooltip("道でつながっているステージ番号（片方）")]
		public int stageNumberA;
		[Tooltip("道でつながっているステージ番号（もう片方）")]
		public int stageNumberB;
		[Tooltip("この道が道順に入っている時だけ出す、赤い点線")]
		public Image imageRoute;
	}

	[Tooltip("エリアのノードリスト（要素番号 = ステージ番号。マップにないステージは root を空にする）")]
	[SerializeField] AreaNode[] areaNodes;
	[Tooltip("エリア同士をつなぐ道のリスト")]
	[SerializeField] AreaLink[] areaLinks;

	[Header("現在地")]
	[Tooltip("現在地のノードを囲む、赤鉛筆の丸")]
	[SerializeField] Image imageCurrentCircle;
	[Tooltip("画面左上のエリア番号・英語名")]
	[SerializeField] TextMeshProUGUI textCurrentAreaCode;
	[Tooltip("画面左上の日本語のエリア名")]
	[SerializeField] Text textCurrentAreaName;
	[Tooltip("画面左上のエリアアイコン")]
	[SerializeField] Image imageCurrentAreaIcon;

	[Header("目的地（ミッション終了のコンピューター）")]
	[Tooltip("目的地のノードに付ける、赤鉛筆の×")]
	[SerializeField] Image imageTargetCross;
	[Tooltip("道順の最後に付ける矢印（Pivotは矢印の先にする）")]
	[SerializeField] Image imageRouteArrow;
	[Tooltip("TARGET の文字")]
	[SerializeField] TextMeshProUGUI targetLabel;
	[Tooltip("右下の写真の親")]
	[SerializeField] GameObject targetPhotoCard;
	[Tooltip("目的地の写真")]
	[SerializeField] Image imageTargetPhoto;
	[Tooltip("写真の下のエリア番号・英語名")]
	[SerializeField] TextMeshProUGUI textTargetPhotoAreaCode;
	[Tooltip("写真の下の日本語のエリア名")]
	[SerializeField] Text textTargetPhotoAreaName;

	[Header("色")]
	[SerializeField] Color nodeFillColor;
	[SerializeField] Color nodeIconColor;
	[SerializeField] Color currentNodeFillColor;
	[SerializeField] Color currentNodeIconColor;
	[Tooltip("ふつうのエリア名の色")]
	[SerializeField] Color labelColor;
	[Tooltip("現在地と目的地のエリア名の色")]
	[SerializeField] Color markedLabelColor;

	[Header("動き")]
	[Tooltip("赤鉛筆を書く速さ（1秒間に書く線の数。丸・道1本・矢印・×を、それぞれ1本と数える）")]
	[SerializeField] float drawStrokesPerSecond;

	[Tooltip("マップにないエリアを表すステージ番号")]
	const int NoStageNumber = -1;
	[Tooltip("ノード中心から、エリア名までの位置")]
	static readonly Vector2 LabelOffset = new Vector2(12.0f, -51.0f);
	[Tooltip("現在地のノード中心から、エリア名までの位置（赤い丸と、すぐ下のエリアに付く×の間に入れる）")]
	static readonly Vector2 CurrentAreaLabelOffset = new Vector2(42.0f, -50.0f);
	[Tooltip("目的地のノード中心から、エリア名までの位置（×の線の下に入れる）")]
	static readonly Vector2 TargetAreaLabelOffset = new Vector2(32.0f, -61.0f);
	[Tooltip("ノード中心から、右に出す TARGET の文字までの位置（左に出す時は X を反対にする）")]
	static readonly Vector2 TargetLabelOffset = new Vector2(72.0f, 38.5f);
	[Tooltip("現在地がこの範囲で右上にある時は、丸やエリア名と重ならないように TARGET を左に出す")]
	static readonly Vector2 NearCurrentAreaRange = new Vector2(300.0f, 200.0f);
	[Tooltip("目的地のノード中心から、矢印の先までの長さ")]
	const float RouteArrowDistance = 60.0f;

	/// <summary>マップの表示・非表示状態</summary>
	bool mapActive = false;
	/// <summary>現在地のステージ番号</summary>
	int currentStageNumber = NoStageNumber;
	/// <summary>目的地のステージ番号</summary>
	int targetStageNumber = NoStageNumber;
	/// <summary>赤鉛筆の線（書く順番）</summary>
	List<Image> strokes = new List<Image>();
	/// <summary>書き終わった線の数（書いている途中は、2.5本のような間の値になる）</summary>
	float drawnStrokeCount = 0.0f;

	void Start()
	{
		this.gameObject.SetActive(mapActive);
	}

	/// <summary>
	/// マップを開くたびに、赤鉛筆を最初から書き直す
	/// </summary>
	void OnEnable()
	{
		drawnStrokeCount = 0.0f;
		ApplyStrokes();
	}

	void Update()
	{
		// ポーズ中（timeScale = 0）でも動くように unscaledDeltaTime を使う
		drawnStrokeCount += drawStrokesPerSecond * Time.unscaledDeltaTime;
		ApplyStrokes();
	}

	/// <summary>
	/// 書き終わった線の数を、線の画像に反映する（fillAmountは、線を何割まで見せるか）
	/// </summary>
	void ApplyStrokes()
	{
		for (int i = 0; i < strokes.Count; i++)
		{
			strokes[i].fillAmount = Mathf.Clamp01(drawnStrokeCount - i);
		}
	}

	/// <summary>
	/// 現在のプレイヤーステージ番号の設定
	/// </summary>
	/// <param name="currentPlayerStageNumber">ステージ番号</param>
	public void SetCurrentPlayerStageNumber(int currentPlayerStageNumber)
	{
		currentStageNumber = currentPlayerStageNumber;

		AreaNode current = GetAreaNode(currentStageNumber);
		textCurrentAreaCode.text = current != null ? "CURRENT AREA  [ " + current.areaCode + " : " + current.areaName + " ]" : "CURRENT AREA  [ UNKNOWN ]";
		textCurrentAreaName.text = current != null ? current.areaNameJapanese : "不明なエリア";

		imageCurrentAreaIcon.enabled = current != null;
		if (current != null)
		{
			imageCurrentAreaIcon.sprite = current.icon.sprite;
		}

		RefreshMap();
	}

	/// <summary>
	/// ミッション終了のコンピューターステージ番号の設定
	/// </summary>
	/// <param name="endComputerStageNumber">ステージ番号（-1 で非表示）</param>
	public void SetEndComputerStageNumber(int endComputerStageNumber = NoStageNumber)
	{
		targetStageNumber = endComputerStageNumber;
		RefreshMap();
	}

	/// <summary>
	/// 現在地と目的地に合わせて、ノード・赤鉛筆の線・写真を付け直す
	/// </summary>
	void RefreshMap()
	{
		AreaNode current = GetAreaNode(currentStageNumber);
		AreaNode target = GetAreaNode(targetStageNumber);

		RefreshNodes(current, target);

		//赤鉛筆の線は、書く順番（丸 → 道順 → 矢印 → ×）にリストへ入れる
		strokes.Clear();
		RefreshMark(imageCurrentCircle, current);
		List<int> route = FindRoute(current, target);
		RefreshRoute(route);
		RefreshMark(imageTargetCross, target);
		ApplyStrokes();

		RefreshTargetLabel(current, target, route);
		RefreshTargetPhoto(target);
	}

	/// <summary>
	/// ノードの色と、エリア名の文字・色・位置を付け直す
	/// </summary>
	/// <param name="current">現在地のエリア（ない時は null）</param>
	/// <param name="target">目的地のエリア（ない時は null）</param>
	void RefreshNodes(AreaNode current, AreaNode target)
	{
		for (int i = 0; i < areaNodes.Length; i++)
		{
			AreaNode node = areaNodes[i];
			if (node.root == null)
			{
				continue;
			}

			bool isCurrent = node == current;
			node.fill.color = isCurrent ? currentNodeFillColor : nodeFillColor;
			node.icon.color = isCurrent ? currentNodeIconColor : nodeIconColor;

			bool isTarget = node == target;
			node.label.text = node.areaCode + "\n" + node.areaName;
			node.label.color = isCurrent || isTarget ? markedLabelColor : labelColor;
			node.label.rectTransform.anchoredPosition = node.root.anchoredPosition + GetLabelOffset(isCurrent, isTarget);
		}
	}

	/// <summary>
	/// ノード中心から、エリア名までの位置を返す
	/// </summary>
	/// <param name="isCurrent">現在地か？</param>
	/// <param name="isTarget">目的地か？（現在地と同じエリアの時は、×を避ける目的地の位置にする）</param>
	/// <returns>エリア名までの位置</returns>
	Vector2 GetLabelOffset(bool isCurrent, bool isTarget)
	{
		if (isTarget == true)
		{
			return TargetAreaLabelOffset;
		}

		return isCurrent ? CurrentAreaLabelOffset : LabelOffset;
	}

	/// <summary>
	/// 丸や×をエリアに重ねて、書く線のリストに入れる
	/// </summary>
	/// <param name="imageMark">丸か×の画像</param>
	/// <param name="node">付けるエリア（ない時は null。画像を隠す）</param>
	void RefreshMark(Image imageMark, AreaNode node)
	{
		imageMark.enabled = node != null;
		if (node == null)
		{
			return;
		}

		imageMark.rectTransform.anchoredPosition = node.root.anchoredPosition;
		strokes.Add(imageMark);
	}

	/// <summary>
	/// 現在地から目的地までの道順を探す
	/// </summary>
	/// <param name="current">現在地のエリア（ない時は null）</param>
	/// <param name="target">目的地のエリア（ない時は null）</param>
	/// <returns>通るステージ番号のリスト（現在地か目的地がない時は空のリスト）</returns>
	List<int> FindRoute(AreaNode current, AreaNode target)
	{
		if (current == null || target == null)
		{
			return new List<int>();
		}

		return MapRouteFinder.FindShortestRoute(areaLinks, currentStageNumber, targetStageNumber);
	}

	/// <summary>
	/// 道順の道に赤い点線を出し、最後の道に矢印を付ける
	/// </summary>
	/// <param name="route">通るステージ番号のリスト</param>
	void RefreshRoute(List<int> route)
	{
		for (int i = 0; i < areaLinks.Length; i++)
		{
			areaLinks[i].imageRoute.enabled = false;
		}

		imageRouteArrow.enabled = false;

		for (int i = 0; i < route.Count - 1; i++)
		{
			Vector2 from = GetAreaNode(route[i]).root.anchoredPosition;
			Vector2 to = GetAreaNode(route[i + 1]).root.anchoredPosition;
			Quaternion rotation = Quaternion.FromToRotation(Vector3.right, to - from);

			//道の真ん中に、進む向きに回して置く
			Image imageRoute = GetAreaLink(route[i], route[i + 1]).imageRoute;
			imageRoute.enabled = true;
			imageRoute.rectTransform.anchoredPosition = Vector2.Lerp(from, to, 0.5f);
			imageRoute.rectTransform.localRotation = rotation;
			strokes.Add(imageRoute);

			bool isLast = i == route.Count - 2;
			if (isLast == true)
			{
				imageRouteArrow.enabled = true;
				imageRouteArrow.rectTransform.anchoredPosition = to - (to - from).normalized * RouteArrowDistance;
				imageRouteArrow.rectTransform.localRotation = rotation;
				strokes.Add(imageRouteArrow);
			}
		}
	}

	/// <summary>
	/// TARGET の文字を、目的地の右上か左上に置く
	/// ふつうは右上。道順が右から来る時と、現在地がすぐ右上にある時は、重ならないように左上に置く
	/// </summary>
	/// <param name="current">現在地のエリア（ない時は null）</param>
	/// <param name="target">目的地のエリア（ない時は null。文字を隠す）</param>
	/// <param name="route">通るステージ番号のリスト</param>
	void RefreshTargetLabel(AreaNode current, AreaNode target, List<int> route)
	{
		targetLabel.enabled = target != null;
		if (target == null)
		{
			return;
		}

		Vector2 targetPosition = target.root.anchoredPosition;
		bool isLeft = false;
		if (1 < route.Count)
		{
			Vector2 toPrevious = GetAreaNode(route[route.Count - 2]).root.anchoredPosition - targetPosition;
			Vector2 toCurrent = current.root.anchoredPosition - targetPosition;
			bool isRouteFromRight = 0.0f < toPrevious.x;
			bool isCurrentNearUpperRight = 0.0f <= toCurrent.x && toCurrent.x < NearCurrentAreaRange.x && 0.0f <= toCurrent.y && toCurrent.y < NearCurrentAreaRange.y;
			isLeft = isRouteFromRight || isCurrentNearUpperRight;
		}

		float side = isLeft ? -1.0f : 1.0f;
		targetLabel.rectTransform.pivot = new Vector2(isLeft ? 1.0f : 0.0f, 0.5f);
		targetLabel.alignment = isLeft ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
		targetLabel.rectTransform.anchoredPosition = targetPosition + new Vector2(TargetLabelOffset.x * side, TargetLabelOffset.y);
	}

	/// <summary>
	/// 右下の写真を、目的地の写真に差し替える
	/// </summary>
	/// <param name="target">目的地のエリア（ない時は null。写真を隠す）</param>
	void RefreshTargetPhoto(AreaNode target)
	{
		bool isShow = target != null && target.photo != null;
		targetPhotoCard.SetActive(isShow);
		if (isShow == false)
		{
			return;
		}

		imageTargetPhoto.sprite = target.photo;
		textTargetPhotoAreaCode.text = "TARGET  " + target.areaCode + " : " + target.areaName;
		textTargetPhotoAreaName.text = target.areaNameJapanese;
	}

	/// <summary>
	/// マップの表示・非表示切り替え
	/// </summary>
	public void EnableMap()
	{
		mapActive = mapActive ? false : true;
		this.gameObject.SetActive(mapActive);
	}

	/// <summary>
	/// マップを閉じる（マップを開いたまま演出が始まった時に、画面をふさがないようにする）
	/// </summary>
	public void HideMap()
	{
		mapActive = false;
		this.gameObject.SetActive(mapActive);
	}

	/// <summary>
	/// ステージ番号のエリアを取得（マップにないステージは null）
	/// ExitMarker（出口の黄色い横線の目印）も、行き先のエリア名とアイコンを出すのに使う
	/// </summary>
	/// <param name="stageNumber">ステージ番号</param>
	public AreaNode GetAreaNode(int stageNumber)
	{
		if (areaNodes == null || stageNumber < 0 || areaNodes.Length <= stageNumber)
		{
			return null;
		}

		AreaNode node = areaNodes[stageNumber];
		return node.root != null ? node : null;
	}

	/// <summary>
	/// 現在地のエリアを取得（コンピューターのメール画面が、今いるエリアの名前を出すのに使う）
	/// </summary>
	/// <returns>現在地のエリア（マップにないステージは null）</returns>
	public AreaNode GetCurrentAreaNode()
	{
		return GetAreaNode(currentStageNumber);
	}

	/// <summary>
	/// 2つのエリアをつなぐ道を取得
	/// </summary>
	/// <param name="stageNumber1">ステージ番号（片方）</param>
	/// <param name="stageNumber2">ステージ番号（もう片方）</param>
	/// <returns>道（つながっていない時は null）</returns>
	AreaLink GetAreaLink(int stageNumber1, int stageNumber2)
	{
		for (int i = 0; i < areaLinks.Length; i++)
		{
			AreaLink areaLink = areaLinks[i];
			bool isSameDirection = areaLink.stageNumberA == stageNumber1 && areaLink.stageNumberB == stageNumber2;
			bool isOppositeDirection = areaLink.stageNumberA == stageNumber2 && areaLink.stageNumberB == stageNumber1;
			if (isSameDirection || isOppositeDirection)
			{
				return areaLink;
			}
		}

		return null;
	}
}
