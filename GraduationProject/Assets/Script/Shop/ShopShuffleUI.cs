using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// お店のシャッフルカード
/// ・持っている枚数を文字に出す
/// ・シャッフルボタンを押すと1枚使って、お店のカードを入れ替える
/// </summary>
public class ShopShuffleUI : MonoBehaviour
{
    [Header("シャッフルカードのデータ（Assets/Data/Card/Shuffle）")]
    [SerializeField] private ItemCardData shuffleCard;

    [Header("カードを並べている ShopCardSpawner")]
    [SerializeField] private ShopCardSpawner spawner;

    [Header("持っている枚数を出す文字（0 の Text）")]
    [SerializeField] private Text countText;

    [Header("シャッフルボタン（持っていないときは押せなくする・任意）")]
    [SerializeField] private Button shuffleButton;

    [Header("シャッフルしたときの音（任意）")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip shuffleSE;

    private void Update()
    {
        int count = ShopItemBag.GetCount(shuffleCard);
        if (countText != null) countText.text = count.ToString();
        if (shuffleButton != null) shuffleButton.interactable = count > 0;
    }

    /// <summary>
    /// シャッフルボタンから呼ぶ
    /// </summary>
    public void UseShuffle()
    {
        if (spawner == null) return;
        if (!ShopItemBag.Use(shuffleCard)) return;   // 持っていない

        spawner.ShuffleCards();
        if (audioSource != null && shuffleSE != null) audioSource.PlayOneShot(shuffleSE);
    }
}
