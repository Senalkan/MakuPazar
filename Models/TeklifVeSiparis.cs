namespace MakuPazar.Core.Models;

public static class TeklifDurumlari
{
    public const string Beklemede = "Beklemede";
    public const string KabulEdildi = "KabulEdildi";
    public const string Reddedildi = "Reddedildi";
    public const string IptalEdildi = "IptalEdildi";
}

public static class SiparisDurumlari
{
    public const string Beklemede = "Beklemede";
    public const string Onaylandi = "Onaylandi";
    public const string Tamamlandi = "Tamamlandi";
    public const string IptalEdildi = "IptalEdildi";
}

public sealed class Teklif
{
    public int TeklifId { get; set; }
    public int IlanId { get; set; }
    public string IlanBaslik { get; set; } = string.Empty;
    public int IlanSahibiId { get; set; }
    public string IlanSahibiAdSoyad { get; set; } = string.Empty;
    public int TeklifVerenId { get; set; }
    public string TeklifVerenAdSoyad { get; set; } = string.Empty;
    public string? TeklifVerenOgrenciNo { get; set; }
    public int? SunulanIlanId { get; set; }
    public string? SunulanIlanBaslik { get; set; }
    public decimal TeklifTutari { get; set; }
    public string? Aciklama { get; set; }
    public string Durum { get; set; } = TeklifDurumlari.Beklemede;
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? YanitTarihi { get; set; }

    // Karsi teklif akisi
    public int? SonTeklifVerenId { get; set; }
    public string? SonTeklifVerenAdSoyad { get; set; }
    public string? TeslimNoktasi { get; set; }
    public int KarsiTeklifSayisi { get; set; }
    public int? OlusturulanSiparisId { get; set; }

    // Sinif diyagrami ve gezinim iliskileri
    public Ilan? Ilan { get; set; }
    public Ilan? SunulanIlan { get; set; }
    public Kullanici? TeklifVeren { get; set; }

    /// <summary>Teklifin son hâli belirtilen kullanıcıya mı ait?</summary>
    public bool SonTeklifSahibiMi(int kullaniciId) =>
        (SonTeklifVerenId ?? TeklifVerenId) == kullaniciId;
}

public sealed class TeklifGonderIstegi
{
    public int IlanId { get; set; }
    public int TeklifVerenId { get; set; }
    public int? SunulanIlanId { get; set; }
    public decimal TeklifTutari { get; set; }
    public string? Aciklama { get; set; }
    public string? TeslimNoktasi { get; set; }
}

public sealed class IlanEslesme
{
    public int IhtiyacIlanId { get; set; }
    public string IhtiyacBaslik { get; set; } = string.Empty;
    public decimal MaksimumButce { get; set; }
    public int ArayanKullaniciId { get; set; }
    public string ArayanAdSoyad { get; set; } = string.Empty;
    public int SatisIlanId { get; set; }
    public string SatisBaslik { get; set; } = string.Empty;
    public decimal SatisFiyat { get; set; }
    public int SaticiKullaniciId { get; set; }
    public string SaticiAdSoyad { get; set; } = string.Empty;
    public string KategoriAdi { get; set; } = string.Empty;
}

public sealed class Siparis
{
    public int SiparisId { get; set; }
    public int IlanId { get; set; }
    public string IlanBaslik { get; set; } = string.Empty;
    public int AliciId { get; set; }
    public string AliciAdSoyad { get; set; } = string.Empty;
    public int SaticiId { get; set; }
    public string SaticiAdSoyad { get; set; } = string.Empty;
    public decimal AnlasilanTutar { get; set; }
    public string TeslimNoktasi { get; set; } = string.Empty;
    public string Durum { get; set; } = SiparisDurumlari.Beklemede;
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? TamamlanmaTarihi { get; set; }
    public bool DegerlendirildiMi { get; set; }

    // Karsilikli onay akisi
    public bool AliciOnayladiMi { get; set; }
    public bool SaticiOnayladiMi { get; set; }
    public bool OtomatikOnaylandiMi { get; set; }
    public DateTime? AliciOnayTarihi { get; set; }
    public DateTime? SaticiOnayTarihi { get; set; }
    public DateTime? OnaySonTarihi { get; set; }

    // Sinif diyagrami ve gezinim iliskileri
    public Ilan? Ilan { get; set; }
    public Kullanici? Alici { get; set; }
    public Kullanici? Satici { get; set; }

    public bool KarsilikliOnaylandiMi => AliciOnayladiMi && SaticiOnayladiMi;
}
