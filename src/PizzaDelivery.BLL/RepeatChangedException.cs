namespace PizzaDelivery.BLL;

public sealed class RepeatChangedException : InvalidOperationException
{
    public RepeatChangedException() : base("Цены или наличие изменились. Проверь состав заказа.") { }
}
