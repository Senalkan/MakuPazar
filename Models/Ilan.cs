namespace MakuPazar.Core.Models;

/// <summary>
/// İlan türlerini tanımlayan sabit değerler.
/// Veritabanındaki <c>Ilanlar.IlanTuru</c> sütununun CHECK kısıtlamasıyla birebir eşleşir.
/// </summary>
public static class IlanTurleri
{
    public const string Satis = "SATIS";
    public const string Ihtiyac = "IHTIYAC";
}

/// <summary>
/// İkinci el ürünlerin kullanım durumunu tanımlayan sabitler ve kullanıcı arayüzü etiketleri.
/// </summary>
public static class UrunDurumlari
{
    public const string Sifir = "Sifir";
    public const string YeniGibi = "YeniGibi";
    public const string Iyi = "Iyi";
    public const string Orta = "Orta";

    /// <summary>Veritabanı kodunu ekranda gösterilecek Türkçe etikete dönüştürür.</summary>
    public static string EtiketGetir(string? kod) => kod switch
    {
        Sifir => "Sıfır",
        YeniGibi => "Yeni Gibi",
        Iyi => "İyi",
        Orta => "Orta",
        _ => "Belirtilmedi"
    };
}

/// <summary>
/// İlanın yaşam döngüsü durumlarını tanımlayan sabit değerler.
/// </summary>
public static class IlanDurumlari
{
    public const string Aktif = "Aktif";
    public const string Pasif = "Pasif";
    public const string Satildi = "Satildi";
    public const string Kaldirildi = "Kaldirildi";
}

/// <summary>
/// Ana sayfa listelemelerinde kullanılan sıralama seçenekleri.
/// </summary>
public static class IlanSiralamalari
{
    public const string Rastgele = "Rastgele";
    public const string EnYeni = "EnYeni";
    public const string EnEski = "EnEski";
    public const string EnPahali = "EnPahali";
    public const string EnUcuz = "EnUcuz";
    public const string EnCokGoruntulenen = "EnCokGoruntulenen";
}

/// <summary>
/// Veritabanındaki <c>dbo.Ilanlar</c> tablosuna karşılık gelen alan varlığı (Entity).
/// Hem satış (<c>SATIS</c>) hem ihtiyaç (<c>IHTIYAC</c>) ilanlarını tek modelde temsil eder;
/// JOIN sorgularından gelen satıcı, kategori ve kapak fotoğrafı özet alanlarını da taşır.
/// </summary>
public sealed class Ilan
{
    public int IlanId { get; set; }
    public int KullaniciId { get; set; }
    public string SaticiAdSoyad { get; set; } = string.Empty;
    public string? SaticiOgrenciNo { get; set; }
    public string SaticiBolum { get; set; } = string.Empty;
    public string? SaticiProfilFotoYolu { get; set; }
    public int KategoriId { get; set; }
    public string KategoriAdi { get; set; } = string.Empty;
    public string IlanTuru { get; set; } = IlanTurleri.Satis;
    public string Baslik { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    // Satış ilanında Fiyat dolu, İhtiyaç ilanında MaksimumButce dolu olduğu için ikisi de nullable (decimal?) tanımlıdır
    public decimal? Fiyat { get; set; }
    public decimal? MaksimumButce { get; set; }
    public string? UrunDurumu { get; set; }
    public string IlanDurumu { get; set; } = IlanDurumlari.Aktif;
    public int GoruntulenmeSayisi { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? GuncellemeTarihi { get; set; }
    public string? KapakFotoYolu { get; set; }
    public int FotoSayisi { get; set; }
    public bool FavorideMi { get; set; }

    // İlişkisel gezinim (navigation) özellikleri — Class Diagram (.cd) üzerindeki bağlantı oklarını da üretir
    public Kullanici? Kullanici { get; set; }
    public Kategori? Kategori { get; set; }
    public List<IlanFotografi> Fotograflar { get; set; } = new();

    /// <summary>Satış ilanında fiyatı, ihtiyaç ilanında maksimum bütçeyi döndürür.</summary>
    // '=>' Sadece okunabilen (get-only) hesaplanan özellik; '??' soldaki null ise sağdakine geçer
    public decimal GosterilenTutar => Fiyat ?? MaksimumButce ?? 0m;
}

/// <summary>
/// <c>dbo.IlanFotograflari</c> tablosuna karşılık gelen çoklu ilan görseli varlığı.
/// </summary>
public sealed class IlanFotografi
{
    public int FotoId { get; set; }
    public int IlanId { get; set; }
    public string DosyaYolu { get; set; } = string.Empty;
    public bool KapakMi { get; set; }
    public DateTime YuklenmeTarihi { get; set; }
}

/// <summary>
/// İlan arama ve filtreleme ekranından gelen kriterleri <c>sp_IlanlariFiltrele</c> yordamına taşıyan DTO.
/// </summary>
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

/// <summary>
/// Yeni satış veya ihtiyaç ilanı oluşturma isteğini taşıyan veri transfer nesnesi (DTO).
/// </summary>
public sealed class IlanOlusturIstegi
{
    public int KullaniciId { get; set; }
    public int KategoriId { get; set; }
    public string IlanTuru { get; set; } = IlanTurleri.Satis;
    public string Baslik { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    // Satış ilanında Fiyat dolu, İhtiyaç ilanında MaksimumButce dolu olduğu için ikisi de nullable (decimal?) tanımlıdır
    public decimal? Fiyat { get; set; }
    public decimal? MaksimumButce { get; set; }
    public string? UrunDurumu { get; set; }
    public string? FotoYolu { get; set; }
    public List<string> FotoYollari { get; set; } = new();
}

/// <summary>
/// Mevcut bir ilanı güncelleme isteğini taşıyan veri transfer nesnesi (DTO).
/// </summary>
public sealed class IlanGuncelleIstegi
{
    public int IlanId { get; set; }
    public int IslemYapanId { get; set; }
    public int KategoriId { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    // Satış ilanında Fiyat dolu, İhtiyaç ilanında MaksimumButce dolu olduğu için ikisi de nullable (decimal?) tanımlıdır
    public decimal? Fiyat { get; set; }
    public decimal? MaksimumButce { get; set; }
    public string? UrunDurumu { get; set; }
    public string IlanDurumu { get; set; } = IlanDurumlari.Aktif;
    public string? FotoYolu { get; set; }
    public List<string> FotoYollari { get; set; } = new();
    public bool FotograflarGuncellendi { get; set; }
}
