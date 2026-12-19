using MakuPazar.Core.DataAccess;
using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using Microsoft.Data.SqlClient;
using Xunit;

namespace MakuPazar.Tests;

/// <summary>
/// MaküPazar çekirdek katmanının (güvenlik, yapılandırma ve veritabanı erişimi)
/// doğruluğunu denetleyen xUnit birim ve bütünleştirme testleri.
/// </summary>
public sealed class TemelTestleri
{
    private static VeritabaniBaglantisi BaglantiOlustur()
    {
        var ayarlar = YapilandirmaServisi.AyarlariYukle();
        return new VeritabaniBaglantisi(ayarlar.Veritabani.BaglantiCumlesi);
    }

    /// <summary>PBKDF2-SHA256 özet üretimi ve doğru/yanlış şifre doğrulamasını test eder.</summary>
    // [Fact] Attribute (Nitelik): xUnit test motoruna bu metodun çalıştırılacak bir birim testi olduğunu bildirir
    [Fact]
    public void SifreHashleyici_HashOlusturVeDogrula_BasariliOlmali()
    {
        const string sifre = "Maku2026!Guvenli";
        string hash = SifreHashleyici.HashOlustur(sifre);

        Assert.StartsWith("PBKDF2$", hash);
        Assert.True(SifreHashleyici.Dogrula(sifre, hash));
        Assert.False(SifreHashleyici.Dogrula("YanlisSifre", hash));
    }

    /// <summary>appsettings.json dosyasından MakuPazarDB bağlantı cümlesinin okunduğunu doğrular.</summary>
    [Fact]
    public void YapilandirmaServisi_BaglantiCumlesiniYuklemeli()
    {
        var ayarlar = YapilandirmaServisi.AyarlariYukle();
        Assert.False(string.IsNullOrWhiteSpace(ayarlar.Veritabani.BaglantiCumlesi));
        Assert.Contains("MakuPazarDB", ayarlar.Veritabani.BaglantiCumlesi);
    }

    /// <summary>SQL Server bağlantısını ve başlangıç kategorilerinin okunabildiğini doğrular.</summary>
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

    /// <summary>Öğrenci numarası boş bırakıldığında kullanıcı kaydının iş kuralı gereği reddedildiğini doğrular.</summary>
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

    /// <summary>
    /// Uçtan uca kullanıcı kayıt, e-posta/öğrenci no ile giriş ve profil güncelleme akışını test eder;
    /// test sonunda oluşan geçici kaydı veritabanından temizler.
    /// </summary>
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
            // 1. Yeni öğrenci kaydı oluşturma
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

            // 2. E-posta adresi ile giriş doğrulaması
            var girisSonuc = await servis.GirisYapAsync(eposta, "Test1234!");
            Assert.True(girisSonuc.Basarili, girisSonuc.Mesaj);
            Assert.Equal(olusanId, girisSonuc.Veri!.KullaniciId);

            // 3. Öğrenci numarası ile giriş doğrulaması
            var ogrNoGiris = await servis.GirisYapAsync(ogrNo, "Test1234!");
            Assert.True(ogrNoGiris.Basarili, ogrNoGiris.Mesaj);

            // 4. Hatalı şifre denemesi reddedilmeli
            var hataliGiris = await servis.GirisYapAsync(eposta, "Yanlis123");
            Assert.False(hataliGiris.Basarili);

            // 5. Profil bilgisi güncelleme ve doğrulama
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
            // Test tamamlandığında geçici öğrenci kaydını veritabanından temizle
            if (olusanId.HasValue)
            {
                await using var conn = await db.AcikBaglantiAlAsync();
                await using var cmd = new SqlCommand("DELETE FROM dbo.Kullanicilar WHERE KullaniciId = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", olusanId.Value);
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }

    /// <summary>
    /// Satış ve ihtiyaç ilanlarının ondalıklı tutarlarla oluşturulup güncellenebildiğini ve
    /// CK_Ilanlar_FiyatButceTutarliligi kısıtlamasına uyduğunu doğrular.
    /// </summary>
    [Fact]
    public async Task IlanServisi_SatisVeIhtiyacIlaniGuncelleme_BasariliOlmali()
    {
        var db = BaglantiOlustur();
        var kullaniciServisi = new KullaniciServisi(new KullaniciDeposu(db));
        var kategoriServisi = new KategoriServisi(new KategoriDeposu(db));
        var ilanServisi = new IlanServisi(new IlanDeposu(db));

        string benzersiz = Guid.NewGuid().ToString("N")[..8];
        string eposta = $"test.ilan.{benzersiz}@ogr.mehmetakif.edu.tr";
        string ogrNo = $"2027{benzersiz[..4]}";

        int? kullaniciId = null;
        var olusanIlanIdler = new List<int>();
        try
        {
            var kayit = await kullaniciServisi.KayitOlAsync(new KullaniciKayitIstegi
            {
                AdSoyad = "Test İlan Kullanıcı",
                OgrenciNo = ogrNo,
                Eposta = eposta,
                Sifre = "Test1234!",
                Universite = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)",
                Bolum = "Bilgisayar Mühendisliği"
            });
            Assert.True(kayit.Basarili, kayit.Mesaj);
            kullaniciId = kayit.Veri!.KullaniciId;

            var kategoriler = await kategoriServisi.AktifKategorileriGetirAsync();
            Assert.NotEmpty(kategoriler);
            int kategoriId = kategoriler[0].KategoriId;

            // 1. SATIS ilanı oluştur ve ondalıklı fiyatla güncelle
            var satisOlustur = await ilanServisi.IlanOlusturAsync(new IlanOlusturIstegi
            {
                KullaniciId = kullaniciId.Value,
                KategoriId = kategoriId,
                IlanTuru = IlanTurleri.Satis,
                Baslik = "Test Satış İlanı",
                Aciklama = "Test satış açıklaması",
                Fiyat = 1000.25m,
                UrunDurumu = UrunDurumlari.YeniGibi
            });
            Assert.True(satisOlustur.Basarili, satisOlustur.Mesaj);
            olusanIlanIdler.Add(satisOlustur.Veri);

            var satisGuncelle = await ilanServisi.IlanGuncelleAsync(new IlanGuncelleIstegi
            {
                IlanId = satisOlustur.Veri,
                IslemYapanId = kullaniciId.Value,
                KategoriId = kategoriId,
                Baslik = "Test Satış İlanı Güncel",
                Aciklama = "Test satış açıklaması güncel",
                Fiyat = 1250.75m,
                UrunDurumu = UrunDurumlari.Iyi,
                IlanDurumu = IlanDurumlari.Pasif
            });
            Assert.True(satisGuncelle.Basarili, satisGuncelle.Mesaj);

            var satisDetay = await ilanServisi.DetayGetirAsync(satisOlustur.Veri, goruntulenmeArtir: false);
            Assert.NotNull(satisDetay);
            Assert.Equal("Test Satış İlanı Güncel", satisDetay!.Baslik);
            Assert.Equal(1250.75m, satisDetay.Fiyat);
            Assert.Null(satisDetay.MaksimumButce);
            Assert.Equal(IlanDurumlari.Pasif, satisDetay.IlanDurumu);

            // 2. IHTIYAC ilanı oluştur ve ondalıklı bütçeyle güncelle
            var ihtiyacOlustur = await ilanServisi.IlanOlusturAsync(new IlanOlusturIstegi
            {
                KullaniciId = kullaniciId.Value,
                KategoriId = kategoriId,
                IlanTuru = IlanTurleri.Ihtiyac,
                Baslik = "Test İhtiyaç İlanı",
                Aciklama = "Test ihtiyaç açıklaması",
                MaksimumButce = 500.10m
            });
            Assert.True(ihtiyacOlustur.Basarili, ihtiyacOlustur.Mesaj);
            olusanIlanIdler.Add(ihtiyacOlustur.Veri);

            var ihtiyacGuncelle = await ilanServisi.IlanGuncelleAsync(new IlanGuncelleIstegi
            {
                IlanId = ihtiyacOlustur.Veri,
                IslemYapanId = kullaniciId.Value,
                KategoriId = kategoriId,
                Baslik = "Test İhtiyaç İlanı Güncel",
                Aciklama = "Test ihtiyaç açıklaması güncel",
                MaksimumButce = 650.50m,
                IlanDurumu = IlanDurumlari.Aktif
            });
            Assert.True(ihtiyacGuncelle.Basarili, ihtiyacGuncelle.Mesaj);

            var ihtiyacDetay = await ilanServisi.DetayGetirAsync(ihtiyacOlustur.Veri, goruntulenmeArtir: false);
            Assert.NotNull(ihtiyacDetay);
            Assert.Equal("Test İhtiyaç İlanı Güncel", ihtiyacDetay!.Baslik);
            Assert.Null(ihtiyacDetay.Fiyat);
            Assert.Equal(650.50m, ihtiyacDetay.MaksimumButce);
            Assert.Equal(IlanDurumlari.Aktif, ihtiyacDetay.IlanDurumu);
        }
        finally
        {
            await using var conn = await db.AcikBaglantiAlAsync();
            foreach (int ilanId in olusanIlanIdler)
            {
                await using var cmdIlan = new SqlCommand("DELETE FROM dbo.Ilanlar WHERE IlanId = @Id", conn);
                cmdIlan.Parameters.AddWithValue("@Id", ilanId);
                await cmdIlan.ExecuteNonQueryAsync();
            }
            if (kullaniciId.HasValue)
            {
                await using var cmdBildirim = new SqlCommand("DELETE FROM dbo.Bildirimler WHERE KullaniciId = @Id", conn);
                cmdBildirim.Parameters.AddWithValue("@Id", kullaniciId.Value);
                await cmdBildirim.ExecuteNonQueryAsync();

                await using var cmdKullanici = new SqlCommand("DELETE FROM dbo.Kullanicilar WHERE KullaniciId = @Id", conn);
                cmdKullanici.Parameters.AddWithValue("@Id", kullaniciId.Value);
                await cmdKullanici.ExecuteNonQueryAsync();
            }
        }
    }

    /// <summary>
    /// Karşılıklı onaylı siparişte yalnızca alıcının teslim alıp siparişi tamamlayabildiğini,
    /// satıcının tek taraflı tamamlayamadığını ve değerlendirme listesinin satılan ürün başlığını
    /// döndürdüğünü doğrular.
    /// </summary>
    [Fact]
    public async Task SiparisTeslimSadeceAliciVeDegerlendirmeUrunBasligi_DogruCalismali()
    {
        var db = BaglantiOlustur();
        var kullaniciServisi = new KullaniciServisi(new KullaniciDeposu(db));
        var kategoriServisi = new KategoriServisi(new KategoriDeposu(db));
        var ilanServisi = new IlanServisi(new IlanDeposu(db));
        var sosyalServis = new SiparisVeMesajServisi(new SiparisVeMesajDeposu(db));

        string benzersiz = Guid.NewGuid().ToString("N")[..6];
        int? saticiId = null;
        int? aliciId = null;
        int? ilanId = null;
        int? siparisId = null;

        try
        {
            var satici = await kullaniciServisi.KayitOlAsync(new KullaniciKayitIstegi
            {
                AdSoyad = "Test Satıcı",
                OgrenciNo = $"2028{benzersiz[..4]}",
                Eposta = $"satici.{benzersiz}@ogr.mehmetakif.edu.tr",
                Sifre = "Test1234!",
                Universite = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)",
                Bolum = "Bilgisayar Mühendisliği"
            });
            Assert.True(satici.Basarili, satici.Mesaj);
            saticiId = satici.Veri!.KullaniciId;

            var alici = await kullaniciServisi.KayitOlAsync(new KullaniciKayitIstegi
            {
                AdSoyad = "Test Alıcı",
                OgrenciNo = $"2029{benzersiz[..4]}",
                Eposta = $"alici.{benzersiz}@ogr.mehmetakif.edu.tr",
                Sifre = "Test1234!",
                Universite = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)",
                Bolum = "Yönetim Bilişim Sistemleri"
            });
            Assert.True(alici.Basarili, alici.Mesaj);
            aliciId = alici.Veri!.KullaniciId;

            var kategoriler = await kategoriServisi.AktifKategorileriGetirAsync();
            Assert.NotEmpty(kategoriler);

            string urunBaslik = $"Test Teslim Ürün {benzersiz}";
            var ilanSonuc = await ilanServisi.IlanOlusturAsync(new IlanOlusturIstegi
            {
                KullaniciId = saticiId.Value,
                KategoriId = kategoriler[0].KategoriId,
                IlanTuru = IlanTurleri.Satis,
                Baslik = urunBaslik,
                Aciklama = "Test teslim doğrulama ilanı açıklaması",
                Fiyat = 350.00m,
                UrunDurumu = UrunDurumlari.YeniGibi
            });
            Assert.True(ilanSonuc.Basarili, ilanSonuc.Mesaj);
            ilanId = ilanSonuc.Veri;

            var siparisSonuc = await sosyalServis.SiparisOlusturAsync(
                ilanId.Value, aliciId.Value, "MAKÜ Kütüphane Önü", 350.00m);
            Assert.True(siparisSonuc.Basarili, siparisSonuc.Mesaj);
            siparisId = siparisSonuc.Veri;

            var saticiOnay = await sosyalServis.SiparisOnaylaAsync(siparisId.Value, saticiId.Value);
            Assert.True(saticiOnay.Basarili, saticiOnay.Mesaj);

            var aliciOnay = await sosyalServis.SiparisOnaylaAsync(siparisId.Value, aliciId.Value);
            Assert.True(aliciOnay.Basarili, aliciOnay.Mesaj);

            // Satıcı tek taraflı olarak siparişi 'Tamamlandi' yapamamalı.
            var saticiTamamla = await sosyalServis.SiparisDurumGuncelleAsync(
                siparisId.Value, saticiId.Value, SiparisDurumlari.Tamamlandi);
            Assert.False(saticiTamamla.Basarili);

            // Yalnızca alıcı teslim alıp siparişi tamamlayabilmeli.
            var aliciTamamla = await sosyalServis.SiparisDurumGuncelleAsync(
                siparisId.Value, aliciId.Value, SiparisDurumlari.Tamamlandi);
            Assert.True(aliciTamamla.Basarili, aliciTamamla.Mesaj);

            var degerlendirmeSonuc = await sosyalServis.DegerlendirmeEkleAsync(
                siparisId.Value, aliciId.Value, 5, "Hızlı ve temiz teslimat.");
            Assert.True(degerlendirmeSonuc.Basarili, degerlendirmeSonuc.Mesaj);

            var yorumlar = await sosyalServis.KullaniciDegerlendirmeleriniGetirAsync(saticiId.Value);
            var kayit = Assert.Single(yorumlar);
            Assert.Equal(urunBaslik, kayit.IlanBaslik);
            Assert.Equal(ilanId.Value, kayit.IlanId);
        }
        finally
        {
            await using var conn = await db.AcikBaglantiAlAsync();
            if (siparisId.HasValue)
            {
                await using var cmd1 = new SqlCommand("DELETE FROM dbo.Degerlendirmeler WHERE SiparisId = @Id", conn);
                cmd1.Parameters.AddWithValue("@Id", siparisId.Value);
                await cmd1.ExecuteNonQueryAsync();

                await using var cmd2 = new SqlCommand("DELETE FROM dbo.Siparisler WHERE SiparisId = @Id", conn);
                cmd2.Parameters.AddWithValue("@Id", siparisId.Value);
                await cmd2.ExecuteNonQueryAsync();
            }
            if (ilanId.HasValue)
            {
                await using var cmd3 = new SqlCommand("DELETE FROM dbo.Ilanlar WHERE IlanId = @Id", conn);
                cmd3.Parameters.AddWithValue("@Id", ilanId.Value);
                await cmd3.ExecuteNonQueryAsync();
            }
            foreach (var uid in new[] { saticiId, aliciId })
            {
                if (!uid.HasValue) continue;
                await using var cmdB = new SqlCommand("DELETE FROM dbo.Bildirimler WHERE KullaniciId = @Id", conn);
                cmdB.Parameters.AddWithValue("@Id", uid.Value);
                await cmdB.ExecuteNonQueryAsync();

                await using var cmdU = new SqlCommand("DELETE FROM dbo.Kullanicilar WHERE KullaniciId = @Id", conn);
                cmdU.Parameters.AddWithValue("@Id", uid.Value);
                await cmdU.ExecuteNonQueryAsync();
            }
        }
    }

    /// <summary>
    /// Bir ilana birden fazla fotoğraf eklenebildiğini, ilkinin kapak olduğunu ve güncelleme sırasında
    /// fotoğraf listesinin değiştirilebildiğini doğrular.
    /// </summary>
    [Fact]
    public async Task IlanServisi_CokluFotoEklemeVeGuncelleme_BasariliOlmali()
    {
        var db = BaglantiOlustur();
        var kullaniciServisi = new KullaniciServisi(new KullaniciDeposu(db));
        var kategoriServisi = new KategoriServisi(new KategoriDeposu(db));
        var ilanServisi = new IlanServisi(new IlanDeposu(db));

        string benzersiz = Guid.NewGuid().ToString("N")[..6];
        int? kullaniciId = null;
        int? ilanId = null;
        var geciciDosyalar = new List<string>();
        var olusanFotoYollari = new List<string>();

        try
        {
            for (int i = 1; i <= 3; i++)
            {
                string f = Path.Combine(Path.GetTempPath(), $"makupazar_test_{benzersiz}_{i}.png");
                await File.WriteAllBytesAsync(f, new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
                geciciDosyalar.Add(f);
            }

            var kullanici = await kullaniciServisi.KayitOlAsync(new KullaniciKayitIstegi
            {
                AdSoyad = "Test Çoklu Foto",
                OgrenciNo = $"2030{benzersiz[..4]}",
                Eposta = $"foto.{benzersiz}@ogr.mehmetakif.edu.tr",
                Sifre = "Test1234!",
                Universite = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)",
                Bolum = "Bilgisayar Mühendisliği"
            });
            Assert.True(kullanici.Basarili, kullanici.Mesaj);
            kullaniciId = kullanici.Veri!.KullaniciId;

            var kategoriler = await kategoriServisi.AktifKategorileriGetirAsync();
            Assert.NotEmpty(kategoriler);
            int kategoriId = kategoriler[0].KategoriId;

            var olustur = await ilanServisi.IlanOlusturAsync(new IlanOlusturIstegi
            {
                KullaniciId = kullaniciId.Value,
                KategoriId = kategoriId,
                IlanTuru = IlanTurleri.Satis,
                Baslik = $"Çoklu Foto Test {benzersiz}",
                Aciklama = "Çoklu fotoğraf doğrulama testi",
                Fiyat = 420.00m,
                UrunDurumu = UrunDurumlari.YeniGibi,
                FotoYollari = new List<string>(geciciDosyalar)
            });
            Assert.True(olustur.Basarili, olustur.Mesaj);
            ilanId = olustur.Veri;

            var detay1 = await ilanServisi.DetayGetirAsync(ilanId.Value, goruntulenmeArtir: false);
            Assert.NotNull(detay1);
            Assert.Equal(3, detay1!.Fotograflar.Count);
            Assert.Equal(1, detay1.Fotograflar.Count(f => f.KapakMi));
            olusanFotoYollari.AddRange(detay1.Fotograflar.Select(f => f.DosyaYolu));

            var guncelle = await ilanServisi.IlanGuncelleAsync(new IlanGuncelleIstegi
            {
                IlanId = ilanId.Value,
                IslemYapanId = kullaniciId.Value,
                KategoriId = kategoriId,
                Baslik = $"Çoklu Foto Test Güncel {benzersiz}",
                Aciklama = "Çoklu fotoğraf güncelleme testi",
                Fiyat = 450.00m,
                UrunDurumu = UrunDurumlari.Iyi,
                IlanDurumu = IlanDurumlari.Aktif,
                FotoYollari = new List<string> { detay1.Fotograflar[1].DosyaYolu, detay1.Fotograflar[2].DosyaYolu },
                FotograflarGuncellendi = true
            });
            Assert.True(guncelle.Basarili, guncelle.Mesaj);

            var detay2 = await ilanServisi.DetayGetirAsync(ilanId.Value, goruntulenmeArtir: false);
            Assert.NotNull(detay2);
            Assert.Equal(2, detay2!.Fotograflar.Count);
            Assert.Equal(1, detay2.Fotograflar.Count(f => f.KapakMi));
            Assert.Equal(detay1.Fotograflar[1].DosyaYolu, detay2.KapakFotoYolu);
        }
        finally
        {
            await using var conn = await db.AcikBaglantiAlAsync();
            if (ilanId.HasValue)
            {
                await using var cmdI = new SqlCommand("DELETE FROM dbo.Ilanlar WHERE IlanId = @Id", conn);
                cmdI.Parameters.AddWithValue("@Id", ilanId.Value);
                await cmdI.ExecuteNonQueryAsync();
            }
            if (kullaniciId.HasValue)
            {
                await using var cmdB = new SqlCommand("DELETE FROM dbo.Bildirimler WHERE KullaniciId = @Id", conn);
                cmdB.Parameters.AddWithValue("@Id", kullaniciId.Value);
                await cmdB.ExecuteNonQueryAsync();

                await using var cmdU = new SqlCommand("DELETE FROM dbo.Kullanicilar WHERE KullaniciId = @Id", conn);
                cmdU.Parameters.AddWithValue("@Id", kullaniciId.Value);
                await cmdU.ExecuteNonQueryAsync();
            }
            foreach (var f in geciciDosyalar.Concat(olusanFotoYollari).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try { if (File.Exists(f)) File.Delete(f); } catch { }
            }
        }
    }
}
