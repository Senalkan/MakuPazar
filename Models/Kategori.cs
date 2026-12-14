namespace MakuPazar.Core.Models;

/// <summary>
/// Veritabanındaki <c>dbo.Kategoriler</c> tablosuna karşılık gelen alan varlığı (Entity).
/// İlanları konusal olarak gruplamak ve filtrelemek için kullanılır.
/// </summary>
public sealed class Kategori
{
    public int KategoriId { get; set; }
    public string KategoriAdi { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public string? IkonKodu { get; set; }
    public bool AktifMi { get; set; } = true;
    public DateTime OlusturmaTarihi { get; set; }
}
