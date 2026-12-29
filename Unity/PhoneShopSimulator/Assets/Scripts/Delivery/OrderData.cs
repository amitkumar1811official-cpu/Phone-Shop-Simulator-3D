using System;

/// <summary>
/// Phase 6 - one supplier delivery order placed from the Shop Computer ORDERS tab.
/// Cash is deducted the moment the order is placed; the delivery van then brings the
/// cardboard boxes to the warehouse and the stock is added when unloading finishes.
/// Pending (not yet delivered) orders are persisted via SaveData.orders.
/// </summary>
[Serializable]
public class DeliveryOrder
{
    public string code;          // ORD-00001
    public string productId;     // ShopCatalog product id
    public string productName;
    public int qty;
    public int unitCost;
    public int fee;
    public int totalPaid;
    public int boxes;
    public int day;              // shop day when the order was placed
    public string status;        // Placed / Arriving / Unloading / Delivered
    public float progress01;     // 0..1, shown in the ORDERS tab
}

/// <summary>Phase 6 - tuning constants for the supplier delivery pipeline.</summary>
public static class DeliveryCatalog
{
    public const int DeliveryFee = 500;
    public const int MaxQueued = 3;
    public const int QtyStep = 5;
    public const int QtyMin = 5;
    public const int QtyMax = 25;
    public const int MaxBoxesPerOrder = 6;
    public const string WorkerModelId = "NPC_15";

    /// <summary>Cardboard boxes the worker unloads for an order (1 box per 5 pieces, max 6).</summary>
    public static int BoxCountFor(int qty)
    {
        int boxes = (qty + QtyStep - 1) / QtyStep;
        if (boxes < 1) boxes = 1;
        if (boxes > MaxBoxesPerOrder) boxes = MaxBoxesPerOrder;
        return boxes;
    }
}
