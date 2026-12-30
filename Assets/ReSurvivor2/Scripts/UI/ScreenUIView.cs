using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// スケルトンコード
/// スクリーンUIビュー
/// MVPパターンのView担当
/// </summary>
public class ScreenUIView : MonoBehaviour
{
    [Header("照準")]

    [Tooltip("クロスヘアー")]
    [SerializeField] Image imageCrosshair;

    [Tooltip("ヒットレティクル")]
    [SerializeField] Image imageHitReticule;
    public Image ImageHitReticule => imageHitReticule;

    [Header("武器クイックセレクト")]
    [Tooltip("武器切り替え時に一時的に表示する十字キーの武器UI全体（CanvasGroupのアルファ値でまとめてフェードする）")]
    [SerializeField] CanvasGroup weaponQuickSelect;
    public CanvasGroup WeaponQuickSelect => weaponQuickSelect;

    [Tooltip("十字キー右：ハンドガンのスロット")]
    [SerializeField] WeaponQuickSelectSlot handGunSlot;
    public WeaponQuickSelectSlot HandGunSlot => handGunSlot;

    [Tooltip("十字キー左：アサルトライフルのスロット")]
    [SerializeField] WeaponQuickSelectSlot assaultRifleSlot;
    public WeaponQuickSelectSlot AssaultRifleSlot => assaultRifleSlot;

    [Tooltip("十字キー下：ショットガンのスロット")]
    [SerializeField] WeaponQuickSelectSlot shotGunSlot;
    public WeaponQuickSelectSlot ShotGunSlot => shotGunSlot;

    [Tooltip("十字キー上：地雷のスロット")]
    [SerializeField] WeaponQuickSelectSlot mineSlot;
    public WeaponQuickSelectSlot MineSlot => mineSlot;

    [Header("画面エフェクト")]
    [Tooltip("ダメージ画像エフェクト")]
    [SerializeField] Image imageDamage;
    public Image ImageDamage => imageDamage;

    [Tooltip("HP回復画像エフェクト")]
    [SerializeField] Image imageHpHeal;
    public Image ImageHpHeal => imageHpHeal;

    [Tooltip("スタミナ回復画像エフェクト")]
    [SerializeField] Image imageStaminaHeal;
    public Image ImageStaminaHeal => imageStaminaHeal;

    [Header("キルフラッシュ")]
    [Tooltip("キルフラッシュ画像（敵を倒した瞬間に画面のフチを光らせる）")]
    [SerializeField] Image imageKillFlash;
    public Image ImageKillFlash => imageKillFlash;

    [Tooltip("キルフラッシュの色（アルファ値は光った瞬間の濃さ）")]
    [SerializeField] Color killFlashColor = new Color(1.0f, 0.0f, 0.0f, 0.6f);
    public Color KillFlashColor => killFlashColor;

    [Tooltip("キルフラッシュが消えるまでの時間（秒）")]
    [SerializeField] float killFlashFadeTime = 0.5f;
    public float KillFlashFadeTime => killFlashFadeTime;

    [Header("ロード")]
    [Tooltip("ロード画面")]
    [SerializeField] Image panelLoading;
    public Image PanelLoading => panelLoading;

    [Tooltip("ロードスライダー")]
    [SerializeField] Slider sliderLoading;
    public Slider SliderLoading
    {
        get { return sliderLoading; }
        set { sliderLoading = value; }
    }

    [Header("フェード")]
    [Tooltip("フェード用画像")]
    [SerializeField] Image imageFade;
    public Image ImageFade => imageFade;

    [Header("ポーズUI")]
    [Tooltip("ポーズメニュー")]
    [SerializeField] PauseMenuView pauseMenuView;
    public PauseMenuView PauseMenuView => pauseMenuView;

    [Header("マップUI")]
    [Tooltip("マップイメージ")]
    [SerializeField] MapUI mapUI;
    public MapUI MapUI => mapUI;

    [Header("アイテム取得")]
    [Tooltip("アイテム取得ログ")]
    [SerializeField] ItemOutPutLog itemOutPutLog;
    public ItemOutPutLog ItemOutPutLog => itemOutPutLog;

    [Header("演出中に隠すHUD")]
    [Tooltip("敵の方向の表示・アイテム取得ログなど、演出（カットシーン）の間は隠すUI")]
    [SerializeField] CanvasGroup[] hudCanvasGroups;

    [Header("セーブ")]
    [Tooltip("セーブテキスト")]
    [SerializeField] TextMeshProUGUI saveNowText;
    public TextMeshProUGUI SaveNowText => saveNowText;

    void Start()
    {
        //ヒットレティクル
        imageHitReticule.color = Color.clear;

        //武器クイックセレクトUIを透明にする
        //非表示のアルファ値
        const float Weapon_Quick_Select_Hide_Alpha = 0.0f;
        weaponQuickSelect.alpha = Weapon_Quick_Select_Hide_Alpha;

        //ダメージ画像エフェクト
        imageDamage.color = Color.clear;

        //HP回復画像エフェクト
        imageHpHeal.color = Color.clear;

        //スタミナ回復画像エフェクト
        imageStaminaHeal.color = Color.clear;

        //キルフラッシュ画像
        imageKillFlash.color = Color.clear;

        //セーブ表示用テキストを透明にする
        saveNowText.color = new Color(saveNowText.color.r, saveNowText.color.g, saveNowText.color.b, 0f);
    }

    /// <summary>
    /// 演出中に隠すHUDのアルファ値を、まとめて決める
    /// </summary>
    /// <param name="alpha">アルファ値</param>
    public void SetHudAlpha(float alpha)
    {
        foreach (CanvasGroup hudCanvasGroup in hudCanvasGroups)
        {
            hudCanvasGroup.alpha = alpha;
        }
    }

    /// <summary>
    /// 照準とマップを隠す（構えたまま・マップを開いたまま演出が始まった時に、残らないようにする。照準は、構えている間は毎フレーム表示し直される）
    /// </summary>
    public void HideCrosshairAndMap()
    {
        imageCrosshair.gameObject.SetActive(false);
        mapUI.HideMap();
    }

    /// <summary>
    /// クロスヘア（レティクル）の表示/非表示かつ色の切り替え
    /// </summary>
    public void Crosshair(bool isAim, bool isTargetHit)
    {
        if (isAim == true)
        {
            imageCrosshair.gameObject.SetActive(true);

            if (isTargetHit == true)
            {
                imageCrosshair.color = new Color32(255, 0, 0, 150);
            }
            else
            {
                imageCrosshair.color = new Color32(255, 255, 255, 150);
            }

            return;
        }

        imageCrosshair.gameObject.SetActive(false);
    }
}
