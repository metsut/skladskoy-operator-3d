using UnityEngine;

[CreateAssetMenu(fileName = "NewCell", menuName = "Warehouse/Cell Data")]
public class CellData : ScriptableObject
{
    [Header("Адрес")]
    public string address;

    [Header("Вместимость")]
    public int maxCapacity;
    public int currentOccupied;

    [Header("Правила хранения")]
    public ItemCategory allowedCategory;
    public bool isOccupied;
}
