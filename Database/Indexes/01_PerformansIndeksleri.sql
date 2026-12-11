SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- MaküPazar - Performans Indeksleri
-- ============================================================================

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ilanlar_Tur_Durum_Kategori_Fiyat' AND object_id = OBJECT_ID(N'dbo.Ilanlar'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Ilanlar_Tur_Durum_Kategori_Fiyat
        ON dbo.Ilanlar (IlanDurumu, IlanTuru, KategoriId, Fiyat)
        INCLUDE (Baslik, MaksimumButce, UrunDurumu, GoruntulenmeSayisi, OlusturmaTarihi, KullaniciId);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ilanlar_KullaniciId_Durum' AND object_id = OBJECT_ID(N'dbo.Ilanlar'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Ilanlar_KullaniciId_Durum
        ON dbo.Ilanlar (KullaniciId, IlanDurumu, OlusturmaTarihi DESC);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Siparisler_SaticiId_Durum' AND object_id = OBJECT_ID(N'dbo.Siparisler'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Siparisler_SaticiId_Durum
        ON dbo.Siparisler (SaticiId, Durum)
        INCLUDE (AnlasilanTutar, IlanId, AliciId);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Mesajlar_AliciId_OkunduMu_Tarih' AND object_id = OBJECT_ID(N'dbo.Mesajlar'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Mesajlar_AliciId_OkunduMu_Tarih
        ON dbo.Mesajlar (AliciId, OkunduMu, GonderimTarihi DESC)
        INCLUDE (GonderenId, IlanId, Icerik);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bildirimler_KullaniciId_OkunduMu' AND object_id = OBJECT_ID(N'dbo.Bildirimler'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Bildirimler_KullaniciId_OkunduMu
        ON dbo.Bildirimler (KullaniciId, OkunduMu, OlusturmaTarihi DESC);
END
GO
