namespace Catalog.Api;

public sealed record ProductLookupQuery(Guid[]? Ids, string? Search);
