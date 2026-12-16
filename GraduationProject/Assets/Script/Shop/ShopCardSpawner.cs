using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 店員さんを開いたとき、今日の購入一覧のカードを並べる
/// 枚数は1〜8枚、平均5枚のランダム。一日に一回だけ決め直す（RollForNewDayで予約）
/// 選んだカードの合計と、買う処理もここで行う
/// </summary>
public class ShopCardSpawner : MonoBehaviour
{
    [Header("カードのプレハブ（ItemCardView を付けたもの）")]
    [SerializeField] private ItemCardView cardPrefab;

    [Header("カードを並べる親（Grid Layout Group を付けたもの）")]
    [SerializeField] private Transform cardParent;

    [Header("売る可能性のあるアイテム全部")]
    [SerializeField] private List<ItemCardData> allCards = new List<ItemCardData>();

    [Header("チュートリアル中に並べるカード（空なら Coins・HaveCard+1・Negotiation を名前で探す）")]
    [SerializeField] private List<ItemCardData> tutorialCards = new List<ItemCardData>();

    [Header("一日の枚数（最低1・最大8・平均5）")]
    [SerializeField] private int minCount = 1;
    [SerializeField] private int maxCount = 8;
    [SerializeField] private float averageCount = 5f;
    [Tooltip("ばらつき。大きいほど、最低や最大になりやすい")]
    [SerializeField] private float spread = 1.6f;

    [Header("選んだ枚数を出す文字（「会計する」の数字・任意）")]
    [SerializeField] private Text selectedCountText;

    [Header("あと何枚持てるかを出す文字（任意）")]
    [SerializeField] private Text remainingText;
    [Tooltip("{0} に残りの枚数が入る。数字だけなら {0} のまま")]
    [SerializeField] private string remainingFormat = "{0}";

    [Header("店長のセリフ（ShopkeeperTalk・任意）")]
    [SerializeField] private ShopkeeperTalk talk;

    [Header("効果音")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("カードを選んだとき")]
    [SerializeField] private AudioClip selectSE;

    // 次に店を開いたとき、枚数を決め直すかどうか
    private static bool needsRoll = true;

    // チュートリアル用の並びを、もう出したか（1回だけ出す）
    private static bool tutorialLineupDone;

    // チュートリアル用のカードの名前（tutorialCards が空のときに使う）
    private static readonly string[] TutorialCardNames = { "Coins", "HaveCard+1", "Negotiation" };

    // 今日並べるアイテム
    private readonly List<ItemCardData> todayCards = new List<ItemCardData>();

    // 今日のカードを、もう買ったかどうか（店を閉じても覚えておく）
    private readonly List<bool> todayPurchased = new List<bool>();

    // 今日のカードが無料か（チュートリアルの最初の並びだけ無料）
    private readonly List<bool> todayFree = new List<bool>();

    // 今並んでいるカード
    private readonly List<ItemCardView> views = new List<ItemCardView>();

    /// <summary>
    /// 日が変わったとき（寝たとき）に呼ぶ。次に開いたとき、枚数を決め直す
    /// </summary>
    public static void RollForNewDay()
    {
        needsRoll = true;
    }

    /// <summary>
    /// 最初からやり直すときに呼ぶ（並びを決め直し、チュートリアル用の並びも出していないことにする）
    /// </summary>
    public static void ResetAll()
    {
        needsRoll = true;
        tutorialLineupDone = false;
    }

    /// <summary>
    /// 店員さんを開いたときに呼ぶ（カードを並べ直す）
    /// </summary>
    public void Refresh()
    {
        // チュートリアル中は、決まった3枚を並べる（1回だけ）
        if (TutorialManager.IsRunning && !tutorialLineupDone)
        {
            SetTutorialLineup();
            tutorialLineupDone = true;
            needsRoll = false;
        }
        else if (needsRoll)
        {
            RollToday();
            needsRoll = false;
        }
        Rebuild();
    }

    // チュートリアル用の並び（Coins・HaveCard+1・Negotiation）
    private void SetTutorialLineup()
    {
        todayCards.Clear();
        todayPurchased.Clear();

        List<ItemCardData> cards = new List<ItemCardData>();
        if (tutorialCards.Count > 0)
        {
            foreach (ItemCardData card in tutorialCards)
            {
                if (card != null) cards.Add(card);
            }
        }
        else
        {
            // 名前で、売る可能性のあるアイテムの中から探す
            foreach (string cardName in TutorialCardNames)
            {
                ItemCardData card = allCards.Find(c => c != null && c.name == cardName);
                if (card != null) cards.Add(card);
                else Debug.LogWarning("[ShopCardSpawner] チュートリアル用のカード「" + cardName + "」が allCards にありません。", this);
            }
        }

        // チュートリアルの最初の並びは、無料にする
        todayFree.Clear();
        foreach (ItemCardData card in cards)
        {
            todayCards.Add(card);
            todayPurchased.Add(false);
            todayFree.Add(true);
        }
    }

    /// <summary>
    /// 選んでいるカードの値段の合計
    /// </summary>
    public int GetSelectedTotal()
    {
        int total = 0;
        foreach (ItemCardView view in views)
        {
            if (view != null && view.IsSelected) total += view.Price;
        }
        return total;
    }

    /// <summary>
    /// 選んでいるカードの枚数
    /// </summary>
    public int GetSelectedCount()
    {
        int count = 0;
        foreach (ItemCardView view in views)
        {
            if (view != null && view.IsSelected) count++;
        }
        return count;
    }

    /// <summary>
    /// 選んでいるカードを買う。お金が足りないときは買わずに false を返す
    /// </summary>
    public bool BuySelected()
    {
        if (MonayManager.Instance == null) return false;
        if (GetSelectedCount() == 0) return false;

        // これ以上持てないときは買えない
        if (!CanBuySelected())
        {
            OnSelectBlocked();
            return false;
        }

        int total = GetSelectedTotal();
        if (MonayManager.Instance.CurrentMonay < total) return false;

        // 所持金から引く
        MonayManager.Instance.SpendMonay(total);

        // 返金のカードを使っていたら、1割戻る
        MonayManager.Instance.ApplyRefund(total);

        // 選択中 → 購入 に切り替える
        for (int i = 0; i < views.Count; i++)
        {
            if (views[i] != null && views[i].IsSelected)
            {
                views[i].MarkPurchased();
                todayPurchased[i] = true;

                // 手数を増やすカードは、すぐに効果を出す（持ち物には入れない）
                if (todayCards[i].IsInstant) ShopItemBag.AddCapacity(todayCards[i].handSizeIncrease);
                // それ以外は、持ち物に入れる
                else ShopItemBag.Add(todayCards[i]);
            }
        }

        OnSelectionChanged();

        // チュートリアル：3種類のカードを買った（並びが3種類より少ないときは、全部買ったら）
        HashSet<ItemCardData> boughtKinds = new HashSet<ItemCardData>();
        bool allBought = true;
        for (int i = 0; i < todayCards.Count; i++)
        {
            if (todayPurchased[i]) boughtKinds.Add(todayCards[i]);
            else allBought = false;
        }
        if (boughtKinds.Count >= 3 || allBought) TutorialManager.Complete("Shop_buycard");

        return true;
    }

    /// <summary>
    /// カードを選んだときに呼ばれる（店長がひとこと）
    /// </summary>
    public void OnCardSelected()
    {
        PlaySE(selectSE);
        if (talk != null) talk.SaySelect();
    }

    /// <summary>
    /// カードの選択が変わったときに呼ばれる（枚数の文字を直す）
    /// </summary>
    public void OnSelectionChanged()
    {
        if (selectedCountText != null) selectedCountText.text = GetSelectedCount().ToString();
        if (remainingText != null) remainingText.text = string.Format(remainingFormat, ShopItemBag.Remaining);
    }

    /// <summary>
    /// もう1枚選べるか（選んでいる枚数が、あと持てる枚数に届いていないか）
    /// </summary>
    public bool CanSelectMore(ItemCardData data)
    {
        if (data == null) return false;

        // 手数を増やすカード：上限に届いていないか（今選んでいる分も合わせて）
        if (data.IsInstant)
        {
            return ShopItemBag.Capacity + SelectedHandIncrease() + data.handSizeIncrease <= ShopItemBag.MaxCapacity;
        }

        // ふつうのカード：持ち物の枠が空いているか
        return SelectedBagCount() < ShopItemBag.Remaining;
    }

    // 選んでいるカードのうち、持ち物に入るカードの枚数
    private int SelectedBagCount()
    {
        int count = 0;
        foreach (ItemCardView view in views)
        {
            if (view != null && view.IsSelected && !view.Data.IsInstant) count++;
        }
        return count;
    }

    // 選んでいる手数を増やすカードで、合わせて何枚増えるか
    private int SelectedHandIncrease()
    {
        int total = 0;
        foreach (ItemCardView view in views)
        {
            if (view != null && view.IsSelected && view.Data.IsInstant) total += view.Data.handSizeIncrease;
        }
        return total;
    }

    // 選んでいるカードを、全部買えるか（持ち物の枠と、手数の上限）
    private bool CanBuySelected()
    {
        if (SelectedBagCount() > ShopItemBag.Remaining) return false;
        if (ShopItemBag.Capacity + SelectedHandIncrease() > ShopItemBag.MaxCapacity) return false;
        return true;
    }

    /// <summary>
    /// これ以上持てないので、選べなかったとき（店長がひとこと）
    /// </summary>
    public void OnSelectBlocked()
    {
        if (talk != null) talk.SayBagFull();
    }

    /// <summary>
    /// まだ買っていないカードを、別のカードに入れ替える（シャッフルカードを使ったとき）
    /// 買ったカードはそのまま残す
    /// </summary>
    public void ShuffleCards()
    {
        if (allCards.Count == 0) return;

        for (int i = 0; i < todayCards.Count; i++)
        {
            if (todayPurchased[i]) continue;
            todayCards[i] = allCards[Random.Range(0, allCards.Count)];
            if (i < todayFree.Count) todayFree[i] = false;   // 入れ替えたカードは、ふつうの値段
        }

        // 選んでいたカードもなくして、並べ直す
        Rebuild();
    }

    private void RollToday()
    {
        todayCards.Clear();
        todayPurchased.Clear();
        todayFree.Clear();

        int upper = maxCount;
        int count = Mathf.Clamp(Mathf.RoundToInt(Gaussian(averageCount, spread)), minCount, upper);

        // 同じアイテムが出てもOK。候補の中から毎回ランダムに選ぶ
        for (int i = 0; i < count && allCards.Count > 0; i++)
        {
            int index = Random.Range(0, allCards.Count);
            todayCards.Add(allCards[index]);
            todayPurchased.Add(false);
            todayFree.Add(false);
        }
    }

    private void Rebuild()
    {
        if (cardPrefab == null || cardParent == null) return;

        // 前のカードを消す
        foreach (Transform child in cardParent)
        {
            Destroy(child.gameObject);
        }
        views.Clear();

        // 今日のカードを並べる（買ったものは「購入」の判子のまま）
        for (int i = 0; i < todayCards.Count; i++)
        {
            ItemCardView view = Instantiate(cardPrefab, cardParent);
            view.Setup(todayCards[i], this, todayPurchased[i], i < todayFree.Count && todayFree[i]);
            views.Add(view);
        }

        OnSelectionChanged();
    }

    // 平均と、ばらつきから、ふつうの分布の数を作る（Box-Muller法）
    private float Gaussian(float mean, float deviation)
    {
        float u1 = 1f - Random.value;
        float u2 = Random.value;
        float z = Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
        return mean + deviation * z;
    }

    // 効果音を鳴らす（AudioSource か音が空なら鳴らさない）
    private void PlaySE(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }
}
