using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.PL.Models;

public sealed class CouponCard
{
    private readonly CouponInfo coupon;

    public CouponCard(CouponInfo coupon) => this.coupon = coupon;

    public int Percent => coupon.Percent;
    public DateTime Expires => coupon.Expiration.ToLocalTime();
    public string Status => coupon.Status;
    public bool IsAvailable => coupon.Status == "Доступен";
}
