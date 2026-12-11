-- ============================================================================
-- MaküPazar - Kullanıcı ve Kategori Stored Procedure Yapıları
-- Kapsam: Kullanicilar (INSERT, SELECT, UPDATE, DELETE) ve Kategoriler (SELECT, INSERT)
-- ============================================================================

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

USE MakuPazarDB;
GO

-- 1. Kullanici Kayit (INSERT - Okul DB / Demo Ogrenci Tanimlama)
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciKayit
    @OgrenciNo      NVARCHAR(20),
    @DisSistemId    NVARCHAR(100) = NULL,
    @AdSoyad        NVARCHAR(120),
    @Eposta         NVARCHAR(150),
    @SifreHash      NVARCHAR(256),
    @Universite     NVARCHAR(150),
    @Bolum          NVARCHAR(120),
    @Rol            NVARCHAR(20) = N'Ogrenci',
    @ProfilFotoYolu NVARCHAR(500) = NULL,
    @YeniKullaniciId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF LTRIM(RTRIM(ISNULL(@OgrenciNo, N''))) = N''
    BEGIN
        RAISERROR(N'Öğrenci numarası zorunludur.', 16, 1);
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.Kullanicilar WHERE Eposta = LOWER(LTRIM(RTRIM(@Eposta))))
    BEGIN
        RAISERROR(N'Bu e-posta adresi ile kayıtlı bir öğrenci zaten mevcut.', 16, 1);
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.Kullanicilar WHERE OgrenciNo = LTRIM(RTRIM(@OgrenciNo)))
    BEGIN
        RAISERROR(N'Bu öğrenci numarası ile kayıtlı bir öğrenci zaten mevcut.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.Kullanicilar
    (
        OgrenciNo,
        DisSistemId,
        AdSoyad,
        Eposta,
        SifreHash,
        Universite,
        Bolum,
        Rol,
        ProfilFotoYolu,
        AktifMi
    )
    VALUES
    (
        LTRIM(RTRIM(@OgrenciNo)),
        NULLIF(LTRIM(RTRIM(@DisSistemId)), N''),
        LTRIM(RTRIM(@AdSoyad)),
        LOWER(LTRIM(RTRIM(@Eposta))),
        @SifreHash,
        LTRIM(RTRIM(@Universite)),
        LTRIM(RTRIM(@Bolum)),
        @Rol,
        @ProfilFotoYolu,
        1
    );

    SET @YeniKullaniciId = CAST(SCOPE_IDENTITY() AS INT);
END
GO

-- 2. Kullanici Giris / Kimlik Bilgisi Getir (SELECT - E-posta veya OgrenciNo ile)
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciGirisGetir
    @GirisBilgisi NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        KullaniciId,
        OgrenciNo,
        DisSistemId,
        AdSoyad,
        Eposta,
        SifreHash,
        Universite,
        Bolum,
        Rol,
        ProfilFotoYolu,
        AktifMi,
        KayitTarihi
    FROM dbo.Kullanicilar
    WHERE (Eposta = LOWER(LTRIM(RTRIM(@GirisBilgisi))) OR OgrenciNo = LTRIM(RTRIM(@GirisBilgisi)))
      AND AktifMi = 1;
END
GO

-- 3. Kullanici Profilini ID ile Getir (SELECT)
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciProfilGetir
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        KullaniciId,
        OgrenciNo,
        DisSistemId,
        AdSoyad,
        Eposta,
        Universite,
        Bolum,
        Rol,
        ProfilFotoYolu,
        AktifMi,
        KayitTarihi
    FROM dbo.Kullanicilar
    WHERE KullaniciId = @KullaniciId;
END
GO

-- 4. Kullanici Profilini Guncelle (UPDATE)
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciProfilGuncelle
    @KullaniciId    INT,
    @AdSoyad        NVARCHAR(120),
    @OgrenciNo      NVARCHAR(20) = NULL,
    @Universite     NVARCHAR(150),
    @Bolum          NVARCHAR(120),
    @ProfilFotoYolu NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Kullanicilar WHERE KullaniciId = @KullaniciId AND AktifMi = 1)
    BEGIN
        RAISERROR(N'Güncellenecek aktif kullanıcı bulunamadı.', 16, 1);
        RETURN;
    END

    IF @OgrenciNo IS NOT NULL AND EXISTS (
        SELECT 1 FROM dbo.Kullanicilar
        WHERE OgrenciNo = LTRIM(RTRIM(@OgrenciNo))
          AND KullaniciId <> @KullaniciId
    )
    BEGIN
        RAISERROR(N'Bu öğrenci numarası başka bir hesaba ait.', 16, 1);
        RETURN;
    END

    UPDATE dbo.Kullanicilar
    SET
        AdSoyad        = LTRIM(RTRIM(@AdSoyad)),
        OgrenciNo      = NULLIF(LTRIM(RTRIM(@OgrenciNo)), N''),
        Universite     = LTRIM(RTRIM(@Universite)),
        Bolum          = LTRIM(RTRIM(@Bolum)),
        ProfilFotoYolu = COALESCE(@ProfilFotoYolu, ProfilFotoYolu)
    WHERE KullaniciId = @KullaniciId;
END
GO

-- 5. Kullaniciyi Pasife Cek / Silme CRUD (DELETE - iliskisel butunluk icin yumusak silme)
CREATE OR ALTER PROCEDURE dbo.sp_KullaniciPasifYap
    @KullaniciId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Kullanicilar
    SET AktifMi = 0
    WHERE KullaniciId = @KullaniciId;
END
GO

-- 6. Kategorileri Listele (SELECT)
CREATE OR ALTER PROCEDURE dbo.sp_KategorileriListele
    @SadeceAktifler BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        KategoriId,
        KategoriAdi,
        Aciklama,
        IkonKodu,
        AktifMi,
        OlusturmaTarihi
    FROM dbo.Kategoriler
    WHERE (@SadeceAktifler = 0 OR AktifMi = 1)
    ORDER BY KategoriAdi ASC;
END
GO

-- 7. Yeni Kategori Ekle (INSERT)
CREATE OR ALTER PROCEDURE dbo.sp_KategoriEkle
    @KategoriAdi    NVARCHAR(80),
    @Aciklama       NVARCHAR(250) = NULL,
    @IkonKodu       NVARCHAR(40) = NULL,
    @YeniKategoriId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = LTRIM(RTRIM(@KategoriAdi)))
    BEGIN
        RAISERROR(N'Bu kategori adı zaten mevcut.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (LTRIM(RTRIM(@KategoriAdi)), @Aciklama, @IkonKodu, 1);

    SET @YeniKategoriId = CAST(SCOPE_IDENTITY() AS INT);
END
GO
