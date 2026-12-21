using UnityEngine;

public class SupplyBox : MonoBehaviour
{
    [Header("Данные содержимого")]
    public ItemData itemInside;
    public int quantity;

    [Header("Визуал")]
    public Renderer labelRenderer;
}
