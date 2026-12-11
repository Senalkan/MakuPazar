using MakuPazar.Core.DataAccess;
using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using Microsoft.Data.SqlClient;
using Xunit;

namespace MakuPazar.Tests;

public sealed class TemelTestleri
{
    private static VeritabaniBaglantisi BaglantiOlustur()
    {
        var ayarlar = YapilandirmaServisi.AyarlariYukle();
        return new VeritabaniBaglantisi(ayarlar.Veritabani.BaglantiCumlesi);
    }

    [Fact]
    public void SifreHashleyici_HashOlusturVeDogrula_BasariliOlmali()
    {
        const string sifre = "Maku2026!Guvenli";
        string hash = SifreHashleyici.HashOlustur(sifre);

        Assert.StartsWith("PBKDF2$", hash);
        Assert.True(SifreHashleyici.Dogrula(sifre, hash));
        Assert.False(SifreHashleyici.Dogrula("YanlisSifre", hash));
    }

    [Fact]
    public void YapilandirmaServisi_BaglantiCumlesiniYuklemeli()
    {
        var ayarlar = YapilandirmaServisi.AyarlariYukle();
        Assert.False(string.IsNullOrWhiteSpace(ayarlar.Veritabani.BaglantiCumlesi));
        Assert.Contains("MakuPazarDB", ayarlar.Veritabani.BaglantiCumlesi);
    }

    [Fact]
    public async Task Veritabani_BaglantiVeKategoriler_Calismali()
    {
        var db = BaglantiOlustur();
        var (baglandi, detay) = await db.BaglantiTestEtAsync();

        Assert.True(baglandi, $"Veritabanına bağlanılamadı: {detay}");

        var kategoriServisi = new KategoriServisi(new KategoriDeposu(db));
        var kategoriler = await kategoriServisi.AktifKategorileriGetirAsync();

        Assert.NotEmpty(kategoriler);
        Assert.Contains(kategoriler, k => k.KategoriAdi.Contains("Elektronik"));
    }

    [Fact]
    public async Task KullaniciServisi_OgrenciNoOlmadanKayitReddedilmeli()
    {
        var db = BaglantiOlustur();
        var servis = new KullaniciServisi(new KullaniciDeposu(db));

        var sonuc = await servis.KayitOlAsync(new KullaniciKayitIstegi
        {
            AdSoyad = "Test Öğrenci",
            OgrenciNo = "",
            Eposta = "test.ogrno@ogr.mehmetakif.edu.tr",
            Sifre = "Test1234!",
            Universite = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)",
            Bolum = "Bilgisayar Mühendisliği"
        });

        Assert.False(sonuc.Basarili);
        Assert.Contains("Öğrenci numarası", sonuc.Mesaj);
    }

    [Fact]
    public async Task KullaniciServisi_KayitGirisProfilGuncelleVeTemizle_BasariliOlmali()
    {
        var db = BaglantiOlustur();
        var depo = new KullaniciDeposu(db);
        var servis = new KullaniciServisi(depo);

        string benzersiz = Guid.NewGuid().ToString("N")[..8];
        string eposta = $"test.{benzersiz}@ogr.mehmetakif.edu.tr";
        string ogrNo = $"2026{benzersiz[..4]}";

        int? olusanId = null;
        try
        {
            // 1. Kayit
            var kayitSonuc = await servis.KayitOlAsync(new KullaniciKayitIstegi
            {
                AdSoyad = "Ahmet Yılmaz",
                OgrenciNo = ogrNo,
                Eposta = eposta,
                Sifre = "Test1234!",
                Universite = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)",
                Bolum = "Bilgisayar Mühendisliği"
            });

            Assert.True(kayitSonuc.Basarili, kayitSonuc.Mesaj);
            Assert.NotNull(kayitSonuc.Veri);
            olusanId = kayitSonuc.Veri!.KullaniciId;
            Assert.Equal(KullaniciRolleri.Ogrenci, kayitSonuc.Veri.Rol);

            // 2. Giris (E-posta ile)
            var girisSonuc = await servis.GirisYapAsync(eposta, "Test1234!");
            Assert.True(girisSonuc.Basarili, girisSonuc.Mesaj);
            Assert.Equal(olusanId, girisSonuc.Veri!.KullaniciId);

            // 3. Giris (OgrenciNo ile)
            var ogrNoGiris = await servis.GirisYapAsync(ogrNo, "Test1234!");
            Assert.True(ogrNoGiris.Basarili, ogrNoGiris.Mesaj);

            // 4. Hatali sifre reddedilmeli
            var hataliGiris = await servis.GirisYapAsync(eposta, "Yanlis123");
            Assert.False(hataliGiris.Basarili);

            // 5. Profil Guncelleme
            var guncelleSonuc = await servis.ProfilGuncelleAsync(
                olusanId.Value,
                KullaniciRolleri.Ogrenci,
                new ProfilGuncellemeIstegi
                {
                    KullaniciId = olusanId.Value,
                    AdSoyad = "Ahmet Demir Yılmaz",
                    OgrenciNo = ogrNo,
                    Universite = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)",
                    Bolum = "Yazılım Mühendisliği"
                });

            Assert.True(guncelleSonuc.Basarili, guncelleSonuc.Mesaj);
            Assert.Equal("Yazılım Mühendisliği", guncelleSonuc.Veri!.Bolum);
        }
        finally
        {
            // Test verisini veritabanindan temizle
            if (olusanId.HasValue)
            {
                await using var conn = await db.AcikBaglantiAlAsync();
                await using var cmd = new SqlCommand("DELETE FROM dbo.Kullanicilar WHERE KullaniciId = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", olusanId.Value);
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}
