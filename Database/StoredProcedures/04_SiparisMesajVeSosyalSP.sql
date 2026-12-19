SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- ============================================================================
-- 04. Siparişler, Mesajlar, Favoriler, Değerlendirmeler ve Bildirimler SP'leri
-- VTYS Teknikleri: İki taraflı onay akışı, OUTPUT INTO ile tablo değişkenine kayıt,
-- CTE (WITH) ile sohbet gruplama, Toggle mantığı ve tekil değerlendirme denetimi.
-- ============================================================================

-- 1. Sipariş Oluştur (INSERT + Alıcı ve Satıcıya Bildirim)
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
        N'"' + @IlanBaslik + N'" ilanınız için yeni bir elden teslim sipariş talebi oluşturuldu. Satışın geçerli olması için alıcı ile karşılıklı onay gerekir. 15 gün içinde onaylamazsanız sipariş otomatik onaylanacaktır.',
        N'Siparis'
    ),
    (
        @AliciId,
        N'Sipariş Talebiniz Oluşturuldu',
        N'"' + @IlanBaslik + N'" için sipariş talebiniz oluşturuldu. Satışın geçerli olması için satıcı ile karşılıklı onay vermelisiniz.',
        N'Siparis'
    );
END
GO

-- 2. Sipariş Onayla (Alıcı ve satıcı karşılıklı onaylar; ikisi de onaylayınca durum 'Onaylandi' olur)
CREATE OR ALTER PROCEDURE dbo.sp_SiparisOnayla
    @SiparisId   INT,
    @KullaniciId INT,
    @Sonuc       NVARCHAR(300) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE
        @AliciId    INT,
        @SaticiId   INT,
        @Durum      NVARCHAR(20),
        @AliciOnay  BIT,
        @SaticiOnay BIT,
        @IlanBaslik NVARCHAR(150);

    SELECT
        @AliciId    = s.AliciId,
        @SaticiId   = s.SaticiId,
        @Durum      = s.Durum,
        @AliciOnay  = s.AliciOnayladiMi,
        @SaticiOnay = s.SaticiOnayladiMi,
        @IlanBaslik = i.Baslik
    FROM dbo.Siparisler s
    INNER JOIN dbo.Ilanlar i ON i.IlanId = s.IlanId
    WHERE s.SiparisId = @SiparisId;

    IF @AliciId IS NULL
    BEGIN
        SET @Sonuc = N'Sipariş bulunamadı.';
        RETURN;
    END

    IF @Durum = N'IptalEdildi'
    BEGIN
        SET @Sonuc = N'İptal edilmiş sipariş onaylanamaz.';
        RETURN;
    END

    IF @Durum = N'Tamamlandi'
    BEGIN
        SET @Sonuc = N'Tamamlanmış sipariş yeniden onaylanamaz.';
        RETURN;
    END

    IF @KullaniciId NOT IN (@AliciId, @SaticiId)
    BEGIN
        SET @Sonuc = N'Bu siparişi onaylama yetkiniz yok.';
        RETURN;
    END

    IF @KullaniciId = @AliciId
    BEGIN
        IF @AliciOnay = 1
        BEGIN
            SET @Sonuc = N'Alıcı onayınız zaten kayıtlı. Satıcının onayı bekleniyor.';
            RETURN;
        END

        UPDATE dbo.Siparisler
        SET AliciOnayladiMi = 1,
            AliciOnayTarihi = SYSDATETIME()
        WHERE SiparisId = @SiparisId;

        SET @AliciOnay = 1;
    END
    ELSE
    BEGIN
        IF @SaticiOnay = 1
        BEGIN
            SET @Sonuc = N'Satıcı onayınız zaten kayıtlı. Alıcının onayı bekleniyor.';
            RETURN;
        END

        UPDATE dbo.Siparisler
        SET SaticiOnayladiMi = 1,
            SaticiOnayTarihi = SYSDATETIME(),
            OtomatikOnaylandiMi = 0
        WHERE SiparisId = @SiparisId;

        SET @SaticiOnay = 1;
    END

    IF @AliciOnay = 1 AND @SaticiOnay = 1
    BEGIN
        UPDATE dbo.Siparisler
        SET Durum = N'Onaylandi'
        WHERE SiparisId = @SiparisId;

        INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
        VALUES
        (
            @AliciId,
            N'Sipariş Karşılıklı Onaylandı',
            N'"' + @IlanBaslik + N'" siparişi alıcı ve satıcı tarafından onaylandı. Teslim aldıktan sonra satıcıyı puanlayabilirsiniz.',
            N'Siparis'
        ),
        (
            @SaticiId,
            N'Sipariş Karşılıklı Onaylandı',
            N'"' + @IlanBaslik + N'" siparişi alıcı ve satıcı tarafından onaylandı. Teslim sonrası alıcı sizi puanlayabilir.',
            N'Siparis'
        );

        SET @Sonuc = N'Sipariş karşılıklı onaylandı. Teslim sonrası alıcı satıcıyı puanlayabilir.';
    END
    ELSE IF @KullaniciId = @AliciId
    BEGIN
        INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
        VALUES
        (
            @SaticiId,
            N'Alıcı Siparişi Onayladı',
            N'"' + @IlanBaslik + N'" siparişinde alıcı onay verdi. 15 gün içinde onaylamazsanız sipariş otomatik onaylanacaktır.',
            N'Siparis'
        );

        SET @Sonuc = N'Onayınız kaydedildi. Satıcının onayı bekleniyor.';
    END
    ELSE
    BEGIN
        INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
        VALUES
        (
            @AliciId,
            N'Satıcı Siparişi Onayladı',
            N'"' + @IlanBaslik + N'" siparişinde satıcı onay verdi. Siz de onayladığınızda satış kesinleşir.',
            N'Siparis'
        );

        SET @Sonuc = N'Onayınız kaydedildi. Alıcının onayı bekleniyor.';
    END
END
GO

-- 3. Sipariş Durumu Güncelle (İptal / Teslim Al; karşılıklı onay için sp_SiparisOnayla kullanılır)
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

    DECLARE
        @AliciId    INT,
        @SaticiId   INT,
        @Durum      NVARCHAR(20),
        @AliciOnay  BIT,
        @SaticiOnay BIT,
        @IlanId     INT;

    SELECT
        @AliciId    = AliciId,
        @SaticiId   = SaticiId,
        @Durum      = Durum,
        @AliciOnay  = AliciOnayladiMi,
        @SaticiOnay = SaticiOnayladiMi,
        @IlanId     = IlanId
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

    IF @Durum = N'Tamamlandi' AND @YeniDurum <> N'Tamamlandi'
    BEGIN
        RAISERROR(N'Tamamlanmış siparişin durumu değiştirilemez.', 16, 1);
        RETURN;
    END

    IF @YeniDurum = N'Onaylandi' AND (@AliciOnay = 0 OR @SaticiOnay = 0)
    BEGIN
        RAISERROR(N'Satışın onaylanması için alıcı ve satıcı karşılıklı onay vermelidir.', 16, 1);
        RETURN;
    END

    IF @YeniDurum = N'Tamamlandi' AND @Durum <> N'Onaylandi'
    BEGIN
        RAISERROR(N'Teslim alınmadan önce alıcı ve satıcı siparişi karşılıklı onaylamalıdır.', 16, 1);
        RETURN;
    END

    IF @YeniDurum = N'Tamamlandi' AND @IslemYapanId <> @AliciId
    BEGIN
        RAISERROR(N'Siparişi yalnızca alıcı ürünü teslim aldıktan sonra tamamlayabilir.', 16, 1);
        RETURN;
    END

    IF @YeniDurum = N'IptalEdildi' AND @Durum = N'IptalEdildi'
    BEGIN
        RAISERROR(N'Bu sipariş zaten iptal edilmiş.', 16, 1);
        RETURN;
    END

    UPDATE dbo.Siparisler
    SET
        Durum            = @YeniDurum,
        TamamlanmaTarihi = CASE WHEN @YeniDurum = N'Tamamlandi' THEN SYSDATETIME() ELSE TamamlanmaTarihi END
    WHERE SiparisId = @SiparisId;

    IF @YeniDurum = N'IptalEdildi'
    BEGIN
        DECLARE @KarsiTarafId INT = CASE WHEN @IslemYapanId = @AliciId THEN @SaticiId ELSE @AliciId END;
        DECLARE @IlanBaslik NVARCHAR(150);
        SELECT @IlanBaslik = Baslik FROM dbo.Ilanlar WHERE IlanId = @IlanId;

        INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
        VALUES
        (
            @KarsiTarafId,
            N'Sipariş İptal Edildi',
            N'"' + COALESCE(@IlanBaslik, N'Sipariş') + N'" siparişi karşı taraf tarafından iptal edildi.',
            N'Siparis'
        );
    END
END
GO

-- 4. Kullanıcı Siparişlerini Listele (SELECT + 15 Günlük Otomatik Onay Kontrolü)
--    UPDATE ... OUTPUT ... INTO @Otomatik yapısı ile güncellenen siparişler yakalanıp bildirim üretilir.
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciSiparisleriniGetir
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    -- Alıcı onayladıktan sonra satıcı 15 gün içinde onaylamadıysa siparişi otomatik onayla.
    DECLARE @Otomatik TABLE
    (
        SiparisId INT,
        AliciId   INT,
        SaticiId  INT,
        IlanId    INT
    );

    UPDATE s
    SET SaticiOnayladiMi  = 1,
        SaticiOnayTarihi  = SYSDATETIME(),
        OtomatikOnaylandiMi = 1,
        Durum             = N'Onaylandi'
    OUTPUT inserted.SiparisId, inserted.AliciId, inserted.SaticiId, inserted.IlanId
        INTO @Otomatik (SiparisId, AliciId, SaticiId, IlanId)
    FROM dbo.Siparisler s
    WHERE s.AliciOnayladiMi = 1
      AND s.SaticiOnayladiMi = 0
      AND s.Durum = N'Beklemede'
      AND DATEADD(DAY, 15, COALESCE(s.AliciOnayTarihi, s.OlusturmaTarihi)) <= SYSDATETIME()
      AND (s.AliciId = @KullaniciId OR s.SaticiId = @KullaniciId);

    IF EXISTS (SELECT 1 FROM @Otomatik)
    BEGIN
        INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
        SELECT
            o.SaticiId,
            N'Sipariş Otomatik Onaylandı',
            N'"' + i.Baslik + N'" siparişinde 15 gün içinde onay vermediğiniz için sipariş otomatik onaylandı.',
            N'Siparis'
        FROM @Otomatik o
        INNER JOIN dbo.Ilanlar i ON i.IlanId = o.IlanId;

        INSERT INTO dbo.Bildirimler (KullaniciId, Baslik, Mesaj, BildirimTuru)
        SELECT
            o.AliciId,
            N'Sipariş Otomatik Onaylandı',
            N'"' + i.Baslik + N'" siparişinde satıcı 15 gün içinde onay vermediği için sipariş otomatik onaylandı.',
            N'Siparis'
        FROM @Otomatik o
        INNER JOIN dbo.Ilanlar i ON i.IlanId = o.IlanId;
    END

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
        CAST(CASE WHEN d.DegerlendirmeId IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS DegerlendirildiMi,
        s.AliciOnayladiMi,
        s.SaticiOnayladiMi,
        s.OtomatikOnaylandiMi,
        s.AliciOnayTarihi,
        s.SaticiOnayTarihi,
        DATEADD(DAY, 15, COALESCE(s.AliciOnayTarihi, s.OlusturmaTarihi)) AS OnaySonTarihi
    FROM dbo.Siparisler s
    INNER JOIN dbo.Ilanlar i           ON i.IlanId = s.IlanId
    INNER JOIN dbo.Kullanicilar alici  ON alici.KullaniciId = s.AliciId
    INNER JOIN dbo.Kullanicilar satici ON satici.KullaniciId = s.SaticiId
    LEFT JOIN dbo.Degerlendirmeler d   ON d.SiparisId = s.SiparisId AND d.DegerlendirenId = @KullaniciId
    WHERE s.AliciId = @KullaniciId OR s.SaticiId = @KullaniciId
    ORDER BY s.OlusturmaTarihi DESC;
END
GO

-- 5. Mesaj Gönder (INSERT + Alıcıya Bildirim)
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

-- 6. Sohbet Kişilerini Getir (CTE / WITH + GROUP BY + SUM ile Okunmamış Sayısı Hesaplama)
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
        u.ProfilFotoYolu AS KarsiTarafFotoYolu,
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
    GROUP BY u.KullaniciId, u.AdSoyad, u.Bolum, u.ProfilFotoYolu
    ORDER BY SonMesajTarihi DESC;
END
GO

-- 7. İki Kullanıcı Arasındaki Mesaj Geçmişini Getir ve Karşıdan Gelenleri Okundu İşaretle (UPDATE + SELECT)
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
        g.ProfilFotoYolu AS GonderenFotoYolu,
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

-- 8. Favorilere Ekle / Çıkar (Toggle Mantığı - Varsa DELETE, Yoksa INSERT)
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

-- 9. Kullanıcının Favori İlanlarını Listele (SELECT + INNER JOIN + OUTER APPLY)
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

-- 10. Değerlendirme Ekle (Yalnızca tamamlanan siparişte alıcı satıcıyı 1–5 yıldızla puanlar)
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

    IF @DegerlendirenId <> @AliciId
    BEGIN
        RAISERROR(N'Yalnızca satın alan kişi satıcıyı puanlayabilir.', 16, 1);
        RETURN;
    END

    IF @Puan NOT BETWEEN 1 AND 5
    BEGIN
        RAISERROR(N'Puan 1 ile 5 yıldız arasında olmalıdır.', 16, 1);
        RETURN;
    END

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Degerlendirmeler
        WHERE SiparisId = @SiparisId
          AND DegerlendirenId = @DegerlendirenId
    )
    BEGIN
        RAISERROR(N'Bu sipariş için zaten değerlendirme yaptınız.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.Degerlendirmeler (SiparisId, DegerlendirenId, DegerlendirilenId, Puan, Yorum)
    VALUES (@SiparisId, @DegerlendirenId, @SaticiId, @Puan, NULLIF(LTRIM(RTRIM(@Yorum)), N''));
END
GO

-- 11. Kullanıcının Aldığı Değerlendirmeleri Listele (SELECT)
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciDegerlendirmeleriniGetir
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        d.DegerlendirmeId,
        d.SiparisId,
        s.IlanId,
        i.Baslik         AS IlanBaslik,
        d.DegerlendirenId,
        u.AdSoyad        AS DegerlendirenAdSoyad,
        u.ProfilFotoYolu AS DegerlendirenFotoYolu,
        d.Puan,
        d.Yorum,
        d.OlusturmaTarihi
    FROM dbo.Degerlendirmeler d
    INNER JOIN dbo.Siparisler s   ON s.SiparisId = d.SiparisId
    INNER JOIN dbo.Ilanlar i      ON i.IlanId = s.IlanId
    INNER JOIN dbo.Kullanicilar u ON u.KullaniciId = d.DegerlendirenId
    WHERE d.DegerlendirilenId = @KullaniciId
    ORDER BY d.OlusturmaTarihi DESC;
END
GO

-- 12. Bildirimleri Getir (Okunmamışlar Üstte) ve Okundu İşaretle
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
