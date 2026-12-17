using System.Data;
using MakuPazar.Core.Models;

namespace MakuPazar.Core.DataAccess;

/// <summary>
/// Satıcı sıralaması, satıcı profil özeti, kategori analizleri ve yönetici istatistikleri için
/// SQL Server raporlama Stored Procedure'lerini çalıştıran ADO.NET veri erişim sınıfı.
/// </summary>
public sealed class RaporVeYonetimDeposu
{
    private readonly VeritabaniBaglantisi _veritabani;

    public RaporVeYonetimDeposu(VeritabaniBaglantisi veritabani)
    {
        _veritabani = veritabani;
    }

    // GROUP BY, HAVING ve JOIN kullanan sp_EnCokSatanOgrenciler prosedürüyle satıcı sıralamasını çeker
    public async Task<IReadOnlyList<SaticiSiralamasiOgesi>> EnCokSatanOgrencileriGetirAsync(CancellationToken iptal = default)
    {
        var liste = new List<SaticiSiralamasiOgesi>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_EnCokSatanOgrenciler");

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(new SaticiSiralamasiOgesi
            {
                KullaniciId = r.GetInt32(r.GetOrdinal("KullaniciId")),
                AdSoyad = r.GetString(r.GetOrdinal("AdSoyad")),
                OgrenciNo = r.IsDBNull(r.GetOrdinal("OgrenciNo")) ? null : r.GetString(r.GetOrdinal("OgrenciNo")),
                Universite = r.GetString(r.GetOrdinal("Universite")),
                Bolum = r.GetString(r.GetOrdinal("Bolum")),
                ProfilFotoYolu = r.IsDBNull(r.GetOrdinal("ProfilFotoYolu")) ? null : r.GetString(r.GetOrdinal("ProfilFotoYolu")),
                ToplamSatisSayisi = r.GetInt32(r.GetOrdinal("ToplamSatisSayisi")),
                ToplamSatisCirosu = r.GetDecimal(r.GetOrdinal("ToplamSatisCirosu")),
                OrtalamaPuan = r.GetDecimal(r.GetOrdinal("OrtalamaPuan")),
                DegerlendirmeSayisi = r.GetInt32(r.GetOrdinal("DegerlendirmeSayisi"))
            });
        }
        return liste;
    }

    // Satıcının toplam tamamlanan satış sayısını ve ortalama yıldız puanını sp_SaticiProfilOzetiGetir ile okur
    public async Task<SaticiProfilOzeti?> SaticiProfilOzetiGetirAsync(int kullaniciId, CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_SaticiProfilOzetiGetir");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        if (!await r.ReadAsync(iptal))
            return null;

        return new SaticiProfilOzeti
        {
            KullaniciId = r.GetInt32(r.GetOrdinal("KullaniciId")),
            AdSoyad = r.GetString(r.GetOrdinal("AdSoyad")),
            OgrenciNo = r.IsDBNull(r.GetOrdinal("OgrenciNo")) ? null : r.GetString(r.GetOrdinal("OgrenciNo")),
            Universite = r.GetString(r.GetOrdinal("Universite")),
            Bolum = r.GetString(r.GetOrdinal("Bolum")),
            ProfilFotoYolu = r.IsDBNull(r.GetOrdinal("ProfilFotoYolu")) ? null : r.GetString(r.GetOrdinal("ProfilFotoYolu")),
            KayitTarihi = r.GetDateTime(r.GetOrdinal("KayitTarihi")),
            TamamlananSatisSayisi = r.GetInt32(r.GetOrdinal("TamamlananSatisSayisi")),
            OrtalamaPuan = r.GetDecimal(r.GetOrdinal("OrtalamaPuan")),
            DegerlendirmeSayisi = r.GetInt32(r.GetOrdinal("DegerlendirmeSayisi"))
        };
    }

    // Kategori bazında toplam ilan, ortalama, en düşük ve en yüksek fiyatları sp_KategoriBazliIstatistikler'den çeker
    public async Task<IReadOnlyList<KategoriIstatistigi>> KategoriBazliIstatistikleriGetirAsync(bool sadeceIlaniOlanlar = false, CancellationToken iptal = default)
    {
        var liste = new List<KategoriIstatistigi>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_KategoriBazliIstatistikler");
        komut.Parameters.Add("@SadeceIlaniOlanlar", SqlDbType.Bit).Value = sadeceIlaniOlanlar;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(new KategoriIstatistigi
            {
                KategoriId = r.GetInt32(r.GetOrdinal("KategoriId")),
                KategoriAdi = r.GetString(r.GetOrdinal("KategoriAdi")),
                ToplamIlanSayisi = r.GetInt32(r.GetOrdinal("ToplamIlanSayisi")),
                AktifSatisSayisi = r.GetInt32(r.GetOrdinal("AktifSatisSayisi")),
                AktifIhtiyacSayisi = r.GetInt32(r.GetOrdinal("AktifIhtiyacSayisi")),
                OrtalamaSatisFiyati = r.GetDecimal(r.GetOrdinal("OrtalamaSatisFiyati")),
                EnDusukSatisFiyati = r.GetDecimal(r.GetOrdinal("EnDusukSatisFiyati")),
                EnYuksekSatisFiyati = r.GetDecimal(r.GetOrdinal("EnYuksekSatisFiyati"))
            });
        }
        return liste;
    }

    // Yönetici panelinin üst kartlarındaki genel sistem özet sayılarını sp_YoneticiGenelIstatistikler'den okur
    public async Task<YoneticiGenelIstatistigi> GenelIstatistikleriGetirAsync(CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_YoneticiGenelIstatistikler");

        await using var r = await komut.ExecuteReaderAsync(iptal);
        if (!await r.ReadAsync(iptal))
            return new YoneticiGenelIstatistigi();

        return new YoneticiGenelIstatistigi
        {
            ToplamKullanici = r.GetInt32(r.GetOrdinal("ToplamKullanici")),
            AktifIlanSayisi = r.GetInt32(r.GetOrdinal("AktifIlanSayisi")),
            SatilanIlanSayisi = r.GetInt32(r.GetOrdinal("SatilanIlanSayisi")),
            TamamlananSiparisSayisi = r.GetInt32(r.GetOrdinal("TamamlananSiparisSayisi")),
            ToplamIslemHacmi = r.GetDecimal(r.GetOrdinal("ToplamIslemHacmi")),
            OrtalamaSatisFiyati = r.GetDecimal(r.GetOrdinal("OrtalamaSatisFiyati")),
            EnYuksekSatisFiyati = r.GetDecimal(r.GetOrdinal("EnYuksekSatisFiyati")),
            EnDusukSatisFiyati = r.GetDecimal(r.GetOrdinal("EnDusukSatisFiyati"))
        };
    }

    // Yönetici ilan moderasyonu tablosu için tüm ilanları sp_YoneticiIlanListesi ile getirir
    public async Task<IReadOnlyList<YoneticiIlanOzeti>> TumIlanlariGetirAsync(CancellationToken iptal = default)
    {
        var liste = new List<YoneticiIlanOzeti>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_YoneticiIlanListesi");

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(new YoneticiIlanOzeti
            {
                IlanId = r.GetInt32(r.GetOrdinal("IlanId")),
                Baslik = r.GetString(r.GetOrdinal("Baslik")),
                IlanTuru = r.GetString(r.GetOrdinal("IlanTuru")),
                IlanDurumu = r.GetString(r.GetOrdinal("IlanDurumu")),
                Tutar = r.GetDecimal(r.GetOrdinal("Tutar")),
                GoruntulenmeSayisi = r.GetInt32(r.GetOrdinal("GoruntulenmeSayisi")),
                KategoriAdi = r.GetString(r.GetOrdinal("KategoriAdi")),
                SaticiAdSoyad = r.GetString(r.GetOrdinal("SaticiAdSoyad")),
                SaticiOgrenciNo = r.IsDBNull(r.GetOrdinal("SaticiOgrenciNo")) ? null : r.GetString(r.GetOrdinal("SaticiOgrenciNo")),
                OlusturmaTarihi = r.GetDateTime(r.GetOrdinal("OlusturmaTarihi"))
            });
        }
        return liste;
    }
}
