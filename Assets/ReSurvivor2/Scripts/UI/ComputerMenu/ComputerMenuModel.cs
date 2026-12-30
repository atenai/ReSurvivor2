using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// コンピューターメニューモデル
/// MVPパターンのModel担当
/// </summary>
public class ComputerMenuModel
{
	/// <summary> ミッションリスト </summary>
	List<MasterMissionEntity> missionList = new List<MasterMissionEntity>();
	public List<MasterMissionEntity> MissionList => missionList;

	/// <summary> 現在のメールリストの選択インデックス </summary>
	int currentMailListSelectedIndex = 0;
	public int CurrentMailListSelectedIndex
	{
		get { return currentMailListSelectedIndex; }
		set { currentMailListSelectedIndex = value; }
	}

	/// <summary> コンピューターメニュー表示中か？ </summary>
	bool isComputerMenuActive = false;
	/// <summary> コンピューターメニュー表示中か？のプロパティ </summary>
	public bool IsComputerMenuActive
	{
		get { return isComputerMenuActive; }
		set { isComputerMenuActive = value; }
	}

	/// <summary> 現在選択されているYes/Noダイアログのインデックス</summary>
	int currentYesNoDialogSelectedIndex = 0;
	public int CurrentYesNoDialogSelectedIndex
	{
		get { return currentYesNoDialogSelectedIndex; }
		set { currentYesNoDialogSelectedIndex = value; }
	}

	/// <summary>  Yes/Noダイアログ表示直後の入力を1フレームだけ無視するフラグ</summary>
	bool skipYesNoDialogInput = false;
	public bool SkipYesNoDialogInput
	{
		get { return skipYesNoDialogInput; }
		set { skipYesNoDialogInput = value; }
	}

	/// <summary>
	/// コンピューターメニューのミッションリストの初期化
	/// </summary>
	/// <param name="missionList">ミッションリスト</param>
	public void InitComputerMenuMissionList(List<MasterMissionEntity> missionList)//4
	{
		this.missionList.Clear();
		this.missionList.AddRange(missionList);
	}
}
