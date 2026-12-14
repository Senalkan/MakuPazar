namespace MakuPazar.Core.Models;

public sealed class SohbetKisisi
{
    public int KarsiTarafId { get; set; }
    public string KarsiTarafAdSoyad { get; set; } = string.Empty;
    public string KarsiTarafBolum { get; set; } = string.Empty;
    public DateTime SonMesajTarihi { get; set; }
    public int OkunmamisSayisi { get; set; }
    public string SonMesajIcerik { get; set; } = string.Empty;
}

public sealed class Mesaj
{
    public int MesajId { get; set; }
    public int GonderenId { get; set; }
    public string GonderenAdSoyad { get; set; } = string.Empty;
    public int AliciId { get; set; }
    public string AliciAdSoyad { get; set; } = string.Empty;
    public int? IlanId { get; set; }
    public string? IlanBaslik { get; set; }
    public string Icerik { get; set; } = string.Empty;
    public bool OkunduMu { get; set; }
    public DateTime GonderimTarihi { get; set; }

    // Sinif diyagrami ve gezinim iliskileri
    public Kullanici? Gonderen { get; set; }
    public Kullanici? Alici { get; set; }
    public Ilan? Ilan { get; set; }
}

public sealed class Degerlendirme
{
    public int DegerlendirmeId { get; set; }
    public int SiparisId { get; set; }
    public int DegerlendirenId { get; set; }
    public string DegerlendirenAdSoyad { get; set; } = string.Empty;
    public byte Puan { get; set; }
    public string? Yorum { get; set; }
    public DateTime OlusturmaTarihi { get; set; }

    // Sinif diyagrami ve gezinim iliskileri
    public Siparis? Siparis { get; set; }
    public Kullanici? Degerlendiren { get; set; }
}

public sealed class Bildirim
{
    public int BildirimId { get; set; }
    public int KullaniciId { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public string Mesaj { get; set; } = string.Empty;
    public string BildirimTuru { get; set; } = string.Empty;
    public bool OkunduMu { get; set; }
    public DateTime OlusturmaTarihi { get; set; }

    // Sinif diyagrami ve gezinim iliskileri
    public Kullanici? Kullanici { get; set; }
}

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
