SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- 03. Teklifler ve Otomatik Ilan Eslestirme Stored Procedure'leri
-- ============================================================================

-- 1. Ihtiyac Ilanina Teklif Gonder (INSERT + Bildirim)
CREATE OR ALTER PROCEDURE dbo.sp_TeklifGonder
    @IlanId         INT,
    @TeklifVerenId  INT,
    @SunulanIlanId  INT = NULL,
    @TeklifTutari   DECIMAL(12, 2),
    @Aciklama       NVARCHAR(500) = NULL,
    @YeniTeklifId   INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @HedefSahipId INT, @IlanBaslik NVARCHAR(150), @IlanTuru NVARCHAR(20), @IlanDurumu NVARCHAR(20);
    SELECT
        @HedefSahipId = KullaniciId,
        @IlanBaslik   = Baslik,
        @IlanTuru     = IlanTuru,
        @IlanDurumu   = IlanDurumu
    FROM dbo.Ilanlar
    WHERE IlanId = @IlanId;

    IF @HedefSahipId IS NULL
    BEGIN
        RAISERROR(N'Teklif gönderilecek ilan bulunamadı.', 16, 1);
        RETURN;
    END

    IF @IlanDurumu <> N'Aktif'
    BEGIN
        RAISERROR(N'Yalnızca aktif ilanlara teklif gönderilebilir.', 16, 1);
        RETURN;
    END

    IF @HedefSahipId = @TeklifVerenId
    BEGIN
        RAISERROR(N'Kendi ilanınıza teklif gönderemezsiniz.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.Teklifler (IlanId, TeklifVerenId, SunulanIlanId, TeklifTutari, Aciklama, Durum)
    VALUES (@IlanId, @TeklifVerenId, @SunulanIlanId, @TeklifTutari, @Aciklama, N'Beklemede');

    SET @YeniTeklifId = CAST(SCOPE_IDENTITY() AS INT);

    INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
    VALUES
    (
        @HedefSahipId,
        N'Yeni Teklif Geldi',
        N'"' + @IlanBaslik + N'" ilanınız için ' + FORMAT(@TeklifTutari, N'N2') + N' TL tutarında yeni bir teklif var.',
        N'Teklif'
    );
END
GO

-- 2. Bir Ilana Gelen Teklifleri Listele (SELECT)
CREATE OR ALTER PROCEDURE dbo.sp_IlanTeklifleriniGetir
    @IlanId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        t.TeklifId,
        t.IlanId,
        i.Baslik        AS IlanBaslik,
        t.TeklifVerenId,
        u.AdSoyad       AS TeklifVerenAdSoyad,
        u.OgrenciNo     AS TeklifVerenOgrenciNo,
        t.SunulanIlanId,
        si.Baslik       AS SunulanIlanBaslik,
        t.TeklifTutari,
        t.Aciklama,
        t.Durum,
        t.OlusturmaTarihi,
        t.YanitTarihi
    FROM dbo.Teklifler t
    INNER JOIN dbo.Ilanlar i      ON i.IlanId = t.IlanId
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = t.TeklifVerenId
    LEFT JOIN dbo.Ilanlar si      ON si.IlanId = t.SunulanIlanId
    WHERE t.IlanId = @IlanId
    ORDER BY t.OlusturmaTarihi DESC;
END
GO

-- 3. Kullanicinin Gonderdigi ve Aldigi Teklifleri Listele (SELECT)
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciTeklifleriniGetir
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        t.TeklifId,
        t.IlanId,
        i.Baslik        AS IlanBaslik,
        i.KullaniciId   AS IlanSahibiId,
        sahip.AdSoyad   AS IlanSahibiAdSoyad,
        t.TeklifVerenId,
        veren.AdSoyad   AS TeklifVerenAdSoyad,
        veren.OgrenciNo AS TeklifVerenOgrenciNo,
        t.SunulanIlanId,
        si.Baslik       AS SunulanIlanBaslik,
        t.TeklifTutari,
        t.Aciklama,
        t.Durum,
        t.OlusturmaTarihi,
        t.YanitTarihi
    FROM dbo.Teklifler t
    INNER JOIN dbo.Ilanlar i          ON i.IlanId = t.IlanId
    INNER JOIN dbo.Kullanicilar sahip ON sahip.KullaniciId = i.KullaniciId
    INNER JOIN dbo.Kullanicilar veren ON veren.KullaniciId = t.TeklifVerenId
    LEFT JOIN dbo.Ilanlar si          ON si.IlanId = t.SunulanIlanId
    WHERE t.TeklifVerenId = @KullaniciId OR i.KullaniciId = @KullaniciId
    ORDER BY t.OlusturmaTarihi DESC;
END
GO

-- 4. Teklifi Kabul Et veya Reddet (UPDATE + Bildirim)
CREATE OR ALTER PROCEDURE dbo.sp_TeklifYanitla
    @TeklifId     INT,
    @IslemYapanId INT,
    @YeniDurum    NVARCHAR(20) -- 'KabulEdildi' veya 'Reddedildi'
AS
BEGIN
    SET NOCOUNT ON;

    IF @YeniDurum NOT IN (N'KabulEdildi', N'Reddedildi')
    BEGIN
        RAISERROR(N'Geçersiz teklif yanıtı.', 16, 1);
        RETURN;
    END

    DECLARE @IlanId INT, @IlanSahibiId INT, @TeklifVerenId INT, @IlanBaslik NVARCHAR(150);
    SELECT
        @IlanId        = t.IlanId,
        @IlanSahibiId  = i.KullaniciId,
        @TeklifVerenId = t.TeklifVerenId,
        @IlanBaslik    = i.Baslik
    FROM dbo.Teklifler t
    INNER JOIN dbo.Ilanlar i ON i.IlanId = t.IlanId
    WHERE t.TeklifId = @TeklifId;

    IF @IlanId IS NULL
    BEGIN
        RAISERROR(N'Teklif bulunamadı.', 16, 1);
        RETURN;
    END

    IF @IlanSahibiId <> @IslemYapanId
    BEGIN
        RAISERROR(N'Yalnızca kendi ilanınıza gelen teklifleri yanıtlayabilirsiniz.', 16, 1);
        RETURN;
    END

    UPDATE dbo.Teklifler
    SET Durum = @YeniDurum, YanitTarihi = SYSDATETIME()
    WHERE TeklifId = @TeklifId;

    IF @YeniDurum = N'KabulEdildi'
    BEGIN
        UPDATE dbo.Teklifler
        SET Durum = N'Reddedildi', YanitTarihi = SYSDATETIME()
        WHERE IlanId = @IlanId AND TeklifId <> @TeklifId AND Durum = N'Beklemede';
    END

    INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
    VALUES
    (
        @TeklifVerenId,
        CASE WHEN @YeniDurum = N'KabulEdildi' THEN N'Teklifin Kabul Edildi!' ELSE N'Teklifin Reddedildi' END,
        N'"' + @IlanBaslik + N'" ilanına yaptığınız teklif ' +
        CASE WHEN @YeniDurum = N'KabulEdildi' THEN N'kabul edildi.' ELSE N'reddedildi.' END,
        N'Teklif'
    );
END
GO

-- 5. Akilli Ilan Eslestirme (SATIS <-> IHTIYAC kategori, baslik ve fiyat/butce uyumu)
CREATE OR ALTER PROCEDURE dbo.sp_IlanEslesmeleriniBul
    @KullaniciId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ihtiyac.IlanId          AS IhtiyacIlanId,
        ihtiyac.Baslik          AS IhtiyacBaslik,
        ihtiyac.MaksimumButce,
        ihtiyac.KullaniciId     AS ArayanKullaniciId,
        arayan.AdSoyad          AS ArayanAdSoyad,
        satis.IlanId            AS SatisIlanId,
        satis.Baslik            AS SatisBaslik,
        satis.Fiyat             AS SatisFiyat,
        satis.KullaniciId       AS SaticiKullaniciId,
        satici.AdSoyad          AS SaticiAdSoyad,
        k.KategoriAdi
    FROM dbo.Ilanlar ihtiyac
    INNER JOIN dbo.Ilanlar satis
        ON satis.KategoriId = ihtiyac.KategoriId
       AND satis.IlanTuru = N'SATIS'
       AND satis.IlanDurumu = N'Aktif'
       AND satis.KullaniciId <> ihtiyac.KullaniciId
       AND satis.Fiyat <= ihtiyac.MaksimumButce
    INNER JOIN dbo.Kullanicilar arayan ON arayan.KullaniciId = ihtiyac.KullaniciId
    INNER JOIN dbo.Kullanicilar satici ON satici.KullaniciId = satis.KullaniciId
    INNER JOIN dbo.Kategoriler k       ON k.KategoriId = ihtiyac.KategoriId
    WHERE ihtiyac.IlanTuru = N'IHTIYAC'
      AND ihtiyac.IlanDurumu = N'Aktif'
      AND (
            @KullaniciId IS NULL
            OR ihtiyac.KullaniciId = @KullaniciId
            OR satis.KullaniciId = @KullaniciId
          )
      AND (
            satis.Baslik LIKE N'%' + LEFT(LTRIM(RTRIM(ihtiyac.Baslik)), 4) + N'%'
            OR ihtiyac.Baslik LIKE N'%' + LEFT(LTRIM(RTRIM(satis.Baslik)), 4) + N'%'
            OR EXISTS (
                SELECT 1
                FROM STRING_SPLIT(LOWER(ihtiyac.Baslik), N' ') s1
                WHERE LEN(s1.value) >= 3
                  AND LOWER(satis.Baslik) LIKE N'%' + s1.value + N'%'
            )
          )
    ORDER BY (ihtiyac.MaksimumButce - satis.Fiyat) DESC, satis.OlusturmaTarihi DESC;
END
GO
