using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// スケルトンコード
/// ミッションを管理するマネージャークラス
/// </summary>
public class MissionManager : MonoBehaviour
{
    /// <summary> シングルトンで作成（ゲーム中に１つのみにする）</summary>
	static MissionManager singletonInstance = null;
    /// <summary>シングルトンのプロパティ</summary>
    public static MissionManager SingletonInstance => singletonInstance;

    [Tooltip("初回ロードかどうか：なぜなら毎度ステージが切り替わる度にセーブデータをロードしてしまうと不具合が起きるため")]
    static bool isFirstLoad = true;
    public static bool IsFirstLoad
    {
        get { return isFirstLoad; }
        set { isFirstLoad = value; }
    }

    [Header("ミッション")]

    [Tooltip("マスターデータのミッション情報")]
    [SerializeField] MasterMission masterMission;//２番目で作成したエクセルをスクリプト化したクラスの変数を作成する
    /// <summary>
    /// マスターデータのミッション情報のプロパティ
    /// </summary>
    public MasterMission MasterMission => masterMission;

    List<MasterMissionEntity> cachedMissionList = new List<MasterMissionEntity>();
    /// <summary>
    /// マスターデータのミッション情報をキャッシュするリスト
    /// MissionSerchList()でマスターデータのミッション情報を検索して取得する際に、
    /// 毎回マスターデータから検索するのではなく、
    /// 一度検索して取得したミッション情報をこのリストにキャッシュしておいて、
    /// 次回以降の検索でこのリストから取得するようにすることで、パフォーマンスの向上を図ることができる。
    /// </summary>
    public List<MasterMissionEntity> CachedMissionList
    {
        get { return cachedMissionList; }
        set { cachedMissionList = value; }
    }

    [Tooltip("ミッションがアクティブか？どうか")]
    bool isMissionActive = false;
    public bool IsMissionActive
    {
        get { return isMissionActive; }
        set { isMissionActive = value; }
    }

    /// <summary>ミッションエンドのコンピューター名</summary>
    EnumManager.StageTYPE endComputerStageNumber;
    /// <summary>ミッションエンドのコンピューター名のプロパティ </summary>
    public EnumManager.StageTYPE EndComputerStageNumber
    {
        get { return endComputerStageNumber; }
        set { endComputerStageNumber = value; }
    }

    [Tooltip("現在のミッションID")]
    [SerializeField] int currentMissionID = -1;
    public int CurrentMissionID
    {
        get { return currentMissionID; }
        set { currentMissionID = value; }
    }

    [Tooltip("ミッションID0のクリア状況")]
    [SerializeField] bool missionID0 = false;
    public bool MissionID0 => missionID0;
    [Tooltip("ミッションID1のクリア状況")]
    [SerializeField] bool missionID1 = false;
    public bool MissionID1 => missionID1;
    [Tooltip("ミッションID2のクリア状況")]
    [SerializeField] bool missionID2 = false;
    public bool MissionID2 => missionID2;
    [Tooltip("ミッションID3（Stage0 → Stage11）のクリア状況")]
    [SerializeField] bool missionID3 = false;
    public bool MissionID3 => missionID3;

    [Tooltip("ミッションID0（Stage0 → Stage4）の番号（MasterMission の MissionID）")]
    const int MissionNumber0 = 0;
    [Tooltip("ミッションID1（Stage0 → Stage1）の番号")]
    const int MissionNumber1 = 1;
    [Tooltip("ミッションID2（Stage4 → Stage0）の番号")]
    const int MissionNumber2 = 2;
    [Tooltip("ミッションID3（Stage0 → Stage11）の番号")]
    const int MissionNumber3 = 3;

    void Awake()
    {
        //staticな変数instanceはメモリ領域は確保されていますが、初回では中身が入っていないので、中身を入れます。
        if (singletonInstance == null)
        {
            singletonInstance = this;//thisというのは自分自身のインスタンスという意味になります。この場合、Playerのインスタンスという意味になります。
            DontDestroyOnLoad(this.gameObject);//シーンを切り替えた時に破棄しない
        }
        else
        {
            Destroy(this.gameObject);//中身がすでに入っていた場合、自身のインスタンスがくっついているゲームオブジェクトを破棄します。
        }

        Load();
    }

    /// <summary>
    /// セーブ
    /// </summary>
    public void Save()
    {
        Debug.Log("<color=cyan>ミッションマネージャーセーブ</color>");
        ES3.Save<bool>("MissionID0", missionID0);
        ES3.Save<bool>("MissionID1", missionID1);
        ES3.Save<bool>("MissionID2", missionID2);
        ES3.Save<bool>("MissionID3", missionID3);
    }

    /// <summary>
    /// ロード
    /// </summary>
    void Load()
    {
        Debug.Log("<color=red>isFirstLoad : " + isFirstLoad + "</color>");
        if (isFirstLoad == false)
        {
            return;
        }
        isFirstLoad = false;

        Debug.Log("<color=purple>ミッションマネージャーロード</color>");
        missionID0 = ES3.Load<bool>("MissionID0", false);
        Debug.Log("<color=purple>ミッションID0 : " + missionID0 + "</color>");
        missionID1 = ES3.Load<bool>("MissionID1", false);
        Debug.Log("<color=purple>ミッションID1 : " + missionID1 + "</color>");
        missionID2 = ES3.Load<bool>("MissionID2", false);
        Debug.Log("<color=purple>ミッションID2 : " + missionID2 + "</color>");
        missionID3 = ES3.Load<bool>("MissionID3", false);
        Debug.Log("<color=purple>ミッションID3 : " + missionID3 + "</color>");
    }

    void Start()
    {
        Debug.Log("<color=green>ミッションID0 : " + missionID0 + "</color>");
        Debug.Log("<color=green>ミッションID1 : " + missionID1 + "</color>");
        Debug.Log("<color=green>ミッションID2 : " + missionID2 + "</color>");
        Debug.Log("<color=green>ミッションID3 : " + missionID3 + "</color>");
    }

    /// <summary>
    /// ミッション検索リスト
    /// </summary>
    /// <param name="computerTYPE">コンピュータータイプ</param>
    /// <returns>ミッションリスト</returns>
    public List<MasterMissionEntity> MissionSerchList(EnumManager.StageTYPE currentComputerStageNumber)//2
    {
        //引数のコンピュータータイプからマスターデータのミッション情報を照らし合わせて、StartComputerStageNumberと一致したコンピュータータイプの情報を全て取得する
        List<MasterMissionEntity> result = MasterMission.Sheet1.Where((MasterMissionEntity excelLine) => excelLine.StartComputerStageNumber == currentComputerStageNumber).ToList();

        if (result == null)
        {
            Debug.Log("<color=red>マスターデータのミッション情報がnull</color>");
        }

        return result;
    }

    /// <summary>
    /// ミッション
    /// </summary>
    /// <param name="currentComputerStageNumber">現在のコンピューターステージ番号</param>
    /// <param name="computerTransform">使っているコンピューター（キーボードを打つ音を鳴らす位置）</param>
    public void Mission(EnumManager.StageTYPE currentComputerStageNumber, Transform computerTransform)//7
    {
        Debug.Log("<color=red>ミッションID0 : " + missionID0 + "</color>");
        Debug.Log("<color=red>ミッションID1 : " + missionID1 + "</color>");
        Debug.Log("<color=red>ミッションID2 : " + missionID2 + "</color>");
        Debug.Log("<color=red>ミッションID3 : " + missionID3 + "</color>");
        if (isMissionActive == true)//ミッション中の場合
        {
            if (currentComputerStageNumber == EndComputerStageNumber)
            {
                Debug.Log("<color=blue>ミッション終了</color>");
                ComputerMenuPresenter.SingletonInstance.ShowMissionResult();//20
                //コンピューターの画面が開くので、キーボードを打つ音を、使っているコンピューターの位置で鳴らす
                SoundManager.SingletonInstance.ComputerUseSEPool.GetGameObject(computerTransform);
                MissionIDUpdate();
                MissionReset();//21
                SaveAndLoadDataManager.SingletonInstance.AllManagerSave();
                ChangeSceneManager.SingletonInstance.GameClear();
            }
            else
            {
                Debug.Log("<color=red>目的のコンピューターではない</color>");
            }
        }
        else if (isMissionActive == false)//ミッション中でない場合
        {
            SaveAndLoadDataManager.SingletonInstance.AllManagerSave();
            ComputerMenuPresenter.SingletonInstance.ShowComputerMenu();//8
            //コンピューターの画面が開くので、キーボードを打つ音を、使っているコンピューターの位置で鳴らす
            SoundManager.SingletonInstance.ComputerUseSEPool.GetGameObject(computerTransform);
        }
    }

    /// <summary>
    /// ミッションIDの状態を更新
    /// </summary>
    void MissionIDUpdate()
    {
        Debug.Log("<color=blue>ミッションID0 : " + missionID0 + "</color>");
        Debug.Log("<color=blue>ミッションID1 : " + missionID1 + "</color>");
        Debug.Log("<color=blue>ミッションID2 : " + missionID2 + "</color>");
        Debug.Log("<color=blue>ミッションID3 : " + missionID3 + "</color>");
        if (currentMissionID == MissionNumber0)
        {
            missionID0 = true;
        }
        else if (currentMissionID == MissionNumber1)
        {
            missionID1 = true;
        }
        else if (currentMissionID == MissionNumber2)
        {
            missionID2 = true;
        }
        else if (currentMissionID == MissionNumber3)
        {
            missionID3 = true;
        }
    }

    /// <summary>
    /// ミッションがクリアされているかどうかの判定
    /// </summary>
    /// <param name="missionID"></param>
    /// <returns></returns>
    public bool IsMissionIDClearCheck(int missionID)
    {
        Debug.Log("<color=yellow>ミッションID0 : " + missionID0 + "</color>");
        Debug.Log("<color=yellow>ミッションID1 : " + missionID1 + "</color>");
        Debug.Log("<color=yellow>ミッションID2 : " + missionID2 + "</color>");
        Debug.Log("<color=yellow>ミッションID3 : " + missionID3 + "</color>");
        if (missionID == MissionNumber0)
        {
            return missionID0;
        }
        else if (missionID == MissionNumber1)
        {
            return missionID1;
        }
        else if (missionID == MissionNumber2)
        {
            return missionID2;
        }
        else if (missionID == MissionNumber3)
        {
            return missionID3;
        }
        else
        {
            Debug.LogError("ミッションIDの値が不正です。");
            return false;
        }
    }

    /// <summary>
    /// ミッションの状態をリセット
    /// </summary>
    void MissionReset()//21
    {
        isMissionActive = false;
        currentMissionID = -1;
        ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.MapUI.SetEndComputerStageNumber(-1);
    }
}
