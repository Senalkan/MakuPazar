# MaküPazar Veritabanı ER Diyagramı

Aşağıdaki Mermaid ER diyagramı, **MaküPazarDB** ilişkisel veritabanı şemasını (10 tablo, Primary Key, Foreign Key ve bire-çok / bire-bir ilişkileri) göstermektedir.

```mermaid
erDiagram
    KULLANICILAR ||--o{ ILANLAR : "yayinlar"
    KATEGORILER ||--o{ ILANLAR : "siniflandirir"
    ILANLAR ||--o{ ILAN_FOTOGRAFLARI : "icermektedir"
    ILANLAR ||--o{ TEKLIFLER : "alir"
    KULLANICILAR ||--o{ TEKLIFLER : "gonderir"
    ILANLAR ||--o{ SIPARISLER : "konu_olur"
    KULLANICILAR ||--o{ SIPARISLER : "alici_satici_olur"
    KULLANICILAR ||--o{ MESAJLAR : "gonderir_alir"
    ILANLAR ||--o{ MESAJLAR : "ilgili_ilan"
    KULLANICILAR ||--o{ FAVORILER : "kaydeder"
    ILANLAR ||--o{ FAVORILER : "favorilenir"
    SIPARISLER ||--o{ DEGERLENDIRMELER : "degerlendirilir"
    KULLANICILAR ||--o{ DEGERLENDIRMELER : "puanlar"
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
