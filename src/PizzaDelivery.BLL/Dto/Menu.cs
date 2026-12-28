namespace PizzaDelivery.BLL.Dto;

public record Menu(IReadOnlyList<MenuProduct> Products, IReadOnlyList<Topping> Toppings);
