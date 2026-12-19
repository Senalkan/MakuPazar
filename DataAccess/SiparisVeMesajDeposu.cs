using System.Data;
using MakuPazar.Core.Models;
using Microsoft.Data.SqlClient;

namespace MakuPazar.Core.DataAccess;

/// <summary>
/// Sipariş, mesajlaşma, favori, değerlendirme ve bildirim tabloları için ADO.NET veri erişim sınıfı.
/// Karşılıklı sipariş onayı, mesaj okundu takibi ve kullanıcı puanlama Stored Procedure'lerini çalıştırır.
/// </summary>
public sealed class SiparisVeMesajDeposu
{
    private readonly VeritabaniBaglantisi _veritabani;

    public SiparisVeMesajDeposu(VeritabaniBaglantisi veritabani)
    {
        _veritabani = veritabani;
    }

    // Yeni elden teslim siparişini sp_SiparisOlustur prosedürüyle oluşturur ve SiparisId döndürür
    public async Task<int> SiparisOlusturAsync(int ilanId, int aliciId, string teslimNoktasi, decimal? anlasilanTutar = null, CancellationToken iptal = default)
    {
        return await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_SiparisOlustur", islem);

            komut.Parameters.Add("@IlanId", SqlDbType.Int).Value = ilanId;
            komut.Parameters.Add("@AliciId", SqlDbType.Int).Value = aliciId;
            komut.Parameters.Add("@TeslimNoktasi", SqlDbType.NVarChar, 150).Value = teslimNoktasi;
            komut.Parameters.Add("@AnlasilanTutar", SqlDbType.Decimal).Value = (object?)anlasilanTutar ?? DBNull.Value;

            var cikti = new SqlParameter("@YeniSiparisId", SqlDbType.Int) { Direction = ParameterDirection.Output };
            komut.Parameters.Add(cikti);

            await komut.ExecuteNonQueryAsync(iptal);
            return Convert.ToInt32(cikti.Value);
        }, iptal);
    }

    // Siparişi Tamamlandi veya IptalEdildi yapar (Tamamlandi olunca SQL Trigger ilanı otomatik 'Satildi' yapar)
    public async Task SiparisDurumGuncelleAsync(int siparisId, int islemYapanId, string yeniDurum, CancellationToken iptal = default)
    {
        await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_SiparisDurumGuncelle", islem);

            komut.Parameters.Add("@SiparisId", SqlDbType.Int).Value = siparisId;
            komut.Parameters.Add("@IslemYapanId", SqlDbType.Int).Value = islemYapanId;
            komut.Parameters.Add("@YeniDurum", SqlDbType.NVarChar, 20).Value = yeniDurum;

            await komut.ExecuteNonQueryAsync(iptal);
            return true;
        }, iptal);
    }

    // Alıcı veya satıcının karşılıklı sipariş onayını sp_SiparisOnayla ile kaydedip sonuç mesajını döndürür
    public async Task<string> SiparisOnaylaAsync(int siparisId, int kullaniciId, CancellationToken iptal = default)
    {
        return await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_SiparisOnayla", islem);

            komut.Parameters.Add("@SiparisId", SqlDbType.Int).Value = siparisId;
            komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;
            var sonuc = new SqlParameter("@Sonuc", SqlDbType.NVarChar, 300) { Direction = ParameterDirection.Output };
            komut.Parameters.Add(sonuc);

            await komut.ExecuteNonQueryAsync(iptal);
            return sonuc.Value as string ?? string.Empty;
        }, iptal);
    }

    // Kullanıcının alıcı veya satıcı olduğu tüm siparişleri sp_KullaniciSiparisleriniGetir ile çeker
    public async Task<IReadOnlyList<Siparis>> KullaniciSiparisleriniGetirAsync(int kullaniciId, CancellationToken iptal = default)
    {
        var liste = new List<Siparis>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_KullaniciSiparisleriniGetir");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(new Siparis
            {
                SiparisId = r.GetInt32(r.GetOrdinal("SiparisId")),
                IlanId = r.GetInt32(r.GetOrdinal("IlanId")),
                IlanBaslik = r.GetString(r.GetOrdinal("IlanBaslik")),
                AliciId = r.GetInt32(r.GetOrdinal("AliciId")),
                AliciAdSoyad = r.GetString(r.GetOrdinal("AliciAdSoyad")),
                SaticiId = r.GetInt32(r.GetOrdinal("SaticiId")),
                SaticiAdSoyad = r.GetString(r.GetOrdinal("SaticiAdSoyad")),
                AnlasilanTutar = r.GetDecimal(r.GetOrdinal("AnlasilanTutar")),
                TeslimNoktasi = r.GetString(r.GetOrdinal("TeslimNoktasi")),
                Durum = r.GetString(r.GetOrdinal("Durum")),
                OlusturmaTarihi = r.GetDateTime(r.GetOrdinal("OlusturmaTarihi")),
                TamamlanmaTarihi = r.IsDBNull(r.GetOrdinal("TamamlanmaTarihi")) ? null : r.GetDateTime(r.GetOrdinal("TamamlanmaTarihi")),
                DegerlendirildiMi = r.GetBoolean(r.GetOrdinal("DegerlendirildiMi")),
                AliciOnayladiMi = r.GetBoolean(r.GetOrdinal("AliciOnayladiMi")),
                SaticiOnayladiMi = r.GetBoolean(r.GetOrdinal("SaticiOnayladiMi")),
                OtomatikOnaylandiMi = r.GetBoolean(r.GetOrdinal("OtomatikOnaylandiMi")),
                AliciOnayTarihi = r.IsDBNull(r.GetOrdinal("AliciOnayTarihi")) ? null : r.GetDateTime(r.GetOrdinal("AliciOnayTarihi")),
                SaticiOnayTarihi = r.IsDBNull(r.GetOrdinal("SaticiOnayTarihi")) ? null : r.GetDateTime(r.GetOrdinal("SaticiOnayTarihi")),
                OnaySonTarihi = r.IsDBNull(r.GetOrdinal("OnaySonTarihi")) ? null : r.GetDateTime(r.GetOrdinal("OnaySonTarihi"))
            });
        }
        return liste;
    }

    // İki öğrenci arasındaki mesajı sp_MesajGonder prosedürüyle dbo.Mesajlar tablosuna ekler
    public async Task<int> MesajGonderAsync(int gonderenId, int aliciId, int? ilanId, string icerik, CancellationToken iptal = default)
    {
        return await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_MesajGonder", islem);

            komut.Parameters.Add("@GonderenId", SqlDbType.Int).Value = gonderenId;
            komut.Parameters.Add("@AliciId", SqlDbType.Int).Value = aliciId;
            komut.Parameters.Add("@IlanId", SqlDbType.Int).Value = (object?)ilanId ?? DBNull.Value;
            komut.Parameters.Add("@Icerik", SqlDbType.NVarChar, 1000).Value = icerik;

            var cikti = new SqlParameter("@YeniMesajId", SqlDbType.Int) { Direction = ParameterDirection.Output };
            komut.Parameters.Add(cikti);

            await komut.ExecuteNonQueryAsync(iptal);
            return Convert.ToInt32(cikti.Value);
        }, iptal);
    }

    // Sol sohbet listesindeki konuştuğumuz kişileri ve okunmamış mesaj sayılarını getirir
    public async Task<IReadOnlyList<SohbetKisisi>> SohbetKisileriniGetirAsync(int kullaniciId, CancellationToken iptal = default)
    {
        var liste = new List<SohbetKisisi>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_SohbetKisileriniGetir");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(new SohbetKisisi
            {
                KarsiTarafId = r.GetInt32(r.GetOrdinal("KarsiTarafId")),
                KarsiTarafAdSoyad = r.GetString(r.GetOrdinal("KarsiTarafAdSoyad")),
                KarsiTarafBolum = r.GetString(r.GetOrdinal("KarsiTarafBolum")),
                KarsiTarafFotoYolu = IstegeBagliMetinOku(r, "KarsiTarafFotoYolu"),
                SonMesajTarihi = r.GetDateTime(r.GetOrdinal("SonMesajTarihi")),
                OkunmamisSayisi = r.GetInt32(r.GetOrdinal("OkunmamisSayisi")),
                SonMesajIcerik = r.IsDBNull(r.GetOrdinal("SonMesajIcerik")) ? string.Empty : r.GetString(r.GetOrdinal("SonMesajIcerik"))
            });
        }
        return liste;
    }

    // Seçilen kişiyle olan mesaj geçmişini getirir (ve okunmamış gelen mesajları SP içinde okundu işaretler)
    public async Task<IReadOnlyList<Mesaj>> MesajGecmisiniGetirAsync(int kullaniciId, int karsiTarafId, CancellationToken iptal = default)
    {
        var liste = new List<Mesaj>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_MesajGecmisiniGetir");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;
        komut.Parameters.Add("@KarsiTarafId", SqlDbType.Int).Value = karsiTarafId;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(new Mesaj
            {
                MesajId = r.GetInt32(r.GetOrdinal("MesajId")),
                GonderenId = r.GetInt32(r.GetOrdinal("GonderenId")),
                GonderenAdSoyad = r.GetString(r.GetOrdinal("GonderenAdSoyad")),
                GonderenFotoYolu = IstegeBagliMetinOku(r, "GonderenFotoYolu"),
                AliciId = r.GetInt32(r.GetOrdinal("AliciId")),
                AliciAdSoyad = r.GetString(r.GetOrdinal("AliciAdSoyad")),
                IlanId = r.IsDBNull(r.GetOrdinal("IlanId")) ? null : r.GetInt32(r.GetOrdinal("IlanId")),
                IlanBaslik = r.IsDBNull(r.GetOrdinal("IlanBaslik")) ? null : r.GetString(r.GetOrdinal("IlanBaslik")),
                Icerik = r.GetString(r.GetOrdinal("Icerik")),
                OkunduMu = r.GetBoolean(r.GetOrdinal("OkunduMu")),
                GonderimTarihi = r.GetDateTime(r.GetOrdinal("GonderimTarihi"))
            });
        }
        return liste;
    }

    // İlan favorideyse çıkarır, değilse ekler; son durumu @FavorideMi Output parametresiyle döndürür
    public async Task<bool> FavoriEkleCikarAsync(int kullaniciId, int ilanId, CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_FavoriEkleCikar");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;
        komut.Parameters.Add("@IlanId", SqlDbType.Int).Value = ilanId;
        var cikti = new SqlParameter("@FavorideMi", SqlDbType.Bit) { Direction = ParameterDirection.Output };
        komut.Parameters.Add(cikti);

        await komut.ExecuteNonQueryAsync(iptal);
        return Convert.ToBoolean(cikti.Value);
    }

    // Kullanıcının favorilediği aktif ilanları sp_FavorileriListele ile getirir
    public async Task<IReadOnlyList<Ilan>> FavorileriListeleAsync(int kullaniciId, CancellationToken iptal = default)
    {
        var liste = new List<Ilan>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_FavorileriListele");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(IlanDeposu.OkuyucudanIlanOlustur(r));
        }
        return liste;
    }

    // Tamamlanan sipariş sonrası satıcıya verilen 1-5 yıldız puanı ve yorumu sp_DegerlendirmeEkle ile kaydeder
    public async Task DegerlendirmeEkleAsync(int siparisId, int degerlendirenId, byte puan, string? yorum, CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_DegerlendirmeEkle");
        komut.Parameters.Add("@SiparisId", SqlDbType.Int).Value = siparisId;
        komut.Parameters.Add("@DegerlendirenId", SqlDbType.Int).Value = degerlendirenId;
        komut.Parameters.Add("@Puan", SqlDbType.TinyInt).Value = puan;
        komut.Parameters.Add("@Yorum", SqlDbType.NVarChar, 600).Value = (object?)yorum ?? DBNull.Value;

        await komut.ExecuteNonQueryAsync(iptal);
    }

    // Satıcının aldığı yıldız puanlarını ve yorumları sp_KullaniciDegerlendirmeleriniGetir ile okur
    public async Task<IReadOnlyList<Degerlendirme>> KullaniciDegerlendirmeleriniGetirAsync(int kullaniciId, CancellationToken iptal = default)
    {
        var liste = new List<Degerlendirme>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_KullaniciDegerlendirmeleriniGetir");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(new Degerlendirme
            {
                DegerlendirmeId = r.GetInt32(r.GetOrdinal("DegerlendirmeId")),
                SiparisId = r.GetInt32(r.GetOrdinal("SiparisId")),
                IlanId = IstegeBagliIntOku(r, "IlanId"),
                IlanBaslik = IstegeBagliMetinOku(r, "IlanBaslik") ?? string.Empty,
                DegerlendirenId = r.GetInt32(r.GetOrdinal("DegerlendirenId")),
                DegerlendirenAdSoyad = r.GetString(r.GetOrdinal("DegerlendirenAdSoyad")),
                DegerlendirenFotoYolu = IstegeBagliMetinOku(r, "DegerlendirenFotoYolu"),
                Puan = r.GetByte(r.GetOrdinal("Puan")),
                Yorum = r.IsDBNull(r.GetOrdinal("Yorum")) ? null : r.GetString(r.GetOrdinal("Yorum")),
                OlusturmaTarihi = r.GetDateTime(r.GetOrdinal("OlusturmaTarihi"))
            });
        }
        return liste;
    }

    // Kullanıcıya düşen sistem/eşleşme/sipariş bildirimlerini sp_BildirimleriGetir ile listeler
    public async Task<IReadOnlyList<Bildirim>> BildirimleriGetirAsync(int kullaniciId, CancellationToken iptal = default)
    {
        var liste = new List<Bildirim>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_BildirimleriGetir");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(new Bildirim
            {
                BildirimId = r.GetInt32(r.GetOrdinal("BildirimId")),
                KullaniciId = r.GetInt32(r.GetOrdinal("KullaniciId")),
                Baslik = r.GetString(r.GetOrdinal("Baslik")),
                Mesaj = r.GetString(r.GetOrdinal("Mesaj")),
                BildirimTuru = r.GetString(r.GetOrdinal("BildirimTuru")),
                OkunduMu = r.GetBoolean(r.GetOrdinal("OkunduMu")),
                OlusturmaTarihi = r.GetDateTime(r.GetOrdinal("OlusturmaTarihi"))
            });
        }
        return liste;
    }

    // Bildirimleri okundu olarak işaretler (sp_BildirimleriOkunduYap)
    public async Task BildirimleriOkunduYapAsync(int kullaniciId, int? bildirimId = null, CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_BildirimleriOkunduYap");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;
        komut.Parameters.Add("@BildirimId", SqlDbType.Int).Value = (object?)bildirimId ?? DBNull.Value;
        await komut.ExecuteNonQueryAsync(iptal);
    }

    private static int SutunSirasi(SqlDataReader r, string sutunAdi)
    {
        for (int i = 0; i < r.FieldCount; i++)
        {
            if (string.Equals(r.GetName(i), sutunAdi, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    private static string? IstegeBagliMetinOku(SqlDataReader r, string sutunAdi)
    {
        int idx = SutunSirasi(r, sutunAdi);
        return idx < 0 || r.IsDBNull(idx) ? null : r.GetString(idx);
    }

    private static int IstegeBagliIntOku(SqlDataReader r, string sutunAdi)
    {
        int idx = SutunSirasi(r, sutunAdi);
        return idx < 0 || r.IsDBNull(idx) ? 0 : r.GetInt32(idx);
    }
}
