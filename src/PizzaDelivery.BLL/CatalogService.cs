using Microsoft.EntityFrameworkCore;
using PizzaDelivery.DAL.Entities;
using PizzaDelivery.BLL.Dto;
using PizzaDelivery.DAL;

namespace PizzaDelivery.BLL;

public sealed class CatalogService
{
    private readonly PizzaDatabase database;
    internal CatalogService(PizzaDatabase database) => this.database = database;
    public Task<Menu> Load() => database.Read(Read);

    internal static async Task<Menu> Read(PizzaDbContext db)
    {
        var products = (await db.Products.AsNoTracking().Where(p => p.Active)
            .Include(p => p.Variants).ThenInclude(v => v.Recipe).AsSplitQuery().OrderBy(p => p.Id).ToListAsync()).Select(p => new MenuProduct(p.Id, p.Name, p.Category, p.Description, p.Image,
            p.IsBuilder, p.Variants.OrderBy(v => v.Id).Select(v => new MenuVariant(v.Id, v.Portion, v.Price,
                v.Recipe.Select(r => new Portion(r.IngredientId, r.Portions)).ToArray())).ToArray())).ToList();
        var toppings = (await db.Ingredients.AsNoTracking().OrderBy(i => i.Id).ToListAsync()).Select(i => new Topping(i.Id, i.Name, i.Price, i.Active)).ToList();
        return new Menu(products, toppings);
    }

    public static CartLine Price(Menu menu, int variantId, IReadOnlyCollection<Portion> portions, int quantity, int lineId = 0)
    {
        var product = menu.Products.FirstOrDefault(p => p.Variants.Any(v => v.Id == variantId));
        var variant = product?.Variants.First(v => v.Id == variantId);
        if (variant is null || product is null)
            return new CartLine(lineId, variantId, "Товар недоступен", "", quantity, 0, "", [], "Позиция снята с продажи.");

        var toppings = menu.Toppings.ToDictionary(i => i.Id);
        var issue = portions.Any(p => !toppings.TryGetValue(p.Id, out var item) || !item.Active)
            ? "В составе есть недоступный ингредиент." : null;
        if (portions.Any(p => p.Count is < 1 or > 5) || portions.Select(p => p.Id).Distinct().Count() != portions.Count)
            issue = "Проверь количество порций.";
        decimal Cost(IEnumerable<Portion> recipe) => recipe.Sum(p =>
            toppings.TryGetValue(p.Id, out var item) ? p.Count * item.Price : 0);
        var minimum = menu.Products.FirstOrDefault(p => p.Builder)?.Variants.FirstOrDefault(v => v.Size == variant.Size)?.Price ?? 1m;
        decimal price = Math.Max(minimum, variant.Price + Cost(portions) - Cost(variant.Recipe));
        string recipe = string.Join(", ", portions.Select(p =>
            $"{toppings.GetValueOrDefault(p.Id)?.Name ?? "Ингредиент"} ×{p.Count}"));
        return new CartLine(lineId, variantId, product.Name, variant.Size, quantity, price, recipe, portions.ToArray(), issue);
    }

    internal static MenuVariant Variant(Menu menu, int id) => menu.Products.SelectMany(p => p.Variants)
        .FirstOrDefault(v => v.Id == id) ?? throw new InvalidOperationException("Товар больше недоступен.");

    internal static void RequireAvailable(CartLine line)
    {
        if (line.Issue is string issue)
            throw new InvalidOperationException(issue);
    }
}
