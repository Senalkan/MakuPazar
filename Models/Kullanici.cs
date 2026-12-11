namespace MakuPazar.Core.Models;

/// <summary>
/// Platformdaki kullanici rollerini tanimlar.
/// </summary>
public static class KullaniciRolleri
{
    public const string Ogrenci = "Ogrenci";
    public const string Yonetici = "Yonetici";
}

/// <summary>
/// Kullanicilar tablosuna karsilik gelen alan varligi.
/// </summary>
public sealed class Kullanici
{
    public int KullaniciId { get; set; }
    public string? OgrenciNo { get; set; }
    public string? DisSistemId { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public string SifreHash { get; set; } = string.Empty;
    public string Universite { get; set; } = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)";
    public string Bolum { get; set; } = string.Empty;
    public string Rol { get; set; } = KullaniciRolleri.Ogrenci;
    public string? ProfilFotoYolu { get; set; }
    public bool AktifMi { get; set; } = true;
    public DateTime KayitTarihi { get; set; }
}

/// <summary>
/// Yeni ogrenci/kullanici kaydi icin veri transfer nesnesi (WinForms ve Web/Mobil API uyumlu).
/// </summary>
public sealed class KullaniciKayitIstegi
{
    public string? OgrenciNo { get; set; }
    public string? DisSistemId { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public string Sifre { get; set; } = string.Empty;
    public string Universite { get; set; } = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)";
    public string Bolum { get; set; } = string.Empty;
    public string? ProfilFotoYolu { get; set; }
}

/// <summary>
/// Kullanici profil guncelleme istegi.
/// </summary>
public sealed class ProfilGuncellemeIstegi
{
    public int KullaniciId { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string? OgrenciNo { get; set; }
    public string Universite { get; set; } = string.Empty;
    public string Bolum { get; set; } = string.Empty;
    public string? ProfilFotoYolu { get; set; }
}

/// <summary>
/// Servis katmani islemleri icin standart sonuc zarfi.
/// </summary>
public class IslemSonucu
{
    public bool Basarili { get; init; }
    public string Mesaj { get; init; } = string.Empty;

    public static IslemSonucu Tamam(string mesaj = "İşlem başarılı.") =>
        new() { Basarili = true, Mesaj = mesaj };

    public static IslemSonucu Hata(string mesaj) =>
        new() { Basarili = false, Mesaj = mesaj };
}

/// <summary>
/// Veri donen servis islemleri icin standart sonuc zarfi.
/// </summary>
public sealed class IslemSonucu<T> : IslemSonucu
{
    public T? Veri { get; init; }

    public static IslemSonucu<T> Tamam(T veri, string mesaj = "İşlem başarılı.") =>
        new() { Basarili = true, Veri = veri, Mesaj = mesaj };

    public new static IslemSonucu<T> Hata(string mesaj) =>
        new() { Basarili = false, Mesaj = mesaj };
}
