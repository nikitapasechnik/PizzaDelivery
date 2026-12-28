using Microsoft.EntityFrameworkCore;
using PizzaDelivery.DAL.Entities;
using PizzaDelivery.BLL.Dto;
using PizzaDelivery.DAL;

namespace PizzaDelivery.BLL;

public sealed class CartService
{
    private readonly PizzaDatabase database;
    internal CartService(PizzaDatabase database) => this.database = database;

    public Task<CheckoutQuote> Quote(int user, int? coupon = null) =>
        database.Read(async db => await Quote(db, user, coupon));

    public Task<Dictionary<int, int>> StandardCounts(int user) => database.Read(async db =>
        await db.CartItems.Where(i => i.UserId == user && !i.Custom)
            .ToDictionaryAsync(i => i.ProductVariantId, i => i.Quantity));

    internal static async Task<CheckoutQuote> Quote(PizzaDbContext db, int user, int? coupon)
    {
        var menu = await CatalogService.Read(db);
        var rows = await db.CartItems.Where(i => i.UserId == user).Include(i => i.Ingredients).OrderBy(i => i.Id).ToListAsync();
        var lines = rows.Select(row => CatalogService.Price(menu, row.ProductVariantId,
            row.Ingredients.Select(i => new Portion(i.IngredientId, i.Portions)).ToArray(), row.Quantity, row.Id)).ToList();
        int percent = coupon is int id ? CouponService.Available(await db.Coupons.Where(c => c.UserId == user).OrderByDescending(c => c.Id).ToListAsync(), id).Percent : 0;
        return new CheckoutQuote(lines, coupon,
            decimal.Round(lines.Sum(line => line.Total) * percent / 100, 2, MidpointRounding.AwayFromZero));
    }

    public Task ChangeStandard(int user, int variantId, int change) => database.Write(async db =>
    {
        var line = await db.CartItems.Include(i => i.Ingredients)
            .SingleOrDefaultAsync(i => i.UserId == user && i.ProductVariantId == variantId && !i.Custom);
        if (change > 0)
        {
            var menu = await CatalogService.Read(db);
            var recipe = line is null ? CatalogService.Variant(menu, variantId).Recipe :
                line.Ingredients.Select(i => new Portion(i.IngredientId, i.Portions)).ToArray();
            CatalogService.RequireAvailable(CatalogService.Price(menu, variantId, recipe, 1));
            if (line is null)
                Add(db, user, variantId, recipe, false, 1);
            else
                Set(db, line, line.Quantity + change);
        }
        else if (line is not null)
            Set(db, line, line.Quantity + change);
        return true;
    }, user);

    public Task ChangeLine(int user, int lineId, int change) => database.Write(async db =>
    {
        var line = await db.CartItems.SingleOrDefaultAsync(i => i.UserId == user && i.Id == lineId);
        if (line is not null)
            Set(db, line, line.Quantity + change);
        return true;
    }, user);

    public Task AddCustom(int user, int variantId, Portion[] portions) => database.Write(async db =>
    {
        var menu = await CatalogService.Read(db);
        if (!menu.Products.Any(p => p.Category == "Пицца" && p.Variants.Any(v => v.Id == variantId)))
            throw new InvalidOperationException("Редактировать состав можно у пиццы.");
        CatalogService.RequireAvailable(CatalogService.Price(menu, variantId, portions, 1));
        Add(db, user, variantId, portions, true, 1);
        return true;
    }, user);

    internal static CartItem Add(PizzaDbContext db, int user, int variant, IEnumerable<Portion> portions, bool custom, int quantity)
    {
        var item = new CartItem
        {
            UserId = user, ProductVariantId = variant, Quantity = quantity, Custom = custom,
            Ingredients = portions.Select(p => new CartIngredient { IngredientId = p.Id, Portions = p.Count }).ToList()
        };
        db.CartItems.Add(item);
        return item;
    }

    private static void Set(PizzaDbContext db, CartItem line, int count)
    {
        if (count > 99)
            throw new InvalidOperationException("В одной позиции может быть не больше 99 товаров.");
        if (count <= 0)
            db.CartItems.Remove(line);
        else
            line.Quantity = count;
    }
}
