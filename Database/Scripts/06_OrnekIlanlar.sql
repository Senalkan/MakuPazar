SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

-- ============================================================================
-- MaküPazar - Örnek Öğrenci ve İlan Verileri (Demo / Sunum Seed Script)
-- İdempotent Yapı: IF NOT EXISTS kontrolleri sayesinde hata vermeden
-- birden fazla kez çalıştırılabilir; CK_Ilanlar_FiyatButceTutarliligi ve tüm
-- trigger/kısıtlamalarla %100 uyumludur.
-- ============================================================================

USE MakuPazarDB;
GO

-- 1. Örnek MAKÜ Öğrenci Kullanıcıları
IF NOT EXISTS (SELECT 1 FROM dbo.Kullanicilar WHERE Eposta = N'ayse.yilmaz@ogr.mehmetakif.edu.tr')
    INSERT INTO dbo.Kullanicilar (OgrenciNo, AdSoyad, Eposta, SifreHash, Bolum, Rol, AktifMi)
    VALUES (N'221101045', N'Ayşe Yılmaz', N'ayse.yilmaz@ogr.mehmetakif.edu.tr', N'DEMO_HASH_AYSE', N'Yönetim Bilişim Sistemleri', N'Ogrenci', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kullanicilar WHERE Eposta = N'mehmet.demir@ogr.mehmetakif.edu.tr')
    INSERT INTO dbo.Kullanicilar (OgrenciNo, AdSoyad, Eposta, SifreHash, Bolum, Rol, AktifMi)
    VALUES (N'221102018', N'Mehmet Demir', N'mehmet.demir@ogr.mehmetakif.edu.tr', N'DEMO_HASH_MEHMET', N'Bilgisayar Mühendisliği', N'Ogrenci', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kullanicilar WHERE Eposta = N'zeynep.kaya@ogr.mehmetakif.edu.tr')
    INSERT INTO dbo.Kullanicilar (OgrenciNo, AdSoyad, Eposta, SifreHash, Bolum, Rol, AktifMi)
    VALUES (N'231103072', N'Zeynep Kaya', N'zeynep.kaya@ogr.mehmetakif.edu.tr', N'DEMO_HASH_ZEYNEP', N'İktisadi ve İdari Bilimler', N'Ogrenci', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kullanicilar WHERE Eposta = N'emre.celik@ogr.mehmetakif.edu.tr')
    INSERT INTO dbo.Kullanicilar (OgrenciNo, AdSoyad, Eposta, SifreHash, Bolum, Rol, AktifMi)
    VALUES (N'211104091', N'Emre Çelik', N'emre.celik@ogr.mehmetakif.edu.tr', N'DEMO_HASH_EMRE', N'Elektrik-Elektronik Mühendisliği', N'Ogrenci', 1);
GO

DECLARE @AyseId   INT = (SELECT TOP 1 KullaniciId FROM dbo.Kullanicilar WHERE Eposta = N'ayse.yilmaz@ogr.mehmetakif.edu.tr');
DECLARE @MehmetId INT = (SELECT TOP 1 KullaniciId FROM dbo.Kullanicilar WHERE Eposta = N'mehmet.demir@ogr.mehmetakif.edu.tr');
DECLARE @ZeynepId INT = (SELECT TOP 1 KullaniciId FROM dbo.Kullanicilar WHERE Eposta = N'zeynep.kaya@ogr.mehmetakif.edu.tr');
DECLARE @EmreId   INT = (SELECT TOP 1 KullaniciId FROM dbo.Kullanicilar WHERE Eposta = N'emre.celik@ogr.mehmetakif.edu.tr');

DECLARE @KatBilgisayar INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Bilgisayar & Tablet');
DECLARE @KatKitap      INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Ders Kitapları & Notlar');
DECLARE @KatElektronik INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Elektronik');
DECLARE @KatEv         INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Ev & Yaşam');
DECLARE @KatBisiklet   INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Bisiklet & Ulaşım');
DECLARE @KatOyun       INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Oyun & Konsol');
DECLARE @KatMuzik      INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Müzik & Hobi');
DECLARE @KatSpor       INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Spor & Outdoor');
DECLARE @KatKirtasiye  INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Kırtasiye & Ofis');
DECLARE @KatGiyim      INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Giyim & Aksesuar');
DECLARE @KatDiger      INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE KategoriAdi = N'Diğer');

-- Fallback: eksik kategori varsa ilk aktif kategoriye düş
DECLARE @VarsayilanKat INT = (SELECT TOP 1 KategoriId FROM dbo.Kategoriler WHERE AktifMi = 1 ORDER BY KategoriId);
SET @KatBilgisayar = COALESCE(@KatBilgisayar, @VarsayilanKat);
SET @KatKitap      = COALESCE(@KatKitap,      @VarsayilanKat);
SET @KatElektronik = COALESCE(@KatElektronik, @VarsayilanKat);
SET @KatEv         = COALESCE(@KatEv,         @VarsayilanKat);
SET @KatBisiklet   = COALESCE(@KatBisiklet,   @VarsayilanKat);
SET @KatOyun       = COALESCE(@KatOyun,       @VarsayilanKat);
SET @KatMuzik      = COALESCE(@KatMuzik,      @VarsayilanKat);
SET @KatSpor       = COALESCE(@KatSpor,       @VarsayilanKat);
SET @KatKirtasiye  = COALESCE(@KatKirtasiye,  @VarsayilanKat);
SET @KatGiyim      = COALESCE(@KatGiyim,      @VarsayilanKat);
SET @KatDiger      = COALESCE(@KatDiger,      @VarsayilanKat);

-- ============================================================================
-- 2. Örnek SATILIK İlanları (8 Adet)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'Logitech M330 Sessiz Kablosuz Mouse + Pad')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@MehmetId, @KatBilgisayar, N'SATIS',
            N'Logitech M330 Sessiz Kablosuz Mouse + Pad',
            N'Kütüphanede ders çalışırken hiç ses çıkarmıyor, nano alıcısı ve sıfır ayarında mouse pad ile birlikte İstiklal Yerleşkesi içinde elden teslim.',
            450.00, NULL, N'YeniGibi', N'Aktif', 42, DATEADD(HOUR, -8, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'YBS Algoritma ve Veri Yapıları Ders Kitabı + Sınav Notları')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@AyseId, @KatKitap, N'SATIS',
            N'YBS Algoritma ve Veri Yapıları Ders Kitabı + Sınav Notları',
            N'Temiz kullanılmış, çiziksiz ders kitabı. Yanında vize-final özet notlarımı da veriyorum. İİBF kantininde teslim edebilirim.',
            180.00, NULL, N'Iyi', N'Aktif', 89, DATEADD(DAY, -1, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'Anker Soundcore Q20i ANC Kulak Üstü Kulaklık')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@EmreId, @KatElektronik, N'SATIS',
            N'Anker Soundcore Q20i ANC Kulak Üstü Kulaklık',
            N'Aktif gürültü engelleme özelliği kusursuz çalışıyor, kutusu ve şarj kablosu mevcut. Pili 40 saate kadar gidiyor.',
            1650.00, NULL, N'YeniGibi', N'Aktif', 115, DATEADD(DAY, -2, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'LED Dokunmatik Şarjlı Çalışma Masa Lambası')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@ZeynepId, @KatEv, N'SATIS',
            N'LED Dokunmatik Şarjlı Çalışma Masa Lambası',
            N'Hediye geldi, hiç kullanılmadı. 3 kademeli gün ışığı/beyaz ışık modu ve USB şarj kablosu var. KYK yurdunda veya merkezde teslim.',
            320.00, NULL, N'Sifir', N'Aktif', 64, DATEADD(HOUR, -14, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'Kron XC150 27.5 Jant Kampüs Bisikleti + Kilit')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@EmreId, @KatBisiklet, N'SATIS',
            N'Kron XC150 27.5 Jant Kampüs Bisikleti + Kilit',
            N'21 vites, bakımları yeni yapıldı. Kampüs içi ulaşımda çok rahat. Çelik şifreli kilit ve ön aydınlatma fiyata dahildir.',
            7250.00, NULL, N'Iyi', N'Aktif', 143, DATEADD(DAY, -6, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'DualSense Kablosuz Oyun Kolu (PS5 / PC Uyumlu)')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@MehmetId, @KatOyun, N'SATIS',
            N'DualSense Kablosuz Oyun Kolu (PS5 / PC Uyumlu)',
            N'Drift veya tuş basmama sorunu kesinlikle yok, PC''de FIFA ve hikaye oyunları için kullandım. Deneyerek teslim alabilirsiniz.',
            2100.00, NULL, N'YeniGibi', N'Aktif', 78, DATEADD(DAY, -4, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'Valencia VC104 Klasik Gitar + Taşıma Kılıfı')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@AyseId, @KatMuzik, N'SATIS',
            N'Valencia VC104 Klasik Gitar + Taşıma Kılıfı',
            N'Başlangıç ve orta seviye için ideal, telleri yeni değişti. Sırt askılı kalın kılıfı ve 3 adet pena ile verilecektir.',
            2400.00, NULL, N'Iyi', N'Aktif', 51, DATEADD(DAY, -5, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'Casio fx-991EX ClassWiz Bilimsel Hesap Makinesi')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@ZeynepId, @KatKirtasiye, N'SATIS',
            N'Casio fx-991EX ClassWiz Bilimsel Hesap Makinesi',
            N'Mühendislik ve sayısal sınavlarda çok kullanışlı, matris/integral hesaplıyor. Sürgülü koruma kapağıyla birlikte tertemiz.',
            550.00, NULL, N'YeniGibi', N'Aktif', 97, DATEADD(DAY, -1, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'The North Face Siyah Kapüşonlu Sweatshirt (M Beden)')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@ZeynepId, @KatGiyim, N'SATIS',
            N'The North Face Siyah Kapüşonlu Sweatshirt (M Beden)',
            N'Sadece bir sezon giyildi, tüylenme veya solma yok. Burdur kışında kampüste çok sıcak tutuyor. İstiklal Yerleşkesi veya merkezde elden teslim.',
            1150.00, NULL, N'YeniGibi', N'Aktif', 54, DATEADD(HOUR, -12, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'Herschel Su Geçirmez Laptop Bölmeli Kampüs Sırt Çantası')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@MehmetId, @KatGiyim, N'SATIS',
            N'Herschel Su Geçirmez Laptop Bölmeli Kampüs Sırt Çantası',
            N'15.6 inç laptop bölmeli, fermuarları ve askıları sapasağlam. Kütüphane ve derslere giderken çok kullanışlı. Temiz durumda, deneyerek alabilirsiniz.',
            950.00, NULL, N'Iyi', N'Aktif', 68, DATEADD(DAY, -2, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'Stanley 470 ml Paslanmaz Çelik Kahve Termosu (Siyah)')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@AyseId, @KatDiger, N'SATIS',
            N'Stanley 470 ml Paslanmaz Çelik Kahve Termosu (Siyah)',
            N'Sızdırmaz kapaklı, sabah derslerinde kahveyi 6 saat sıcak tutuyor. Kutusuz ama darbesiz ve tertemiz. İİBF veya kütüphane önünde elden teslim.',
            850.00, NULL, N'YeniGibi', N'Aktif', 73, DATEADD(HOUR, -6, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'Orta Boy Tekerlekli Sert Kabuk Seyahat Valizi')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@EmreId, @KatDiger, N'SATIS',
            N'Orta Boy Tekerlekli Sert Kabuk Seyahat Valizi',
            N'Tekerlekleri 360 derece döner, çekçek kolu ve şifreli kilidi sorunsuz çalışıyor. Sadece birkaç kez memleket yolculuğunda kullanıldı, içi tertemiz.',
            1350.00, NULL, N'Iyi', N'Aktif', 41, DATEADD(DAY, -3, SYSDATETIME()));

-- ============================================================================
-- 3. Örnek İHTİYAÇ / ARANAN İlanları (4 Adet)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'24 İnç IPS Monitör Arıyorum (HDMI Girişli)')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@AyseId, @KatBilgisayar, N'IHTIYAC',
            N'24 İnç IPS Monitör Arıyorum (HDMI Girişli)',
            N'Ölü pikselsiz, 75Hz veya 144Hz, proje ve kodlama için ikinci ekran arıyorum. Burdur merkez veya kampüs içi teslim alabilirim.',
            NULL, 3500.00, NULL, N'Aktif', 37, DATEADD(DAY, -1, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'Veritabanı Yönetim Sistemleri (VTYS) T-SQL Kaynak Kitap')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@ZeynepId, @KatKitap, N'IHTIYAC',
            N'Veritabanı Yönetim Sistemleri (VTYS) T-SQL Kaynak Kitap',
            N'Normalizasyon, stored procedure ve trigger konularını anlatan Türkçe veya İngilizce ders kitabı/notu arıyorum.',
            NULL, 250.00, NULL, N'Aktif', 28, DATEADD(HOUR, -18, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'İstiklal Yerleşkesi Yakını Yurt Tipi Mini Kettle')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@MehmetId, @KatEv, N'IHTIYAC',
            N'İstiklal Yerleşkesi Yakını Yurt Tipi Mini Kettle',
            N'Çelik gövdeli, kireçsiz ve sorunsuz çalışan küçük su ısıtıcı arıyorum. Bütçeme uygun tekliflere açığım.',
            NULL, 450.00, NULL, N'Aktif', 33, DATEADD(DAY, -4, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.Ilanlar WHERE Baslik = N'Decathlon Kamp Matı ve 2 Kişilik Çadır Arıyorum')
    INSERT INTO dbo.Ilanlar (KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama, Fiyat, MaksimumButce, UrunDurumu, IlanDurumu, GoruntulenmeSayisi, OlusturmaTarihi)
    VALUES (@EmreId, @KatSpor, N'IHTIYAC',
            N'Decathlon Kamp Matı ve 2 Kişilik Çadır Arıyorum',
            N'Salda ve Lisinia gezileri için temiz, fermuarları sağlam 2 kişilik çadır ve mat arıyorum. Tek tek de teklif verebilirsiniz.',
            NULL, 1800.00, NULL, N'Aktif', 22, DATEADD(DAY, -7, SYSDATETIME()));
GO
