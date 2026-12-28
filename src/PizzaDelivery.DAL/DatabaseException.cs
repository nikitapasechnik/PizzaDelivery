namespace PizzaDelivery.DAL;

public sealed class DatabaseException : Exception
{
    public DatabaseException(string message, Exception inner) : base(message, inner) { }
}
