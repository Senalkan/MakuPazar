SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- MaküPazar - T-SQL Trigger (Tetikleyici) Yapıları
-- VTYS Mantığı:
--   SQL Server DML trigger'ları işlem sırasında iki sanal (pseudo) tablo üretir:
--   - inserted: INSERT/UPDATE sonrası yeni satır değerlerini tutar.
--   - deleted : DELETE/UPDATE öncesi eski satır değerlerini tutar.
--
-- 1. trg_SiparisTamamlandi_IlanSatildiYap (AFTER UPDATE ON dbo.Siparisler):
--    Durum sütunu 'Tamamlandi' değerine geçtiğinde (inserted vs deleted farkı)
--    ilgili ilanı otomatik kapatır (SATIS -> 'Satildi', IHTIYAC -> 'Pasif'),
--    varsa alıcının eşleşen ihtiyaç ilanını kapatır ve taraflara bildirim ekler.
-- 2. trg_IlanEklendi_OtomatikEslesmeBildirimi (AFTER INSERT ON dbo.Ilanlar):
--    Yeni aktif ilan açıldığında inserted sanal tablosu üzerinden karşı türde
--    (SATIS <-> IHTIYAC) kategori ve fiyat/bütçe uyumuna sahip kullanıcılara
--    otomatik eşleşme bildirimi üretir.
-- ============================================================================

CREATE OR ALTER TRIGGER dbo.trg_SiparisTamamlandi_IlanSatildiYap
ON dbo.Siparisler
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Durum sütunu güncellenmediyse trigger gereksiz yere çalışmadan erken çıkar.
    IF NOT UPDATE(Durum)
        RETURN;

    -- Yalnızca eski durumu 'Tamamlandi' olmayıp yeni durumu 'Tamamlandi' olan satırlar
    -- (inserted ve deleted sanal tablolarının birleştirilmesiyle) tespit edilir.
    -- Satış ilanı 'Satildi' olurken, karşılanan ihtiyaç ilanı 'Pasif' yapılır.
    UPDATE i
    SET
        i.IlanDurumu       = CASE WHEN i.IlanTuru = N'IHTIYAC' THEN N'Pasif' ELSE N'Satildi' END,
        i.GuncellemeTarihi = SYSDATETIME()
    FROM dbo.Ilanlar i
    INNER JOIN inserted ins ON ins.IlanId = i.IlanId
    INNER JOIN deleted del  ON del.SiparisId = ins.SiparisId
    WHERE ins.Durum = N'Tamamlandi'
      AND del.Durum <> N'Tamamlandi';

    -- Satış ilanı üzerinden tamamlanan siparişte, alıcının aynı kategorideki
    -- bütçesi yeten aktif ihtiyaç ilanları da otomatik 'Pasif' yapılır.
    UPDATE iht
    SET
        iht.IlanDurumu       = N'Pasif',
        iht.GuncellemeTarihi = SYSDATETIME()
    FROM dbo.Ilanlar iht
    INNER JOIN inserted ins ON ins.Durum = N'Tamamlandi'
    INNER JOIN deleted del  ON del.SiparisId = ins.SiparisId AND del.Durum <> N'Tamamlandi'
    INNER JOIN dbo.Ilanlar urun ON urun.IlanId = ins.IlanId
    WHERE iht.IlanTuru = N'IHTIYAC'
      AND iht.IlanDurumu = N'Aktif'
      AND iht.KullaniciId = ins.AliciId
      AND iht.KategoriId = urun.KategoriId
      AND iht.MaksimumButce >= ins.AnlasilanTutar
      AND iht.IlanId <> ins.IlanId;

    -- Alıcıya teslim ve puanlama bildirimi ekle (inserted -> yeni sipariş bilgileri)
    INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
    SELECT
        ins.AliciId,
        N'Sipariş Tamamlandı',
        N'"' + i.Baslik + N'" siparişi tamamlandı. Satıcıyı yıldız vererek puanlayabilirsiniz.',
        N'Siparis'
    FROM inserted ins
    INNER JOIN deleted del ON del.SiparisId = ins.SiparisId
    INNER JOIN dbo.Ilanlar i ON i.IlanId = ins.IlanId
    WHERE ins.Durum = N'Tamamlandi'
      AND del.Durum <> N'Tamamlandi';

    -- Satıcıya satış tamamlandı bildirimi ekle
    INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
    SELECT
        ins.SaticiId,
        N'Satışınız Tamamlandı',
        N'"' + i.Baslik + N'" satıldı. Satış tamamlandı; alıcı sizi yıldız vererek puanlayabilir.',
        N'Siparis'
    FROM inserted ins
    INNER JOIN deleted del ON del.SiparisId = ins.SiparisId
    INNER JOIN dbo.Ilanlar i ON i.IlanId = ins.IlanId
    WHERE ins.Durum = N'Tamamlandi'
      AND del.Durum <> N'Tamamlandi';
END
GO

CREATE OR ALTER TRIGGER dbo.trg_IlanEklendi_OtomatikEslesmeBildirimi
ON dbo.Ilanlar
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- Yeni eklenen SATIS ilanı için bütçesi uygun IHTIYAC sahiplerine eşleşme bildirimi gönder
    INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
    SELECT DISTINCT
        ihtiyac.KullaniciId,
        N'Aradığın Ürün Bulundu!',
        N'"' + ins.Baslik + N'" (' + FORMAT(ins.Fiyat, N'N2') + N' TL) ilanı bütçenizle eşleşti.',
        N'Eslesme'
    FROM inserted ins
    INNER JOIN dbo.Ilanlar ihtiyac
        ON ihtiyac.KategoriId = ins.KategoriId
       AND ihtiyac.IlanTuru = N'IHTIYAC'
       AND ihtiyac.IlanDurumu = N'Aktif'
       AND ihtiyac.KullaniciId <> ins.KullaniciId
       AND ins.Fiyat <= ihtiyac.MaksimumButce
    WHERE ins.IlanTuru = N'SATIS'
      AND ins.IlanDurumu = N'Aktif';

    -- Yeni eklenen IHTIYAC ilanı için fiyatı bütçeye uyan SATIS sahiplerine bildirim gönder
    INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
    SELECT DISTINCT
        satis.KullaniciId,
        N'Ürününe Alıcı Olabilir!',
        N'"' + ins.Baslik + N'" ihtiyaç ilanı, "' + satis.Baslik + N'" ürününüzle eşleşiyor.',
        N'Eslesme'
    FROM inserted ins
    INNER JOIN dbo.Ilanlar satis
        ON satis.KategoriId = ins.KategoriId
       AND satis.IlanTuru = N'SATIS'
       AND satis.IlanDurumu = N'Aktif'
       AND satis.KullaniciId <> ins.KullaniciId
       AND satis.Fiyat <= ins.MaksimumButce
    WHERE ins.IlanTuru = N'IHTIYAC'
      AND ins.IlanDurumu = N'Aktif';
END
GO
