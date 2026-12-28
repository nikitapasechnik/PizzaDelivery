using PizzaDelivery.DAL;

namespace PizzaDelivery.BLL;

public sealed class PizzaApplication
{
    public CatalogService Catalog { get; }
    public AuthService Auth { get; }
    public CartService Cart { get; }
    public OrderService Orders { get; }
    public CouponService Coupons { get; }
    public ReportService Reports { get; }

    public PizzaApplication(string connectionString)
    {
        var database = new PizzaDatabase(connectionString);
        Catalog = new CatalogService(database);
        Auth = new AuthService(database);
        Cart = new CartService(database);
        Orders = new OrderService(database);
        Coupons = new CouponService(database);
        Reports = new ReportService(Orders);
    }
}
