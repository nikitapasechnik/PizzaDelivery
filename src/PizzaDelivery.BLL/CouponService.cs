using Microsoft.EntityFrameworkCore;
using PizzaDelivery.DAL;
using PizzaDelivery.DAL.Entities;
using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.BLL;

public sealed class CouponService
{
    private readonly PizzaDatabase database;
    internal CouponService(PizzaDatabase database) => this.database = database;

    public Task<IReadOnlyList<CouponInfo>> List(int user) => database.Write<IReadOnlyList<CouponInfo>>(async db =>
    {
        await CompleteOrders(db, user);
        return (await db.Coupons.Where(c => c.UserId == user).OrderByDescending(c => c.Id).ToListAsync()).Select(c => new CouponInfo(c.Id, c.Percent, c.ExpiresAt,
            c.UsedOrderId.HasValue ? "Использован" : c.ExpiresAt <= DateTime.UtcNow ? "Истёк" : "Доступен")).ToList();
    }, user);

    internal static Coupon Available(IEnumerable<Coupon> coupons, int id) =>
        coupons.SingleOrDefault(c => c.Id == id && c.UsedOrderId is null && c.ExpiresAt > DateTime.UtcNow)
        ?? throw new InvalidOperationException("Купон уже использован или истёк.");

    internal static async Task CompleteOrders(PizzaDbContext db, int user)
    {
        var now = DateTime.UtcNow;
        var dueOrders = await db.Orders.Where(o => o.UserId == user && o.DeliveredAt == null
            && o.CancelledAt == null && o.DeliveryDueAt <= now).ToListAsync();
        foreach (var order in dueOrders)
        {
            order.DeliveredAt = order.DeliveryDueAt;
            var (percent, days) = (order.Subtotal - order.Discount) switch { >= 2000m => (15, 30), >= 1000m => (10, 14), _ => (5, 7) };
            db.Coupons.Add(new Coupon { UserId = user, SourceOrderId = order.Id, Percent = percent,
                ExpiresAt = order.DeliveryDueAt.AddDays(days) });
        }
    }
}
