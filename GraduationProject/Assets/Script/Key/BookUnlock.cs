using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 図鑑のロック（お金を払うと、今のお宝のこの欄が見られる）
/// </summary>
public class BookUnlock : MonoBehaviour
{
    [Header("ロックしているブロック"), SerializeField]
    private GameObject lockedBlock;

    [Header("ロックしている値段"),SerializeField]
    private int unlockPrice=10000;

    [Header("値段を出すText（「解除:10000$」のように出る）"), SerializeField]
    private Text priceText;

    [Header("ロックを解除したときのSE"), SerializeField]
    private AudioClip unlockSE;
    [Header("お金が足りなくて解除できなかったときのSE（任意）"), SerializeField]
    private AudioClip failSE;
    [Header("音を鳴らすAudioSource（空なら自動で作る）"), SerializeField]
    private AudioSource audioSource;

    /// <summary>
    /// 音を鳴らす（AudioSource がなければ、ここに作る）
    /// </summary>
    private void PlaySE(AudioClip clip)
    {
        if (clip == null) return;

        //解除するとロックのブロックが非表示になり、その中の AudioSource は音が止まってしまう
        //そのときは、図鑑の外に作った音専用の物で鳴らす
        AudioSource source = audioSource;
        if (source == null || (lockedBlock != null && source.transform.IsChildOf(lockedBlock.transform)))
        {
            source = GetSharedSource();
        }
        source.PlayOneShot(clip);
    }

    //ロックの音を鳴らす専用の物（図鑑の外に1つだけ作る）
    private static AudioSource sharedSource;

    private static AudioSource GetSharedSource()
    {
        if (sharedSource == null)
        {
            GameObject go = new GameObject("BookUnlockSE");
            sharedSource = go.AddComponent<AudioSource>();
            sharedSource.playOnAwake = false;
            sharedSource.spatialBlend = 0f;   //2D（距離で小さくならない）
        }
        return sharedSource;
    }

    private void Awake()
    {
        UpdatePriceText();
    }

    //Inspector で値段を変えたら、すぐ文字にも出す
    private void OnValidate()
    {
        UpdatePriceText();
    }

    /// <summary>
    /// 値段の文字を「解除:値段$」にする
    /// </summary>
    private void UpdatePriceText()
    {
        if (priceText != null) priceText.text = "解除:" + unlockPrice + "$";
    }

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
            PlaySE(unlockSE);
        }
        else
        {
            PlaySE(failSE);
            Debug.Log("お金が足りません");
        }
    }

    /// <summary>
    /// 今のお宝を買ってあるかで、ロックを出すか消すか決める（図鑑を開いたときに呼ぶ）
    /// </summary>
    public void Refresh()
    {
        UpdatePriceText();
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
