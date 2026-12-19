SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

-- ============================================================================
-- MaküPazar - Aktif İlan Kapak Görselleri (Demo / Sunum Seed Script)
-- İdempotent Yapı: Her ilan için henüz fotoğraf yoksa KapakMi = 1 görsel ekler.
-- ============================================================================

USE MakuPazarDB;
GO

DECLARE @Klasor NVARCHAR(400) = N'C:\Users\alkan\.gemini\antigravity\scratch\MakuPazar\Database\DemoGorseller\';

DECLARE @Eslemeler TABLE (Baslik NVARCHAR(150), Dosya NVARCHAR(120));
INSERT INTO @Eslemeler (Baslik, Dosya) VALUES
(N'Logitech M330 Sessiz Kablosuz Mouse + Pad',                        N'mouse.jpg'),
(N'YBS Algoritma ve Veri Yapıları Ders Kitabı + Sınav Notları',       N'algoritma_kitap.jpg'),
(N'Anker Soundcore Q20i ANC Kulak Üstü Kulaklık',                     N'kulaklik.jpg'),
(N'LED Dokunmatik Şarjlı Çalışma Masa Lambası',                       N'masa_lambasi.jpg'),
(N'Kron XC150 27.5 Jant Kampüs Bisikleti + Kilit',                    N'bisiklet.jpg'),
(N'DualSense Kablosuz Oyun Kolu (PS5 / PC Uyumlu)',                   N'dualsense.jpg'),
(N'Valencia VC104 Klasik Gitar + Taşıma Kılıfı',                      N'gitar.jpg'),
(N'Casio fx-991EX ClassWiz Bilimsel Hesap Makinesi',                  N'hesap_makinesi.jpg'),
(N'24 İnç IPS Monitör Arıyorum (HDMI Girişli)',                       N'monitor.jpg'),
(N'Veritabanı Yönetim Sistemleri (VTYS) T-SQL Kaynak Kitap',          N'vtys_kitap.jpg'),
(N'İstiklal Yerleşkesi Yakını Yurt Tipi Mini Kettle',                 N'kettle.jpg'),
(N'Decathlon Kamp Matı ve 2 Kişilik Çadır Arıyorum',                  N'cadir_mat.png'),
(N'kettle ihtiyacım var',                                             N'kettle.jpg'),
(N'laptop ihtiyacım var',                                             N'laptop.jpg'),
(N'Mac ruj',                                                          N'ruj.jpg'),
(N'dsgrergt',                                                         N'laptop.jpg'),
(N'The North Face Siyah Kapüşonlu Sweatshirt (M Beden)',              N'sweatshirt.png'),
(N'Herschel Su Geçirmez Laptop Bölmeli Kampüs Sırt Çantası',          N'sirt_cantasi.png'),
(N'Stanley 470 ml Paslanmaz Çelik Kahve Termosu (Siyah)',             N'termos.png'),
(N'Orta Boy Tekerlekli Sert Kabuk Seyahat Valizi',                    N'valiz.png');

INSERT INTO dbo.IlanFotograflari (IlanId, DosyaYolu, KapakMi)
SELECT
    i.IlanId,
    @Klasor + e.Dosya,
    1
FROM @Eslemeler e
INNER JOIN dbo.Ilanlar i
    ON i.Baslik = e.Baslik
WHERE i.IlanDurumu = N'Aktif'
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.IlanFotograflari f
      WHERE f.IlanId = i.IlanId
  );
GO
