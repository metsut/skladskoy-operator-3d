using System.Collections.Generic;
using UnityEngine;

public class Cart : MonoBehaviour
{
    [Header("Настройки вместимости")]
    public int maxCapacity = 8;
    public Transform[] slots;
    private List<SupplyBox> boxesOnCart = new List<SupplyBox>();

    public bool HasSpace() { return boxesOnCart.Count < maxCapacity; }

    public bool AddBox(SupplyBox box)
    {
        if (!HasSpace()) return false;

        Transform targetSlot = slots[boxesOnCart.Count];

        box.transform.SetParent(targetSlot);

        box.transform.localPosition = Vector3.zero;

        box.transform.rotation = Quaternion.identity;

        SetPhysics(box, false);
        boxesOnCart.Add(box);
        return true;
    }

    public SupplyBox RemoveBox()
    {
        if (boxesOnCart.Count == 0) return null;
        SupplyBox box = boxesOnCart[boxesOnCart.Count - 1];
        boxesOnCart.RemoveAt(boxesOnCart.Count - 1);
        box.transform.SetParent(null);
        SetPhysics(box, true);
        return box;
    }

    private void SetPhysics(SupplyBox box, bool state)
    {
        Rigidbody boxRb = box.GetComponent<Rigidbody>();
        if (boxRb != null) boxRb.isKinematic = !state;
        Collider boxCol = box.GetComponent<Collider>();
        if (boxCol != null) boxCol.enabled = state;
    }
}
