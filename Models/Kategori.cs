namespace MakuPazar.Core.Models;

/// <summary>
/// Kategoriler tablosuna karsilik gelen alan varligi.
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
