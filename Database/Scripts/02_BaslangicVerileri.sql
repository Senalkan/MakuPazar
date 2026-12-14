SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

-- ============================================================================
-- MaküPazar - Başlangıç Kategori Verileri (Seed Script)
-- İdempotent Yapı: IF NOT EXISTS / UPDATE kontrolleri sayesinde hata vermeden
-- birden fazla kez güvenle çalıştırılabilir.
-- Kategoriler, kampüs ikinci el kullanımına uygun başlıklarla tanımlanır.
-- Not: İlanlar tablosuna başlangıçta sahte ilan eklenmez (ana sayfa boş açılır).
-- ============================================================================

USE MakuPazarDB;
GO

-- Önceki sürümden kalan kategori adlarını güncel karşılıklarına taşı
UPDATE dbo.Kategoriler
SET KategoriAdi = N'Ev & Yaşam',
    Aciklama    = N'Yurt ve ev için mobilya, mutfak, dekorasyon ve küçük ev aletleri',
    IkonKodu    = N'home'
WHERE KategoriAdi = N'Ev & Yurt Eşyası'
  AND NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Ev & Yaşam');

UPDATE dbo.Kategoriler
SET KategoriAdi = N'Kırtasiye & Ofis',
    Aciklama    = N'Defter, kalem, dosya, hesap makinesi ve ofis malzemeleri',
    IkonKodu    = N'pen'
WHERE KategoriAdi = N'Kırtasiye & Çizim'
  AND NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Kırtasiye & Ofis');

UPDATE dbo.Kategoriler
SET KategoriAdi = N'Oyun & Konsol',
    Aciklama    = N'Oyun konsolu, oyun CD''si, kutu oyunu ve oyuncu ekipmanları',
    IkonKodu    = N'gamepad'
WHERE KategoriAdi = N'Diğer'
  AND NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Oyun & Konsol');

-- Eksik kategorileri ekle
IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Ders Kitapları & Notlar')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Ders Kitapları & Notlar', N'Ders kitapları, üniversite kaynakları, sınav notları ve fotokopiler', N'book', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Elektronik')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Elektronik', N'Telefon, kulaklık, kamera, ses sistemi ve elektronik aksesuarlar', N'cpu', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Bilgisayar & Tablet')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Bilgisayar & Tablet', N'Dizüstü bilgisayar, tablet, monitör, klavye, fare ve donanım', N'laptop', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Ev & Yaşam')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Ev & Yaşam', N'Yurt ve ev için mobilya, mutfak, dekorasyon ve küçük ev aletleri', N'home', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Kırtasiye & Ofis')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Kırtasiye & Ofis', N'Defter, kalem, dosya, hesap makinesi ve ofis malzemeleri', N'pen', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Giyim & Aksesuar')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Giyim & Aksesuar', N'Mont, sweatshirt, ayakkabı, çanta ve kişisel aksesuarlar', N'shirt', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Spor & Outdoor')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Spor & Outdoor', N'Fitness ekipmanları, kamp malzemeleri, mat ve spor ürünleri', N'sport', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Müzik & Hobi')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Müzik & Hobi', N'Gitar, bağlama, kutu oyunları, koleksiyon ve hobi ürünleri', N'music', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Bisiklet & Ulaşım')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Bisiklet & Ulaşım', N'Kampüs içi bisiklet, scooter, kask ve kilit aksesuarları', N'bike', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Kozmetik & Kişisel Bakım')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Kozmetik & Kişisel Bakım', N'Parfüm, makyaj, saç bakım ürünleri ve kişisel bakım aletleri', N'sparkles', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Oyun & Konsol')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Oyun & Konsol', N'Oyun konsolu, oyun CD''si, kutu oyunu ve oyuncu ekipmanları', N'gamepad', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Kategoriler WHERE KategoriAdi = N'Diğer')
    INSERT INTO dbo.Kategoriler (KategoriAdi, Aciklama, IkonKodu, AktifMi)
    VALUES (N'Diğer', N'Diğer kategorilere uymayan ikinci el ürünler', N'tag', 1);
GO
