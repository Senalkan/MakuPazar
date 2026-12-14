namespace MakuPazar.Core.Models;

public static class IlanTurleri
{
    public const string Satis = "SATIS";
    public const string Ihtiyac = "IHTIYAC";
}

public static class UrunDurumlari
{
    public const string Sifir = "Sifir";
    public const string YeniGibi = "YeniGibi";
    public const string Iyi = "Iyi";
    public const string Orta = "Orta";

    public static string EtiketGetir(string? kod) => kod switch
    {
        Sifir => "Sıfır",
        YeniGibi => "Yeni Gibi",
        Iyi => "İyi",
        Orta => "Orta",
        _ => "Belirtilmedi"
    };
}

public static class IlanDurumlari
{
    public const string Aktif = "Aktif";
    public const string Pasif = "Pasif";
    public const string Satildi = "Satildi";
    public const string Kaldirildi = "Kaldirildi";
}

public static class IlanSiralamalari
{
    public const string Rastgele = "Rastgele";
    public const string EnYeni = "EnYeni";
    public const string EnEski = "EnEski";
    public const string EnPahali = "EnPahali";
    public const string EnUcuz = "EnUcuz";
    public const string EnCokGoruntulenen = "EnCokGoruntulenen";
}

public sealed class Ilan
{
    public int IlanId { get; set; }
    public int KullaniciId { get; set; }
    public string SaticiAdSoyad { get; set; } = string.Empty;
    public string? SaticiOgrenciNo { get; set; }
    public string SaticiBolum { get; set; } = string.Empty;
    public int KategoriId { get; set; }
    public string KategoriAdi { get; set; } = string.Empty;
    public string IlanTuru { get; set; } = IlanTurleri.Satis;
    public string Baslik { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    public decimal? Fiyat { get; set; }
    public decimal? MaksimumButce { get; set; }
    public string? UrunDurumu { get; set; }
    public string IlanDurumu { get; set; } = IlanDurumlari.Aktif;
    public int GoruntulenmeSayisi { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? GuncellemeTarihi { get; set; }
    public string? KapakFotoYolu { get; set; }
    public bool FavorideMi { get; set; }
    public Kullanici? Kullanici { get; set; }
    public Kategori? Kategori { get; set; }
    public List<IlanFotografi> Fotograflar { get; set; } = new();

    public decimal GosterilenTutar => Fiyat ?? MaksimumButce ?? 0m;
}

public sealed class IlanFotografi
{
    public int FotoId { get; set; }
    public int IlanId { get; set; }
    public string DosyaYolu { get; set; } = string.Empty;
    public bool KapakMi { get; set; }
    public DateTime YuklenmeTarihi { get; set; }
}

public sealed class IlanFiltreIstegi
{
    public string? AramaMetni { get; set; }
    public int? KategoriId { get; set; }
    public string? IlanTuru { get; set; }
    public string? UrunDurumu { get; set; }
    public decimal? MinFiyat { get; set; }
    public decimal? MaxFiyat { get; set; }
    public string Siralama { get; set; } = IlanSiralamalari.Rastgele;
    public int? AktifKullaniciId { get; set; }
}

public sealed class IlanOlusturIstegi
{
    public int KullaniciId { get; set; }
    public int KategoriId { get; set; }
    public string IlanTuru { get; set; } = IlanTurleri.Satis;
    public string Baslik { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    public decimal? Fiyat { get; set; }
    public decimal? MaksimumButce { get; set; }
    public string? UrunDurumu { get; set; }
    public string? FotoYolu { get; set; }
}

public sealed class IlanGuncelleIstegi
{
    public int IlanId { get; set; }
    public int IslemYapanId { get; set; }
    public int KategoriId { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    public decimal? Fiyat { get; set; }
    public decimal? MaksimumButce { get; set; }
    public string? UrunDurumu { get; set; }
    public string IlanDurumu { get; set; } = IlanDurumlari.Aktif;
    public string? FotoYolu { get; set; }
}
