using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewOrder", menuName = "Warehouse/Order Data")]
public class OrderData : ScriptableObject
{
    public string orderId;
    public List<OrderLine> lines;

    public OrderStatus currentStatus = OrderStatus.New;
}

public enum OrderStatus
{
    New,
    InPicking,
    Collected,
    Verified,
    Packed,
    Shipped
}
