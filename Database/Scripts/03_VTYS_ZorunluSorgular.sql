-- ============================================================================
-- MaküPazar - VTYS Dersi Icin Zorunlu SQL Sorgulari Derlemesi
-- (Uygulamada Stored Procedure'ler icinde birebir kullanilmaktadir)
-- ============================================================================

USE MakuPazarDB;
GO

-- 1. En Pahali Aktif Satis Urunu (Subquery + MAX + INNER JOIN)
SELECT
    i.IlanId,
    i.Baslik,
    i.Fiyat,
    k.KategoriAdi,
    u.AdSoyad AS Satici
FROM dbo.Ilanlar i
INNER JOIN dbo.Kategoriler k  ON k.KategoriId  = i.KategoriId
INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = i.KullaniciId
WHERE i.IlanTuru = N'SATIS'
  AND i.IlanDurumu = N'Aktif'
  AND i.Fiyat = (
      SELECT MAX(Fiyat)
      FROM dbo.Ilanlar
      WHERE IlanTuru = N'SATIS' AND IlanDurumu = N'Aktif'
  );
GO

-- 2. En Cok Satis Yapan Ogrenciler (INNER JOIN, LEFT JOIN, GROUP BY, HAVING, ORDER BY, COUNT, AVG)
SELECT
    u.KullaniciId,
    u.AdSoyad,
    u.OgrenciNo,
    COUNT(DISTINCT s.SiparisId) AS TamamlananSatisSayisi,
    COALESCE(AVG(CAST(d.Puan AS DECIMAL(4, 2))), 0) AS OrtalamaPuan
FROM dbo.Kullanicilar u
INNER JOIN dbo.Siparisler s
    ON s.SaticiId = u.KullaniciId
   AND s.Durum = N'Tamamlandi'
LEFT JOIN dbo.Degerlendirmeler d
    ON d.DegerlendirilenId = u.KullaniciId
GROUP BY u.KullaniciId, u.AdSoyad, u.OgrenciNo
HAVING COUNT(DISTINCT s.SiparisId) >= 1
ORDER BY TamamlananSatisSayisi DESC, OrtalamaPuan DESC;
GO

-- 3. Kategori Bazli Urun Istatistikleri (LEFT JOIN, GROUP BY, HAVING, COUNT, AVG, MIN, MAX)
SELECT
    k.KategoriAdi,
    COUNT(i.IlanId) AS ToplamIlan,
    COALESCE(AVG(CASE WHEN i.IlanTuru = N'SATIS' THEN i.Fiyat END), 0) AS OrtalamaFiyat,
    COALESCE(MIN(CASE WHEN i.IlanTuru = N'SATIS' THEN i.Fiyat END), 0) AS EnDusukFiyat,
    COALESCE(MAX(CASE WHEN i.IlanTuru = N'SATIS' THEN i.Fiyat END), 0) AS EnYuksekFiyat
FROM dbo.Kategoriler k
LEFT JOIN dbo.Ilanlar i ON i.KategoriId = k.KategoriId
GROUP BY k.KategoriAdi
HAVING COUNT(i.IlanId) >= 0
ORDER BY ToplamIlan DESC;
GO
