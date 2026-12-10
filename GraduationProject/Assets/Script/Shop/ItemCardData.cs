using UnityEngine;

/// <summary>
/// 店で売るアイテム1つ分の情報（名前・説明・値段・アイコン）
/// Projectで右クリック→Create→Shop→Item Card Data で作る
/// </summary>
/// <summary>
/// カードの効果の種類（バッグで使えるか、どこで使うかも、これで決まる）
/// </summary>
public enum ItemEffect
{
    None,              // まだ効果なし
    DayPlus,           // 日数を1日延ばす（バッグで使う）
    NegotiationBoost,  // 次の交渉の失敗率を下げる（バッグで使う）
    Shuffle,           // お店のカードを入れ替える（お店で使う）
    SalesUp,           // 売上を上げる（オークションの手紙で使う）
    Gamble,            // 売上が2倍か半分（オークションの手紙で使う）
    InterestDown,      // 次の返済額が10%下がる（バッグで使う）
    Refund,            // 次の買い物で1割のお金が戻る（バッグで使う）
    Roulette,          // 次の返済額が半分か1.5倍（バッグで使う）
}

[CreateAssetMenu(fileName = "ItemCard", menuName = "Shop/Item Card Data")]
public class ItemCardData : ScriptableObject
{
    [Header("アイテム名")]
    public string itemName;

    [Header("説明文")]
    [TextArea]
    public string explanation;

    [Header("値段")]
    public int price;

    [Header("アイコン")]
    public Sprite icon;

    [Header("効果の種類（バッグで使えるか、どこで使うか）")]
    public ItemEffect effect = ItemEffect.None;

    // バッグの「使う」ボタンで使えるカードか
    public bool CanUseInBag =>
        effect == ItemEffect.DayPlus || effect == ItemEffect.NegotiationBoost ||
        effect == ItemEffect.InterestDown || effect == ItemEffect.Refund || effect == ItemEffect.Roulette;

    // どこで使うかの説明
    public string UsePlace
    {
        get
        {
            switch (effect)
            {
                case ItemEffect.DayPlus:
                case ItemEffect.NegotiationBoost:
                case ItemEffect.InterestDown:
                case ItemEffect.Refund:
                case ItemEffect.Roulette: return "ここで使えます";
                case ItemEffect.Shuffle: return "お店で使います";
                case ItemEffect.SalesUp:
                case ItemEffect.Gamble: return "オークションの手紙で使います";
                default: return "まだ使えません";
            }
        }
    }

    [Header("買ったら、持てるカードの枚数を増やす数（0 なら増やさない）")]
    [Tooltip("1 以上なら、買った瞬間に効果が出て、持ち物には入らない")]
    public int handSizeIncrease = 0;

    // 買った瞬間に効果が出るカードか（持ち物の枠を使わない）
    public bool IsInstant => handSizeIncrease > 0;
}
