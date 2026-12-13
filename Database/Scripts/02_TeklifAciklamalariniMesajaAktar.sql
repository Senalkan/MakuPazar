SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- Teklif aciklamalarinin mesaj kutusuna geri doldurulmasi
-- Mesaj kutusu ozelligi eklenmeden once olusturulan tekliflerin aciklamalari
-- Mesajlar tablosunda yoktu. Bu betik, kendisine ait mesaj kaydi bulunmayan
-- her teklif icin bir mesaj olusturur (tekrar calistirilabilir).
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
