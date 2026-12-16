using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 購入一覧の1枚分のカード表示
/// プレハブの5つの項目（アイコン・名前・説明・値段・判子）に、データを流し込む
/// カードを押すと「選択中」、もう一度押すと選択をやめる。買ったら「購入」になる
/// </summary>
public class ItemCardView : MonoBehaviour, IPointerClickHandler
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

    [Header("カードの暗さ（1 がそのまま、小さいほど暗い）")]
    [Range(0f, 1f)][SerializeField] private float selectedBrightness = 0.6f;
    [Range(0f, 1f)][SerializeField] private float purchasedBrightness = 0.5f;

    // 暗くする対象（判子以外の絵と文字）と、元の色
    private Graphic[] graphics;
    private Color[] baseColors;

    public ItemCardData Data { get; private set; }

    // このカードの値段（無料のときは 0）
    public int Price { get; private set; }

    // 選択中かどうか
    public bool IsSelected { get; private set; }

    // もう買ったかどうか
    public bool IsPurchased { get; private set; }

    // このカードを並べた ShopCardSpawner（選択が変わったことを知らせる）
    private ShopCardSpawner owner;

    private void Awake()
    {
        // 元の色を覚えておく（判子は暗くしない）
        graphics = GetComponentsInChildren<Graphic>(true);
        baseColors = new Color[graphics.Length];
        for (int i = 0; i < graphics.Length; i++)
        {
            baseColors[i] = graphics[i].color;
        }
    }

    /// <summary>
    /// アイテムのデータを、カードに表示する
    /// </summary>
    public void Setup(ItemCardData data, ShopCardSpawner spawner, bool purchased, bool free = false)
    {
        Data = data;
        owner = spawner;
        Price = free ? 0 : data.price;

        if (iconImage != null) iconImage.sprite = data.icon;
        if (nameText != null) nameText.text = data.itemName;
        if (explanationText != null) explanationText.text = data.explanation;
        if (moneyText != null) moneyText.text = free ? "無料" : data.price + "$";

        IsSelected = false;
        IsPurchased = purchased;
        SetStamp(purchased ? StampState.Purchased : StampState.None);
    }

    /// <summary>
    /// カードを押したとき（選択中 ⇔ 選択なし を切り替える）
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        // 買ったカードは、もう選べない
        if (IsPurchased) return;

        // これ以上持てないときは、新しく選べない（店長がひとこと）
        if (!IsSelected && owner != null && !owner.CanSelectMore(Data))
        {
            owner.OnSelectBlocked();
            return;
        }

        IsSelected = !IsSelected;
        SetStamp(IsSelected ? StampState.Selected : StampState.None);

        if (owner != null)
        {
            if (IsSelected) owner.OnCardSelected();
            owner.OnSelectionChanged();
        }
    }

    /// <summary>
    /// 買ったときに呼ぶ（選択中 → 購入 に切り替える）
    /// </summary>
    public void MarkPurchased()
    {
        IsSelected = false;
        IsPurchased = true;
        SetStamp(StampState.Purchased);
    }

    /// <summary>
    /// 判子の表示を切り替える（なし・購入・選択中）
    /// </summary>
    public void SetStamp(StampState state)
    {
        // 選択中・購入のときは、カードを少し暗くする
        if (state == StampState.Selected) SetBrightness(selectedBrightness);
        else if (state == StampState.Purchased) SetBrightness(purchasedBrightness);
        else SetBrightness(1f);

        if (stampImage == null) return;

        if (state == StampState.None)
        {
            stampImage.gameObject.SetActive(false);
            return;
        }

        stampImage.gameObject.SetActive(true);
        stampImage.sprite = state == StampState.Purchased ? purchaseStamp : selectedStamp;
    }

    // 判子以外の絵と文字の明るさを変える（透明度はそのまま）
    private void SetBrightness(float brightness)
    {
        if (graphics == null) return;

        for (int i = 0; i < graphics.Length; i++)
        {
            if (graphics[i] == null || graphics[i] == stampImage) continue;

            Color c = baseColors[i];
            graphics[i].color = new Color(c.r * brightness, c.g * brightness, c.b * brightness, c.a);
        }
    }
}
