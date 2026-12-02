using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 購入一覧の1枚分のカード表示
/// プレハブの5つの項目（アイコン・名前・説明・値段・判子）に、データを流し込む
/// </summary>
public class ItemCardView : MonoBehaviour
{
    public enum StampState
    {
        None,       // 判子なし
        Purchased,  // 購入
        Selected    // 選択中
    }

    [Header("プレハブの項目（Hierarchyの名前どおりに接続）")]
    [SerializeField] private Image iconImage;      // Img_ItemIcon
    [SerializeField] private Text nameText;        // Txt_ItemName
    [SerializeField] private Text explanationText; // Txt_ItemExplanation
    [SerializeField] private Text moneyText;       // Txt_ItemMoney
    [SerializeField] private Image stampImage;     // Img_Stamp

    [Header("判子の絵")]
    [SerializeField] private Sprite purchaseStamp; // Stamp_Purchase
    [SerializeField] private Sprite selectedStamp; // Stamp_Selected

    public ItemCardData Data { get; private set; }

    /// <summary>
    /// アイテムのデータを、カードに表示する
    /// </summary>
    public void Setup(ItemCardData data)
    {
        Data = data;

        if (iconImage != null) iconImage.sprite = data.icon;
        if (nameText != null) nameText.text = data.itemName;
        if (explanationText != null) explanationText.text = data.explanation;
        if (moneyText != null) moneyText.text = data.price + "$";

        SetStamp(StampState.None);
    }

    /// <summary>
    /// 判子の表示を切り替える（なし・購入・選択中）
    /// </summary>
    public void SetStamp(StampState state)
    {
        if (stampImage == null) return;

        if (state == StampState.None)
        {
            stampImage.gameObject.SetActive(false);
            return;
        }

        stampImage.gameObject.SetActive(true);
        stampImage.sprite = state == StampState.Purchased ? purchaseStamp : selectedStamp;
    }
}
