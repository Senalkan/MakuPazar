-- ============================================================================
-- MaküPazar - VTYS Dersi İçin Zorunlu SQL Sorguları Derlemesi
-- Not: Bu sorgular yalnızca örnek değildir; uygulamadaki Stored Procedure'lerin
-- (sp_EnPahaliUrunGetir, sp_EnCokSatanOgrenciler, sp_KategoriBazliIstatistikler)
-- içerisinde doğrudan çalıştırılmaktadır.
-- ============================================================================

USE MakuPazarDB;
GO

-- 1. En Pahalı Aktif Satış Ürünü
--    Teknikler: Alt Sorgu (Subquery) + MAX() kümeleme fonksiyonu + çoklu INNER JOIN
--    Amaç: En yüksek fiyata sahip aktif satış ilanını kategori ve satıcı adıyla birlikte bulmak.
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

-- 2. En Çok Satış Yapan Öğrenciler Sıralaması
--    Teknikler: INNER JOIN (yalnızca tamamlanmış siparişi olan satıcılar),
--    LEFT JOIN (değerlendirmesi olmasa bile satıcıyı kaybetmemek için),
--    GROUP BY, HAVING (satış sayısı >= 1 filtresi), ORDER BY, COUNT(DISTINCT), AVG() + COALESCE.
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

-- 3. Kategori Bazlı Ürün İstatistikleri
--    Teknikler: LEFT JOIN (hiç ilanı olmayan kategorilerin de 0 ile listelenmesi için),
--    GROUP BY, HAVING, COUNT(), AVG(), MIN(), MAX(), koşullu CASE WHEN ve COALESCE.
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
