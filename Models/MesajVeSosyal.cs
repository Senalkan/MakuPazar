namespace MakuPazar.Core.Models;

/// <summary>
/// Mesajlaşma ekranındaki sol kişi listesinde gösterilen sohbet özeti DTO'su.
/// <c>sp_SohbetKisileriniGetir</c> sorgusunun sonucunu taşır.
/// </summary>
public sealed class SohbetKisisi
{
    public int KarsiTarafId { get; set; }
    public string KarsiTarafAdSoyad { get; set; } = string.Empty;
    public string KarsiTarafBolum { get; set; } = string.Empty;
    public string? KarsiTarafFotoYolu { get; set; }
    public DateTime SonMesajTarihi { get; set; }
    public int OkunmamisSayisi { get; set; }
    public string SonMesajIcerik { get; set; } = string.Empty;
}

/// <summary>
/// Veritabanındaki <c>dbo.Mesajlar</c> tablosuna karşılık gelen mesaj varlığı.
/// İki öğrenci arasındaki ilan bağlantılı veya genel yazışmaları temsil eder.
/// </summary>
public sealed class Mesaj
{
    public int MesajId { get; set; }
    public int GonderenId { get; set; }
    public string GonderenAdSoyad { get; set; } = string.Empty;
    public string? GonderenFotoYolu { get; set; }
    public int AliciId { get; set; }
    public string AliciAdSoyad { get; set; } = string.Empty;
    public int? IlanId { get; set; }
    public string? IlanBaslik { get; set; }
    public string Icerik { get; set; } = string.Empty;
    public bool OkunduMu { get; set; }
    public DateTime GonderimTarihi { get; set; }

    // Sınıf diyagramı ve ilişkisel gezinim (navigation) özellikleri
    public Kullanici? Gonderen { get; set; }
    public Kullanici? Alici { get; set; }
    public Ilan? Ilan { get; set; }
}

/// <summary>
/// Veritabanındaki <c>dbo.Degerlendirmeler</c> tablosuna karşılık gelen puanlama varlığı.
/// Tamamlanan bir sipariş sonrası alıcının satıcıya verdiği 1–5 yıldız ve yorumu tutar.
/// </summary>
public sealed class Degerlendirme
{
    public int DegerlendirmeId { get; set; }
    public int SiparisId { get; set; }
    public int IlanId { get; set; }
    public string IlanBaslik { get; set; } = string.Empty;
    public int DegerlendirenId { get; set; }
    public string DegerlendirenAdSoyad { get; set; } = string.Empty;
    public string? DegerlendirenFotoYolu { get; set; }
    public byte Puan { get; set; }
    public string? Yorum { get; set; }
    public DateTime OlusturmaTarihi { get; set; }

    // Sınıf diyagramı ve ilişkisel gezinim (navigation) özellikleri
    public Siparis? Siparis { get; set; }
    public Kullanici? Degerlendiren { get; set; }
}

/// <summary>
/// Veritabanındaki <c>dbo.Bildirimler</c> tablosuna karşılık gelen bildirim varlığı.
/// Trigger ve Stored Procedure'ler tarafından üretilen olayları kullanıcıya iletir.
/// </summary>
public sealed class Bildirim
{
    public int BildirimId { get; set; }
    public int KullaniciId { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public string Mesaj { get; set; } = string.Empty;
    public string BildirimTuru { get; set; } = string.Empty;
    public bool OkunduMu { get; set; }
    public DateTime OlusturmaTarihi { get; set; }

    // Sınıf diyagramı ve ilişkisel gezinim (navigation) özellikleri
    public Kullanici? Kullanici { get; set; }
}

/// <summary>
/// Tamamlanan satış sayısına ve puan ortalamasına göre oluşturulan satıcı sıralaması DTO'su.
/// <c>sp_EnCokSatanOgrenciler</c> (GROUP BY / HAVING / JOIN) çıktısını taşır.
/// </summary>
public sealed class SaticiSiralamasiOgesi
{
    public int KullaniciId { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string? OgrenciNo { get; set; }
    public string Universite { get; set; } = string.Empty;
    public string Bolum { get; set; } = string.Empty;
    public string? ProfilFotoYolu { get; set; }
    public int ToplamSatisSayisi { get; set; }
    public decimal ToplamSatisCirosu { get; set; }
    public decimal OrtalamaPuan { get; set; }
    public int DegerlendirmeSayisi { get; set; }
}

/// <summary>
/// Satıcı profil penceresinde gösterilen özet performans ve güven puanı DTO'su.
/// </summary>
public sealed class SaticiProfilOzeti
{
    public int KullaniciId { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string? OgrenciNo { get; set; }
    public string Universite { get; set; } = string.Empty;
    public string Bolum { get; set; } = string.Empty;
    public string? ProfilFotoYolu { get; set; }
    public DateTime KayitTarihi { get; set; }
    public int TamamlananSatisSayisi { get; set; }
    public decimal OrtalamaPuan { get; set; }
    public int DegerlendirmeSayisi { get; set; }
}

/// <summary>
/// Kategori bazında ilan sayısı ve fiyat özetlerini (AVG, MIN, MAX) taşıyan rapor DTO'su.
/// </summary>
public sealed class KategoriIstatistigi
{
    public int KategoriId { get; set; }
    public string KategoriAdi { get; set; } = string.Empty;
    public int ToplamIlanSayisi { get; set; }
    public int AktifSatisSayisi { get; set; }
    public int AktifIhtiyacSayisi { get; set; }
    public decimal OrtalamaSatisFiyati { get; set; }
    public decimal EnDusukSatisFiyati { get; set; }
    public decimal EnYuksekSatisFiyati { get; set; }
}

/// <summary>
/// Yönetici panelindeki genel sistem metriklerini taşıyan özet istatistik DTO'su.
/// </summary>
public sealed class YoneticiGenelIstatistigi
{
    public int ToplamKullanici { get; set; }
    public int AktifIlanSayisi { get; set; }
    public int SatilanIlanSayisi { get; set; }
    public int TamamlananSiparisSayisi { get; set; }
    public decimal ToplamIslemHacmi { get; set; }
    public decimal OrtalamaSatisFiyati { get; set; }
    public decimal EnYuksekSatisFiyati { get; set; }
    public decimal EnDusukSatisFiyati { get; set; }
}

/// <summary>
/// Yönetici panelindeki moderasyon tablosu için ilan özet bilgilerini taşıyan DTO.
/// </summary>
public sealed class YoneticiIlanOzeti
{
    public int IlanId { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public string IlanTuru { get; set; } = string.Empty;
    public string IlanDurumu { get; set; } = string.Empty;
    public decimal Tutar { get; set; }
    public int GoruntulenmeSayisi { get; set; }
    public string KategoriAdi { get; set; } = string.Empty;
    public string SaticiAdSoyad { get; set; } = string.Empty;
    public string? SaticiOgrenciNo { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
}
