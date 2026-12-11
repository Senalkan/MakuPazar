SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- 04. Siparisler, Mesajlar, Favoriler, Degerlendirmeler ve Bildirimler SP'leri
-- ============================================================================

-- 1. Siparis Olustur (INSERT + Bildirim)
CREATE OR ALTER PROCEDURE dbo.sp_SiparisOlustur
    @IlanId         INT,
    @AliciId        INT,
    @TeslimNoktasi  NVARCHAR(150) = N'MAKÜ İstiklal Yerleşkesi',
    @AnlasilanTutar DECIMAL(12, 2) = NULL,
    @YeniSiparisId  INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SaticiId INT, @IlanBaslik NVARCHAR(150), @IlanTuru NVARCHAR(20), @IlanDurumu NVARCHAR(20), @ListeFiyat DECIMAL(12, 2);
    SELECT
        @SaticiId   = KullaniciId,
        @IlanBaslik = Baslik,
        @IlanTuru   = IlanTuru,
        @IlanDurumu = IlanDurumu,
        @ListeFiyat = COALESCE(Fiyat, MaksimumButce)
    FROM dbo.Ilanlar
    WHERE IlanId = @IlanId;

    IF @SaticiId IS NULL
    BEGIN
        RAISERROR(N'İlan bulunamadı.', 16, 1);
        RETURN;
    END

    IF @IlanDurumu <> N'Aktif'
    BEGIN
        RAISERROR(N'Bu ilan artık aktif değil.', 16, 1);
        RETURN;
    END

    IF @SaticiId = @AliciId
    BEGIN
        RAISERROR(N'Kendi ilanınız için sipariş oluşturamazsınız.', 16, 1);
        RETURN;
    END

    DECLARE @SonTutar DECIMAL(12, 2) = COALESCE(@AnlasilanTutar, @ListeFiyat);

    INSERT INTO dbo.Siparisler (IlanId, AliciId, SaticiId, AnlasilanTutar, TeslimNoktasi, Durum)
    VALUES (@IlanId, @AliciId, @SaticiId, @SonTutar, LTRIM(RTRIM(@TeslimNoktasi)), N'Beklemede');

    SET @YeniSiparisId = CAST(SCOPE_IDENTITY() AS INT);

    INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
    VALUES
    (
        @SaticiId,
        N'Yeni Satın Alma Talebi',
        N'"' + @IlanBaslik + N'" ilanınız için yeni bir elden teslim sipariş talebi oluşturuldu.',
        N'Siparis'
    );
END
GO

-- 2. Siparis Durumu Guncelle (UPDATE -> Tamamlandi oldugunda trg_SiparisTamamlandi_IlanSatildiYap tetiklenir)
CREATE OR ALTER PROCEDURE dbo.sp_SiparisDurumGuncelle
    @SiparisId    INT,
    @IslemYapanId INT,
    @YeniDurum    NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    IF @YeniDurum NOT IN (N'Onaylandi', N'Tamamlandi', N'IptalEdildi')
    BEGIN
        RAISERROR(N'Geçersiz sipariş durumu.', 16, 1);
        RETURN;
    END

    DECLARE @AliciId INT, @SaticiId INT;
    SELECT @AliciId = AliciId, @SaticiId = SaticiId
    FROM dbo.Siparisler
    WHERE SiparisId = @SiparisId;

    IF @AliciId IS NULL
    BEGIN
        RAISERROR(N'Sipariş bulunamadı.', 16, 1);
        RETURN;
    END

    IF @IslemYapanId NOT IN (@AliciId, @SaticiId)
    BEGIN
        RAISERROR(N'Yalnızca kendi siparişinizi yönetebilirsiniz.', 16, 1);
        RETURN;
    END

    IF @YeniDurum IN (N'Onaylandi', N'Tamamlandi') AND @IslemYapanId <> @SaticiId
    BEGIN
        RAISERROR(N'Siparişi onaylama veya tamamlama işlemini satıcı yapmalıdır.', 16, 1);
        RETURN;
    END

    UPDATE dbo.Siparisler
    SET
        Durum            = @YeniDurum,
        TamamlanmaTarihi = CASE WHEN @YeniDurum = N'Tamamlandi' THEN SYSDATETIME() ELSE TamamlanmaTarihi END
    WHERE SiparisId = @SiparisId;
END
GO

-- 3. Kullanici Siparislerini Listele (SELECT)
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciSiparisleriniGetir
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        s.SiparisId,
        s.IlanId,
        i.Baslik        AS IlanBaslik,
        s.AliciId,
        alici.AdSoyad   AS AliciAdSoyad,
        s.SaticiId,
        satici.AdSoyad  AS SaticiAdSoyad,
        s.AnlasilanTutar,
        s.TeslimNoktasi,
        s.Durum,
        s.OlusturmaTarihi,
        s.TamamlanmaTarihi,
        CAST(CASE WHEN d.DegerlendirmeId IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS DegerlendirildiMi
    FROM dbo.Siparisler s
    INNER JOIN dbo.Ilanlar i           ON i.IlanId = s.IlanId
    INNER JOIN dbo.Kullanicilar alici  ON alici.KullaniciId = s.AliciId
    INNER JOIN dbo.Kullanicilar satici ON satici.KullaniciId = s.SaticiId
    LEFT JOIN dbo.Degerlendirmeler d   ON d.SiparisId = s.SiparisId AND d.DegerlendirenId = @KullaniciId
    WHERE s.AliciId = @KullaniciId OR s.SaticiId = @KullaniciId
    ORDER BY s.OlusturmaTarihi DESC;
END
GO

-- 4. Mesaj Gonder (INSERT + Bildirim)
CREATE OR ALTER PROCEDURE dbo.sp_MesajGonder
    @GonderenId   INT,
    @AliciId      INT,
    @IlanId       INT = NULL,
    @Icerik       NVARCHAR(1000),
    @YeniMesajId  INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF @GonderenId = @AliciId
    BEGIN
        RAISERROR(N'Kendinize mesaj gönderemezsiniz.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.Mesajlar (GonderenId, AliciId, IlanId, Icerik)
    VALUES (@GonderenId, @AliciId, @IlanId, LTRIM(RTRIM(@Icerik)));

    SET @YeniMesajId = CAST(SCOPE_IDENTITY() AS INT);

    DECLARE @GonderenAd NVARCHAR(120);
    SELECT @GonderenAd = AdSoyad FROM dbo.Kullanicilar WHERE KullaniciId = @GonderenId;

    INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
    VALUES
    (
        @AliciId,
        N'Yeni Mesaj',
        COALESCE(@GonderenAd, N'Bir öğrenci') + N' size mesaj gönderdi.',
        N'Mesaj'
    );
END
GO

-- 5. Sohbet Kisilerini Getir (SELECT - son mesaj ve okunmamis sayisi)
CREATE OR ALTER PROCEDURE dbo.sp_SohbetKisileriniGetir
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    WITH MesajTaraflari AS
    (
        SELECT
            CASE WHEN GonderenId = @KullaniciId THEN AliciId ELSE GonderenId END AS KarsiTarafId,
            IlanId,
            Icerik,
            GonderimTarihi,
            CASE WHEN AliciId = @KullaniciId AND OkunduMu = 0 THEN 1 ELSE 0 END AS Okunmamis
        FROM dbo.Mesajlar
        WHERE GonderenId = @KullaniciId OR AliciId = @KullaniciId
    )
    SELECT
        u.KullaniciId   AS KarsiTarafId,
        u.AdSoyad       AS KarsiTarafAdSoyad,
        u.Bolum         AS KarsiTarafBolum,
        MAX(m.GonderimTarihi) AS SonMesajTarihi,
        SUM(m.Okunmamis)      AS OkunmamisSayisi,
        (
            SELECT TOP 1 m2.Icerik
            FROM dbo.Mesajlar m2
            WHERE (m2.GonderenId = @KullaniciId AND m2.AliciId = u.KullaniciId)
               OR (m2.GonderenId = u.KullaniciId AND m2.AliciId = @KullaniciId)
            ORDER BY m2.GonderimTarihi DESC, m2.MesajId DESC
        ) AS SonMesajIcerik
    FROM MesajTaraflari m
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = m.KarsiTarafId
    GROUP BY u.KullaniciId, u.AdSoyad, u.Bolum
    ORDER BY SonMesajTarihi DESC;
END
GO

-- 6. Iki Kullanici Arasindaki Mesaj Gecmisini Getir ve Okundu Isaretle (SELECT + UPDATE)
CREATE OR ALTER PROCEDURE dbo.sp_MesajGecmisiniGetir
    @KullaniciId    INT,
    @KarsiTarafId   INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Mesajlar
    SET OkunduMu = 1
    WHERE GonderenId = @KarsiTarafId
      AND AliciId = @KullaniciId
      AND OkunduMu = 0;

    SELECT
        m.MesajId,
        m.GonderenId,
        g.AdSoyad AS GonderenAdSoyad,
        m.AliciId,
        a.AdSoyad AS AliciAdSoyad,
        m.IlanId,
        i.Baslik  AS IlanBaslik,
        m.Icerik,
        m.OkunduMu,
        m.GonderimTarihi
    FROM dbo.Mesajlar m
    INNER JOIN dbo.Kullanicilar g ON g.KullaniciId = m.GonderenId
    INNER JOIN dbo.Kullanicilar a ON a.KullaniciId = m.AliciId
    LEFT JOIN dbo.Ilanlar i       ON i.IlanId = m.IlanId
    WHERE (m.GonderenId = @KullaniciId AND m.AliciId = @KarsiTarafId)
       OR (m.GonderenId = @KarsiTarafId AND m.AliciId = @KullaniciId)
    ORDER BY m.GonderimTarihi ASC, m.MesajId ASC;
END
GO

-- 7. Favorilere Ekle / Cikar (Toggle - INSERT / DELETE)
CREATE OR ALTER PROCEDURE dbo.sp_FavoriEkleCikar
    @KullaniciId INT,
    @IlanId      INT,
    @FavorideMi  BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.Favoriler WHERE KullaniciId = @KullaniciId AND IlanId = @IlanId)
    BEGIN
        DELETE FROM dbo.Favoriler WHERE KullaniciId = @KullaniciId AND IlanId = @IlanId;
        SET @FavorideMi = 0;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.Favoriler (KullaniciId, IlanId) VALUES (@KullaniciId, @IlanId);
        SET @FavorideMi = 1;
    END
END
GO

-- 8. Favorileri Listele (SELECT)
CREATE OR ALTER PROCEDURE dbo.sp_FavorileriListele
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        i.IlanId,
        i.KullaniciId,
        u.AdSoyad       AS SaticiAdSoyad,
        u.OgrenciNo     AS SaticiOgrenciNo,
        u.Bolum         AS SaticiBolum,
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
        CAST(1 AS BIT)  AS FavorideMi
    FROM dbo.Favoriler fav
    INNER JOIN dbo.Ilanlar i      ON i.IlanId = fav.IlanId
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = i.KullaniciId
    INNER JOIN dbo.Kategoriler k  ON k.KategoriId  = i.KategoriId
    OUTER APPLY
    (
        SELECT TOP 1 DosyaYolu
        FROM dbo.IlanFotograflari
        WHERE IlanId = i.IlanId
        ORDER BY KapakMi DESC, FotoId ASC
    ) f
    WHERE fav.KullaniciId = @KullaniciId
      AND i.IlanDurumu <> N'Kaldirildi'
    ORDER BY fav.EklenmeTarihi DESC;
END
GO

-- 9. Kullanici Degerlendirmesi Ekle (INSERT)
CREATE OR ALTER PROCEDURE dbo.sp_DegerlendirmeEkle
    @SiparisId       INT,
    @DegerlendirenId INT,
    @Puan            TINYINT,
    @Yorum           NVARCHAR(600) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @AliciId INT, @SaticiId INT, @Durum NVARCHAR(20);
    SELECT @AliciId = AliciId, @SaticiId = SaticiId, @Durum = Durum
    FROM dbo.Siparisler
    WHERE SiparisId = @SiparisId;

    IF @Durum IS NULL
    BEGIN
        RAISERROR(N'Sipariş bulunamadı.', 16, 1);
        RETURN;
    END

    IF @Durum <> N'Tamamlandi'
    BEGIN
        RAISERROR(N'Yalnızca tamamlanan siparişler değerlendirilebilir.', 16, 1);
        RETURN;
    END

    IF @DegerlendirenId NOT IN (@AliciId, @SaticiId)
    BEGIN
        RAISERROR(N'Bu siparişi değerlendirme yetkiniz yok.', 16, 1);
        RETURN;
    END

    DECLARE @HedefId INT = CASE WHEN @DegerlendirenId = @AliciId THEN @SaticiId ELSE @AliciId END;

    INSERT INTO dbo.Degerlendirmeler (SiparisId, DegerlendirenId, DegerlendirilenId, Puan, Yorum)
    VALUES (@SiparisId, @DegerlendirenId, @HedefId, @Puan, NULLIF(LTRIM(RTRIM(@Yorum)), N''));
END
GO

-- 10. Kullanicinin Aldigi Degerlendirmeleri Getir (SELECT)
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciDegerlendirmeleriniGetir
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        d.DegerlendirmeId,
        d.SiparisId,
        d.DegerlendirenId,
        u.AdSoyad AS DegerlendirenAdSoyad,
        d.Puan,
        d.Yorum,
        d.OlusturmaTarihi
    FROM dbo.Degerlendirmeler d
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = d.DegerlendirenId
    WHERE d.DegerlendirilenId = @KullaniciId
    ORDER BY d.OlusturmaTarihi DESC;
END
GO

-- 11. Bildirimleri Getir ve Okundu Isaretle
CREATE OR ALTER PROCEDURE dbo.sp_BildirimleriGetir
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        BildirimId,
        KullaniciId,
        Baslik,
        Mesaj,
        BildirimTuru,
        OkunduMu,
        OlusturmaTarihi
    FROM dbo.Bildirimler
    WHERE KullaniciId = @KullaniciId
    ORDER BY OkunduMu ASC, OlusturmaTarihi DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BildirimleriOkunduYap
    @KullaniciId INT,
    @BildirimId  INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Bildirimler
    SET OkunduMu = 1
    WHERE KullaniciId = @KullaniciId
      AND (@BildirimId IS NULL OR BildirimId = @BildirimId);
END
GO
