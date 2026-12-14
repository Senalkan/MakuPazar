SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- 03. Teklifler, Karşı Teklifler ve Akıllı İlan Eşleştirme Stored Procedure'leri
-- VTYS Teknikleri: Çoklu INNER/LEFT JOIN, durum makinesi kontrolleri,
-- rakip tekliflerin toplu güncellenmesi ve STRING_SPLIT tabanlı kelime eşleştirme.
-- ============================================================================

-- 1. Teklif / Satın Alma Talebi Gönder (INSERT + Mesaj ve Bildirim Oluşturma)
CREATE OR ALTER PROCEDURE dbo.sp_TeklifGonder
    @IlanId         INT,
    @TeklifVerenId  INT,
    @SunulanIlanId  INT = NULL,
    @TeklifTutari   DECIMAL(12, 2),
    @Aciklama       NVARCHAR(500) = NULL,
    @TeslimNoktasi  NVARCHAR(150) = NULL,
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

    -- Aktif siparişi olan ilana (satış veya ihtiyaç) yeni teklif kabul edilmez.
    IF EXISTS
       (
           SELECT 1
           FROM dbo.Siparisler
           WHERE IlanId = @IlanId
             AND Durum IN (N'Beklemede', N'Onaylandi')
       )
    BEGIN
        RAISERROR(N'Bu ilan için zaten aktif bir satın alma süreci var.', 16, 1);
        RETURN;
    END

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Teklifler
        WHERE IlanId = @IlanId
          AND TeklifVerenId = @TeklifVerenId
          AND Durum = N'Beklemede'
    )
    BEGIN
        RAISERROR(N'Bu ilan için zaten yanıt bekleyen bir teklifiniz var.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.Teklifler
    (
        IlanId, TeklifVerenId, SunulanIlanId, TeklifTutari, Aciklama,
        Durum, SonTeklifVerenId, TeslimNoktasi
    )
    VALUES
    (
        @IlanId, @TeklifVerenId, @SunulanIlanId, @TeklifTutari, @Aciklama,
        N'Beklemede', @TeklifVerenId, NULLIF(LTRIM(RTRIM(@TeslimNoktasi)), N'')
    );

    SET @YeniTeklifId = CAST(SCOPE_IDENTITY() AS INT);

    -- Teklif açıklaması aynı zamanda dbo.Mesajlar tablosuna eklenir; böylece taraflar sohbetten devam edebilir.
    INSERT INTO dbo.Mesajlar (GonderenId, AliciId, IlanId, Icerik)
    VALUES
    (
        @TeklifVerenId,
        @HedefSahipId,
        @IlanId,
        N'[Teklif: ' + FORMAT(@TeklifTutari, N'N2', N'tr-TR') + N' TL] ' +
        COALESCE(NULLIF(LTRIM(RTRIM(@Aciklama)), N''), N'Fiyat teklifi gönderildi.')
    );

    IF @IlanTuru = N'SATIS'
    BEGIN
        INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
        VALUES
        (
            @HedefSahipId,
            N'Yeni Satın Alma Talebi',
            N'"' + @IlanBaslik + N'" ilanınız için ' + FORMAT(@TeklifTutari, N'N2') +
            N' TL tutarında satın alma talebi geldi. Teklifler ekranından kabul edebilir, reddedebilir veya karşı teklif verebilirsiniz.',
            N'Teklif'
        );
    END
    ELSE
    BEGIN
        INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
        VALUES
        (
            @HedefSahipId,
            N'Yeni Teklif Geldi',
            N'"' + @IlanBaslik + N'" ilanınız için ' + FORMAT(@TeklifTutari, N'N2') + N' TL tutarında yeni bir teklif var.',
            N'Teklif'
        );
    END
END
GO

-- 2. Bir İlana Gelen Teklifleri Listele (SELECT + Çoklu JOIN)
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
        t.YanitTarihi,
        t.SonTeklifVerenId,
        sonveren.AdSoyad AS SonTeklifVerenAdSoyad,
        t.TeslimNoktasi,
        t.KarsiTeklifSayisi,
        t.OlusturulanSiparisId
    FROM dbo.Teklifler t
    INNER JOIN dbo.Ilanlar i      ON i.IlanId = t.IlanId
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = t.TeklifVerenId
    LEFT JOIN dbo.Ilanlar si      ON si.IlanId = t.SunulanIlanId
    LEFT JOIN dbo.Kullanicilar sonveren ON sonveren.KullaniciId = t.SonTeklifVerenId
    WHERE t.IlanId = @IlanId
    ORDER BY t.OlusturmaTarihi DESC;
END
GO

-- 3. Kullanıcının Gönderdiği ve Aldığı Teklifleri Listele (SELECT)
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
        t.YanitTarihi,
        t.SonTeklifVerenId,
        COALESCE(sonveren.AdSoyad, veren.AdSoyad) AS SonTeklifVerenAdSoyad,
        t.TeslimNoktasi,
        t.KarsiTeklifSayisi,
        t.OlusturulanSiparisId
    FROM dbo.Teklifler t
    INNER JOIN dbo.Ilanlar i          ON i.IlanId = t.IlanId
    INNER JOIN dbo.Kullanicilar sahip ON sahip.KullaniciId = i.KullaniciId
    INNER JOIN dbo.Kullanicilar veren ON veren.KullaniciId = t.TeklifVerenId
    LEFT JOIN dbo.Ilanlar si          ON si.IlanId = t.SunulanIlanId
    LEFT JOIN dbo.Kullanicilar sonveren ON sonveren.KullaniciId = t.SonTeklifVerenId
    WHERE t.TeklifVerenId = @KullaniciId OR i.KullaniciId = @KullaniciId
    ORDER BY t.OlusturmaTarihi DESC;
END
GO

-- 4. Teklifi Kabul Et veya Reddet (UPDATE + Otomatik Sipariş ve Bildirim)
--    Kabul edildiğinde aynı ilandaki diğer bekleyen teklifler reddedilir ve
--    anlaşılan tutar üzerinden otomatik onaylı sipariş kaydı oluşturulur.
CREATE OR ALTER PROCEDURE dbo.sp_TeklifYanitla
    @TeklifId     INT,
    @IslemYapanId INT,
    @YeniDurum    NVARCHAR(20), -- 'KabulEdildi' veya 'Reddedildi'
    @SonucMesaji  NVARCHAR(300) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF @YeniDurum NOT IN (N'KabulEdildi', N'Reddedildi')
    BEGIN
        SET @SonucMesaji = N'Geçersiz teklif yanıtı.';
        RETURN;
    END

    DECLARE
        @IlanId             INT,
        @IlanSahibiId       INT,
        @TeklifVerenId      INT,
        @IlanBaslik         NVARCHAR(150),
        @IlanTuru           NVARCHAR(20),
        @IlanDurumu         NVARCHAR(20),
        @TeklifTutari       DECIMAL(12, 2),
        @Durum              NVARCHAR(20),
        @SonTeklifVerenId   INT,
        @TeslimNoktasi      NVARCHAR(150),
        @SiparisId          INT = NULL;

    SELECT
        @IlanId           = t.IlanId,
        @IlanSahibiId     = i.KullaniciId,
        @TeklifVerenId    = t.TeklifVerenId,
        @IlanBaslik       = i.Baslik,
        @IlanTuru         = i.IlanTuru,
        @IlanDurumu       = i.IlanDurumu,
        @TeklifTutari     = t.TeklifTutari,
        @Durum            = t.Durum,
        @SonTeklifVerenId = COALESCE(t.SonTeklifVerenId, t.TeklifVerenId),
        @TeslimNoktasi    = t.TeslimNoktasi
    FROM dbo.Teklifler t
    INNER JOIN dbo.Ilanlar i ON i.IlanId = t.IlanId
    WHERE t.TeklifId = @TeklifId;

    IF @IlanId IS NULL
    BEGIN
        SET @SonucMesaji = N'Teklif bulunamadı.';
        RETURN;
    END

    IF @IlanDurumu <> N'Aktif'
    BEGIN
        SET @SonucMesaji = N'Bu ilan artık aktif değil.';
        RETURN;
    END

    IF @Durum <> N'Beklemede'
    BEGIN
        SET @SonucMesaji = N'Bu teklif zaten yanıtlanmış.';
        RETURN;
    END

    IF @IslemYapanId NOT IN (@IlanSahibiId, @TeklifVerenId)
    BEGIN
        SET @SonucMesaji = N'Bu teklifi yanıtlama yetkiniz yok.';
        RETURN;
    END

    IF @IslemYapanId = @SonTeklifVerenId
    BEGIN
        SET @SonucMesaji = N'Sıra karşı tarafta; kendi teklifinizi yanıtlayamazsınız.';
        RETURN;
    END

    IF @YeniDurum = N'KabulEdildi'
       AND EXISTS
       (
           SELECT 1
           FROM dbo.Siparisler
           WHERE IlanId = @IlanId
             AND Durum IN (N'Beklemede', N'Onaylandi')
       )
    BEGIN
        SET @SonucMesaji = N'Bu ilan için zaten aktif bir sipariş var.';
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

        -- SATIS ilanında teklif veren alıcıdır; IHTIYAC ilanında ise ilanı açan kullanıcı alıcıdır.
        DECLARE @AliciId  INT = CASE WHEN @IlanTuru = N'SATIS' THEN @TeklifVerenId ELSE @IlanSahibiId END;
        DECLARE @SaticiId INT = CASE WHEN @IlanTuru = N'SATIS' THEN @IlanSahibiId ELSE @TeklifVerenId END;

        DECLARE @Teslim NVARCHAR(150) =
            COALESCE(NULLIF(LTRIM(RTRIM(@TeslimNoktasi)), N''), N'MAKÜ İstiklal Yerleşkesi');

        INSERT INTO dbo.Siparisler
        (
            IlanId, AliciId, SaticiId, AnlasilanTutar, TeslimNoktasi, Durum,
            AliciOnayladiMi, SaticiOnayladiMi, AliciOnayTarihi, SaticiOnayTarihi
        )
        VALUES
        (
            @IlanId, @AliciId, @SaticiId, @TeklifTutari, @Teslim, N'Onaylandi',
            1, 1, SYSDATETIME(), SYSDATETIME()
        );

        SET @SiparisId = CAST(SCOPE_IDENTITY() AS INT);

        UPDATE dbo.Teklifler
        SET OlusturulanSiparisId = @SiparisId
        WHERE TeklifId = @TeklifId;

        INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
        VALUES
        (
            @IlanSahibiId,
            CASE WHEN @IlanTuru = N'SATIS' THEN N'Satış Onaylandı' ELSE N'İhtiyaç İlanınız İçin Anlaşma Sağlandı' END,
            N'"' + @IlanBaslik + N'" için ' + FORMAT(@TeklifTutari, N'N2') +
            N' TL tutarındaki teklif kabul edildi ve sipariş oluşturuldu. Teslim sonrası siparişi tamamlayabilirsiniz.',
            N'Siparis'
        ),
        (
            @TeklifVerenId,
            CASE WHEN @IlanTuru = N'SATIS' THEN N'Satın Alma Talebiniz Onaylandı' ELSE N'Teklifin Kabul Edildi!' END,
            N'"' + @IlanBaslik + N'" ilanına verdiğiniz ' + FORMAT(@TeklifTutari, N'N2') +
            N' TL tutarındaki teklif kabul edildi ve sipariş oluşturuldu. Siparişlerim ekranından teslim sürecini takip edebilirsiniz.',
            N'Siparis'
        );

        SET @SonucMesaji = N'Teklif kabul edildi ve sipariş oluşturuldu. Siparişlerim ekranından takip edebilirsiniz.';
    END
    ELSE
    BEGIN
        DECLARE @BildirimKullaniciId INT =
            CASE WHEN @IslemYapanId = @IlanSahibiId THEN @TeklifVerenId ELSE @IlanSahibiId END;

        INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
        VALUES
        (
            @BildirimKullaniciId,
            N'Teklif Reddedildi',
            N'"' + @IlanBaslik + N'" ilanına yapılan ' + FORMAT(@TeklifTutari, N'N2') + N' TL tutarındaki teklif reddedildi.',
            N'Teklif'
        );

        SET @SonucMesaji = N'Teklif reddedildi.';
    END
END
GO

-- 5. Karşı Teklif Ver (Farklı Tutarla Pazarlık Turu)
--    SonTeklifVerenId kontrolü sayesinde aynı kullanıcının üst üste teklif vermesi engellenir.
CREATE OR ALTER PROCEDURE dbo.sp_TeklifKarsiTeklif
    @TeklifId     INT,
    @IslemYapanId INT,
    @YeniTutar    DECIMAL(12, 2),
    @Aciklama     NVARCHAR(500) = NULL,
    @SonucMesaji  NVARCHAR(300) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF @YeniTutar IS NULL OR @YeniTutar <= 0
    BEGIN
        SET @SonucMesaji = N'Karşı teklif tutarı 0''dan büyük olmalıdır.';
        RETURN;
    END

    DECLARE
        @IlanId           INT,
        @IlanSahibiId     INT,
        @TeklifVerenId    INT,
        @IlanBaslik       NVARCHAR(150),
        @MevcutTutar      DECIMAL(12, 2),
        @Durum            NVARCHAR(20),
        @SonTeklifVerenId INT;

    SELECT
        @IlanId           = t.IlanId,
        @IlanSahibiId     = i.KullaniciId,
        @TeklifVerenId    = t.TeklifVerenId,
        @IlanBaslik       = i.Baslik,
        @MevcutTutar      = t.TeklifTutari,
        @Durum            = t.Durum,
        @SonTeklifVerenId = COALESCE(t.SonTeklifVerenId, t.TeklifVerenId)
    FROM dbo.Teklifler t
    INNER JOIN dbo.Ilanlar i ON i.IlanId = t.IlanId
    WHERE t.TeklifId = @TeklifId;

    IF @IlanId IS NULL
    BEGIN
        SET @SonucMesaji = N'Teklif bulunamadı.';
        RETURN;
    END

    IF @Durum <> N'Beklemede'
    BEGIN
        SET @SonucMesaji = N'Bu teklif zaten yanıtlanmış.';
        RETURN;
    END

    IF @IslemYapanId NOT IN (@IlanSahibiId, @TeklifVerenId)
    BEGIN
        SET @SonucMesaji = N'Bu teklife karşı teklif verme yetkiniz yok.';
        RETURN;
    END

    IF @IslemYapanId = @SonTeklifVerenId
    BEGIN
        SET @SonucMesaji = N'Sıra karşı tarafta; kendi teklifinize karşı teklif veremezsiniz.';
        RETURN;
    END

    IF @YeniTutar = @MevcutTutar
    BEGIN
        SET @SonucMesaji = N'Karşı teklif tutarı mevcut teklifle aynı olamaz.';
        RETURN;
    END

    UPDATE dbo.Teklifler
    SET
        TeklifTutari       = @YeniTutar,
        SonTeklifVerenId   = @IslemYapanId,
        KarsiTeklifSayisi  = KarsiTeklifSayisi + 1,
        Aciklama           = COALESCE(NULLIF(LTRIM(RTRIM(@Aciklama)), N''), Aciklama),
        YanitTarihi        = NULL
    WHERE TeklifId = @TeklifId;

    DECLARE @BildirimKullaniciId INT =
        CASE WHEN @IslemYapanId = @IlanSahibiId THEN @TeklifVerenId ELSE @IlanSahibiId END;

    -- Karşı teklif de otomatik olarak mesaj kutusuna kayıt olarak düşer.
    INSERT INTO dbo.Mesajlar (GonderenId, AliciId, IlanId, Icerik)
    VALUES
    (
        @IslemYapanId,
        @BildirimKullaniciId,
        @IlanId,
        N'[Karşı Teklif: ' + FORMAT(@YeniTutar, N'N2', N'tr-TR') + N' TL] ' +
        COALESCE(NULLIF(LTRIM(RTRIM(@Aciklama)), N''),
                 N'"' + @IlanBaslik + N'" için karşı teklif gönderildi.')
    );

    INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
    VALUES
    (
        @BildirimKullaniciId,
        N'Yeni Karşı Teklif',
        N'"' + @IlanBaslik + N'" için ' + FORMAT(@YeniTutar, N'N2') +
        N' TL tutarında karşı teklif geldi. Teklifler ekranından kabul edebilir, reddedebilir veya yeni bir karşı teklif verebilirsiniz.',
        N'Teklif'
    );

    SET @SonucMesaji = N'Karşı teklifiniz karşı tarafa iletildi.';
END
GO

-- 6. Akıllı İlan Eşleştirme (SATIS <-> IHTIYAC: Kategori, Fiyat/Bütçe ve Başlık Uyumu)
--    İhtiyaç ilanı ile bütçeye uygun satış ilanlarını INNER JOIN ve STRING_SPLIT ile eşleştirir.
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
