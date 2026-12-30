using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// スケルトンコード
/// コンピューターメニュービュー
/// MVPパターンのView担当
/// </summary>
public class ComputerMenuView : MonoBehaviour
{
    [Header("コンピューターUI")]
    [Tooltip("コンピューターメニューパネル")]
    [SerializeField] Image panelComputerMenu;
    public Image PanelComputerMenu => panelComputerMenu;
    [Tooltip("メールリストコンテンツ")]
    [SerializeField] GameObject mailListContent;
    public GameObject MailListContent => mailListContent;
    [Tooltip("メールプレハブ")]
    [SerializeField] GameObject mailPrefab;
    public GameObject MailPrefab => mailPrefab;
    [Tooltip("メールメッセージタイトル")]
    [SerializeField] Text mailTitleMessage;
    public Text MailTitleMessage => mailTitleMessage;
    [Tooltip("メールメッセージ本文")]
    [SerializeField] Text mailMainMessage;
    public Text MailMainMessage => mailMainMessage;
    [Tooltip("今いるエリアの名前（画面の右上。例: AREA 00 : HOME BASE）")]
    [SerializeField] TextMeshProUGUI textCurrentArea;
    [Tooltip("メールの宛先（例: TO : AREA 00）")]
    [SerializeField] TextMeshProUGUI textReceiver;
    [Tooltip("メールがある時だけ表示する部品の親（送り主・目的地のカード・ACCEPT MISSION のボタン）")]
    [SerializeField] GameObject missionParts;
    /// <summary> メールがある時だけ表示する部品の親 </summary>
    public GameObject MissionParts => missionParts;
    [Tooltip("目的地の写真と制限時間のカード")]
    [SerializeField] MailMissionCard missionCard;
    /// <summary> 目的地の写真と制限時間のカード </summary>
    public MailMissionCard MissionCard => missionCard;

    [Tooltip("Yes/Noダイアログ")]
    [SerializeField] Image yesnoDialogImage;
    public Image YesNoDialogImage => yesnoDialogImage;
    [Tooltip("Yes/Noダイアログに出す、目的地と制限時間の文字")]
    [SerializeField] Text yesnoDialogMissionText;
    /// <summary> Yes/Noダイアログに出す、目的地と制限時間の文字 </summary>
    public Text YesNoDialogMissionText => yesnoDialogMissionText;
    [Tooltip("Yes/Noボタンのリスト（NO、YES の順）")]
    [SerializeField] YesNoDialogButton[] yesnoButtons;
    /// <summary> Yes/Noボタンのリスト（NO、YES の順） </summary>
    public YesNoDialogButton[] YesNoButtons => yesnoButtons;

    [Tooltip("リザルト画面")]
    [SerializeField] Image resultImage;
    public Image ResultImage => resultImage;

    /// <summary> メールリストのコンテンツリスト </summary>
    List<Mail> mailListContentList = new List<Mail>();
    public List<Mail> MailListContentList => mailListContentList;

    void Start()
    {
        panelComputerMenu.gameObject.SetActive(false);

        // リザルト画像は初期で非表示・透明にしておく
        resultImage.color = new Color(resultImage.color.r, resultImage.color.g, resultImage.color.b, 0f);
        resultImage.gameObject.SetActive(false);
    }

    /// <summary>
    /// メールリストの全ての子オブジェクトコンテンツを破棄
    /// </summary>
    public void DestroyAllMailListContent()//5
    {
        foreach (Transform mailContent in mailListContent.transform)
        {
            UnityEngine.Object.Destroy(mailContent.gameObject);
        }
        mailListContentList.Clear();
    }

    /// <summary>
    /// 今いるエリアの名前を、画面の右上と、メールの宛先に表示する
    /// </summary>
    /// <param name="currentArea">今いるエリア（マップにないエリアは null）</param>
    public void ShowCurrentArea(MapUI.AreaNode currentArea)
    {
        textCurrentArea.text = MissionTextFormatter.GetAreaTitle(currentArea);
        textReceiver.text = "TO : " + MissionTextFormatter.GetAreaCode(currentArea);
    }

    /// <summary>
    /// メールの数が多くて画面からはみ出す時に、選んでいるメールが見えるところまでリストを動かす
    /// </summary>
    /// <param name="mailIndex">選んでいるメールの番号（0から）</param>
    public void ScrollToMail(int mailIndex)
    {
        RectTransform content = (RectTransform)mailListContent.transform;
        //リストが見えている範囲（Contentの親のViewport）の高さ
        float viewHeight = ((RectTransform)content.parent).rect.height;
        //リストの上の端から、選んでいるメールの下の端までの長さ
        int mailCount = mailIndex + 1;
        float mailBottom = mailCount * ((RectTransform)mailListContentList[mailIndex].transform).rect.height;
        //見えている範囲からはみ出した分だけ、リストを上へ動かす（はみ出していない時は 0 = 元の位置）
        float scrollY = Mathf.Max(0.0f, mailBottom - viewHeight);
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, scrollY);
    }
}
