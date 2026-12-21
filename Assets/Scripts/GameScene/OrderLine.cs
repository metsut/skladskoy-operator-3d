using System;

[Serializable]
public class OrderLine
{
    public ItemData item;
    public int requiredCount;
    public int collectedCount;
}
