namespace Receipts.Api;

internal sealed record StoreLookupDto(Guid Id, string Name, Guid? CategoryId, string? CategoryName);
internal sealed record ProductLookupDto(Guid Id, string Name, Guid? CategoryId, string? CategoryName);
