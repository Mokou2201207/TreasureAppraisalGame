using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 人工知能を活用したお客さんとの交渉管理スクリプト※AI担当
/// </summary>
public class NegotiationManager : MonoBehaviour
{
    public static NegotiationManager Instance { get; private set; }

    [Header("交渉パラメータ・UI設定")]
    [Tooltip("交渉パネル")]
    [SerializeField] private GameObject appraisalAcceptancePanel;
    [Tooltip("交渉の成功確率を表示するテキスト")]
    [SerializeField] private Text failureRateText;
    [Tooltip("現在の交渉提示額を表示するテキスト")]
    [SerializeField] private Text negotiationPriceText;
    [Tooltip("交渉値段を1000$上げるボタン")]
    [SerializeField] private Button increasePriceButton;
    [Tooltip("交渉値段を1000$下げるボタン")]
    [SerializeField] private Button decreasePriceButton;
    [Tooltip("提示額で取引してお客さんを帰すボタン")]
    [SerializeField] private Button sendButton;
    [Tooltip("買い取らずにお客さんを帰らせるボタン（お金が足りないとき用。評価が下がる）")]
    [SerializeField] private Button sendHomeButton;
    [Tooltip("お客さんを帰らせたときの音")]
    [SerializeField] private AudioClip sendHomeSE;

    [Header("失敗確率計算設定")]
    [Tooltip("ここまでの値引きなら失敗しない割合（0.1 = 1割引きまで安全）")]
    [SerializeField, Range(0f, 0.9f)] private float safeDiscountRate = 0.1f;
    [Tooltip("失敗確率の上がり方（1 = まっすぐ。大きいほど、少しの値引きは安全で、大きく値引くと急に上がる）")]
    [SerializeField, Range(0.5f, 3f)] private float failureCurvePower = 1f;

    [Header("鑑定料設定")]
    [Tooltip("1回の鑑定でかかる鑑定料（交渉が決裂しても支払う）")]
    [SerializeField] private int appraisalFee = 2000;
    [Tooltip("鑑定料（金額だけ）を表示するテキスト")]
    [SerializeField] private Text appraisalFeeText;

    [Header("支払いの表示")]
    [Tooltip("支払い（交渉値段＋鑑定料）を表示するテキスト")]
    [SerializeField] private Text totalPriceText;
    [Tooltip("お金が足りないときだけ出す物（「お金が足りません」の文字など）")]
    [SerializeField] private GameObject notEnoughMoneyObject;
    [Tooltip("お金が足りないときの文字の色")]
    [SerializeField] private Color notEnoughColor = new Color(0.94f, 0.27f, 0.24f);

    // 支払いの、ふだんの文字の色（最初の色を覚えておく）
    private Color totalNormalColor;
    private bool colorsSaved = false;

    // 今の鑑定料
    public int AppraisalFee => appraisalFee;

    // 交渉パネルを開いているかどうか
    public bool IsNegotiating => appraisalAcceptancePanel != null && appraisalAcceptancePanel.activeSelf;

    // 現在の交渉提示金額
    private float currentNegotiationPrice = 0f;
    // 基準査定額
    private float baseAppraisalPrice = 0f;
    // 交渉結果の判定中かどうか
    private bool isResolving = false;
    // 交渉パネルを開いたフレーム（鑑定を終えた右クリックで、すぐ戻ってしまわないようにする）
    private int openedFrame = -1;

    // 交渉結果が出たときに成否と提示額を通知する
    public event Action<bool, float> OnNegotiationResolved;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        FindAppraisalAcceptancePanel();
        if (appraisalAcceptancePanel != null)
        {
            appraisalAcceptancePanel.SetActive(false);
        }

        SetupButtonListeners();
    }

    /// <summary>
    /// UIボタンのイベント登録
    /// </summary>
    private void SetupButtonListeners()
    {
        if (increasePriceButton != null)
        {
            increasePriceButton.onClick.RemoveListener(IncreaseNegotiationPrice);
            increasePriceButton.onClick.AddListener(IncreaseNegotiationPrice);
        }

        if (decreasePriceButton != null)
        {
            decreasePriceButton.onClick.RemoveListener(DecreaseNegotiationPrice);
            decreasePriceButton.onClick.AddListener(DecreaseNegotiationPrice);
        }

        if (sendButton != null)
        {
            sendButton.onClick.RemoveListener(OnSendButtonClicked);
            sendButton.onClick.AddListener(OnSendButtonClicked);
        }

        if (sendHomeButton != null)
        {
            sendHomeButton.onClick.RemoveListener(SendCustomerHome);
            sendHomeButton.onClick.AddListener(SendCustomerHome);
        }
    }

    /// <summary>
    /// パネルオブジェクトの自動検出
    /// </summary>
    private void FindAppraisalAcceptancePanel()
    {
        if (appraisalAcceptancePanel == null)
        {
            GameObject panelObj = GameObject.Find("AppraisalAcceptancePanel");
            if (panelObj != null)
            {
                appraisalAcceptancePanel = panelObj;
            }
        }

        if (appraisalAcceptancePanel != null)
        {
            // 各種UIの自動検索
            if (failureRateText == null) failureRateText = FindComponentInChildren<Text>(appraisalAcceptancePanel, "FailureRateText", "FailRateText", "FailureRate");
            if (negotiationPriceText == null) negotiationPriceText = FindComponentInChildren<Text>(appraisalAcceptancePanel, "NegotiationPriceText", "PriceText", "NegotiationPrice");
            if (increasePriceButton == null) increasePriceButton = FindComponentInChildren<Button>(appraisalAcceptancePanel, "IncreasePriceButton", "PriceUpButton", "UpButton");
            if (decreasePriceButton == null) decreasePriceButton = FindComponentInChildren<Button>(appraisalAcceptancePanel, "DecreasePriceButton", "PriceDownButton", "DownButton");
            if (sendButton == null) sendButton = FindComponentInChildren<Button>(appraisalAcceptancePanel, "SendButton", "DecideButton", "OkButton");
            if (appraisalFeeText == null) appraisalFeeText = FindComponentInChildren<Text>(appraisalAcceptancePanel, "AppraisalFeeText", "FeeText");
            if (sendHomeButton == null) sendHomeButton = FindComponentInChildren<Button>(appraisalAcceptancePanel, "SendHomeButton", "GoHomeButton", "RefuseButton");
        }
    }

    /// <summary>
    /// 子オブジェクトから名前候補でコンポーネントを検索
    /// </summary>
    private T FindComponentInChildren<T>(GameObject parent, params string[] candidateNames) where T : Component
    {
        T[] components = parent.GetComponentsInChildren<T>(true);
        foreach (var comp in components)
        {
            foreach (var name in candidateNames)
            {
                if (comp.gameObject.name.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    return comp;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// 鑑定終了時に交渉パネルを表示する処理
    /// </summary>
    public void ShowAppraisalAcceptancePanel()
    {
        if (appraisalAcceptancePanel == null)
        {
            FindAppraisalAcceptancePanel();
        }

        if (appraisalAcceptancePanel != null)
        {
            appraisalAcceptancePanel.SetActive(true);
        }

        // 初期価格と基準額をInspectionManagerから反映
        if (InspectionManager.Instance != null)
        {
            currentNegotiationPrice = InspectionManager.Instance.CurrentCalculatedPrice;
            baseAppraisalPrice = currentNegotiationPrice;
        }

        isResolving = false;
        openedFrame = Time.frameCount;

        // UI表示を更新
        UpdateNegotiationUI();
        SetupButtonListeners();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (!IsNegotiating) return;

        // ESCの設定画面を閉じるとカーソルが固定されるので、交渉中は出し直す
        if (Time.timeScale > 0f && Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Input.GetMouseButtonDown(1) && Time.frameCount != openedFrame)
        {
            BackToInspection();
        }
    }

    /// <summary>
    /// 交渉をやめて鑑定に戻る処理
    /// </summary>
    public void BackToInspection()
    {
        if (isResolving || Time.timeScale == 0f) return;
        if (InspectionManager.Instance == null) return;

        HideAppraisalAcceptancePanel();
        InspectionManager.Instance.ReturnToInspection();
    }

    /// <summary>
    /// 現在の失敗確率を計算する処理
    /// </summary>
    public float CalculateFailureRate()
    {
        // 裏設定：チュートリアルの最初のお客さんは、成功率を最低でも1%にする（失敗率は最大99%）
        if (TutorialManager.IsPending("money_pay")) return Mathf.Min(CalculateNormalFailureRate(), 99f);
        return CalculateNormalFailureRate();
    }

    // ふだんの失敗確率
    private float CalculateNormalFailureRate()
    {
        // タダ（0$）なら、評価に関係なく必ず失敗
        if (currentNegotiationPrice <= 0f) return 100f;
        if (baseAppraisalPrice <= 0f) return 0f;

        // 基準の値段から何割値引きしているか（0 = 値引きなし、1 = タダ）
        float discount = 1f - currentNegotiationPrice / baseAppraisalPrice;

        // 安全な割合までは0%、そこからタダで100%になるように上がる
        float rate = 0f;
        if (discount > safeDiscountRate)
        {
            float k = Mathf.Clamp01((discount - safeDiscountRate) / (1f - safeDiscountRate));
            rate = Mathf.Pow(k, failureCurvePower) * 100f;
        }

        // 交渉のお香を使っていたら、失敗率を下げる
        if (rate > 0f && StallManager.NegotiationBoostCount > 0) rate -= StallManager.NegotiationBoostPercent;

        // お店の評価で少しだけ上下する（評価が低いと上がり、高いと下がる）
        if (rate > 0f && ReputationManager.Instance != null) rate += ReputationManager.Instance.NegotiationOffset;

        return Mathf.Clamp(rate, 0f, 100f);
    }

    /// <summary>
    /// 交渉UI（値段、失敗確率、残り回数）の表示更新
    /// </summary>
    private void UpdateNegotiationUI()
    {
        if (negotiationPriceText != null)
        {
            negotiationPriceText.text = $"{currentNegotiationPrice:N0}$";
        }

        if (appraisalFeeText != null)
        {
            appraisalFeeText.text = $"{appraisalFee:N0}$";
        }

        float failureRate = CalculateFailureRate();
        if (failureRateText != null)
        {
            failureRateText.text = $"{Mathf.RoundToInt(100f - failureRate)}%";
        }

        UpdatePaymentUI();
    }

    /// <summary>
    /// 支払い（交渉値段＋鑑定料）を出して、足りないときは赤くして買取を押せなくする処理
    /// </summary>
    private void UpdatePaymentUI()
    {
        // ふだんの文字の色を、最初に1回だけ覚えておく
        if (!colorsSaved)
        {
            if (totalPriceText != null) totalNormalColor = totalPriceText.color;
            colorsSaved = true;
        }

        int total = Mathf.RoundToInt(currentNegotiationPrice) + appraisalFee;
        int money = MonayManager.Instance != null ? MonayManager.Instance.CurrentMonay : int.MaxValue;
        bool isEnough = money >= total;

        if (totalPriceText != null)
        {
            totalPriceText.text = $"{total:N0}$";
            totalPriceText.color = isEnough ? totalNormalColor : notEnoughColor;
        }

        // 足りないときだけ「お金が足りません」を出して、買取を押せなくする
        if (notEnoughMoneyObject != null) notEnoughMoneyObject.SetActive(!isEnough);
        if (sendButton != null) sendButton.interactable = isEnough;
    }

    /// <summary>
    /// 鑑定料を変える処理（お客さんのレベルに合わせて外から設定する）
    /// </summary>
    public void SetAppraisalFee(int fee)
    {
        appraisalFee = Mathf.Max(0, fee);
        UpdateNegotiationUI();
    }

    /// <summary>
    /// 交渉値段を1000$上げる処理
    /// </summary>
    public void IncreaseNegotiationPrice()
    {
        if (isResolving) return;
        currentNegotiationPrice += 1000f;
        UpdateNegotiationUI();

        // チュートリアル：お金を調整した
        TutorialManager.Complete("money_adjustment");
    }

    /// <summary>
    /// 交渉値段を1000$下げる処理
    /// </summary>
    public void DecreaseNegotiationPrice()
    {
        if (isResolving) return;
        currentNegotiationPrice = Mathf.Max(0f, currentNegotiationPrice - 1000f);
        UpdateNegotiationUI();

        // チュートリアル：お金を調整した
        TutorialManager.Complete("money_adjustment");
    }

    /// <summary>
    /// 交渉パネルを非表示にする処理
    /// </summary>
    public void HideAppraisalAcceptancePanel()
    {
        if (appraisalAcceptancePanel != null)
        {
            appraisalAcceptancePanel.SetActive(false);
        }
    }

    /// <summary>
    /// 買い取らずにお客さんを帰らせる処理（鑑定料は取らない。お店の評価は下がる）
    /// </summary>
    public void SendCustomerHome()
    {
        if (isResolving || Time.timeScale == 0f) return;

        // チュートリアル：交渉のチュートリアル（お金を払う）が終わるまでは、帰らせられない
        if (TutorialManager.IsPending("money_pay")) return;

        isResolving = true;

        // 帰らせたときの音を鳴らす
        PlaySE(sendHomeSE);

        // お客さんを帰らせたので、お店の評価を下げる
        if (ReputationManager.Instance != null) ReputationManager.Instance.OnSendHome();

        // 鑑定の記録は使わないので捨てる
        if (InspectionManager.Instance != null)
        {
            InspectionManager.Instance.TakeAppraisalRecord();
            InspectionManager.Instance.FinishCustomerWithoutBuying();
        }
        else
        {
            HideAppraisalAcceptancePanel();
        }

        isResolving = false;
    }

    /// <summary>
    /// 送信ボタン押下時の処理
    /// </summary>
    public void OnSendButtonClicked()
    {
        if (isResolving) return;

        // チュートリアル：お金を調整するまでは、払えない
        if (TutorialManager.IsPending("money_adjustment")) return;
        isResolving = true;

        // 提示額で取引を確定し、お客さんを帰す
        ResolveNegotiation();
    }

    /// <summary>
    /// 失敗確率で交渉の成否を判定し、すぐにお客さんを帰す処理
    /// </summary>
    private void ResolveNegotiation()
    {
        int price = Mathf.RoundToInt(currentNegotiationPrice);
        int total = appraisalFee + price;

        // 鑑定料と提示額を合わせた金額が所持金に足りないときは交渉せず、値段を下げてもらう
        if (MonayManager.Instance != null && MonayManager.Instance.CurrentMonay < total)
        {
            isResolving = false;
            return;
        }

        float failureRate = CalculateFailureRate();
        bool isSuccess = UnityEngine.Random.Range(0f, 100f) >= failureRate;

        // 裏設定：チュートリアルの最初のお客さんは、必ず成功
        if (TutorialManager.IsPending("money_pay")) isSuccess = true;

        // チュートリアル：お金を払った
        TutorialManager.Complete("money_pay");
        // 交渉1回ぶんのお香の効果を使い切る
        StallManager.ConsumeNegotiationBoost();

        // 買い取りの成功・失敗で、お店の評価を変える
        if (ReputationManager.Instance != null) ReputationManager.Instance.OnPurchase(isSuccess);

        // 鑑定料は結果にかかわらず支払い、成立したときだけ提示額も支払う
        if (MonayManager.Instance != null)
        {
            MonayManager.Instance.SpendMonay(isSuccess ? total : appraisalFee);

            // 返金のカードを使っていたら、買い取れたときだけ1割戻る
            if (isSuccess) MonayManager.Instance.ApplyRefund(total);
        }

        // 買取成功・失敗のはんこを出す
        if (DealResultUI.Instance != null)
        {
            DealResultUI.Instance.Play(isSuccess, isSuccess ? total : appraisalFee);
        }

        // 鑑定結果を受け取り、成立したときだけ買取額を付けて持ち物に入れる
        PurchasedItem record = InspectionManager.Instance != null ? InspectionManager.Instance.TakeAppraisalRecord() : null;
        if (isSuccess && record != null && InventoryManager.Instance != null)
        {
            record.paidPrice = price;
            InventoryManager.Instance.AddItem(record);
        }

        OnNegotiationResolved?.Invoke(isSuccess, currentNegotiationPrice);

        if (InspectionManager.Instance != null)
        {
            if (isSuccess)
            {
                InspectionManager.Instance.BuyItemAndFinishCustomer();
            }
            else
            {
                InspectionManager.Instance.FinishCustomerWithoutBuying();
            }
        }

        isResolving = false;
    }

    /// <summary>
    /// 音を鳴らす処理（画面を閉じても音が止まらないように、音だけの別のオブジェクトで鳴らす）
    /// </summary>
    private void PlaySE(AudioClip clip)
    {
        if (clip == null) return;

        GameObject seObject = new GameObject("SE_" + clip.name);
        AudioSource source = seObject.AddComponent<AudioSource>();
        source.spatialBlend = 0f;
        source.PlayOneShot(clip);
        Destroy(seObject, clip.length + 0.5f);
    }
}
