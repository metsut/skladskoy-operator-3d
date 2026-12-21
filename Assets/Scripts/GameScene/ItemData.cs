using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Warehouse/Item Data")]
public class ItemData : ScriptableObject
{
    public string itemId;
    public string skuId;
    public string itemName;

    [Header("Характеристики")]
    public ItemCategory category;
    public int volumePerUnit;

    [Header("Визуал (для UI и этикеток)")]
    public Color labelColor;
}
