namespace PizzaDelivery.BLL.Dto;

public record PurchaseReport(DateTime From, DateTime To, IReadOnlyList<Purchase> Orders)
{
    public decimal Total => Orders.Sum(o => o.Total);
    public decimal Discount => Orders.Sum(o => o.Discount);
    public decimal Average => Orders.Count == 0 ? 0 : Total / Orders.Count;
    public IReadOnlyList<WeeklyTotal> Weeks => Orders.GroupBy(o =>
    {
        var day = o.Delivered!.Value.ToLocalTime().Date;
        return day.AddDays(-((int)day.DayOfWeek + 6) % 7);
    }).OrderBy(g => g.Key).Select(g => new WeeklyTotal(g.Key, g.Sum(o => o.Total))).ToList();

    public string Favorites => string.Join(", ", Orders.SelectMany(o => o.Items).GroupBy(i => i.Name)
        .OrderByDescending(g => g.Sum(i => i.Quantity)).Take(3).Select(g => $"{g.Key} ×{g.Sum(i => i.Quantity)}"));
}
