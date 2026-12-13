SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- MaküPazar - Trigger Yapilari
-- 1. trg_SiparisTamamlandi_IlanSatildiYap:
--    Siparis Durum = 'Tamamlandi' oldugunda ilgili ilani otomatik 'Satildi' yapar
--    ve alici ile saticiya sistem bildirimi ekler.
-- 2. trg_IlanEklendi_OtomatikEslesmeBildirimi:
--    Yeni aktif ilan acildiginda karsi turde (SATIS <-> IHTIYAC) fiyat/butce
--    ve kategori kriterine uyan kullanicilara otomatik eslesme bildirimi olusturur.
-- ============================================================================

CREATE OR ALTER TRIGGER dbo.trg_SiparisTamamlandi_IlanSatildiYap
ON dbo.Siparisler
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT UPDATE(Durum)
        RETURN;

    -- Yalnizca yeni durumu 'Tamamlandi' olan siparislerin ilanlarini kapat.
    -- Satis ilani 'Satildi' olurken, karsilanan ihtiyac ilani 'Pasif' olur.
    UPDATE i
    SET
        i.IlanDurumu       = CASE WHEN i.IlanTuru = N'IHTIYAC' THEN N'Pasif' ELSE N'Satildi' END,
        i.GuncellemeTarihi = SYSDATETIME()
    FROM dbo.Ilanlar i
    INNER JOIN inserted ins ON ins.IlanId = i.IlanId
    INNER JOIN deleted del  ON del.SiparisId = ins.SiparisId
    WHERE ins.Durum = N'Tamamlandi'
      AND del.Durum <> N'Tamamlandi';

    -- Alim satis ilani uzerinden tamamlanan sipariste, alicinin eslesen aktif
    -- ihtiyac ilanlari da kapatilir (ihtiyac karsilandi).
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

    -- Alici ve saticiya bilgilendirme olustur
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

    -- Saticiya satis bilgisi: urun satildi, alici kendisini puanlayabilir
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

    -- Yeni eklenen SATIS ilani icin uygun IHTIYAC sahiplerine bildirim gonder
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

    -- Yeni eklenen IHTIYAC ilani icin uygun SATIS sahiplerine bildirim gonder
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
