SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- 05. Satıcı Sıralaması, İstatistikler ve Yönetici Paneli Stored Procedure'leri
-- VTYS Zorunlu SQL Teknikleri: INNER JOIN, LEFT JOIN, GROUP BY, HAVING,
-- ORDER BY, AVG, MAX, MIN, SUM, COUNT ve Alt Sorgu (Subquery) yapıları.
-- ============================================================================

-- 1. En Çok Satış Yapan Öğrenciler Sıralaması
--    Yalnızca Durum = 'Tamamlandi' siparişler INNER JOIN ile dahil edilir;
--    değerlendirmesi olmayan satıcıların kaybolmaması için Degerlendirmeler LEFT JOIN ile bağlanır.
CREATE OR ALTER PROCEDURE dbo.sp_EnCokSatanOgrenciler
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.KullaniciId,
        u.AdSoyad,
        u.OgrenciNo,
        u.Universite,
        u.Bolum,
        u.ProfilFotoYolu,
        COUNT(DISTINCT s.SiparisId) AS ToplamSatisSayisi,
        COALESCE(SUM(s.AnlasilanTutar), 0) AS ToplamSatisCirosu,
        COALESCE(AVG(CAST(d.Puan AS DECIMAL(4, 2))), 0) AS OrtalamaPuan,
        COUNT(DISTINCT d.DegerlendirmeId) AS DegerlendirmeSayisi
    FROM dbo.Kullanicilar u
    INNER JOIN dbo.Siparisler s
        ON s.SaticiId = u.KullaniciId
       AND s.Durum = N'Tamamlandi'
    LEFT JOIN dbo.Degerlendirmeler d
        ON d.DegerlendirilenId = u.KullaniciId
    WHERE u.AktifMi = 1
    GROUP BY u.KullaniciId, u.AdSoyad, u.OgrenciNo, u.Universite, u.Bolum, u.ProfilFotoYolu
    HAVING COUNT(DISTINCT s.SiparisId) >= 1
    ORDER BY ToplamSatisSayisi DESC, OrtalamaPuan DESC, ToplamSatisCirosu DESC;
END
GO

-- 2. Satıcı Profil Özeti (İlişkili Alt Sorgular / Correlated Subquery ile satış ve puan hesaplama)
CREATE OR ALTER PROCEDURE dbo.sp_SaticiProfilOzetiGetir
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.KullaniciId,
        u.AdSoyad,
        u.OgrenciNo,
        u.Universite,
        u.Bolum,
        u.ProfilFotoYolu,
        u.KayitTarihi,
        (
            SELECT COUNT(*)
            FROM dbo.Siparisler s
            WHERE s.SaticiId = u.KullaniciId AND s.Durum = N'Tamamlandi'
        ) AS TamamlananSatisSayisi,
        (
            SELECT COALESCE(AVG(CAST(d.Puan AS DECIMAL(4, 2))), 0)
            FROM dbo.Degerlendirmeler d
            WHERE d.DegerlendirilenId = u.KullaniciId
        ) AS OrtalamaPuan,
        (
            SELECT COUNT(*)
            FROM dbo.Degerlendirmeler d
            WHERE d.DegerlendirilenId = u.KullaniciId
        ) AS DegerlendirmeSayisi
    FROM dbo.Kullanicilar u
    WHERE u.KullaniciId = @KullaniciId;
END
GO

-- 3. Kategori Bazlı Ürün İstatistikleri
--    LEFT JOIN + GROUP BY + HAVING + COUNT + AVG + MIN + MAX + koşullu CASE WHEN kullanımı.
CREATE OR ALTER PROCEDURE dbo.sp_KategoriBazliIstatistikler
    @SadeceIlaniOlanlar BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        k.KategoriId,
        k.KategoriAdi,
        COUNT(i.IlanId) AS ToplamIlanSayisi,
        SUM(CASE WHEN i.IlanTuru = N'SATIS' AND i.IlanDurumu = N'Aktif' THEN 1 ELSE 0 END) AS AktifSatisSayisi,
        SUM(CASE WHEN i.IlanTuru = N'IHTIYAC' AND i.IlanDurumu = N'Aktif' THEN 1 ELSE 0 END) AS AktifIhtiyacSayisi,
        COALESCE(AVG(CASE WHEN i.IlanTuru = N'SATIS' THEN i.Fiyat END), 0) AS OrtalamaSatisFiyati,
        COALESCE(MIN(CASE WHEN i.IlanTuru = N'SATIS' THEN i.Fiyat END), 0) AS EnDusukSatisFiyati,
        COALESCE(MAX(CASE WHEN i.IlanTuru = N'SATIS' THEN i.Fiyat END), 0) AS EnYuksekSatisFiyati
    FROM dbo.Kategoriler k
    LEFT JOIN dbo.Ilanlar i
        ON i.KategoriId = k.KategoriId
       AND i.IlanDurumu <> N'Kaldirildi'
    WHERE k.AktifMi = 1
    GROUP BY k.KategoriId, k.KategoriAdi
    HAVING (@SadeceIlaniOlanlar = 0 OR COUNT(i.IlanId) > 0)
    ORDER BY ToplamIlanSayisi DESC, k.KategoriAdi ASC;
END
GO

-- 4. Yönetici Paneli Genel İstatistikler (Skaler Alt Sorgular / Subquery + Toplam/Ort/Max/Min)
CREATE OR ALTER PROCEDURE dbo.sp_YoneticiGenelIstatistikler
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM dbo.Kullanicilar WHERE AktifMi = 1) AS ToplamKullanici,
        (SELECT COUNT(*) FROM dbo.Ilanlar WHERE IlanDurumu = N'Aktif') AS AktifIlanSayisi,
        (SELECT COUNT(*) FROM dbo.Ilanlar WHERE IlanDurumu = N'Satildi') AS SatilanIlanSayisi,
        (SELECT COUNT(*) FROM dbo.Siparisler WHERE Durum = N'Tamamlandi') AS TamamlananSiparisSayisi,
        (SELECT COALESCE(SUM(AnlasilanTutar), 0) FROM dbo.Siparisler WHERE Durum = N'Tamamlandi') AS ToplamIslemHacmi,
        (SELECT COALESCE(AVG(Fiyat), 0) FROM dbo.Ilanlar WHERE IlanTuru = N'SATIS' AND IlanDurumu = N'Aktif') AS OrtalamaSatisFiyati,
        (SELECT COALESCE(MAX(Fiyat), 0) FROM dbo.Ilanlar WHERE IlanTuru = N'SATIS' AND IlanDurumu = N'Aktif') AS EnYuksekSatisFiyati,
        (SELECT COALESCE(MIN(Fiyat), 0) FROM dbo.Ilanlar WHERE IlanTuru = N'SATIS' AND IlanDurumu = N'Aktif') AS EnDusukSatisFiyati;
END
GO

-- 5. Yönetici Paneli Tüm İlanlar Listesi (Moderasyon için çoklu INNER JOIN)
CREATE OR ALTER PROCEDURE dbo.sp_YoneticiIlanListesi
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        i.IlanId,
        i.Baslik,
        i.IlanTuru,
        i.IlanDurumu,
        COALESCE(i.Fiyat, i.MaksimumButce) AS Tutar,
        i.GoruntulenmeSayisi,
        k.KategoriAdi,
        u.AdSoyad AS SaticiAdSoyad,
        u.OgrenciNo AS SaticiOgrenciNo,
        i.OlusturmaTarihi
    FROM dbo.Ilanlar i
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = i.KullaniciId
    INNER JOIN dbo.Kategoriler k  ON k.KategoriId  = i.KategoriId
    ORDER BY i.OlusturmaTarihi DESC;
END
GO
