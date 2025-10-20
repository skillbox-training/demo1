namespace Receipts.Api;

internal sealed record AssignStoreRequest(Guid StoreId, Guid BranchId, Guid? CashierId);
internal sealed record AssignProductRequest(Guid ReceiptItemId, Guid ProductId);
