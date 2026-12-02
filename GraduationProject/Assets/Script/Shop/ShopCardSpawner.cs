using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 店員さんを開いたとき、今日の購入一覧のカードを並べる
/// 枚数は1〜8枚、平均5枚のランダム。一日に一回だけ決め直す（RollForNewDayで予約）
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

    // 次に店を開いたとき、枚数を決め直すかどうか
    private static bool needsRoll = true;

    // 今日並べるアイテム
    private readonly List<ItemCardData> todayCards = new List<ItemCardData>();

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

    private void RollToday()
    {
        todayCards.Clear();

        int upper = maxCount;
        int count = Mathf.Clamp(Mathf.RoundToInt(Gaussian(averageCount, spread)), minCount, upper);

        // 同じアイテムが出てもOK。候補の中から毎回ランダムに選ぶ
        for (int i = 0; i < count && allCards.Count > 0; i++)
        {
            int index = Random.Range(0, allCards.Count);
            todayCards.Add(allCards[index]);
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

        // 今日のカードを並べる
        foreach (ItemCardData data in todayCards)
        {
            ItemCardView view = Instantiate(cardPrefab, cardParent);
            view.Setup(data);
        }
    }

    // 平均と、ばらつきから、ふつうの分布の数を作る（Box-Muller法）
    private float Gaussian(float mean, float deviation)
    {
        float u1 = 1f - Random.value;
        float u2 = Random.value;
        float z = Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
        return mean + deviation * z;
    }
}
