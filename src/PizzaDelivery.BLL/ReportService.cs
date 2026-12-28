using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Fonts;
using PizzaDelivery.BLL.Dto;

namespace PizzaDelivery.BLL;

public sealed class ReportService
{
    private readonly OrderService orders;

    internal ReportService(OrderService orders) => this.orders = orders;

    public async Task<PurchaseReport> Build(int userId, DateTime from, DateTime to)
    {
        if (to.Date < from.Date)
            throw new InvalidOperationException("Проверь даты отчёта.");

        var purchases = await orders.List(userId);
        var rows = purchases.Where(o => o.Delivered is DateTime delivered &&
            delivered.ToLocalTime().Date >= from.Date && delivered.ToLocalTime().Date <= to.Date).ToList();
        return new PurchaseReport(from.Date, to.Date, rows);
    }

    public void SavePdf(PurchaseReport report, string path)
    {
        if (GlobalFontSettings.FontResolver is null)
            GlobalFontSettings.FontResolver = new ReportFonts();

        using var pdf = new PdfDocument();
        pdf.Info.Title = "Покупки за период";
        var title = new XFont("Liberation Sans", 19, XFontStyleEx.Bold);
        var text = new XFont("Liberation Sans", 11);
        using (var g = XGraphics.FromPdfPage(pdf.AddPage()))
        {
            g.DrawString("Покупки за период", title, XBrushes.Black, 44, 58);
            g.DrawString($"{report.From:d} — {report.To:d}", text, XBrushes.Black, 44, 80);
            g.DrawString($"Заказов: {report.Orders.Count}    Всего: {report.Total:N2} руб.    Скидки: {report.Discount:N2} руб.",
                text, XBrushes.Black, 44, 105);
            g.DrawString($"Средний чек: {report.Average:N2} руб.", text, XBrushes.Black, 44, 125);
            var weeks = report.Weeks;
            g.DrawString("Доставленные заказы по неделям", text, XBrushes.Black, 44, 162);
            if (weeks.Count == 0)
                g.DrawString("В выбранном периоде покупок нет.", text, XBrushes.Black, 44, 187);
            else
            {
                const int bottom = 315;
                g.DrawLine(XPens.Gray, 44, bottom, 548, bottom);
                double step = 504.0 / weeks.Count;
                decimal max = Math.Max(1, weeks.Max(w => w.Amount));
                var brush = new XSolidBrush(XColor.FromArgb(153, 55, 33));
                for (int i = 0; i < weeks.Count; i++)
                {
                    double bar = (double)(weeks[i].Amount / max) * 125;
                    if (bar > 0) g.DrawRectangle(brush, 44 + i * step, bottom - bar, Math.Max(.5, step * .7), bar);
                    if (i % Math.Max(1, (weeks.Count + 8) / 9) == 0)
                        g.DrawString(weeks[i].Week.ToString("dd.MM"), text, XBrushes.Black, 44 + i * step, 332);
                }
                g.DrawString($"Максимум за неделю: {max:N2} руб.", text, XBrushes.Black, 44, 357);
            }
            if (report.Favorites.Length > 0)
                g.DrawString("Популярные позиции: " + report.Favorites, text, XBrushes.Black, 44, 385);
        }
        foreach (var rows in report.Orders.Chunk(30))
        {
            using var g = XGraphics.FromPdfPage(pdf.AddPage());
            g.DrawString("Доставленные заказы", title, XBrushes.Black, 44, 58);
            g.DrawString("Заказ", text, XBrushes.Black, 44, 85);
            g.DrawString("Дата доставки", text, XBrushes.Black, 145, 85);
            g.DrawString("Скидка, руб.", text, XBrushes.Black, 320, 85);
            g.DrawString("Итого, руб.", text, XBrushes.Black, 450, 85);
            int y = 110;
            foreach (var order in rows)
            {
                g.DrawString($"№ {order.Id}", text, XBrushes.Black, 44, y);
                g.DrawString(order.Delivered!.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm"), text, XBrushes.Black, 145, y);
                g.DrawString(order.Discount.ToString("N2"), text, XBrushes.Black, 320, y);
                g.DrawString(order.Total.ToString("N2"), text, XBrushes.Black, 450, y);
                y += 22;
            }
        }
        pdf.Save(path);
    }
}
