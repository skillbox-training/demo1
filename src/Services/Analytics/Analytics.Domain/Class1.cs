namespace Analytics.Domain;

public readonly record struct DailySpendDto(DateOnly Day, decimal Total);
public readonly record struct MonthlyAverageDto(int Year, int Month, decimal AveragePerDay);
public readonly record struct CategoryShareDto(string Category, decimal Percent);
