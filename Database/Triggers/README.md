# T-SQL Trigger (Tetikleyici) Yapıları

Bu klasördeki [01_MakupazarTriggerlari.sql](01_MakupazarTriggerlari.sql) dosyası, veri bütünlüğünü ve otomatik olay yönetimini veritabanı katmanında sağlayan iki adet **AFTER** tetikleyici içerir:

1. **`trg_SiparisTamamlandi_IlanSatildiYap` (`dbo.Siparisler` — `AFTER UPDATE`):**
   - `UPDATE(Durum)` ve `inserted` / `deleted` sanal tablolarını karşılaştırarak yalnızca durumu yeni `'Tamamlandi'` olan siparişleri yakalar.
   - Satış ilanını `'Satildi'`, karşılanan ihtiyaç ilanını `'Pasif'` durumuna geçirir ve alıcı ile satıcıya sistem bildirimi oluşturur.
2. **`trg_IlanEklendi_OtomatikEslesmeBildirimi` (`dbo.Ilanlar` — `AFTER INSERT`):**
   - `inserted` tablosundaki yeni aktif ilanı mevcut aktif karşı tür ilanlarla (`SATIS` ↔ `IHTIYAC`) kategori ve fiyat/bütçe kriterine göre eşleştirerek kullanıcılara otomatik bildirim üretir.
