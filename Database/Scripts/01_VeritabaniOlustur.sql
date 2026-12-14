-- ============================================================================
-- MaküPazar - Veritabanı ve Tablo Oluşturma Betiği (DDL)
-- Veritabanı: MakuPazarDB | Hedef: Microsoft SQL Server (T-SQL)
-- Tasarım Yaklaşımı: 3. Normal Form (3NF) uyumlu ilişkisel veritabanı modeli
-- Bütünlük Kısıtlamaları: PK (Varlık), FK (Referans), UNIQUE & CHECK (Alan)
-- ============================================================================

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF DB_ID(N'MakuPazarDB') IS NULL
BEGIN
    CREATE DATABASE MakuPazarDB;
END
GO

USE MakuPazarDB;
GO

-- 1. Kullanicilar Tablosu (Varlık Bütünlüğü: PK_Kullanicilar; Tekillik: UQ_Kullanicilar_Eposta;
--    Alan Bütünlüğü: CK_Kullanicilar_Rol, CK_Kullanicilar_AdSoyad_BosOlamaz)
IF OBJECT_ID(N'dbo.Kullanicilar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Kullanicilar
    (
        KullaniciId      INT IDENTITY(1,1) NOT NULL,
        OgrenciNo        NVARCHAR(20)      NULL,
        DisSistemId      NVARCHAR(100)     NULL,
        AdSoyad          NVARCHAR(120)     NOT NULL,
        Eposta           NVARCHAR(150)     NOT NULL,
        SifreHash        NVARCHAR(256)     NOT NULL,
        Universite       NVARCHAR(150)     NOT NULL CONSTRAINT DF_Kullanicilar_Universite DEFAULT N'Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)',
        Bolum            NVARCHAR(120)     NOT NULL,
        Rol              NVARCHAR(20)      NOT NULL CONSTRAINT DF_Kullanicilar_Rol DEFAULT N'Ogrenci',
        ProfilFotoYolu   NVARCHAR(500)     NULL,
        AktifMi          BIT               NOT NULL CONSTRAINT DF_Kullanicilar_AktifMi DEFAULT (1),
        KayitTarihi      DATETIME2(0)      NOT NULL CONSTRAINT DF_Kullanicilar_KayitTarihi DEFAULT SYSDATETIME(),

        CONSTRAINT PK_Kullanicilar PRIMARY KEY CLUSTERED (KullaniciId),
        CONSTRAINT UQ_Kullanicilar_Eposta UNIQUE (Eposta),
        CONSTRAINT CK_Kullanicilar_Rol CHECK (Rol IN (N'Ogrenci', N'Yonetici')),
        CONSTRAINT CK_Kullanicilar_AdSoyad_BosOlamaz CHECK (LEN(LTRIM(RTRIM(AdSoyad))) >= 2)
    );
END
GO

-- Filtrelenmiş Tekil İndeks (Filtered Unique Index):
-- Öğrenci numarası NULL olmayan kayıtlarda aynı numaranın tekrar girilmesini engeller.
    WHERE name = N'UQ_Kullanicilar_OgrenciNo'
      AND object_id = OBJECT_ID(N'dbo.Kullanicilar')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UQ_Kullanicilar_OgrenciNo
        ON dbo.Kullanicilar (OgrenciNo)
        WHERE OgrenciNo IS NOT NULL;
END
GO

-- 2. Kategoriler Tablosu (Ürün sınıflandırması; UQ_Kategoriler_KategoriAdi ile tekil ad)
IF OBJECT_ID(N'dbo.Kategoriler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Kategoriler
    (
        KategoriId       INT IDENTITY(1,1) NOT NULL,
        KategoriAdi      NVARCHAR(80)      NOT NULL,
        Aciklama         NVARCHAR(250)     NULL,
        IkonKodu         NVARCHAR(40)      NULL,
        AktifMi          BIT               NOT NULL CONSTRAINT DF_Kategoriler_AktifMi DEFAULT (1),
        OlusturmaTarihi  DATETIME2(0)      NOT NULL CONSTRAINT DF_Kategoriler_OlusturmaTarihi DEFAULT SYSDATETIME(),

        CONSTRAINT PK_Kategoriler PRIMARY KEY CLUSTERED (KategoriId),
        CONSTRAINT UQ_Kategoriler_KategoriAdi UNIQUE (KategoriAdi)
    );
END
GO

-- 3. Ilanlar Tablosu (SATIS ve IHTIYAC ilanları tek tabloda modellenir.
--    Referans Bütünlüğü: FK_Ilanlar_Kullanicilar, FK_Ilanlar_Kategoriler
--    Alan/Tutarlılık Bütünlüğü: CK_Ilanlar_FiyatButceTutarliligi ile SATIS'ta Fiyat, IHTIYAC'ta MaksimumButce zorunlu kılınır.)
IF OBJECT_ID(N'dbo.Ilanlar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Ilanlar
    (
        IlanId             INT IDENTITY(1,1) NOT NULL,
        KullaniciId        INT               NOT NULL,
        KategoriId         INT               NOT NULL,
        IlanTuru           NVARCHAR(20)      NOT NULL,
        Baslik             NVARCHAR(150)     NOT NULL,
        Aciklama           NVARCHAR(2000)    NOT NULL,
        Fiyat              DECIMAL(12, 2)    NULL,
        MaksimumButce      DECIMAL(12, 2)    NULL,
        UrunDurumu         NVARCHAR(20)      NULL,
        IlanDurumu         NVARCHAR(20)      NOT NULL CONSTRAINT DF_Ilanlar_IlanDurumu DEFAULT N'Aktif',
        GoruntulenmeSayisi INT               NOT NULL CONSTRAINT DF_Ilanlar_GoruntulenmeSayisi DEFAULT (0),
        OlusturmaTarihi    DATETIME2(0)      NOT NULL CONSTRAINT DF_Ilanlar_OlusturmaTarihi DEFAULT SYSDATETIME(),
        GuncellemeTarihi   DATETIME2(0)      NULL,

        CONSTRAINT PK_Ilanlar PRIMARY KEY CLUSTERED (IlanId),
        CONSTRAINT FK_Ilanlar_Kullanicilar FOREIGN KEY (KullaniciId) REFERENCES dbo.Kullanicilar (KullaniciId),
        CONSTRAINT FK_Ilanlar_Kategoriler  FOREIGN KEY (KategoriId)  REFERENCES dbo.Kategoriler (KategoriId),
        CONSTRAINT CK_Ilanlar_IlanTuru     CHECK (IlanTuru IN (N'SATIS', N'IHTIYAC')),
        CONSTRAINT CK_Ilanlar_UrunDurumu   CHECK (UrunDurumu IS NULL OR UrunDurumu IN (N'Sifir', N'YeniGibi', N'Iyi', N'Orta')),
        CONSTRAINT CK_Ilanlar_IlanDurumu   CHECK (IlanDurumu IN (N'Aktif', N'Pasif', N'Satildi', N'Kaldirildi')),
        CONSTRAINT CK_Ilanlar_Goruntulenme CHECK (GoruntulenmeSayisi >= 0),
        CONSTRAINT CK_Ilanlar_FiyatButceTutarliligi CHECK
        (
            (IlanTuru = N'SATIS'   AND Fiyat IS NOT NULL AND Fiyat > 0 AND MaksimumButce IS NULL AND UrunDurumu IS NOT NULL)
            OR
            (IlanTuru = N'IHTIYAC' AND MaksimumButce IS NOT NULL AND MaksimumButce > 0 AND Fiyat IS NULL)
        )
    );
END
GO

-- 4. IlanFotograflari Tablosu (1:N ilişki ile çoklu ürün görseli desteği;
--    ON DELETE CASCADE sayesinde ilan silindiğinde bağlı fotoğraflar da otomatik temizlenir.)
IF OBJECT_ID(N'dbo.IlanFotograflari', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IlanFotograflari
    (
        FotoId           INT IDENTITY(1,1) NOT NULL,
        IlanId           INT               NOT NULL,
        DosyaYolu        NVARCHAR(500)     NOT NULL,
        KapakMi          BIT               NOT NULL CONSTRAINT DF_IlanFotograflari_KapakMi DEFAULT (0),
        YuklenmeTarihi   DATETIME2(0)      NOT NULL CONSTRAINT DF_IlanFotograflari_YuklenmeTarihi DEFAULT SYSDATETIME(),

        CONSTRAINT PK_IlanFotograflari PRIMARY KEY CLUSTERED (FotoId),
        CONSTRAINT FK_IlanFotograflari_Ilanlar FOREIGN KEY (IlanId) REFERENCES dbo.Ilanlar (IlanId) ON DELETE CASCADE
    );
END
GO

-- 5. Teklifler Tablosu (İlanlara gelen fiyat teklifleri ve karşı teklif pazarlık süreci;
--    CK_Teklifler_Tutar > 0 ile geçersiz tutar engellenir.)
IF OBJECT_ID(N'dbo.Teklifler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Teklifler
    (
        TeklifId         INT IDENTITY(1,1) NOT NULL,
        IlanId           INT               NOT NULL,
        TeklifVerenId    INT               NOT NULL,
        SunulanIlanId    INT               NULL,
        TeklifTutari     DECIMAL(12, 2)    NOT NULL,
        Aciklama         NVARCHAR(500)     NULL,
        Durum            NVARCHAR(20)      NOT NULL CONSTRAINT DF_Teklifler_Durum DEFAULT N'Beklemede',
        OlusturmaTarihi  DATETIME2(0)      NOT NULL CONSTRAINT DF_Teklifler_OlusturmaTarihi DEFAULT SYSDATETIME(),
        YanitTarihi      DATETIME2(0)      NULL,
        SonTeklifVerenId INT               NULL,
        TeslimNoktasi    NVARCHAR(150)     NULL,
        KarsiTeklifSayisi INT              NOT NULL CONSTRAINT DF_Teklifler_KarsiTeklifSayisi DEFAULT 0,
        OlusturulanSiparisId INT           NULL,

        CONSTRAINT PK_Teklifler PRIMARY KEY CLUSTERED (TeklifId),
        CONSTRAINT FK_Teklifler_Ilanlar       FOREIGN KEY (IlanId)        REFERENCES dbo.Ilanlar (IlanId),
        CONSTRAINT FK_Teklifler_TeklifVeren   FOREIGN KEY (TeklifVerenId) REFERENCES dbo.Kullanicilar (KullaniciId),
        CONSTRAINT FK_Teklifler_SunulanIlan   FOREIGN KEY (SunulanIlanId) REFERENCES dbo.Ilanlar (IlanId),
        CONSTRAINT CK_Teklifler_Tutar         CHECK (TeklifTutari > 0),
        CONSTRAINT CK_Teklifler_Durum         CHECK (Durum IN (N'Beklemede', N'KabulEdildi', N'Reddedildi', N'IptalEdildi'))
    );
END
GO

-- 6. Siparisler Tablosu (Kampüs içi elden teslim sipariş takibi ve karşılıklı onay;
--    CK_Siparisler_Taraflar (AliciId <> SaticiId) ile kullanıcının kendi ilanını satın alması engellenir.)
IF OBJECT_ID(N'dbo.Siparisler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Siparisler
    (
        SiparisId        INT IDENTITY(1,1) NOT NULL,
        IlanId           INT               NOT NULL,
        AliciId          INT               NOT NULL,
        SaticiId         INT               NOT NULL,
        AnlasilanTutar   DECIMAL(12, 2)    NOT NULL,
        TeslimNoktasi    NVARCHAR(150)     NOT NULL CONSTRAINT DF_Siparisler_TeslimNoktasi DEFAULT N'MAKÜ İstiklal Yerleşkesi',
        Durum            NVARCHAR(20)      NOT NULL CONSTRAINT DF_Siparisler_Durum DEFAULT N'Beklemede',
        OlusturmaTarihi  DATETIME2(0)      NOT NULL CONSTRAINT DF_Siparisler_OlusturmaTarihi DEFAULT SYSDATETIME(),
        TamamlanmaTarihi DATETIME2(0)      NULL,
        AliciOnayladiMi  BIT               NOT NULL CONSTRAINT DF_Siparisler_AliciOnayladiMi DEFAULT (0),
        SaticiOnayladiMi BIT               NOT NULL CONSTRAINT DF_Siparisler_SaticiOnayladiMi DEFAULT (0),
        AliciOnayTarihi  DATETIME2(0)      NULL,
        SaticiOnayTarihi DATETIME2(0)      NULL,
        OtomatikOnaylandiMi BIT            NOT NULL CONSTRAINT DF_Siparisler_OtomatikOnaylandiMi DEFAULT (0),

        CONSTRAINT PK_Siparisler PRIMARY KEY CLUSTERED (SiparisId),
        CONSTRAINT FK_Siparisler_Ilanlar FOREIGN KEY (IlanId)   REFERENCES dbo.Ilanlar (IlanId),
        CONSTRAINT FK_Siparisler_Alici   FOREIGN KEY (AliciId)  REFERENCES dbo.Kullanicilar (KullaniciId),
        CONSTRAINT FK_Siparisler_Satici  FOREIGN KEY (SaticiId) REFERENCES dbo.Kullanicilar (KullaniciId),
        CONSTRAINT CK_Siparisler_Tutar   CHECK (AnlasilanTutar > 0),
        CONSTRAINT CK_Siparisler_Durum   CHECK (Durum IN (N'Beklemede', N'Onaylandi', N'Tamamlandi', N'IptalEdildi')),
        CONSTRAINT CK_Siparisler_Taraflar CHECK (AliciId <> SaticiId)
    );
END
GO

-- 7. Mesajlar Tablosu (Öğrenciler arası ilan bağlantılı veya genel mesajlaşma;
--    CK_Mesajlar_Taraflar ile kişinin kendine mesaj atması, CK_Mesajlar_Icerik ile boş mesaj önlenir.)
IF OBJECT_ID(N'dbo.Mesajlar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Mesajlar
    (
        MesajId          INT IDENTITY(1,1) NOT NULL,
        GonderenId       INT               NOT NULL,
        AliciId          INT               NOT NULL,
        IlanId           INT               NULL,
        Icerik           NVARCHAR(1000)    NOT NULL,
        OkunduMu         BIT               NOT NULL CONSTRAINT DF_Mesajlar_OkunduMu DEFAULT (0),
        GonderimTarihi   DATETIME2(0)      NOT NULL CONSTRAINT DF_Mesajlar_GonderimTarihi DEFAULT SYSDATETIME(),

        CONSTRAINT PK_Mesajlar PRIMARY KEY CLUSTERED (MesajId),
        CONSTRAINT FK_Mesajlar_Gonderen FOREIGN KEY (GonderenId) REFERENCES dbo.Kullanicilar (KullaniciId),
        CONSTRAINT FK_Mesajlar_Alici    FOREIGN KEY (AliciId)    REFERENCES dbo.Kullanicilar (KullaniciId),
        CONSTRAINT FK_Mesajlar_Ilanlar  FOREIGN KEY (IlanId)     REFERENCES dbo.Ilanlar (IlanId),
        CONSTRAINT CK_Mesajlar_Taraflar CHECK (GonderenId <> AliciId),
        CONSTRAINT CK_Mesajlar_Icerik   CHECK (LEN(LTRIM(RTRIM(Icerik))) > 0)
    );
END
GO

-- 8. Favoriler Tablosu (Kullanıcılar <-> İlanlar arasında N:M çoka-çok ilişkiyi çözen köprü tablo;
--    UQ_Favoriler_Kullanici_Ilan ile aynı ilanın iki kez favorilenmesi engellenir.)
IF OBJECT_ID(N'dbo.Favoriler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Favoriler
    (
        FavoriId         INT IDENTITY(1,1) NOT NULL,
        KullaniciId      INT               NOT NULL,
        IlanId           INT               NOT NULL,
        EklenmeTarihi    DATETIME2(0)      NOT NULL CONSTRAINT DF_Favoriler_EklenmeTarihi DEFAULT SYSDATETIME(),

        CONSTRAINT PK_Favoriler PRIMARY KEY CLUSTERED (FavoriId),
        CONSTRAINT FK_Favoriler_Kullanicilar FOREIGN KEY (KullaniciId) REFERENCES dbo.Kullanicilar (KullaniciId),
        CONSTRAINT FK_Favoriler_Ilanlar      FOREIGN KEY (IlanId)      REFERENCES dbo.Ilanlar (IlanId),
        CONSTRAINT UQ_Favoriler_Kullanici_Ilan UNIQUE (KullaniciId, IlanId)
    );
END
GO

-- 9. Degerlendirmeler Tablosu (Tamamlanan sipariş sonrası alıcının satıcıya verdiği 1–5 yıldız puan;
--    UQ_Degerlendirmeler_Siparis_Kullanici ile her sipariş için tek değerlendirme kuralı sağlanır.)
IF OBJECT_ID(N'dbo.Degerlendirmeler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Degerlendirmeler
    (
        DegerlendirmeId   INT IDENTITY(1,1) NOT NULL,
        SiparisId         INT               NOT NULL,
        DegerlendirenId   INT               NOT NULL,
        DegerlendirilenId INT               NOT NULL,
        Puan              TINYINT           NOT NULL,
        Yorum             NVARCHAR(600)     NULL,
        OlusturmaTarihi   DATETIME2(0)      NOT NULL CONSTRAINT DF_Degerlendirmeler_OlusturmaTarihi DEFAULT SYSDATETIME(),

        CONSTRAINT PK_Degerlendirmeler PRIMARY KEY CLUSTERED (DegerlendirmeId),
        CONSTRAINT FK_Degerlendirmeler_Siparisler      FOREIGN KEY (SiparisId)         REFERENCES dbo.Siparisler (SiparisId),
        CONSTRAINT FK_Degerlendirmeler_Degerlendiren   FOREIGN KEY (DegerlendirenId)   REFERENCES dbo.Kullanicilar (KullaniciId),
        CONSTRAINT FK_Degerlendirmeler_Degerlendirilen FOREIGN KEY (DegerlendirilenId) REFERENCES dbo.Kullanicilar (KullaniciId),
        CONSTRAINT CK_Degerlendirmeler_Puan            CHECK (Puan BETWEEN 1 AND 5),
        CONSTRAINT CK_Degerlendirmeler_Taraflar        CHECK (DegerlendirenId <> DegerlendirilenId),
        CONSTRAINT UQ_Degerlendirmeler_Siparis_Kullanici UNIQUE (SiparisId, DegerlendirenId)
    );
END
GO

-- 10. Bildirimler Tablosu (Trigger ve Stored Procedure'lerin ürettiği olay bildirimleri)
IF OBJECT_ID(N'dbo.Bildirimler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bildirimler
    (
        BildirimId       INT IDENTITY(1,1) NOT NULL,
        KullaniciId      INT               NOT NULL,
        Baslik           NVARCHAR(120)     NOT NULL,
        Mesaj            NVARCHAR(500)     NOT NULL,
        BildirimTuru     NVARCHAR(30)      NOT NULL,
        OkunduMu         BIT               NOT NULL CONSTRAINT DF_Bildirimler_OkunduMu DEFAULT (0),
        OlusturmaTarihi  DATETIME2(0)      NOT NULL CONSTRAINT DF_Bildirimler_OlusturmaTarihi DEFAULT SYSDATETIME(),

        CONSTRAINT PK_Bildirimler PRIMARY KEY CLUSTERED (BildirimId),
        CONSTRAINT FK_Bildirimler_Kullanicilar FOREIGN KEY (KullaniciId) REFERENCES dbo.Kullanicilar (KullaniciId),
        CONSTRAINT CK_Bildirimler_Tur          CHECK (BildirimTuru IN (N'Teklif', N'Siparis', N'Mesaj', N'Eslesme', N'Sistem'))
    );
END
GO
