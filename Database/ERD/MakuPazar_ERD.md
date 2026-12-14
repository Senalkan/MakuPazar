# MaküPazar Veritabanı Varlık-İlişki Diyagramı (ERD)

**MakuPazarDB** ilişkisel veritabanı, **3. Normal Form (3NF)** ilkelerine göre tasarlanmış **10 tablodan** oluşur. Her tabloda **Birincil Anahtar (PK)** ile varlık bütünlüğü, **Yabancı Anahtar (FK)** ile referans bütünlüğü ve **UNIQUE / CHECK** kısıtlamalarıyla alan bütünlüğü güvence altına alınmıştır.

## İlişkisel Şema Diyagramı (Mermaid ER)

```mermaid
erDiagram
    KULLANICILAR ||--o{ ILANLAR : "yayinlar"
    KATEGORILER ||--o{ ILANLAR : "siniflandirir"
    ILANLAR ||--o{ ILAN_FOTOGRAFLARI : "sahiptir"
    ILANLAR ||--o{ TEKLIFLER : "alir"
    KULLANICILAR ||--o{ TEKLIFLER : "gonderir"
    ILANLAR ||--o{ SIPARISLER : "konu_olur"
    KULLANICILAR ||--o{ SIPARISLER : "alici_veya_satici"
    KULLANICILAR ||--o{ MESAJLAR : "gonderir_alir"
    ILANLAR ||--o{ MESAJLAR : "baglantili_ilan"
    KULLANICILAR ||--o{ FAVORILER : "ekler"
    ILANLAR ||--o{ FAVORILER : "favorilenir"
    SIPARISLER ||--o{ DEGERLENDIRMELER : "puanlanir"
    KULLANICILAR ||--o{ DEGERLENDIRMELER : "yazar_veya_alir"
    KULLANICILAR ||--o{ BILDIRIMLER : "alir"

    KULLANICILAR {
        int KullaniciId PK
        nvarchar OgrenciNo UK
        nvarchar DisSistemId
        nvarchar AdSoyad
        nvarchar Eposta UK
        nvarchar SifreHash
        nvarchar Universite
        nvarchar Bolum
        nvarchar Rol
        nvarchar ProfilFotoYolu
        bit AktifMi
        datetime2 KayitTarihi
    }

    KATEGORILER {
        int KategoriId PK
        nvarchar KategoriAdi UK
        nvarchar Aciklama
        nvarchar IkonKodu
        bit AktifMi
        datetime2 OlusturmaTarihi
    }

    ILANLAR {
        int IlanId PK
        int KullaniciId FK
        int KategoriId FK
        nvarchar IlanTuru
        nvarchar Baslik
        nvarchar Aciklama
        decimal Fiyat
        decimal MaksimumButce
        nvarchar UrunDurumu
        nvarchar IlanDurumu
        int GoruntulenmeSayisi
        datetime2 OlusturmaTarihi
        datetime2 GuncellemeTarihi
    }

    ILAN_FOTOGRAFLARI {
        int FotoId PK
        int IlanId FK
        nvarchar DosyaYolu
        bit KapakMi
        datetime2 YuklenmeTarihi
    }

    TEKLIFLER {
        int TeklifId PK
        int IlanId FK
        int TeklifVerenId FK
        int SunulanIlanId FK
        decimal TeklifTutari
        nvarchar Aciklama
        nvarchar Durum
        datetime2 OlusturmaTarihi
        datetime2 YanitTarihi
        int SonTeklifVerenId
        nvarchar TeslimNoktasi
        int KarsiTeklifSayisi
        int OlusturulanSiparisId
    }

    SIPARISLER {
        int SiparisId PK
        int IlanId FK
        int AliciId FK
        int SaticiId FK
        decimal AnlasilanTutar
        nvarchar TeslimNoktasi
        nvarchar Durum
        datetime2 OlusturmaTarihi
        datetime2 TamamlanmaTarihi
        bit AliciOnayladiMi
        bit SaticiOnayladiMi
        datetime2 AliciOnayTarihi
        datetime2 SaticiOnayTarihi
        bit OtomatikOnaylandiMi
    }

    MESAJLAR {
        int MesajId PK
        int GonderenId FK
        int AliciId FK
        int IlanId FK
        nvarchar Icerik
        bit OkunduMu
        datetime2 GonderimTarihi
    }

    FAVORILER {
        int FavoriId PK
        int KullaniciId FK
        int IlanId FK
        datetime2 EklenmeTarihi
    }

    DEGERLENDIRMELER {
        int DegerlendirmeId PK
        int SiparisId FK
        int DegerlendirenId FK
        int DegerlendirilenId FK
        tinyint Puan
        nvarchar Yorum
        datetime2 OlusturmaTarihi
    }

    BILDIRIMLER {
        int BildirimId PK
        int KullaniciId FK
        nvarchar Baslik
        nvarchar Mesaj
        nvarchar BildirimTuru
        bit OkunduMu
        datetime2 OlusturmaTarihi
    }
```

## Akademik Tasarım ve Bütünlük Notları

### 1. Normalizasyon (3NF) ve Tablo Görevleri
- **`Kullanicilar`:** Öğrenci ve yönetici hesaplarını tekilleştirir (`UQ_Kullanicilar_Eposta` ve `NULL` değerleri hariç tutan filtrelenmiş `UQ_Kullanicilar_OgrenciNo` indeksi).
- **`Kategoriler`:** İlan türünden bağımsız ürün sınıflandırmasını ayrı tabloda tutarak tekrarlı kategori adını (2NF/3NF ihlali) önler.
- **`Ilanlar` ve `IlanFotograflari`:** Tekil ilan bilgileri ile çoklu görsel dosyaları **1:N** ilişkiyle ayrılmıştır. `FK_IlanFotograflari_Ilanlar` üzerinde `ON DELETE CASCADE` tanımlı olduğu için ilanın silinmesi bağlı görselleri otomatik temizler.
- **`Favoriler`:** `Kullanicilar` ile `Ilanlar` arasındaki **N:M (Çoka-Çok)** ilişkiyi çözen köprü (junction) tablodur; `UQ_Favoriler_Kullanici_Ilan` kısıtlamasıyla aynı ilanın iki kez favorilenmesini engeller.

### 2. İş Kurallarını Koruyan `CHECK` Kısıtlamaları
- **`CK_Ilanlar_FiyatButceTutarliligi`:** `IlanTuru = 'SATIS'` iken `Fiyat > 0` ve `MaksimumButce IS NULL`; `IlanTuru = 'IHTIYAC'` iken `MaksimumButce > 0` ve `Fiyat IS NULL` olmasını veritabanı düzeyinde zorunlu kılar.
- **`CK_Siparisler_Taraflar` ve `CK_Mesajlar_Taraflar`:** Öğrencinin kendi ilanına sipariş vermesini (`AliciId <> SaticiId`) ve kendine mesaj göndermesini (`GonderenId <> AliciId`) engeller.
- **`CK_Degerlendirmeler_Puan` ve `UQ_Degerlendirmeler_Siparis_Kullanici`:** Puanların yalnızca 1–5 aralığında olmasını ve her sipariş için tek değerlendirme yapılmasını garantiler.

### 3. Karşı Teklif ve Karşılıklı Sipariş Onayı Alanları
- **`Teklifler`:** `SonTeklifVerenId` ve `KarsiTeklifSayisi` alanları sayesinde teklif pazarlığında sıranın kimde olduğu takip edilir; teklif kabul edildiğinde oluşan sipariş kimliği `OlusturulanSiparisId` alanına yazılır.
- **`Siparisler`:** Kampüs içi elden teslim güvenliği için `AliciOnayladiMi` ve `SaticiOnayladiMi` bayrakları ile `AliciOnayTarihi` / `SaticiOnayTarihi` zaman damgalarını tutar. Alıcı onayladıktan sonra satıcı 15 gün içinde yanıt vermezse `sp_KullaniciSiparisleriniGetir` siparişi otomatik onaylayıp `OtomatikOnaylandiMi = 1` olarak işaretler.
