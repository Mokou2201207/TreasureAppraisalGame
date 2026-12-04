using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 「会計する」を押したら、請求書を出す
/// 開くは Open()、閉じるは Close()、買うは Buy()（ボタンやイベントから呼ぶ）
/// このスクリプトは「会計する」ボタンなど、いつも表示されている物に付ける
/// </summary>
public class InvoiceUI : MonoBehaviour
{
    [Header("請求書のパネル")]
    [SerializeField] private GameObject invoicePanel;

    [Header("カードを並べている ShopCardSpawner")]
    [SerializeField] private ShopCardSpawner spawner;

    [Header("金額を出す文字（請求書の 0$）")]
    [SerializeField] private Text amountText;

    [Header("店長のセリフ（ShopkeeperTalk・任意）")]
    [SerializeField] private ShopkeeperTalk talk;

    [Header("効果音")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("買ったとき")]
    [SerializeField] private AudioClip buySE;
    [Tooltip("請求書の「閉じる」を押したとき")]
    [SerializeField] private AudioClip backSE;

    [Header("出てくる演出の時間（秒）")]
    [SerializeField] private float popTime = 0.15f;
    [Header("出るときの最初の大きさ（1 が普通の大きさ）")]
    [SerializeField] private float startScale = 0.9f;

    // 請求書を開いているかどうか
    public static bool IsInvoiceOpenNow { get; private set; }

    private CanvasGroup group;
    private Coroutine popRoutine;

    private void Awake()
    {
        if (invoicePanel == null) return;

        // ふわっと出すために CanvasGroup を使う（なければ付ける）
        group = invoicePanel.GetComponent<CanvasGroup>();
        if (group == null) group = invoicePanel.AddComponent<CanvasGroup>();

        // 最初は隠しておく
        invoicePanel.SetActive(false);
        IsInvoiceOpenNow = false;
    }

    /// <summary>
    /// 請求書を出す（「会計する」ボタンから呼ぶ）
    /// </summary>
    public void Open()
    {
        if (invoicePanel == null) return;

        // 何も選んでいないときは、請求書を出さずに店長がひとこと
        if (spawner != null && spawner.GetSelectedCount() == 0)
        {
            if (talk != null) talk.SayNothingSelected();
            return;
        }

        invoicePanel.SetActive(true);
        invoicePanel.transform.SetAsLastSibling();
        IsInvoiceOpenNow = true;

        // 選んだカードの合計を、請求書に出す
        int total = spawner != null ? spawner.GetSelectedTotal() : 0;
        if (amountText != null) amountText.text = total + "$";

        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = StartCoroutine(Pop());
    }

    /// <summary>
    /// 請求書を閉じる（「閉じる」ボタンや、店を閉じたときに呼ぶ）
    /// </summary>
    public void Close()
    {
        if (invoicePanel == null) return;

        if (popRoutine != null) StopCoroutine(popRoutine);
        invoicePanel.SetActive(false);
        IsInvoiceOpenNow = false;
    }

    /// <summary>
    /// 請求書から戻る（「閉じる」ボタンから呼ぶ。音を鳴らしてから閉じる）
    /// </summary>
    public void Back()
    {
        PlaySE(backSE);
        Close();
    }

    /// <summary>
    /// 選んだカードを買う（「買う」ボタンから呼ぶ）
    /// </summary>
    public void Buy()
    {
        if (spawner == null) return;

        if (spawner.GetSelectedCount() == 0)
        {
            return;
        }

        if (spawner.BuySelected())
        {
            // 買えたら請求書を閉じて、店長がお礼を言う
            Close();
            PlaySE(buySE);
            if (talk != null) talk.SayBuy();
        }
        else
        {
            Debug.Log("お金が足りない");
        }
    }

    // 小さく薄い状態から、ふわっと出す
    private IEnumerator Pop()
    {
        Transform tr = invoicePanel.transform;
        float t = 0f;

        while (t < popTime)
        {
            t += Time.unscaledDeltaTime;
            float rate = Mathf.Clamp01(t / popTime);

            group.alpha = rate;
            tr.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, rate);
            yield return null;
        }

        group.alpha = 1f;
        tr.localScale = Vector3.one;
        popRoutine = null;
    }

    // 効果音を鳴らす（AudioSource か音が空なら鳴らさない）
    private void PlaySE(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }
}
