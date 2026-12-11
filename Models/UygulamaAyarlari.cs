namespace MakuPazar.Core.Models;

/// <summary>
/// appsettings.json yapilandirma modeli.
/// </summary>
public sealed class UygulamaAyarlari
{
    public VeritabaniAyarlari Veritabani { get; set; } = new();
    public GenelUygulamaAyarlari Uygulama { get; set; } = new();
}

public sealed class VeritabaniAyarlari
{
    public string BaglantiCumlesi { get; set; } = string.Empty;
}

public sealed class GenelUygulamaAyarlari
{
    public string Ad { get; set; } = "MaküPazar";
    public string VarsayilanUniversite { get; set; } = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)";
    public string EntegrasyonModu { get; set; } = "Bagimsiz";
}
