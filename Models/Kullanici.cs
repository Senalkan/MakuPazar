namespace MakuPazar.Core.Models;

/// <summary>
/// Platformdaki kullanıcı rollerini tanımlar.
/// Rol bazlı yetkilendirme (ör. yönetici paneli erişimi) bu sabitler üzerinden yürütülür.
/// </summary>
public static class KullaniciRolleri
{
    public const string Ogrenci = "Ogrenci";
    public const string Yonetici = "Yonetici";
}

/// <summary>
/// Veritabanındaki <c>dbo.Kullanicilar</c> tablosuna karşılık gelen alan varlığı (Entity).
/// Kampüs içi öğrenci ve yönetici hesap bilgilerini temsil eder.
/// </summary>
public sealed class Kullanici
{
    // { get; set; } Property (Özellik): Değeri hem okunabilir (get) hem değiştirilebilir (set)
    public int KullaniciId { get; set; }
    // string? (Nullable): Sonundaki '?' bu sütunun SQL'de NULL (boş) olabileceğini belirtir
    public string? OgrenciNo { get; set; }
    public string? DisSistemId { get; set; }
    // = string.Empty: Başlangıçta null kalmaması için boş metin atanır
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
/// Yeni öğrenci/kullanıcı kaydı için kullanılan veri transfer nesnesi (DTO).
/// Arayüz katmanından servis katmanına yalnızca kayıt için gereken ham verileri taşır.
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
/// Kullanıcı profil bilgilerini güncellemek için kullanılan veri transfer nesnesi (DTO).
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
/// Servis katmanı işlemleri için standart sonuç zarfı (Result Pattern).
/// İşlemin başarılı olup olmadığını ve kullanıcıya gösterilecek mesajı tek nesnede döndürür.
/// </summary>
public class IslemSonucu
{
    // { get; init; }: Değer yalnızca nesne ilk oluşturulurken (new IslemSonucu { ... }) verilebilir;
    // nesne oluştuktan sonra dışarıdan değiştirilemez (güvenli sonuç zarfı sağlar).
    public bool Basarili { get; init; }
    public string Mesaj { get; init; } = string.Empty;

    public static IslemSonucu Tamam(string mesaj = "İşlem başarılı.") =>
        new() { Basarili = true, Mesaj = mesaj };

    public static IslemSonucu Hata(string mesaj) =>
        new() { Basarili = false, Mesaj = mesaj };
}

/// <summary>
/// Başarı durumunda ek veri döndüren servis işlemleri için jenerik sonuç zarfı.
/// </summary>
// <T> Jenerik (Generic) sınıf ve ': IslemSonucu' kalıtımı (Basarili ve Mesaj alanlarını miras alır)
public sealed class IslemSonucu<T> : IslemSonucu
{
    public T? Veri { get; init; }

    public static IslemSonucu<T> Tamam(T veri, string mesaj = "İşlem başarılı.") =>
        new() { Basarili = true, Veri = veri, Mesaj = mesaj };

    public new static IslemSonucu<T> Hata(string mesaj) =>
        new() { Basarili = false, Mesaj = mesaj };
}
