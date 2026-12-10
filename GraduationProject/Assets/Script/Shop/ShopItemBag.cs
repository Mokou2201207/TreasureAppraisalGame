using System.Collections.Generic;

/// <summary>
/// お店で買ったアイテムの持ち物（アイテムごとの数を覚えておく）
/// どのスクリプトからでも ShopItemBag.GetCount(アイテム) のように使える
/// </summary>
public static class ShopItemBag
{
    // アイテムごとの持っている数
    private static readonly Dictionary<ItemCardData, int> counts = new Dictionary<ItemCardData, int>();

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
    /// 全部なくす（最初からやり直すときなど）
    /// </summary>
    public static void Clear()
    {
        counts.Clear();
    }
}
