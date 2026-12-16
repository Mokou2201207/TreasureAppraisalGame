using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// オークション結果の手紙の、売上を変えるアイテムの行
/// ・持っている枚数を「所持 ○」で出す
/// ・使うボタンを押すと1枚使って、売上の合計を変える
///   いつも同じ倍率（コインのカード：1.5倍）か、一か八か（2倍か半分）を選べる
/// ・手紙1通で使えるアイテムは1つだけ（ほかの行も押せなくなる）。受け取ったら次の日にまた使える
/// この行の一番上の物に付ける
/// </summary>
public class AuctionBonusUI : MonoBehaviour
{
    public enum BonusType
    {
        Fixed,    // いつも同じ倍率
        Gamble,   // 一か八か（成功か失敗）
    }

    [Header("この行のカードのデータ（Coins や Dice など）")]
    [SerializeField] private ItemCardData bonusCard;

    [Header("効果の種類")]
    [SerializeField] private BonusType bonusType = BonusType.Fixed;

    [Header("Fixed：売上を何倍にするか")]
    [SerializeField] private float multiplier = 1.5f;

    [Header("Gamble：成功したら何倍・失敗したら何倍・成功する確率（%）")]
    [SerializeField] private float successMultiplier = 2f;
    [SerializeField] private float failMultiplier = 0.5f;
    [Range(0f, 100f)][SerializeField] private float successRate = 50f;

    [Header("使ったときに出す文字（{0} に倍率が入る）")]
    [SerializeField] private string usedMessage = "コインのカード使用！ ×{0}";
    [SerializeField] private string successMessage = "大成功！ 売上 ×{0}";
    [SerializeField] private string failMessage = "失敗… 売上 ×{0}";

    [Header("持っている枚数を出す文字")]
    [SerializeField] private Text countText;

    [Header("使うボタン")]
    [SerializeField] private Button useButton;

    [Header("使ったときに出す文字（任意）")]
    [SerializeField] private Text messageText;

    [Header("使ったあと・持っていないときの行の薄さ（1 がそのまま）")]
    [Range(0f, 1f)][SerializeField] private float disabledAlpha = 0.5f;

    [Header("音（任意）")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("使ったとき（Gamble では成功したとき）")]
    [SerializeField] private AudioClip useSE;
    [Tooltip("Gamble で失敗したとき")]
    [SerializeField] private AudioClip failSE;

    private CanvasGroup group;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
    }

    private void Update()
    {
        AuctionResultUI result = AuctionResultUI.Instance;
        bool used = result != null && result.BonusUsed;
        int count = ShopItemBag.GetCount(bonusCard);

        if (countText != null) countText.text = "所持 " + count;

        // 持っていて、この手紙でまだ何も使っていないときだけ押せる
        bool canUse = count > 0 && !used;
        if (useButton != null) useButton.interactable = canUse;
        group.alpha = canUse ? 1f : disabledAlpha;

        // この行のアイテムを使ったときだけ文字を出す（受け取ったら消える）
        if (messageText != null)
        {
            bool mine = used && result.UsedBonusCard == bonusCard;
            messageText.text = mine ? MakeMessage(result.BonusMultiplier) : "";
        }
    }

    // 使ったときの文字を作る
    private string MakeMessage(float m)
    {
        string format = usedMessage;
        if (bonusType == BonusType.Gamble) format = m >= 1f ? successMessage : failMessage;
        return string.Format(format, m);
    }

    /// <summary>
    /// 使うボタンから呼ぶ
    /// </summary>
    public void UseBonus()
    {
        AuctionResultUI result = AuctionResultUI.Instance;
        if (result == null || result.BonusUsed) return;
        if (!ShopItemBag.Use(bonusCard)) return;   // 持っていない

        float m = multiplier;
        bool success = true;
        if (bonusType == BonusType.Gamble)
        {
            success = Random.Range(0f, 100f) < successRate;
            m = success ? successMultiplier : failMultiplier;
        }

        result.ApplyMultiplier(m, bonusCard);

        // チュートリアル：報酬が1.5倍になるアイテムのボタンを押した
        if (bonusType == BonusType.Fixed) TutorialManager.Complete("push_bonuspoint");

        AudioClip clip = success ? useSE : failSE;
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }
}
