using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// </summary>
public class InteractObjectNotification : MonoBehaviour
{
    /// <summary>
    /// プレイヤーのタグ
    /// </summary>
    readonly string TAG_PLAYER = "Player";

    [Tooltip("通知アイコンのUI")]
    [SerializeField] UnityEngine.UI.Image currentButtonUI;
    [Tooltip("キーボード用のボタン画像")]
    [SerializeField] Sprite spriteKeyboard;

    [Tooltip("上下の振幅")]
    [SerializeField] float amplitude = 10.0f;
    [Tooltip("周期")]
    [SerializeField] float timeSpan = 2.0f;

    /// <summary>
    /// 通知アイコンの初期位置
    /// </summary>
    RectTransform startRectTransform;

    void Start()
    {
        currentButtonUI.sprite = spriteKeyboard;
        startRectTransform = currentButtonUI.rectTransform;
        StartCoroutine(UpdateNotification());
    }

    void OnTriggerEnter(Collider collider)
    {
        if (collider.gameObject.CompareTag(TAG_PLAYER))
        {

        }
    }

    void OnTriggerExit(Collider collider)
    {
        if (collider.gameObject.CompareTag(TAG_PLAYER))
        {

        }
    }

    /// <summary>
    /// 通知アイコンの更新
    /// </summary>
    IEnumerator UpdateNotification()
    {
        while (true)
        {
            MoveNotification();

            yield return null;
        }
    }

    /// <summary>
    /// 通知アイコンを上下に移動させる
    /// </summary>
    void MoveNotification()
    {
        float posY = amplitude * Mathf.Sin(2 * Mathf.PI * Time.time / timeSpan);
        currentButtonUI.rectTransform.anchoredPosition = new Vector2(startRectTransform.anchoredPosition.x, posY);
    }
}


