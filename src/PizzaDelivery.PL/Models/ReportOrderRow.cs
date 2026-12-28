using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.PL.Models;

public sealed class ReportOrderRow
{
    private readonly Purchase order;

    public ReportOrderRow(Purchase order) => this.order = order;

    public int Id => order.Id;
    public DateTime? LocalDeliveryDate => order.Delivered?.ToLocalTime();
    public decimal Total => order.Total;
}
