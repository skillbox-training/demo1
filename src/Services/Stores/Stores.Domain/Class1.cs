using BuildingBlocks.SharedKernel;

namespace Stores.Domain;

public sealed class StoreCategory : BaseEntity
{
    public string Name { get; set; } = string.Empty;
}

public sealed class Store : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public Guid? CategoryId { get; set; }
    public StoreCategory? Category { get; set; }
}

public sealed class Branch : BaseEntity
{
    public Guid StoreId { get; set; }
    public Store? Store { get; set; }
    public string Address { get; set; } = string.Empty;
}

public sealed class Cashier : BaseEntity
{
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string FullName { get; set; } = string.Empty;
}
