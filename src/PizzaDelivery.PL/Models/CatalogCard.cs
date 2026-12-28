using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.PL.Models;

public sealed class CatalogCard
{
    public CatalogCard(MenuProduct product) => Product = product;

    public MenuProduct Product { get; }
    public string Category => Product.Category;
    public string Name => Product.Name;
    public string Description => Product.Description;
    public bool CanCustomize => Category == "Пицца";
    public string? Photo
    {
        get
        {
            string key = Product.Photo;
            if (string.IsNullOrEmpty(key))
            {
                key = Name switch
                {
                    "Курица и перец" => "chicken-pepper",
                    "Ветчина и грибы" => "ham-mushroom",
                    "Два сыра" => "two-cheeses",
                    "Морс" => "mors",
                    "Чесночные гренки" => "garlic-toast",
                    "Чизкейк" => "cheesecake",
                    _ => ""
                };
            }

            return key.Length == 0 ? null : $"pack://application:,,,/Images/{key}.jpg";
        }
    }
}
