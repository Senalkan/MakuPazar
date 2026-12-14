# MaküPazar — Kampüs İkinci El Alışveriş ve İhtiyaç Platformu

**MaküPazar**, Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ) öğrencilerinin kampüs içinde elden teslim mantığıyla ikinci el ürün alıp satabildiği ve ihtiyaç ilanı yayınlayabildiği katmanlı bir **.NET 10 WinForms + SQL Server** masaüstü uygulamasıdır.

Proje, **Yönetim Bilişim Sistemleri (YBS) — Veritabanı Yönetim Sistemleri (VTYS)** dersi gereksinimleri doğrultusunda 3. Normal Form (3NF) ilişkisel şema, **Stored Procedure (Saklı Yordam)** tabanlı güvenli veri erişimi, **Trigger (Tetikleyici)** otomasyonları ve **Covering Nonclustered Index** performans iyileştirmeleri üzerine inşa edilmiştir.

---

## 1. Katmanlı Sistem Mimarisi

Uygulama; arayüz, iş kuralları, veri erişim ve veritabanı sorumluluklarını birbirinden ayıran **çok katmanlı mimari** ile geliştirilmiştir:

```mermaid
flowchart TD
    UI["1 - Arayuz Katmani (MakuPazar.WinForms)<br/>Formlar, Sayfalar ve Tema Bilesenleri"] --> SVC["3_IsKurallari (Services)<br/>Dogrulama, Yetkilendirme, PBKDF2-SHA256, Hata Gunlugu"]
    SVC --> DAL["2_VeriErisim (DataAccess)<br/>ADO.NET VeritabaniBaglantisi, Transaction ve Depolar"]
    SVC --> MDL["1_Modeller (Models)<br/>Varliklar (Entity) ve Veri Transfer Nesneleri (DTO)"]
    DAL --> MDL
    DAL --> DB["MakuPazarDB (SQL Server)<br/>10 Tablo, Stored Procedure, Trigger ve Index Yapilari"]
```

- **`Models` (Varlıklar ve DTO'lar):** Veritabanı tablolarına karşılık gelen varlık sınıflarını (`Kullanici`, `Kategori`, `Ilan`, `Teklif`, `Siparis`, `Mesaj`, `Degerlendirme`, `Bildirim`) ve servis istek/cevap zarflarını (`IslemSonucu<T>`, `IlanFiltreIstegi`, `KullaniciKayitIstegi`) barındırır.
- **`DataAccess` (Veri Erişim Katmanı):** Doğrudan string SQL birleştirmek yerine yalnızca `CommandType.StoredProcedure` ve `SqlParameter` kullanarak **SQL Injection** saldırılarını önler. Yazma işlemleri `VeritabaniBaglantisi.TransactionIleCalistirAsync` üzerinden **ACID** uyumlu atomik `SqlTransaction` bloğunda çalışır (hata durumunda `Rollback`, başarıda `Commit`).
- **`Services` (İş Kuralları Katmanı):** Girdi doğrulamalarını, rol bazlı yetkilendirmeyi (`Ogrenci` / `Yonetici`), **PBKDF2-SHA256** tuzlu şifre özetlemeyi (`SifreHashleyici`), dış yapılandırma okumayı (`YapilandirmaServisi`) ve güvenli hata günlüğünü (`HataGunlugu`) yönetir. UI bağımlılığı olmadığı için aynı çekirdek katman ileride bir ASP.NET Core Web API projesine doğrudan bağlanabilir.
- **`Forms` (Arayüz Katmanı):** Koyu tema destekli ana kabuk (`MakuPazarAnaKontrol` `UserControl`), sekme sayfaları (`Forms/Controls/`) ve açılan detay pencerelerinden (`Forms/*.cs`) oluşur. `MakuPazarAnaKontrol` bir `UserControl` olduğu için üniversitenin mevcut masaüstü uygulamasına doğrudan gömülebilir.

---

## 2. Visual Studio Solution Explorer Rehberi

Proje dosyaları fiziksel olarak bozulmadan, Visual Studio sağdaki **Solution Explorer** penceresinde her bileşenin kolayca bulunabilmesi için mantıksal klasörler altında gruplanmıştır:

| Solution Explorer Klasörü | Kapsadığı Proje / Dosyalar | İçerik Açıklaması |
| :--- | :--- | :--- |
| **`1 - Arayuz Katmani (Sayfalar ve Formlar)`** | `MakuPazar.WinForms` | Masaüstü kullanıcı arayüzü |
| ↳ `1_Sayfalar_ve_Listeler (Ana Ekranlar)` | `Forms/Controls/*.cs` | Ana sayfa, teklifler/eşleşmeler, mesajlar/siparişler, favoriler, satıcı sıralaması, profil, yönetici paneli |
| ↳ `2_Acilan_Pencereler (Giris ve Detay Formlari)` | `AnaForm.cs`, `GirisForm.cs`, `IlanDetayForm.cs`, `IlanDuzenleForm.cs`, `SaticiProfilForm.cs`, `DegerlendirmeForm.cs` | Giriş/kayıt, ilan detay/düzenleme, satıcı profili ve değerlendirme pencereleri |
| ↳ `3_Tema_ve_Gorsel_Bilesenler` | `Forms/UI/*.cs` | Tema paleti, özel çizimli kontroller, sekme çubuğu, avatar ve animasyon bileşenleri |
| **`2 - Is ve Veri Katmani (Modeller, Servisler, SQL)`** | `MakuPazar.Core` | Arayüzden bağımsız çekirdek kütüphane |
| ↳ `1_Modeller (Tablo Varliklari)` | `Models/*.cs` | Tablo varlıkları, sabitler ve DTO sınıfları |
| ↳ `2_VeriErisim (SQL ve StoredProcedure)` | `DataAccess/*.cs` | ADO.NET bağlantı/transaction yöneticisi ve Repository depoları |
| ↳ `3_IsKurallari (Servisler ve Guvenlik)` | `Services/*.cs` | İş kuralları, PBKDF2 şifre hashleme, yapılandırma ve hata günlüğü |
| **`3 - Veritabani Betikleri (Tablolar, SP, Trigger, Diyagram)`** | Doğrudan çözüm öğeleri | Tek tıkla açılabilen SQL ve diyagram dosyaları |
| ↳ `Tablolar_ve_Kurulum` | `Database/Scripts/*.sql` | DDL tablo kurulumu, başlangıç kategorileri, geçiş betikleri ve VTYS sorguları |
| ↳ `Stored_Procedures` | `Database/StoredProcedures/*.sql` | Tüm CRUD, filtreleme, pazarlık, eşleşme ve raporlama saklı yordamları |
| ↳ `Trigger_ve_Indeksler` | `Database/Triggers/*.sql`, `Database/Indexes/*.sql` | Otomatik durum/bildirim tetikleyicileri ve performans indeksleri |
| ↳ `ER_Diyagrami` | `Database/ERD/MakuPazar_ERD.md` | Tüm tabloları ve sütunları içeren güncel Mermaid ER diyagramı |
| **`4 - Birim Testler`** | `MakuPazar.Tests` (`TemelTestleri.cs`) | xUnit tabanlı şifre, yapılandırma ve veritabanı testleri |

---

## 3. Veritabanı Tasarımı (`MakuPazarDB`)

Veritabanı **3. Normal Form (3NF)** ilkelerine uygun **10 ilişkisel tablodan** oluşur. Ayrıntılı sütun listesi ve kısıtlama açıklamaları için [MakuPazar_ERD.md](Database/ERD/MakuPazar_ERD.md) dosyasına bakabilirsiniz.

### Özet İlişki Şeması

```mermaid
erDiagram
    KULLANICILAR ||--o{ ILANLAR : "yayinlar"
    KATEGORILER ||--o{ ILANLAR : "siniflandirir"
    ILANLAR ||--o{ ILAN_FOTOGRAFLARI : "icermektedir"
    ILANLAR ||--o{ TEKLIFLER : "alir"
    KULLANICILAR ||--o{ TEKLIFLER : "gonderir"
    ILANLAR ||--o{ SIPARISLER : "konu_olur"
    KULLANICILAR ||--o{ SIPARISLER : "alici_veya_satici"
    KULLANICILAR ||--o{ MESAJLAR : "gonderir_alir"
    KULLANICILAR ||--o{ FAVORILER : "kaydeder"
    ILANLAR ||--o{ FAVORILER : "favorilenir"
    SIPARISLER ||--o{ DEGERLENDIRMELER : "degerlendirilir"
    KULLANICILAR ||--o{ BILDIRIMLER : "alir"
```

### Temel VTYS Teknikleri

1. **Veri Bütünlüğü Kısıtlamaları (`01_VeritabaniOlustur.sql`):**
   - **Varlık ve Tekillik Bütünlüğü:** Tüm tablolarda `PRIMARY KEY CLUSTERED`, ayrıca `UQ_Kullanicilar_Eposta`, `UQ_Kategoriler_KategoriAdi`, `UQ_Favoriler_Kullanici_Ilan`, `UQ_Degerlendirmeler_Siparis_Kullanici` ve `NULL` değerleri hariç tutan filtrelenmiş `UQ_Kullanicilar_OgrenciNo` tekil indeksi.
   - **Referans Bütünlüğü:** `FOREIGN KEY` bağlantıları; `IlanFotograflari` tablosunda `ON DELETE CASCADE`.
   - **Alan Bütünlüğü (`CHECK`):** `CK_Ilanlar_FiyatButceTutarliligi` (satış ilanında `Fiyat > 0`, ihtiyaç ilanında `MaksimumButce > 0`), `CK_Siparisler_Taraflar` (`AliciId <> SaticiId`), `CK_Mesajlar_Taraflar` (`GonderenId <> AliciId`), `CK_Degerlendirmeler_Puan` (`1..5`).
2. **Stored Procedure Yaklaşımı (`Database/StoredProcedures/`):**
   - Bütün veritabanı işlemleri parametreli saklı yordamlar üzerinden yürütülür (`sp_IlanlariFiltrele`, `sp_TeklifKarsiTeklif`, `sp_SiparisOnayla`, `sp_EnCokSatanOgrenciler`, `sp_KategoriBazliIstatistikler` vb.).
   - `INNER JOIN`, `LEFT JOIN`, `OUTER APPLY`, `GROUP BY`, `HAVING`, `COUNT(DISTINCT ...)`, `AVG`, `MIN`, `MAX`, `SUM`, CTE (`WITH`) ve alt sorgular (`Subquery`) doğrudan uygulama özelliklerine hizmet eder. Ayrıca ders değerlendirmesi için özet sorgular [03_VTYS_ZorunluSorgular.sql](Database/Scripts/03_VTYS_ZorunluSorgular.sql) dosyasında derlenmiştir.
3. **Trigger Yapıları (`01_MakupazarTriggerlari.sql`):**
   - `trg_SiparisTamamlandi_IlanSatildiYap` (`AFTER UPDATE ON dbo.Siparisler`): SQL Server'ın `inserted` ve `deleted` sanal tablolarını karşılaştırarak sipariş `'Tamamlandi'` olduğunda satış ilanını `'Satildi'`, karşılanan ihtiyaç ilanını `'Pasif'` yapar ve alıcı/satıcıya bildirim ekler.
   - `trg_IlanEklendi_OtomatikEslesmeBildirimi` (`AFTER INSERT ON dbo.Ilanlar`): `inserted` tablosu üzerinden yeni eklenen aktif ilanı karşı türdeki (`SATIS` ↔ `IHTIYAC`) bütçe ve kategoriye uygun ilanlarla eşleştirip otomatik bildirim üretir.
4. **Performans İndeksleri (`01_PerformansIndeksleri.sql`):**
   - Sık sorgulanan filtreleme, profil listeleme, satıcı ciro/satış raporu ve okunmamış mesaj/bildirim sorguları için bileşik **Nonclustered Index** ve `INCLUDE(...)` yan tümceli **Covering Index** yapıları tanımlanmıştır (Key Lookup maliyetini ortadan kaldırır).

---

## 4. Öne Çıkan Uygulama Özellikleri

- **Ana Sayfa ve Akıllı Filtreleme:** Anahtar kelime arama, kategori, ilan türü (`SATIS` / `IHTIYAC`), ürün durumu, fiyat aralığı ve sıralama filtreleri.
- **Karşı Teklifli Pazarlık Akışı:** Satın alma talebi veya teklif gönderildiğinde ilan sahibi kabul/red verebilir ya da farklı bir fiyatla **karşı teklif** gönderebilir. Sıra her zaman karşı taraftadır (`SonTeklifVerenId`); teklif mesaj kutusuna `[Teklif: ... TL]` biçiminde otomatik düşer ve kabul edildiğinde anlaşılan tutar üzerinden siparişe dönüşür.
- **Karşılıklı Sipariş Onayı ve 15 Gün Otomatik Onay:** Elden teslim güvenliği için alıcı ve satıcı siparişi karşılıklı onaylar; alıcı onayladıktan sonra satıcı 15 gün içinde onay vermezse sistem siparişi otomatik onaylar. Teslim sonrasında alıcı satıcıyı 1–5 yıldızla değerlendirebilir.
- **Salt Okunur Öğrenci Profili:** Ad soyad, öğrenci numarası, üniversite ve bölüm bilgileri okul kaydından geldiği için salt okunurdur; aktif ve geçmiş ilanlar ayrı sekmelerde görüntülenir.
- **Favoriler, Bildirimler, Satıcı Sıralaması ve Yönetici Paneli:** Favori takibi, bildirim merkezi, tamamlanmış siparişlere göre satıcı liderlik tablosu ve yönetici rolüne özel moderasyon/istatistik paneli.

> **Akademik Not:** Üniversitenin Öğrenci Bilgi Sistemi (OBS) veritabanı bu proje kapsamında doğrudan bağlı değildir. Bu nedenle giriş ekranındaki **"Demo Öğrenci Kaydı"** sekmesi sunum ve test amacıyla örnek öğrenci hesabı oluşturur.

---

## 5. Kurulum ve Çalıştırma

### Adım 1: Veritabanının Kurulması (SQL Server)

SQL Server Management Studio (SSMS) veya `sqlcmd` üzerinde aşağıdaki betikleri **sırasıyla** çalıştırın:

1. [Database/Scripts/01_VeritabaniOlustur.sql](Database/Scripts/01_VeritabaniOlustur.sql)
2. [Database/Scripts/02_BaslangicVerileri.sql](Database/Scripts/02_BaslangicVerileri.sql)
3. [Database/StoredProcedures/01_KullaniciVeKategoriSP.sql](Database/StoredProcedures/01_KullaniciVeKategoriSP.sql)
4. [Database/StoredProcedures/02_IlanVeFotografSP.sql](Database/StoredProcedures/02_IlanVeFotografSP.sql)
5. [Database/StoredProcedures/03_TeklifVeEslesmeSP.sql](Database/StoredProcedures/03_TeklifVeEslesmeSP.sql)
6. [Database/StoredProcedures/04_SiparisMesajVeSosyalSP.sql](Database/StoredProcedures/04_SiparisMesajVeSosyalSP.sql)
7. [Database/StoredProcedures/05_RaporVeYonetimSP.sql](Database/StoredProcedures/05_RaporVeYonetimSP.sql)
8. [Database/Triggers/01_MakupazarTriggerlari.sql](Database/Triggers/01_MakupazarTriggerlari.sql)
9. [Database/Indexes/01_PerformansIndeksleri.sql](Database/Indexes/01_PerformansIndeksleri.sql)

Eski bir veritabanını güncelliyorsanız, Stored Procedure'leri yeniden çalıştırmadan önce şu idempotent geçiş betiklerini uygulayın:
- [Database/Scripts/04_SiparisOnayVePuanlama.sql](Database/Scripts/04_SiparisOnayVePuanlama.sql)
- [Database/Scripts/05_TeklifKarsiTeklif.sql](Database/Scripts/05_TeklifKarsiTeklif.sql)

`sqlcmd` kullanırken Türkçe karakterlerin korunması için `-f 65001` (UTF-8) parametresini kullanın:

```powershell
sqlcmd -S localhost -E -C -d MakuPazarDB -f 65001 -i "Database\Scripts\02_BaslangicVerileri.sql"
```

### Adım 2: Bağlantı Ayarı

Kök dizindeki `appsettings.json` dosyasında SQL Server bağlantı cümlesini kendi sunucunuza göre düzenleyin (örnek şablon: `appsettings.example.json`):

```json
{
  "Veritabani": {
    "BaglantiCumlesi": "Server=localhost;Database=MakuPazarDB;Integrated Security=True;TrustServerCertificate=True;"
  }
}
```

### Adım 3: Visual Studio veya Komut Satırı ile Çalıştırma

**Visual Studio ile:**
1. **`MakuPazar.sln`** dosyasını açın (.NET 10 SDK yüklü olmalıdır).
2. Çözüm Gezgini'nde **`MakuPazar.WinForms`** projesine sağ tıklayıp **"Başlangıç Projesi Olarak Ayarla"** seçin.
3. **F5** ile uygulamayı başlatın.

**Komut satırı (.NET CLI) ile:**

```powershell
dotnet build MakuPazar.sln
dotnet test Tests\MakuPazar.Tests.csproj
dotnet run --project Forms\MakuPazar.WinForms.csproj
```

---

## 6. Birim ve Bütünleştirme Testleri

[Tests/TemelTestleri.cs](Tests/TemelTestleri.cs) dosyasında **xUnit** kullanılarak yazılmış testler yer alır:
- PBKDF2-SHA256 şifre özetleme ve doğrulama testi
- `appsettings.json` yapılandırma okuma testi
- SQL Server bağlantısı ve kategori listeleme testi
- Öğrenci numarası olmadan kayıt reddini denetleyen iş kuralı testi
- Uçtan uca öğrenci kayıt, giriş, profil güncelleme ve test verisi temizleme testi

---

## 7. Kullanılan Teknolojiler

- **.NET 10 / C#** — Çekirdek kütüphane ve masaüstü uygulama altyapısı
- **Windows Forms** — Özel çizimli koyu/modern tema bileşenleri ve gömülebilir `UserControl` mimarisi
- **Microsoft SQL Server (T-SQL)** — 3NF tablolar, kısıtlamalar, Stored Procedure, Trigger ve Covering Index yapıları
- **ADO.NET (`Microsoft.Data.SqlClient`)** — Parametreli komutlar ve atomik Transaction yönetimi
- **xUnit** — Birim ve veritabanı bütünleştirme testleri
