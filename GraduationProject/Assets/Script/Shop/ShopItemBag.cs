using System.Collections.Generic;

/// <summary>
/// お店で買ったアイテムの持ち物（アイテムごとの数を覚えておく）
/// どのスクリプトからでも ShopItemBag.GetCount(アイテム) のように使える
/// </summary>
public static class ShopItemBag
{
    // アイテムごとの持っている数
    private static readonly Dictionary<ItemCardData, int> counts = new Dictionary<ItemCardData, int>();

    // 持てるカードの枚数（全部のアイテムを合わせて）
    public static int Capacity = 3;

    // 持てるカードの枚数の上限
    public const int MaxCapacity = 8;

    /// <summary>
    /// 持てるカードの枚数を増やす（上限は MaxCapacity）
    /// </summary>
    public static void AddCapacity(int amount)
    {
        Capacity = System.Math.Min(MaxCapacity, Capacity + amount);
    }

    /// <summary>
    /// 今持っているカードの合計枚数
    /// </summary>
    public static int TotalCount
    {
        get
        {
            int total = 0;
            foreach (int n in counts.Values) total += n;
            return total;
        }
    }

    /// <summary>
    /// あと何枚持てるか
    /// </summary>
    public static int Remaining => System.Math.Max(0, Capacity - TotalCount);

    /// <summary>
    /// アイテムを1つ増やす（買ったとき）
    /// </summary>
    public static void Add(ItemCardData item)
    {
        if (item == null) return;
        counts[item] = GetCount(item) + 1;
    }

    /// <summary>
    /// 持っている数
    /// </summary>
    public static int GetCount(ItemCardData item)
    {
        if (item == null) return 0;
        return counts.TryGetValue(item, out int n) ? n : 0;
    }

    /// <summary>
    /// アイテムを1つ使う。持っていなければ false
    /// </summary>
    public static bool Use(ItemCardData item)
    {
        int n = GetCount(item);
        if (n <= 0) return false;
        counts[item] = n - 1;
        return true;
    }

    /// <summary>
    /// 持っているアイテムの一覧（1枚以上あるものだけ）
    /// </summary>
    public static List<ItemCardData> GetItems()
    {
        List<ItemCardData> list = new List<ItemCardData>();
        foreach (KeyValuePair<ItemCardData, int> pair in counts)
        {
            if (pair.Key != null && pair.Value > 0) list.Add(pair.Key);
        }
        return list;
    }

    /// <summary>
    /// 全部なくす（最初からやり直すときなど）
    /// </summary>
    public static void Clear()
    {
        counts.Clear();
    }
}
