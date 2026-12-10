using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 図鑑のロック（お金を払うと、今のお宝のこの欄が見られる）
/// </summary>
public class BookUnlock : MonoBehaviour
{
    [Header("ロックしているブロック"), SerializeField]
    private GameObject lockedBlock;

    [Header("ロックしている値段"),SerializeField]
    private int unlockPrice=10000;

    /// <summary>
    /// 図鑑のロックを解除する（ボタンから呼ぶ）
    /// </summary>
    public void TryUnlock()
    {
        //今鑑定しているお宝
        if (InspectionManager.Instance == null || MonayManager.Instance == null || lockedBlock == null) return;
        ItemData data = InspectionManager.Instance.CurrentItemData;
        if (data == null) return;

        //お宝の名前と、この欄の名前をつなげて、箱に入れる名前にする
        string key = data.itemName + "_" + gameObject.name;

        //お金が足りているか確認する
        if (MonayManager.Instance.CurrentMonay >= unlockPrice)
        {
            MonayManager.Instance.SpendMonay(unlockPrice);
            TreasureBookManager.Instance.Unlock(key);
            lockedBlock.SetActive(false);
        }
        else
        {
            Debug.Log("お金が足りません");
        }
    }

    /// <summary>
    /// 今のお宝を買ってあるかで、ロックを出すか消すか決める（図鑑を開いたときに呼ぶ）
    /// </summary>
    public void Refresh()
    {
        if (lockedBlock == null) return;
        ItemData data = InspectionManager.Instance != null ? InspectionManager.Instance.CurrentItemData : null;

        //鑑定していないときはロックしておく
        if (data == null)
        {
            lockedBlock.SetActive(true);
            return;
        }

        string key = data.itemName + "_" + gameObject.name;

        if (TreasureBookManager.Instance.IsUnlocked(key))
        {
            lockedBlock.SetActive(false);
        }
        else
        {
            lockedBlock.SetActive(true);
        }
    }
}
