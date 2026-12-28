using Microsoft.EntityFrameworkCore;
using PizzaDelivery.DAL;
using PizzaDelivery.DAL.Entities;
using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.BLL;

public sealed class OrderService
{
    private readonly PizzaDatabase database;
    internal OrderService(PizzaDatabase database) => this.database = database;

    public Task<int> Checkout(int user, Guid attempt, CheckoutQuote expected, string address, string phone, string code) =>
        database.Write(async db =>
        {
            if (await db.Orders.SingleOrDefaultAsync(o => o.UserId == user && o.AttemptId == attempt) is Order past)
                return past.Id;
            if (address.Trim().Length is < 5 or > 200 || phone.Length > 30 || phone.Count(char.IsAsciiDigit) < 7 ||
                phone.Any(c => !char.IsAsciiDigit(c) && !"+() -".Contains(c)))
                throw new InvalidOperationException("Проверь адрес и телефон доставки.");
            var current = await CartService.Quote(db, user, expected.CouponId);
            if (current.Lines.Count == 0)
                throw new InvalidOperationException("Корзина пуста.");
            foreach (var line in current.Lines)
                CatalogService.RequireAvailable(line);
            if (current.Total != expected.Total || current.Discount != expected.Discount ||
                !current.Lines.Select(Signature).SequenceEqual(expected.Lines.Select(Signature)))
                throw new InvalidOperationException("Состав или цены изменились. Проверь обновлённую корзину.");
            if (code.Length != 4 || code.Any(c => !char.IsAsciiDigit(c)))
                throw new InvalidOperationException("Введи четыре цифры кода оплаты.");
            if (code != "1000")
                throw new InvalidOperationException("Оплата отклонена. Корзина сохранена.");
            var now = DateTime.UtcNow;
            var toppings = (await db.Ingredients.AsNoTracking().OrderBy(i => i.Id).ToListAsync()).ToDictionary(i => i.Id);
            var order = new Order
            {
                UserId = user, AttemptId = attempt, Phone = phone.Trim(), Address = address.Trim(),
                Subtotal = current.Subtotal, Discount = current.Discount, CreatedAt = now, DeliveryDueAt = now.AddSeconds(90),
                Items = current.Lines.Select(l => new OrderItem
                {
                    Name = l.Name, Portion = l.Size, ProductVariantId = l.VariantId, Quantity = l.Quantity, UnitPrice = l.Price,
                    Ingredients = l.Portions.Select(p => new OrderIngredient
                    {
                        IngredientId = p.Id, Name = toppings[p.Id].Name, Portions = p.Count
                    }).ToList()
                }).ToList()
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            if (current.CouponId is int id)
                CouponService.Available(await db.Coupons.Where(c => c.UserId == user).OrderByDescending(c => c.Id).ToListAsync(), id).UsedOrderId = order.Id;
            foreach (var item in await db.CartItems.Where(i => i.UserId == user).Include(i => i.Ingredients).OrderBy(i => i.Id).ToListAsync())
                db.CartItems.Remove(item);
            return order.Id;
        }, user);

    public Task Cancel(int user, int orderId) => database.Write(async db =>
    {
        var order = await db.Orders.SingleOrDefaultAsync(o => o.UserId == user && o.Id == orderId)
            ?? throw new InvalidOperationException("Заказ не найден.");

        if (order.CancelledAt.HasValue)
            return false;

        var now = DateTime.UtcNow;
        if (order.DeliveredAt.HasValue || order.DeliveryDueAt <= now)
            throw new InvalidOperationException("Время доставки уже наступило. Заказ нельзя отменить.");

        order.CancelledAt = now;
        var coupon = await db.Coupons.SingleOrDefaultAsync(c => c.UserId == user && c.UsedOrderId == orderId);
        if (coupon is not null)
            coupon.UsedOrderId = null;
        return true;
    }, user);

    private static string Signature(CartLine l) =>
        $"{l.Id}:{l.VariantId}:{l.Price}:{l.Quantity}:{string.Join(",", l.Portions.OrderBy(p => p.Id))}";

    public Task<IReadOnlyList<Purchase>> List(int user) => database.Write<IReadOnlyList<Purchase>>(async db =>
    {
        await CouponService.CompleteOrders(db, user);
        return (await db.Orders.Where(o => o.UserId == user).Include(o => o.Items).ThenInclude(i => i.Ingredients)
            .AsSplitQuery().OrderByDescending(o => o.Id).ToListAsync()).Select(Map).ToList();
    }, user);

    public Task<IReadOnlyList<RepeatLine>> PreviewRepeat(int user, int order) =>
        database.Read(db => RepeatLines(db, user, order));

    private static async Task<IReadOnlyList<RepeatLine>> RepeatLines(PizzaDbContext db, int user, int order)
    {
        var purchase = await db.Orders.Where(o => o.UserId == user && o.Id == order)
            .Include(o => o.Items).ThenInclude(i => i.Ingredients).AsSplitQuery().SingleOrDefaultAsync()
            ?? throw new InvalidOperationException("Заказ не найден.");
        var menu = await CatalogService.Read(db);
        var variants = menu.Products.Where(p => !p.Builder).SelectMany(p => p.Variants).ToDictionary(v => v.Id);

        var result = new List<RepeatLine>();
        foreach (var item in purchase.Items.OrderBy(i => i.Id))
        {
            var portions = item.Ingredients.Select(i => new Portion(i.IngredientId, i.Portions)).ToArray();
            var current = CatalogService.Price(menu, item.ProductVariantId, portions, item.Quantity, item.Id)
                with { Name = item.Name, Size = item.Portion };
            bool standard = variants.TryGetValue(item.ProductVariantId, out var variant) &&
                SameRecipe(portions, variant.Recipe);
            result.Add(new RepeatLine(current, item.UnitPrice, standard));
        }
        return result;
    }

    public Task<int> Repeat(int user, int order, IReadOnlyList<RepeatLine> preview) => database.Write(async db =>
    {
        var current = await RepeatLines(db, user, order);
        if (!current.Select(RepeatSignature).SequenceEqual(preview.Select(RepeatSignature)))
            throw new RepeatChangedException();

        var standardItems = await db.CartItems.Where(i => i.UserId == user && !i.Custom)
            .Include(i => i.Ingredients).ToDictionaryAsync(i => i.ProductVariantId);
        int quantity = 0;
        foreach (var item in current.Where(i => i.Available))
        {
            var line = item.Current;
            if (item.Standard && standardItems.TryGetValue(line.VariantId, out var existing) &&
                SameRecipe(line.Portions, existing.Ingredients.Select(i => new Portion(i.IngredientId, i.Portions))))
            {
                if (existing.Quantity + line.Quantity > 99)
                    throw new InvalidOperationException("В одной позиции может быть не больше 99 товаров.");
                existing.Quantity += line.Quantity;
            }
            else
            {
                bool custom = !item.Standard || standardItems.ContainsKey(line.VariantId);
                var added = CartService.Add(db, user, line.VariantId, line.Portions, custom, line.Quantity);
                if (!custom)
                    standardItems.Add(line.VariantId, added);
            }
            quantity += line.Quantity;
        }
        return quantity;
    }, user);

    private static (string Line, string? Issue, bool Standard) RepeatSignature(RepeatLine item) =>
        (Signature(item.Current), item.Current.Issue, item.Standard);

    private static bool SameRecipe(IEnumerable<Portion> first, IEnumerable<Portion> second) =>
        first.OrderBy(p => p.Id).SequenceEqual(second.OrderBy(p => p.Id));

    private static Purchase Map(Order o)
    {
        double seconds = (DateTime.UtcNow - o.CreatedAt).TotalSeconds;
        string status = o.CancelledAt.HasValue ? "Отменён" : o.DeliveredAt.HasValue ? "Доставлен"
            : seconds >= 60 ? "В пути" : seconds >= 30 ? "Готовится" : "Принят";
        return new Purchase(o.Id, o.CreatedAt, o.DeliveryDueAt, o.DeliveredAt, o.CancelledAt, status, o.Subtotal - o.Discount, o.Discount,
            o.Items.Select(i => new PurchaseLine(i.Name, i.Portion, i.Quantity, i.UnitPrice,
                string.Join(", ", i.Ingredients.Select(t => $"{t.Name} ×{t.Portions}")))).ToList());
    }
}
