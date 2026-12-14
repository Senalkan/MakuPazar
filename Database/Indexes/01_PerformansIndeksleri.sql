SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- MaküPazar - Performans İndeksleri (Nonclustered & Covering Index Yapıları)
-- VTYS Açıklaması:
--   - Tabloların Primary Key sütunları zaten Clustered Index (fiziksel sıralama)
--     olarak oluşturulmuştur.
--   - Aşağıdaki Nonclustered Index yapıları sık kullanılan WHERE, JOIN ve ORDER BY
--     sütunlarını hızlandırır.
--   - INCLUDE(...) yan tümcesi ile sorgunun ihtiyaç duyduğu diğer sütunlar da
--     indeks yaprak düzeyinde saklanır (Covering Index); böylece SQL Server'ın
--     ana tabloya geri dönme (Key Lookup) maliyeti ortadan kalkar.
-- ============================================================================

-- 1. Ana sayfa filtreleme ve sıralama sorgularını hızlandıran kapsayıcı (Covering) bileşik indeks
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ilanlar_Tur_Durum_Kategori_Fiyat' AND object_id = OBJECT_ID(N'dbo.Ilanlar'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Ilanlar_Tur_Durum_Kategori_Fiyat
        ON dbo.Ilanlar (IlanDurumu, IlanTuru, KategoriId, Fiyat)
        INCLUDE (Baslik, MaksimumButce, UrunDurumu, GoruntulenmeSayisi, OlusturmaTarihi, KullaniciId);
END
GO

-- 2. Profilim sayfasında kullanıcının aktif/geçmiş ilanlarını en yeniden eskiye hızlı getiren indeks
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ilanlar_KullaniciId_Durum' AND object_id = OBJECT_ID(N'dbo.Ilanlar'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Ilanlar_KullaniciId_Durum
        ON dbo.Ilanlar (KullaniciId, IlanDurumu, OlusturmaTarihi DESC);
END
GO

-- 3. Satıcı sıralaması ve ciro hesaplamalarında Siparisler tablosunu hızlandıran kapsayıcı indeks
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Siparisler_SaticiId_Durum' AND object_id = OBJECT_ID(N'dbo.Siparisler'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Siparisler_SaticiId_Durum
        ON dbo.Siparisler (SaticiId, Durum)
        INCLUDE (AnlasilanTutar, IlanId, AliciId);
END
GO

-- 4. Okunmamış mesaj sayacı ve sohbet listesini hızlandıran kapsayıcı indeks
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Mesajlar_AliciId_OkunduMu_Tarih' AND object_id = OBJECT_ID(N'dbo.Mesajlar'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Mesajlar_AliciId_OkunduMu_Tarih
        ON dbo.Mesajlar (AliciId, OkunduMu, GonderimTarihi DESC)
        INCLUDE (GonderenId, IlanId, Icerik);
END
GO

-- 5. Kullanıcının okunmamış bildirimlerini tarih sırasıyla hızla getiren indeks
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bildirimler_KullaniciId_OkunduMu' AND object_id = OBJECT_ID(N'dbo.Bildirimler'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Bildirimler_KullaniciId_OkunduMu
        ON dbo.Bildirimler (KullaniciId, OkunduMu, OlusturmaTarihi DESC);
END
GO
