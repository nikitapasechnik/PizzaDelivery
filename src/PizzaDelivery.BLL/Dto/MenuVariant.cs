namespace PizzaDelivery.BLL.Dto;

public record MenuVariant(int Id, string Size, decimal Price, Portion[] Recipe);
