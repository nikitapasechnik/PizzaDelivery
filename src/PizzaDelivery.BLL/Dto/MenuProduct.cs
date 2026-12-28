namespace PizzaDelivery.BLL.Dto;

public record MenuProduct(int Id, string Name, string Category, string Description, string Photo,
    bool Builder, MenuVariant[] Variants);
