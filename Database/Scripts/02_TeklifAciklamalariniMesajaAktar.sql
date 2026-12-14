SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- Teklif Açıklamalarının Mesaj Kutusuna Geri Doldurulması (Backfill Betiği)
-- Açıklama: Mesaj kutusu entegrasyonu eklenmeden önce oluşturulan eski tekliflerin
-- açıklamalarını dbo.Mesajlar tablosuna aktarır.
-- Kullanılan Teknikler: INNER JOIN (ilgili ilanın sahibini bulmak için),
-- FORMAT/COALESCE (biçimli metin üretimi) ve NOT EXISTS (mükerrer kaydı önleyen
-- idempotent kontrol).
-- ============================================================================

INSERT INTO dbo.Mesajlar (GonderenId, AliciId, IlanId, Icerik, GonderimTarihi)
SELECT
    t.TeklifVerenId,
    i.KullaniciId,
    t.IlanId,
    N'[Teklif: ' + FORMAT(t.TeklifTutari, N'N2', N'tr-TR') + N' TL] ' +
    COALESCE(NULLIF(LTRIM(RTRIM(t.Aciklama)), N''), N'Fiyat teklifi gönderildi.'),
    t.OlusturmaTarihi
FROM dbo.Teklifler t
INNER JOIN dbo.Ilanlar i ON i.IlanId = t.IlanId
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.Mesajlar m
    WHERE m.GonderenId = t.TeklifVerenId
      AND m.AliciId = i.KullaniciId
      AND m.IlanId = t.IlanId
      AND m.Icerik LIKE N'\[Teklif:%' ESCAPE N'\'
);
GO
