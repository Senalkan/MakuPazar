# Performans İndeksleri

Bu klasördeki [01_PerformansIndeksleri.sql](01_PerformansIndeksleri.sql) dosyası, ilan arama, kullanıcı profil listeleme, satıcı liderlik tablosu, mesajlaşma ve bildirim sorgularını hızlandıran **Nonclustered Index** tanımlarını içerir.

- **Bileşik İndeksler (Composite Index):** `WHERE` ve `ORDER BY` koşullarında birlikte geçen sütunları (`IlanDurumu, IlanTuru, KategoriId, Fiyat` gibi) tek ağaç yapısında indeksler.
- **Kapsayıcı İndeksler (`INCLUDE`):** Sorgunun seçtiği ek sütunları indeksin yaprak düzeyine ekleyerek `Key Lookup` (ana tabloya ek okuma) maliyetini ortadan kaldırır.
