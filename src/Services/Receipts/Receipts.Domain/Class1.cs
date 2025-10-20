using BuildingBlocks.SharedKernel;

namespace Receipts.Domain;

public sealed class Receipt : BaseEntity
{
    public Guid StoreId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? CashierId { get; set; }
    public DateTime PurchaseDateUtc { get; set; }
    public decimal Total { get; set; }
    public string RawJson { get; set; } = string.Empty;
    public List<ReceiptItem> Items { get; set; } = new();
}

public sealed class ReceiptItem : BaseEntity
{
    public Guid ReceiptId { get; set; }
    public Receipt? Receipt { get; set; }
    public Guid? ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}
