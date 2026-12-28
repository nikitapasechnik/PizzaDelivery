using PdfSharp.Fonts;

namespace PizzaDelivery.BLL;

internal sealed class ReportFonts : IFontResolver
{
    public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) =>
        new FontResolverInfo(bold ? "LiberationSans-Bold" : "LiberationSans-Regular");

    public byte[] GetFont(string faceName)
    {
        using var stream = typeof(ReportFonts).Assembly
            .GetManifestResourceStream("PizzaDelivery.BLL.Fonts." + faceName + ".ttf")
            ?? throw new InvalidOperationException("Шрифт PDF не найден.");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }
}
