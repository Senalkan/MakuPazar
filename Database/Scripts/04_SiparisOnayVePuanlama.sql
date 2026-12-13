SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- 04. Karsilikli siparis onayi ve yildizli puanlama icin mevcut veritabanini
--     guncelleyen idempotent (tekrar calistirilabilir) migration betigi.
--     Yeni kurulumlarda 01_VeritabaniOlustur.sql bu alanlari zaten olusturur.
-- ============================================================================

IF COL_LENGTH(N'dbo.Siparisler', N'AliciOnayladiMi') IS NULL
    ALTER TABLE dbo.Siparisler
        ADD AliciOnayladiMi BIT NOT NULL
            CONSTRAINT DF_Siparisler_AliciOnayladiMi DEFAULT (0);
GO

IF COL_LENGTH(N'dbo.Siparisler', N'SaticiOnayladiMi') IS NULL
    ALTER TABLE dbo.Siparisler
        ADD SaticiOnayladiMi BIT NOT NULL
            CONSTRAINT DF_Siparisler_SaticiOnayladiMi DEFAULT (0);
GO

IF COL_LENGTH(N'dbo.Siparisler', N'AliciOnayTarihi') IS NULL
    ALTER TABLE dbo.Siparisler
        ADD AliciOnayTarihi DATETIME2(0) NULL;
GO

IF COL_LENGTH(N'dbo.Siparisler', N'SaticiOnayTarihi') IS NULL
    ALTER TABLE dbo.Siparisler
        ADD SaticiOnayTarihi DATETIME2(0) NULL;
GO

IF COL_LENGTH(N'dbo.Siparisler', N'OtomatikOnaylandiMi') IS NULL
    ALTER TABLE dbo.Siparisler
        ADD OtomatikOnaylandiMi BIT NOT NULL
            CONSTRAINT DF_Siparisler_OtomatikOnaylandiMi DEFAULT (0);
GO

-- Mevcut 'Onaylandi' durumundaki siparisler her iki tarafin onayini almasi
-- gerektigi icin gecmis kayitlari geriye donuk onayli kabul et.
UPDATE dbo.Siparisler
SET AliciOnayladiMi  = 1,
    SaticiOnayladiMi = 1,
    AliciOnayTarihi  = COALESCE(AliciOnayTarihi, OlusturmaTarihi),
    SaticiOnayTarihi = COALESCE(SaticiOnayTarihi, OlusturmaTarihi)
WHERE Durum IN (N'Onaylandi', N'Tamamlandi')
  AND (AliciOnayladiMi = 0 OR SaticiOnayladiMi = 0);
GO

PRINT N'Siparis karsilikli onay ve puanlama alanlari hazir.';
GO
