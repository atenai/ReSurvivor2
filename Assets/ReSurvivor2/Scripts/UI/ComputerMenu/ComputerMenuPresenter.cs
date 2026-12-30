using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// スケルトンコード
/// コンピューターメニューを管理するマネージャークラス
/// MVPパターンのPresenter担当
/// </summary>
public class ComputerMenuPresenter : MonoBehaviour
{
    /// <summary> シングルトンで作成（ゲーム中に１つのみにする）</summary>
    static ComputerMenuPresenter singletonInstance = null;
    /// <summary>シングルトンのプロパティ</summary>
    public static ComputerMenuPresenter SingletonInstance => singletonInstance;

    [SerializeField] private ComputerMenuView computerMenuView;

    ComputerMenuModel computerMenuModel = new ComputerMenuModel();
    public ComputerMenuModel ComputerMenuModel => computerMenuModel;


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
    }

    void Start()
    {
        HideYesNoDialog();
    }

    /// <summary>
    /// ミッションメールを作成
    /// </summary>
    public void CreateMissionMail(List<MasterMissionEntity> missionList)//3
    {
        computerMenuModel.InitComputerMenuMissionList(missionList);//4
        computerMenuView.DestroyAllMailListContent();//5
        AddMailListContent();//6
    }

    /// <summary>
    /// メールリストに子オブジェクトコンテンツを追加
    /// </summary>
    void AddMailListContent()//6
    {
        for (int i = 0; i < computerMenuModel.MissionList.Count; i++)
        {
            MasterMissionEntity mission = computerMenuModel.MissionList[i];
            //プレハブをInstantiateしてContentの子オブジェクトに配置
            Mail mailGameObject = UnityEngine.Object.Instantiate(computerMenuView.MailPrefab, new Vector3(0, 0, 0), Quaternion.identity, computerMenuView.MailListContent.transform).GetComponent<Mail>();
            //目的地のエリアの名前は、マップと同じものを使う
            mailGameObject.Initialize(mission, ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.MapUI.GetAreaNode((int)mission.EndComputerStageNumber));
            computerMenuView.MailListContentList.Add(mailGameObject);
        }
    }

    /// <summary>
    /// コンピューターメニューの表示
    /// </summary>
    public void ShowComputerMenu()//8
    {
        computerMenuModel.CurrentMailListSelectedIndex = 0;
        ChangeColorMailListContentImage();//9
        ShowSelectedMail();

        computerMenuModel.IsComputerMenuActive = true;
        computerMenuView.PanelComputerMenu.gameObject.SetActive(true);
    }

    /// <summary>
    /// 選んでいるメールの中身（題名・本文・目的地・制限時間）を、画面の右側に表示する
    /// </summary>
    void ShowSelectedMail()
    {
        //エリアの名前は、マップと同じものを使う
        MapUI mapUI = ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.MapUI;
        computerMenuView.ShowCurrentArea(mapUI.GetCurrentAreaNode());

        //メールが1通もない時は、送り主・目的地のカード・ACCEPT MISSION のボタンを隠す
        bool isMissionExist = computerMenuModel.MissionList.Count != 0;
        computerMenuView.MissionParts.SetActive(isMissionExist);
        if (isMissionExist == false)
        {
            computerMenuView.MailTitleMessage.text = "-----";
            computerMenuView.MailMainMessage.text = "-----";
            return;
        }

        //メールメッセージ
        MasterMissionEntity mission = computerMenuModel.MissionList[computerMenuModel.CurrentMailListSelectedIndex];
        computerMenuView.MailTitleMessage.text = mission.MailTitleMessage;
        computerMenuView.MailMainMessage.text = mission.MailMainMessage;

        //目的地と制限時間（右側のカードと、「ミッションを開始しますか？」のダイアログの両方に出す）
        MapUI.AreaNode targetArea = mapUI.GetAreaNode((int)mission.EndComputerStageNumber);
        computerMenuView.MissionCard.Show(mission, targetArea);
        computerMenuView.YesNoDialogMissionText.text = MissionTextFormatter.GetAreaCode(targetArea) + " " + MissionTextFormatter.GetAreaNameJapanese(targetArea) + "　LIMIT " + MissionTextFormatter.GetLimitTime(mission);

        //選んでいるメールが、リストの見える範囲に入るようにする
        computerMenuView.ScrollToMail(computerMenuModel.CurrentMailListSelectedIndex);
    }

    /// <summary>
    /// メールリストの色変更
    /// </summary> 
    void ChangeColorMailListContentImage()//9
    {
        //メニューの見た目を更新
        for (int i = 0; i < computerMenuModel.MissionList.Count; i++)
        {
            //選択中の項目だけ赤くする
            computerMenuView.MailListContentList[i].SetSelected(i == computerMenuModel.CurrentMailListSelectedIndex);
        }
    }

    public void BeforeUpdate()//10
    {
        //リザルト表示中はメニューの操作を受け付けない
        if (computerMenuView.ResultImage.gameObject.activeSelf == true)
        {
            return;
        }

        UpdateComputerMenuSystem();//11
        if (computerMenuModel.SkipYesNoDialogInput == true)
        {
            // 表示直後のフレームは入力を消費して無視する
            computerMenuModel.SkipYesNoDialogInput = false;
        }
        else
        {
            UpdateYesNoDialog();//13
        }
    }

    /// <summary>
	/// コンピューターメニュー画面の更新
	/// </summary> 
	void UpdateComputerMenuSystem()//11
    {
        if (Input.GetKeyDown(KeyCode.B) || Input.GetButtonDown("XInput B"))
        {
            //コンピューターメニューを閉じる
            if (computerMenuModel.IsComputerMenuActive == true)
            {
                HideComputerMenu();
                return;
            }
        }

        if (computerMenuModel.MissionList.Count == 0)
        {
            return;
        }

        if (computerMenuModel.IsComputerMenuActive == false)
        {
            return;
        }

        if (computerMenuView.YesNoDialogImage.gameObject.activeSelf == true)
        {
            return;
        }

        //上下の矢印キーで選択を変更
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || XInputManager.SingletonInstance.XInputDPadHandler.UpDown)
        {
            computerMenuModel.CurrentMailListSelectedIndex--;
            if (computerMenuModel.CurrentMailListSelectedIndex < 0)
            {
                computerMenuModel.CurrentMailListSelectedIndex = computerMenuModel.MissionList.Count - 1;
            }
            ChangeColorMailListContentImage();
            ShowSelectedMail();
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || XInputManager.SingletonInstance.XInputDPadHandler.DownDown)
        {
            computerMenuModel.CurrentMailListSelectedIndex++;
            if (computerMenuModel.MissionList.Count <= computerMenuModel.CurrentMailListSelectedIndex)
            {
                computerMenuModel.CurrentMailListSelectedIndex = 0;
            }
            ChangeColorMailListContentImage();
            ShowSelectedMail();
        }

        //Enterキーで選択を確定
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetButtonDown("XInput A"))
        {
            //TODO : このダイアログはインスタンス生成するように改修する
            ShowYesNoDialog();//12
        }
    }


    /// <summary>
    /// YesNoダイアログを表示する
    /// TODO : このダイアログはインスタンス生成するように改修する
    /// </summary>
    void ShowYesNoDialog()//12
    {
        computerMenuModel.CurrentYesNoDialogSelectedIndex = 0;
        //前に開いた時の色が一瞬残らないように、表示する前に NO を選んだ見た目へ戻す
        ChangeYesNoDialogButton();
        computerMenuView.YesNoDialogImage.gameObject.SetActive(true);
        // ダイアログ表示直後のフレームでの決定入力を無視する
        computerMenuModel.SkipYesNoDialogInput = true;
    }

    /// <summary>
	/// YesNoダイアログの更新
	/// </summary>
	public void UpdateYesNoDialog()//13
    {
        if (computerMenuView.YesNoDialogImage.gameObject.activeSelf == false)
        {
            return;
        }

        //左右の矢印キーで選択を変更
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || XInputManager.SingletonInstance.XInputDPadHandler.LeftDown)
        {
            computerMenuModel.CurrentYesNoDialogSelectedIndex--;
            if (computerMenuModel.CurrentYesNoDialogSelectedIndex < 0)
            {
                computerMenuModel.CurrentYesNoDialogSelectedIndex = computerMenuView.YesNoButtons.Length - 1;
            }
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || XInputManager.SingletonInstance.XInputDPadHandler.RightDown)
        {
            computerMenuModel.CurrentYesNoDialogSelectedIndex++;
            if (computerMenuView.YesNoButtons.Length <= computerMenuModel.CurrentYesNoDialogSelectedIndex)
            {
                computerMenuModel.CurrentYesNoDialogSelectedIndex = 0;
            }
        }
        ChangeYesNoDialogButton();//14

        //Enterキーで選択を確定
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetButtonDown("XInput A"))
        {
            ExecuteYesNoDialogAction();//15
        }
    }

    /// <summary>
    /// YesNoDialogのボタンの色を変える
    /// </summary> 
    void ChangeYesNoDialogButton()//14
    {
        //メニューの見た目を更新
        for (int i = 0; i < computerMenuView.YesNoButtons.Length; i++)
        {
            //選択中のボタンだけ赤くする
            computerMenuView.YesNoButtons[i].SetSelected(i == computerMenuModel.CurrentYesNoDialogSelectedIndex);
        }
    }


    /// <summary>
    /// YesNoダイアログの決定
    /// </summary>
    void ExecuteYesNoDialogAction()//15
    {
        switch (computerMenuModel.CurrentYesNoDialogSelectedIndex)
        {
            case 0:
                //No
                HideYesNoDialog();
                break;
            case 1:
                //Yes
                ExecuteComputerMenuAction();//16
                HideYesNoDialog();
                break;
        }
    }

    /// <summary>
    /// コンピューターメニューアクションの実行
    /// </summary>
    void ExecuteComputerMenuAction()//16
    {
        ExecuteMission();//17
        HideComputerMenu();//18
    }

    /// <summary>
    /// ミッション実行
    /// </summary>
    void ExecuteMission()//17
    {
        //↓ここをミッションごとに変えるようにする必要がある
        //各ComputerTYPEに紐づいたミッションリストを取得して、そこから選択されたミッション内容を↓に反映すればいい
        MasterMissionEntity result = computerMenuModel.MissionList[computerMenuModel.CurrentMailListSelectedIndex];
        //ミッション開始
        if (result != null)
        {
            Debug.Log("<color=red>ミッション開始</color>");
            MissionManager.SingletonInstance.IsMissionActive = true;
            MissionManager.SingletonInstance.CurrentMissionID = result.MissionID;
            MissionManager.SingletonInstance.EndComputerStageNumber = result.EndComputerStageNumber;
            TimerManager.SingletonInstance.Minute = result.Minute;
            TimerManager.SingletonInstance.Seconds = result.Seconds;
            ScreenUIManagerPresenter.SingletonInstance.ScreenUIView.MapUI.SetEndComputerStageNumber((int)result.EndComputerStageNumber);
        }
    }

    /// <summary>
    /// コンピューターメニューの非表示
    /// </summary>
    public void HideComputerMenu()//18
    {
        HideYesNoDialog();//19
        computerMenuModel.IsComputerMenuActive = false;
        computerMenuView.PanelComputerMenu.gameObject.SetActive(false);
    }

    /// <summary>
    /// YesNoダイアログを非表示にする
    /// </summary>
    void HideYesNoDialog()//19
    {
        computerMenuModel.CurrentYesNoDialogSelectedIndex = 0;
        computerMenuView.YesNoDialogImage.gameObject.SetActive(false);
    }

    /// <summary>
    /// ミッションのリザルト画面を表示する
    /// </summary>
    public void ShowMissionResult(float staySeconds = 1f, float fadeDuration = 0.5f)//20
    {
        computerMenuModel.IsComputerMenuActive = true;

        // 既存のTweenを停止
        computerMenuView.ResultImage.DOKill();

        // 有効化して透明から開始
        computerMenuView.ResultImage.gameObject.SetActive(true);
        computerMenuView.ResultImage.color = new Color(computerMenuView.ResultImage.color.r, computerMenuView.ResultImage.color.g, computerMenuView.ResultImage.color.b, 0f);

        // シーケンス: フェードイン -> 指定秒数待機 -> フェードアウト -> 非表示 + コンピュータメニュー表示
        Sequence seq = DOTween.Sequence();
        seq.Append(computerMenuView.ResultImage.DOFade(0.2f, fadeDuration));
        seq.AppendInterval(staySeconds);
        seq.Append(computerMenuView.ResultImage.DOFade(0f, fadeDuration));
        seq.OnComplete(() =>
        {
            computerMenuView.ResultImage.gameObject.SetActive(false);
            ShowComputerMenu();
        });
        seq.Play();
    }
}
