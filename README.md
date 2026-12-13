# MaküPazar — Kampüs İkinci El Alışveriş ve İhtiyaç Platformu

**MaküPazar**, Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ) öğrencilerinin kampüs içinde
elden teslim mantığıyla ikinci el ürün alıp satabildiği ve ihtiyaç ilanı yayınlayabildiği
bir masaüstü uygulamasıdır. Proje; SQL Server, T-SQL stored procedure'ler ve katmanlı
bir .NET mimarisi üzerine kurulmuştur.

Uygulama tamamlanmış bir ürün olarak çalışır: ana sayfada arama ve rastgele ilan akışı,
mesajlaşma ve sipariş yönetimi, salt okunur öğrenci profili, favoriler, bildirimler,
satıcı sıralaması ve yönetici paneli aynı kabuk içinde yer alır.

## Öne Çıkan Özellikler

- **Ana Sayfa:** Ürün, ders kitabı veya anahtar kelimeyle arama; kategori, ilan türü,
  ürün durumu, fiyat aralığı ve sıralama filtreleri. İlanlar her açılışta rastgele sıralanır.
- **Boş Durum:** Hiç ilan yokken ana sayfada "Şu an ilan yok" mesajı gösterilir.
- **İlan Yönetimi:** Satılık ve ihtiyaç ilanı oluşturma, düzenleme, fotoğraf ekleme,
  ilan detayı, favorileme ve satıcıya mesaj gönderme. Satış ilanlarında fiyat,
  ihtiyaç ilanlarında maksimum bütçe belirtilir.
- **Mesajlar:** Sohbet geçmişi ve okunmamış mesaj sayacı.
- **Teklifler:** Satın alma talebi gönderildiğinde ilan fiyatı üzerinden
  teklif oluşur; satıcı teklifi kabul edebilir, reddedebilir veya farklı bir fiyatla
  karşı teklif verebilir. Sıra her zaman karşı taraftadır ve kabul edilen teklif
  anlaşılan tutar üzerinden siparişe dönüşür (ihtiyaç ilanlarında da sipariş oluşur).
  Teklif ve açıklaması aynı zamanda **Teklifler** listesinde ve **Mesajlar** kutusunda
  `[Teklif: 300,00 TL] açıklama` biçiminde görünür; taraflar oradan da yazışabilir.
- **Siparişlerim:** Yalnızca kendi alım-satım işlemleriniz listelenir. Alıcı ve satıcı karşılıklı onayı olmadan satış onaylanmaz;
  satıcı 15 gün içinde onaylamazsa sistem otomatik onaylar ve satıcıya bilgi verir.
  Teslimden sonra alıcı satıcıyı 1–5 yıldızla puanlayabilir. Sipariş tamamlandığında
  satış ilanı "Satıldı", karşılanan ihtiyaç ilanı "Pasif" olur ve aktif listeden kalkar.
- **Profilim:** Okul kaydından gelen ad soyad, öğrenci numarası, üniversite ve bölüm
  bilgileri **salt okunurdur**; yalnızca profil fotoğrafı değiştirilebilir.
  Aktif ilanlar ve geçmiş ilanlar ayrı sekmelerde listelenir.
- **Favoriler ve Bildirimler:** Favori ilanlar ve okunmamış bildirim merkezi.
- **Satıcı Sıralaması:** Tamamlanan siparişlere göre en çok satış yapan öğrenciler.
- **Yönetim Paneli:** Yalnızca yönetici rolündeki kullanıcılara görünür; uygunsuz ilan
  kaldırma, kategori ekleme ve özet istatistikler.
- **Koyu Tema & Animasyon:** Tüm ekranlar koyu tema paleti, yuvarlatılmış kartlar,
  yumuşak geçişler ve toast bildirimleriyle çalışır.
- **Gömülebilir Yapı:** `MakuPazarAnaKontrol` bir `UserControl` olduğu için okulun mevcut
  masaüstü uygulamasına doğrudan eklenebilir.

> **Not:** Okul Bilgi Sistemi (OBS) veritabanı bu proje kapsamında bağlı değildir.
> Bu nedenle giriş ekranındaki **"Demo Öğrenci Kaydı"** sekmesi yalnızca sunum/test
> amacıyla öğrenci profili oluşturur. Normal giriş **öğrenci numarası + şifre** ile yapılır.

## Mimari

```
MakuPazar.sln
├─ Core/        (MakuPazar.Core)      → Models, DataAccess, Services (UI bağımsız)
├─ Forms/       (MakuPazar.WinForms)  → WinForms arayüzü + gömülebilir UserControl
├─ Tests/       (MakuPazar.Tests)     → xUnit birim ve veritabanı testleri
└─ Database/                          → T-SQL betikleri, stored procedure'ler, ERD
```

- `Core/Models`: `Kullanici`, `Ilan`, `Teklif`, `Siparis`, `Mesaj`, `Favori`, `Bildirim` vb.
- `Core/DataAccess`: Stored procedure tabanlı ADO.NET depoları ve bağlantı yönetimi.
- `Core/Services`: Kimlik/oturum, ilan/pazar, teklif/eşleşme, mesaj/sipariş ve raporlama
  iş kuralları. `MakuPazarServisleri` tüm servisleri tek pakette toplar.
- `Forms/Controls`: Ana kabuk (`MakuPazarAnaKontrol`) ve ekranlar (`AnaSayfaKontrolu`,
  `MesajSiparisKontrolu`, `ProfilKontrolu`, `FavoriBildirimKontrolu`, ...).
- `Forms/UI`: Koyu tema paleti, yuvarlatılmış kartlar, özel butonlar, tablo/sekme stilleri,
  animasyon yardımcıları ve toast bildirimleri.

## Kurulum

### 1. Veritabanı

SQL Server üzerinde betikleri **sırayla** çalıştırın:

```
Database/Scripts/01_VeritabaniOlustur.sql
Database/Scripts/02_BaslangicVerileri.sql
Database/StoredProcedures/01_KullaniciVeKategoriSP.sql
Database/StoredProcedures/02_IlanVeFotografSP.sql
Database/StoredProcedures/03_TeklifVeEslesmeSP.sql
Database/StoredProcedures/04_SiparisMesajVeSosyalSP.sql
Database/StoredProcedures/05_RaporVeYonetimSP.sql
Database/Triggers/01_MakupazarTriggerlari.sql
Database/Indexes/01_PerformansIndeksleri.sql
```

Mevcut bir veritabanını güncellerken, stored procedure'leri yeniden çalıştırmadan
önce şu geçiş betiklerini sırayla uygulayın:

```
Database/Scripts/04_SiparisOnayVePuanlama.sql
Database/Scripts/05_TeklifKarsiTeklif.sql
```

SSMS kullanıyorsanız dosyaları doğrudan açıp çalıştırabilirsiniz. `sqlcmd` ile
çalıştırırken Türkçe karakterlerin bozulmaması için UTF-8 bayrağını kullanın:

```powershell
sqlcmd -S localhost -E -C -d MakuPazarDB -f 65001 -i "Database\Scripts\02_BaslangicVerileri.sql"
```

`Database/Scripts/03_VTYS_ZorunluSorgular.sql` ders kapsamındaki örnek VTYS
sorgularını (JOIN, GROUP BY, alt sorgu, view/procedure kullanımı) içerir.

### 2. Bağlantı Ayarı

`appsettings.json` içindeki bağlantı cümlesini kendi SQL Server kurulumunuza göre
düzenleyin. Varsayılan ayar:

```json
{
  "Veritabani": {
    "BaglantiCumlesi": "Server=localhost;Database=MakuPazarDB;Integrated Security=True;TrustServerCertificate=True;"
  }
}
```

### 3. Visual Studio ile Açma

1. `C:\Users\<kullanıcı>\.gemini\antigravity\scratch\MakuPazar` klasörünü açın.
2. **`MakuPazar.sln`** dosyasına çift tıklayın (klasörü değil, çözüm dosyasını açın).
3. Çözüm Gezgini'nde **MakuPazar.WinForms** projesine sağ tıklayıp
   **"Başlangıç Projesi Olarak Ayarla"** seçin.
4. Üstteki **Başlat (F5)** düğmesiyle uygulamayı çalıştırın.

Çözüm .NET 10 hedefler. Visual Studio'nun **.NET 10 SDK** ile birlikte kurulu olması
gerekir (Visual Studio Installer → Değiştir → ".NET 10 SDK" bileşeni). SDK eksikse
`dotnet --list-sdks` komutu boş döner.

### 4. Komut Satırı ile Çalıştırma

```powershell
dotnet build MakuPazar.sln
dotnet test Tests\MakuPazar.Tests.csproj
dotnet run --project Forms\MakuPazar.WinForms.csproj
```

## Kullanım Akışı

1. Giriş ekranında **öğrenci numarası** ve şifre ile oturum açın.
2. İlk kullanımda demo öğrenci oluşturmak için **Demo Öğrenci Kaydı** sekmesini kullanın.
3. Ana sayfadaki arama kutusu ve filtrelerle ilanları bulun.
4. **＋ İlan Ver** ile satılık veya ihtiyaç ilanı oluşturun.
5. İlan detayından favoriye ekleyin, satıcıya mesaj gönderin veya teklif iletin.
6. **Mesajlar** ve **Siparişlerim** ekranlarından görüşmeleri ve teslim sürecini yönetin.
7. **Profilim** ekranında aktif ve geçmiş ilanlarınızı görüntüleyin; profil fotoğrafınızı güncelleyin.

## Testler

`Tests/TemelTestleri.cs` içinde şifre hashleme, yapılandırma yükleme ve veritabanı
bağlantısı gibi temel akışları doğrulayan xUnit testleri bulunur:

```powershell
dotnet test Tests\MakuPazar.Tests.csproj
```

## Teknolojiler

- .NET 10 / C# 13
- Windows Forms (koyu tema, özel çizimli kontroller, animasyonlar)
- SQL Server + T-SQL Stored Procedure, Trigger ve Index
- ADO.NET (`Microsoft.Data.SqlClient`)
- xUnit
