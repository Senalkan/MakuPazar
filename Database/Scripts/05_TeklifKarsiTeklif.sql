SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- 05. Karsi Teklif / Satin Alma Talebi Akisi icin sema guncellemesi
--    (Mevcut veritabanlarinda guvenle tekrar calistirilabilir.)
-- ============================================================================

IF COL_LENGTH(N'dbo.Teklifler', N'SonTeklifVerenId') IS NULL
    ALTER TABLE dbo.Teklifler ADD SonTeklifVerenId INT NULL;
GO

IF COL_LENGTH(N'dbo.Teklifler', N'TeslimNoktasi') IS NULL
    ALTER TABLE dbo.Teklifler ADD TeslimNoktasi NVARCHAR(150) NULL;
GO

IF COL_LENGTH(N'dbo.Teklifler', N'KarsiTeklifSayisi') IS NULL
    ALTER TABLE dbo.Teklifler
        ADD KarsiTeklifSayisi INT NOT NULL
            CONSTRAINT DF_Teklifler_KarsiTeklifSayisi DEFAULT 0;
GO

IF COL_LENGTH(N'dbo.Teklifler', N'OlusturulanSiparisId') IS NULL
    ALTER TABLE dbo.Teklifler ADD OlusturulanSiparisId INT NULL;
GO

-- Eski kayitlarda son teklif veren, ilk teklif veren kisi kabul edilir.
UPDATE dbo.Teklifler
SET SonTeklifVerenId = TeklifVerenId
WHERE SonTeklifVerenId IS NULL;
GO
