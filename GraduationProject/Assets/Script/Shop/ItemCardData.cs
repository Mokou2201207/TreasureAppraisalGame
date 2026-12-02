using UnityEngine;

/// <summary>
/// 店で売るアイテム1つ分の情報（名前・説明・値段・アイコン）
/// Projectで右クリック→Create→Shop→Item Card Data で作る
/// </summary>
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
}
