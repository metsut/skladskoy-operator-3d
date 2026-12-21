using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewMission", menuName = "Warehouse/Mission Data")]
public class MissionData : ScriptableObject
{
    [Header("Общие данные")]
    public string missionId;
    public string missionName;
    public float timeLimitSeconds;

    [Header("Спавн на уровне (Приемка)")]
    public List<ItemData> itemsToSpawn;
    public int boxesToSpawn;
    public int intentionalErrors;

    [Header("Заказы (Комплектация)")]
    public List<OrderData> ordersToComplete;

    [Header("Требования для успеха")]
    public int minAccuracyPercent;
}
