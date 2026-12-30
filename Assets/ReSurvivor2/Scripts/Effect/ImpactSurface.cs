/// <summary>
/// インフィルコード
/// 弾が当たった物の材質（着弾エフェクトを選ぶのに使う）
/// ※番号は ImpactSurfaceTable.asset に保存されるので、途中に足さずに、必ず一番後ろに足すこと！
/// </summary>
public enum ImpactSurface
{
	/// <summary>石（材質が分からない物も、これにする）</summary>
	Rock = 0,
	/// <summary>コンクリート・しっくい</summary>
	Concrete = 1,
	/// <summary>レンガ</summary>
	Brick = 2,
	/// <summary>アスファルト</summary>
	Asphalt = 3,
	/// <summary>タイル・大理石</summary>
	Tile = 4,
	/// <summary>金属</summary>
	Metal = 5,
	/// <summary>ガラス</summary>
	Glass = 6,
	/// <summary>木</summary>
	Wood = 7,
	/// <summary>土</summary>
	Soil = 8,
	/// <summary>ぬかるみ</summary>
	Mud = 9,
	/// <summary>砂（土のう・布も、これにする）</summary>
	Sand = 10,
	/// <summary>雪</summary>
	Snow = 11,
	/// <summary>薄い板（合板・段ボール）</summary>
	Plywood = 12,
}
