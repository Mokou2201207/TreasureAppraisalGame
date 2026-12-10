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

    [Header("一日の枚数（最低1・最大8・平均5）")]
    [SerializeField] private int minCount = 1;
    [SerializeField] private int maxCount = 8;
    [SerializeField] private float averageCount = 5f;
    [Tooltip("ばらつき。大きいほど、最低や最大になりやすい")]
    [SerializeField] private float spread = 1.6f;

    [Header("選んだ枚数を出す文字（「会計する」の数字・任意）")]
    [SerializeField] private Text selectedCountText;

    [Header("店長のセリフ（ShopkeeperTalk・任意）")]
    [SerializeField] private ShopkeeperTalk talk;

    [Header("効果音")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("カードを選んだとき")]
    [SerializeField] private AudioClip selectSE;

    // 次に店を開いたとき、枚数を決め直すかどうか
    private static bool needsRoll = true;

    // 今日並べるアイテム
    private readonly List<ItemCardData> todayCards = new List<ItemCardData>();

    // 今日のカードを、もう買ったかどうか（店を閉じても覚えておく）
    private readonly List<bool> todayPurchased = new List<bool>();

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
    /// 店員さんを開いたときに呼ぶ（カードを並べ直す）
    /// </summary>
    public void Refresh()
    {
        if (needsRoll)
        {
            RollToday();
            needsRoll = false;
        }
        Rebuild();
    }

    /// <summary>
    /// 選んでいるカードの値段の合計
    /// </summary>
    public int GetSelectedTotal()
    {
        int total = 0;
        foreach (ItemCardView view in views)
        {
            if (view != null && view.IsSelected) total += view.Data.price;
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

        int total = GetSelectedTotal();
        if (MonayManager.Instance.CurrentMonay < total) return false;

        // 所持金から引く
        MonayManager.Instance.SpendMonay(total);

        // 選択中 → 購入 に切り替える
        for (int i = 0; i < views.Count; i++)
        {
            if (views[i] != null && views[i].IsSelected)
            {
                views[i].MarkPurchased();
                todayPurchased[i] = true;

                // 買ったアイテムを持ち物に入れる
                ShopItemBag.Add(todayCards[i]);
            }
        }

        OnSelectionChanged();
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
        }

        // 選んでいたカードもなくして、並べ直す
        Rebuild();
    }

    private void RollToday()
    {
        todayCards.Clear();
        todayPurchased.Clear();

        int upper = maxCount;
        int count = Mathf.Clamp(Mathf.RoundToInt(Gaussian(averageCount, spread)), minCount, upper);

        // 同じアイテムが出てもOK。候補の中から毎回ランダムに選ぶ
        for (int i = 0; i < count && allCards.Count > 0; i++)
        {
            int index = Random.Range(0, allCards.Count);
            todayCards.Add(allCards[index]);
            todayPurchased.Add(false);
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
            view.Setup(todayCards[i], this, todayPurchased[i]);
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
