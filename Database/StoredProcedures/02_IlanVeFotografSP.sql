SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- 02. İlanlar ve İlan Fotoğrafları Stored Procedure'leri
-- VTYS Teknikleri: INNER JOIN, LEFT JOIN, OUTER APPLY (kapak fotoğrafı seçimi),
-- dinamik ORDER BY CASE sıralaması ve çoklu sonuç kümesi (Multiple Result Sets).
-- ============================================================================

-- 1. İlan Oluştur (INSERT - Tür bazlı Fiyat/Bütçe tutarlılığı kontrolü ve kapak fotoğrafı ekleme)
CREATE OR ALTER PROCEDURE dbo.sp_IlanOlustur
    @KullaniciId    INT,
    @KategoriId     INT,
    @IlanTuru       NVARCHAR(20),
    @Baslik         NVARCHAR(150),
    @Aciklama       NVARCHAR(2000),
    @Fiyat          DECIMAL(12, 2) = NULL,
    @MaksimumButce  DECIMAL(12, 2) = NULL,
    @UrunDurumu     NVARCHAR(20) = NULL,
    @FotoYolu       NVARCHAR(500) = NULL,
    @YeniIlanId     INT OUTPUT,
    @EkFotoYollari  NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @IlanTuru = N'SATIS'
    BEGIN
        SET @MaksimumButce = NULL;
        IF @Fiyat IS NULL OR @Fiyat <= 0
        BEGIN
            RAISERROR(N'Satış ilanlarında geçerli bir fiyat girilmelidir.', 16, 1);
            RETURN;
        END
        IF @UrunDurumu IS NULL
            SET @UrunDurumu = N'Iyi';
    END
    ELSE IF @IlanTuru = N'IHTIYAC'
    BEGIN
        SET @Fiyat = NULL;
        IF @MaksimumButce IS NULL OR @MaksimumButce <= 0
        BEGIN
            RAISERROR(N'İhtiyaç ilanlarında geçerli bir maksimum bütçe girilmelidir.', 16, 1);
            RETURN;
        END
    END
    ELSE
    BEGIN
        RAISERROR(N'Geçersiz ilan türü. SATIS veya IHTIYAC olmalıdır.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.Ilanlar
    (
        KullaniciId, KategoriId, IlanTuru, Baslik, Aciklama,
        Fiyat, MaksimumButce, UrunDurumu, IlanDurumu
    )
    VALUES
    (
        @KullaniciId, @KategoriId, @IlanTuru, LTRIM(RTRIM(@Baslik)), LTRIM(RTRIM(@Aciklama)),
        @Fiyat, @MaksimumButce, @UrunDurumu, N'Aktif'
    );

    SET @YeniIlanId = CAST(SCOPE_IDENTITY() AS INT);

    IF @FotoYolu IS NOT NULL AND LTRIM(RTRIM(@FotoYolu)) <> N''
    BEGIN
        INSERT INTO dbo.IlanFotograflari (IlanId, DosyaYolu, KapakMi)
        VALUES (@YeniIlanId, LTRIM(RTRIM(@FotoYolu)), 1);
    END

    IF @EkFotoYollari IS NOT NULL AND LTRIM(RTRIM(@EkFotoYollari)) <> N''
    BEGIN
        INSERT INTO dbo.IlanFotograflari (IlanId, DosyaYolu, KapakMi)
        SELECT @YeniIlanId, LTRIM(RTRIM(value)), 0
        FROM STRING_SPLIT(@EkFotoYollari, N'|')
        WHERE LTRIM(RTRIM(value)) <> N'';
    END
END
GO

-- 2. İlan Güncelle (UPDATE - Yalnızca ilan sahibinin güncellemesine izin veren yetki kontrolü)
CREATE OR ALTER PROCEDURE dbo.sp_IlanGuncelle
    @IlanId         INT,
    @IslemYapanId   INT,
    @KategoriId     INT,
    @Baslik         NVARCHAR(150),
    @Aciklama       NVARCHAR(2000),
    @Fiyat          DECIMAL(12, 2) = NULL,
    @MaksimumButce  DECIMAL(12, 2) = NULL,
    @UrunDurumu     NVARCHAR(20) = NULL,
    @IlanDurumu            NVARCHAR(20),
    @FotoYolu              NVARCHAR(500) = NULL,
    @EkFotoYollari         NVARCHAR(MAX) = NULL,
    @FotograflariDegistir  BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SahipId INT, @IlanTuru NVARCHAR(20);
    SELECT @SahipId = KullaniciId, @IlanTuru = IlanTuru
    FROM dbo.Ilanlar
    WHERE IlanId = @IlanId;

    IF @SahipId IS NULL
    BEGIN
        RAISERROR(N'İlan bulunamadı.', 16, 1);
        RETURN;
    END

    IF @SahipId <> @IslemYapanId
    BEGIN
        RAISERROR(N'Yalnızca kendi ilanınızı güncelleyebilirsiniz.', 16, 1);
        RETURN;
    END

    IF @IlanTuru = N'SATIS'
    BEGIN
        IF @Fiyat IS NULL OR @Fiyat <= 0
        BEGIN
            RAISERROR(N'Satış ilanlarında geçerli bir fiyat girilmelidir.', 16, 1);
            RETURN;
        END
    END
    ELSE IF @IlanTuru = N'IHTIYAC'
    BEGIN
        IF @MaksimumButce IS NULL OR @MaksimumButce <= 0
        BEGIN
            RAISERROR(N'İhtiyaç ilanlarında geçerli bir maksimum bütçe girilmelidir.', 16, 1);
            RETURN;
        END
    END

    UPDATE dbo.Ilanlar
    SET
        KategoriId       = @KategoriId,
        Baslik           = LTRIM(RTRIM(@Baslik)),
        Aciklama         = LTRIM(RTRIM(@Aciklama)),
        Fiyat            = CASE WHEN @IlanTuru = N'SATIS' THEN @Fiyat ELSE NULL END,
        MaksimumButce    = CASE WHEN @IlanTuru = N'IHTIYAC' THEN @MaksimumButce ELSE NULL END,
        UrunDurumu       = CASE WHEN @IlanTuru = N'SATIS' THEN COALESCE(@UrunDurumu, UrunDurumu) ELSE @UrunDurumu END,
        IlanDurumu       = @IlanDurumu,
        GuncellemeTarihi = SYSDATETIME()
    WHERE IlanId = @IlanId;

    IF @FotograflariDegistir = 1
    BEGIN
        DELETE FROM dbo.IlanFotograflari WHERE IlanId = @IlanId;

        IF @FotoYolu IS NOT NULL AND LTRIM(RTRIM(@FotoYolu)) <> N''
        BEGIN
            INSERT INTO dbo.IlanFotograflari (IlanId, DosyaYolu, KapakMi)
            VALUES (@IlanId, LTRIM(RTRIM(@FotoYolu)), 1);
        END

        IF @EkFotoYollari IS NOT NULL AND LTRIM(RTRIM(@EkFotoYollari)) <> N''
        BEGIN
            INSERT INTO dbo.IlanFotograflari (IlanId, DosyaYolu, KapakMi)
            SELECT @IlanId, LTRIM(RTRIM(value)), 0
            FROM STRING_SPLIT(@EkFotoYollari, N'|')
            WHERE LTRIM(RTRIM(value)) <> N'';
        END
    END
    ELSE IF @FotoYolu IS NOT NULL AND LTRIM(RTRIM(@FotoYolu)) <> N''
    BEGIN
        UPDATE dbo.IlanFotograflari SET KapakMi = 0 WHERE IlanId = @IlanId;
        INSERT INTO dbo.IlanFotograflari (IlanId, DosyaYolu, KapakMi)
        VALUES (@IlanId, LTRIM(RTRIM(@FotoYolu)), 1);
    END
END
GO

-- 3. İlan Sil (DELETE - Referans Bütünlüğü Kontrollü Silme)
--    İlana bağlı sipariş, teklif veya mesaj varsa geçmiş kayıtları bozmamak için
--    durum 'Kaldirildi' yapılır (yumuşak silme); bağımlılık yoksa fiziksel DELETE uygulanır.
CREATE OR ALTER PROCEDURE dbo.sp_IlanSil
    @IlanId       INT,
    @IslemYapanId INT,
    @YoneticiMi   BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SahipId INT;
    SELECT @SahipId = KullaniciId FROM dbo.Ilanlar WHERE IlanId = @IlanId;

    IF @SahipId IS NULL
    BEGIN
        RAISERROR(N'Silinecek ilan bulunamadı.', 16, 1);
        RETURN;
    END

    IF @SahipId <> @IslemYapanId AND @YoneticiMi = 0
    BEGIN
        RAISERROR(N'Bu ilanı silme yetkiniz yok.', 16, 1);
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.Siparisler WHERE IlanId = @IlanId)
       OR EXISTS (SELECT 1 FROM dbo.Teklifler WHERE IlanId = @IlanId OR SunulanIlanId = @IlanId)
       OR EXISTS (SELECT 1 FROM dbo.Mesajlar WHERE IlanId = @IlanId)
    BEGIN
        UPDATE dbo.Ilanlar
        SET IlanDurumu = N'Kaldirildi', GuncellemeTarihi = SYSDATETIME()
        WHERE IlanId = @IlanId;
    END
    ELSE
    BEGIN
        DELETE FROM dbo.Favoriler WHERE IlanId = @IlanId;
        DELETE FROM dbo.IlanFotograflari WHERE IlanId = @IlanId;
        DELETE FROM dbo.Ilanlar WHERE IlanId = @IlanId;
    END
END
GO

-- 4. İlanları Arama, Filtreleme ve Sıralama (SELECT + INNER JOIN + OUTER APPLY + LEFT JOIN)
--    Not: EnPahali ve EnUcuz sıralamaları yalnızca aktif SATIS ilanları üzerinden yapılır.
--    OUTER APPLY, her ilanın tek kapak fotoğrafını performanslı biçimde yanına bağlar.
CREATE OR ALTER PROCEDURE dbo.sp_IlanlariFiltrele
    @AramaMetni         NVARCHAR(150) = NULL,
    @KategoriId         INT = NULL,
    @IlanTuru           NVARCHAR(20) = NULL,
    @UrunDurumu         NVARCHAR(20) = NULL,
    @MinFiyat           DECIMAL(12, 2) = NULL,
    @MaxFiyat           DECIMAL(12, 2) = NULL,
    @Siralama           NVARCHAR(30) = N'Rastgele',
    @AktifKullaniciId   INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SadeceAktifSatis BIT = CASE WHEN @Siralama IN (N'EnPahali', N'EnUcuz') THEN 1 ELSE 0 END;

    SELECT
        i.IlanId,
        i.KullaniciId,
        u.AdSoyad       AS SaticiAdSoyad,
        u.OgrenciNo     AS SaticiOgrenciNo,
        u.Bolum         AS SaticiBolum,
        u.ProfilFotoYolu AS SaticiProfilFotoYolu,
        i.KategoriId,
        k.KategoriAdi,
        i.IlanTuru,
        i.Baslik,
        i.Aciklama,
        i.Fiyat,
        i.MaksimumButce,
        i.UrunDurumu,
        i.IlanDurumu,
        i.GoruntulenmeSayisi,
        i.OlusturmaTarihi,
        i.GuncellemeTarihi,
        f.DosyaYolu     AS KapakFotoYolu,
        (SELECT COUNT(*) FROM dbo.IlanFotograflari WHERE IlanId = i.IlanId) AS FotoSayisi,
        CAST(CASE WHEN fav.FavoriId IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS FavorideMi
    FROM dbo.Ilanlar i
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = i.KullaniciId
    INNER JOIN dbo.Kategoriler k  ON k.KategoriId  = i.KategoriId
    OUTER APPLY
    (
        SELECT TOP 1 DosyaYolu
        FROM dbo.IlanFotograflari
        WHERE IlanId = i.IlanId
        ORDER BY KapakMi DESC, FotoId ASC
    ) f
    LEFT JOIN dbo.Favoriler fav
        ON fav.IlanId = i.IlanId
       AND fav.KullaniciId = @AktifKullaniciId
    WHERE i.IlanDurumu = N'Aktif'
      AND u.AktifMi = 1
      AND (@SadeceAktifSatis = 0 OR i.IlanTuru = N'SATIS')
      AND (@KategoriId IS NULL OR i.KategoriId = @KategoriId)
      AND (@IlanTuru IS NULL OR i.IlanTuru = @IlanTuru)
      AND (@UrunDurumu IS NULL OR i.UrunDurumu = @UrunDurumu)
      AND (@AramaMetni IS NULL OR LTRIM(RTRIM(@AramaMetni)) = N''
           OR i.Baslik LIKE N'%' + LTRIM(RTRIM(@AramaMetni)) + N'%'
           OR i.Aciklama LIKE N'%' + LTRIM(RTRIM(@AramaMetni)) + N'%'
           OR k.KategoriAdi LIKE N'%' + LTRIM(RTRIM(@AramaMetni)) + N'%')
      AND (@MinFiyat IS NULL OR COALESCE(i.Fiyat, i.MaksimumButce) >= @MinFiyat)
      AND (@MaxFiyat IS NULL OR COALESCE(i.Fiyat, i.MaksimumButce) <= @MaxFiyat)
    ORDER BY
        CASE WHEN @Siralama = N'EnPahali'          THEN i.Fiyat END DESC,
        CASE WHEN @Siralama = N'EnUcuz'            THEN i.Fiyat END ASC,
        CASE WHEN @Siralama = N'EnYeni'            THEN i.OlusturmaTarihi END DESC,
        CASE WHEN @Siralama = N'EnEski'            THEN i.OlusturmaTarihi END ASC,
        CASE WHEN @Siralama = N'EnCokGoruntulenen' THEN i.GoruntulenmeSayisi END DESC,
        CASE WHEN @Siralama = N'Rastgele'          THEN NEWID() END,
        i.OlusturmaTarihi DESC;
END
GO

-- 5. İlan Detayı Getir ve Görüntülenme Sayısını Artır (UPDATE + Çoklu SELECT Sonuç Kümesi)
--    İlk sonuç kümesi ilan özetini, ikinci sonuç kümesi ilanın tüm fotoğraflarını döndürür.
CREATE OR ALTER PROCEDURE dbo.sp_IlanDetayGetir
    @IlanId           INT,
    @GoruntulenmeArtir BIT = 1,
    @AktifKullaniciId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @GoruntulenmeArtir = 1
    BEGIN
        UPDATE dbo.Ilanlar
        SET GoruntulenmeSayisi = GoruntulenmeSayisi + 1
        WHERE IlanId = @IlanId;
    END

    SELECT
        i.IlanId,
        i.KullaniciId,
        u.AdSoyad       AS SaticiAdSoyad,
        u.OgrenciNo     AS SaticiOgrenciNo,
        u.Bolum         AS SaticiBolum,
        u.ProfilFotoYolu AS SaticiProfilFotoYolu,
        i.KategoriId,
        k.KategoriAdi,
        i.IlanTuru,
        i.Baslik,
        i.Aciklama,
        i.Fiyat,
        i.MaksimumButce,
        i.UrunDurumu,
        i.IlanDurumu,
        i.GoruntulenmeSayisi,
        i.OlusturmaTarihi,
        i.GuncellemeTarihi,
        f.DosyaYolu     AS KapakFotoYolu,
        CAST(CASE WHEN fav.FavoriId IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS FavorideMi
    FROM dbo.Ilanlar i
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = i.KullaniciId
    INNER JOIN dbo.Kategoriler k  ON k.KategoriId  = i.KategoriId
    OUTER APPLY
    (
        SELECT TOP 1 DosyaYolu
        FROM dbo.IlanFotograflari
        WHERE IlanId = i.IlanId
        ORDER BY KapakMi DESC, FotoId ASC
    ) f
    LEFT JOIN dbo.Favoriler fav
        ON fav.IlanId = i.IlanId
       AND fav.KullaniciId = @AktifKullaniciId
    WHERE i.IlanId = @IlanId;

    SELECT FotoId, IlanId, DosyaYolu, KapakMi, YuklenmeTarihi
    FROM dbo.IlanFotograflari
    WHERE IlanId = @IlanId
    ORDER BY KapakMi DESC, FotoId ASC;
END
GO

-- 6. Kullanıcının Aktif ve Geçmiş İlanlarını Listele (Profilim sayfası için)
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciIlanlariniListele
    @KullaniciId INT,
    @DurumGrubu  NVARCHAR(20) = N'Tumu' -- 'Aktif', 'Gecmis', 'Tumu'
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        i.IlanId,
        i.KullaniciId,
        u.AdSoyad       AS SaticiAdSoyad,
        u.OgrenciNo     AS SaticiOgrenciNo,
        u.Bolum         AS SaticiBolum,
        u.ProfilFotoYolu AS SaticiProfilFotoYolu,
        i.KategoriId,
        k.KategoriAdi,
        i.IlanTuru,
        i.Baslik,
        i.Aciklama,
        i.Fiyat,
        i.MaksimumButce,
        i.UrunDurumu,
        i.IlanDurumu,
        i.GoruntulenmeSayisi,
        i.OlusturmaTarihi,
        i.GuncellemeTarihi,
        f.DosyaYolu     AS KapakFotoYolu,
        CAST(0 AS BIT)  AS FavorideMi
    FROM dbo.Ilanlar i
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = i.KullaniciId
    INNER JOIN dbo.Kategoriler k  ON k.KategoriId  = i.KategoriId
    OUTER APPLY
    (
        SELECT TOP 1 DosyaYolu
        FROM dbo.IlanFotograflari
        WHERE IlanId = i.IlanId
        ORDER BY KapakMi DESC, FotoId ASC
    ) f
    WHERE i.KullaniciId = @KullaniciId
      AND (
            @DurumGrubu = N'Tumu'
            OR (@DurumGrubu = N'Aktif'  AND i.IlanDurumu = N'Aktif')
            OR (@DurumGrubu = N'Gecmis' AND i.IlanDurumu IN (N'Satildi', N'Pasif', N'Kaldirildi'))
          )
    ORDER BY i.OlusturmaTarihi DESC;
END
GO

-- 7. En Pahalı Aktif Satış Ürünü Sorgusu (Alt Sorgu / Subquery + MAX() Kümeleme Fonksiyonu)
CREATE OR ALTER PROCEDURE dbo.sp_EnPahaliUrunGetir
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP 1
        i.IlanId,
        i.Baslik,
        i.Fiyat,
        k.KategoriAdi,
        u.AdSoyad AS SaticiAdSoyad
    FROM dbo.Ilanlar i
    INNER JOIN dbo.Kategoriler k  ON k.KategoriId  = i.KategoriId
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = i.KullaniciId
    WHERE i.IlanTuru = N'SATIS'
      AND i.IlanDurumu = N'Aktif'
      AND i.Fiyat = (
          SELECT MAX(Fiyat)
          FROM dbo.Ilanlar
          WHERE IlanTuru = N'SATIS' AND IlanDurumu = N'Aktif'
      )
    ORDER BY i.OlusturmaTarihi DESC;
END
GO
