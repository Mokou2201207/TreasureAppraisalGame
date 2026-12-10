using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// オークション結果の手紙の、売上アップのアイテムの行
/// ・持っている枚数を文字に出す
/// ・使うボタンを押すと1枚使って、売上の合計を何倍かにする（1通に1回だけ）
/// この行の一番上の物に付ける
/// </summary>
public class AuctionBonusUI : MonoBehaviour
{
    [Header("売上アップのカードのデータ（Assets/Data/Card/Coins）")]
    [SerializeField] private ItemCardData bonusCard;

    [Header("売上を何倍にするか")]
    [SerializeField] private float multiplier = 1.5f;

    [Header("持っている枚数を出す文字")]
    [SerializeField] private Text countText;

    [Header("使うボタン")]
    [SerializeField] private Button useButton;

    [Header("使ったときに出す文字（任意）")]
    [SerializeField] private Text messageText;

    [Header("使ったあと・持っていないときの行の薄さ（1 がそのまま）")]
    [Range(0f, 1f)][SerializeField] private float disabledAlpha = 0.5f;

    [Header("使ったときの音（任意）")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip useSE;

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

        // 持っていて、まだ使っていないときだけ押せる
        bool canUse = count > 0 && !used;
        if (useButton != null) useButton.interactable = canUse;
        group.alpha = canUse ? 1f : disabledAlpha;

        // 使ったら文字を出す（新しい手紙では消す）
        if (messageText != null) messageText.text = used ? "コインのカード使用！ ×" + multiplier : "";
    }

    /// <summary>
    /// 使うボタンから呼ぶ
    /// </summary>
    public void UseBonus()
    {
        AuctionResultUI result = AuctionResultUI.Instance;
        if (result == null || result.BonusUsed) return;
        if (!ShopItemBag.Use(bonusCard)) return;   // 持っていない

        result.ApplyMultiplier(multiplier);
        if (audioSource != null && useSE != null) audioSource.PlayOneShot(useSE);
    }
}
