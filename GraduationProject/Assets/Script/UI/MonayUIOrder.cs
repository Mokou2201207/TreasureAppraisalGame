using UnityEngine;

/// <summary>
/// お金の表示（MonayUI）を Canvas の一番前に出したり、元の順番に戻したりする
/// 図鑑や店のUIを開いている間だけ、お金を前に見せるために使う
/// </summary>
public static class MonayUIOrder
{
    private static Transform monayUI;
    private static int originalIndex = -1;
    private static int count;   // 前に出している画面の数（図鑑と店が重なっても、両方閉じたら戻す）

    /// <summary>
    /// MonayUI を一番前に出す（最初の1回だけ、元の順番を覚えておく）
    /// </summary>
    public static void BringToFront()
    {
        if (monayUI == null)
        {
            GameObject go = GameObject.Find("MonayUI");
            if (go == null) return;
            monayUI = go.transform;
        }

        if (count == 0) originalIndex = monayUI.GetSiblingIndex();
        count++;
        monayUI.SetAsLastSibling();
    }

    /// <summary>
    /// MonayUI を元の順番に戻す
    /// </summary>
    public static void Restore()
    {
        if (count <= 0) return;
        count--;
        if (count > 0 || monayUI == null || originalIndex < 0) return;

        monayUI.SetSiblingIndex(originalIndex);
        originalIndex = -1;
    }
}
