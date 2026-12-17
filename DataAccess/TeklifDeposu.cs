using System.Data;
using MakuPazar.Core.Models;
using Microsoft.Data.SqlClient;

namespace MakuPazar.Core.DataAccess;

/// <summary>
/// <c>dbo.Teklifler</c> tablosu ve akıllı ilan eşleştirme sorguları için ADO.NET veri erişim sınıfı.
/// Teklif gönderme, karşılıklı pazarlık (karşı teklif), kabul/red ve ihtiyaç-satış eşleşmelerini yönetir.
/// </summary>
public sealed class TeklifDeposu
{
    private readonly VeritabaniBaglantisi _veritabani;

    public TeklifDeposu(VeritabaniBaglantisi veritabani)
    {
        _veritabani = veritabani;
    }

    // İlan için satın alma talebi / fiyat teklifini sp_TeklifGonder ile kaydedip oluşan TeklifId'yi döndürür
    public async Task<int> GonderAsync(TeklifGonderIstegi istek, CancellationToken iptal = default)
    {
        return await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_TeklifGonder", islem);

            komut.Parameters.Add("@IlanId", SqlDbType.Int).Value = istek.IlanId;
            komut.Parameters.Add("@TeklifVerenId", SqlDbType.Int).Value = istek.TeklifVerenId;
            komut.Parameters.Add("@SunulanIlanId", SqlDbType.Int).Value = (object?)istek.SunulanIlanId ?? DBNull.Value;
            komut.Parameters.Add("@TeklifTutari", SqlDbType.Decimal).Value = istek.TeklifTutari;
            komut.Parameters.Add("@Aciklama", SqlDbType.NVarChar, 500).Value = (object?)istek.Aciklama ?? DBNull.Value;
            komut.Parameters.Add("@TeslimNoktasi", SqlDbType.NVarChar, 150).Value = (object?)istek.TeslimNoktasi ?? DBNull.Value;

            var cikti = new SqlParameter("@YeniTeklifId", SqlDbType.Int) { Direction = ParameterDirection.Output };
            komut.Parameters.Add(cikti);

            await komut.ExecuteNonQueryAsync(iptal);
            return Convert.ToInt32(cikti.Value);
        }, iptal);
    }

    // Kullanıcının aldığı ve gönderdiği tüm teklifleri sp_KullaniciTeklifleriniGetir ile listeler
    public async Task<IReadOnlyList<Teklif>> KullaniciTeklifleriniGetirAsync(int kullaniciId, CancellationToken iptal = default)
    {
        var liste = new List<Teklif>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_KullaniciTeklifleriniGetir");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(new Teklif
            {
                TeklifId = r.GetInt32(r.GetOrdinal("TeklifId")),
                IlanId = r.GetInt32(r.GetOrdinal("IlanId")),
                IlanBaslik = r.GetString(r.GetOrdinal("IlanBaslik")),
                IlanSahibiId = r.GetInt32(r.GetOrdinal("IlanSahibiId")),
                IlanSahibiAdSoyad = r.GetString(r.GetOrdinal("IlanSahibiAdSoyad")),
                TeklifVerenId = r.GetInt32(r.GetOrdinal("TeklifVerenId")),
                TeklifVerenAdSoyad = r.GetString(r.GetOrdinal("TeklifVerenAdSoyad")),
                TeklifVerenOgrenciNo = r.IsDBNull(r.GetOrdinal("TeklifVerenOgrenciNo")) ? null : r.GetString(r.GetOrdinal("TeklifVerenOgrenciNo")),
                SunulanIlanId = r.IsDBNull(r.GetOrdinal("SunulanIlanId")) ? null : r.GetInt32(r.GetOrdinal("SunulanIlanId")),
                SunulanIlanBaslik = r.IsDBNull(r.GetOrdinal("SunulanIlanBaslik")) ? null : r.GetString(r.GetOrdinal("SunulanIlanBaslik")),
                TeklifTutari = r.GetDecimal(r.GetOrdinal("TeklifTutari")),
                Aciklama = r.IsDBNull(r.GetOrdinal("Aciklama")) ? null : r.GetString(r.GetOrdinal("Aciklama")),
                Durum = r.GetString(r.GetOrdinal("Durum")),
                OlusturmaTarihi = r.GetDateTime(r.GetOrdinal("OlusturmaTarihi")),
                YanitTarihi = r.IsDBNull(r.GetOrdinal("YanitTarihi")) ? null : r.GetDateTime(r.GetOrdinal("YanitTarihi")),
                SonTeklifVerenId = r.IsDBNull(r.GetOrdinal("SonTeklifVerenId")) ? null : r.GetInt32(r.GetOrdinal("SonTeklifVerenId")),
                SonTeklifVerenAdSoyad = r.IsDBNull(r.GetOrdinal("SonTeklifVerenAdSoyad")) ? null : r.GetString(r.GetOrdinal("SonTeklifVerenAdSoyad")),
                TeslimNoktasi = r.IsDBNull(r.GetOrdinal("TeslimNoktasi")) ? null : r.GetString(r.GetOrdinal("TeslimNoktasi")),
                KarsiTeklifSayisi = r.GetInt32(r.GetOrdinal("KarsiTeklifSayisi")),
                OlusturulanSiparisId = r.IsDBNull(r.GetOrdinal("OlusturulanSiparisId")) ? null : r.GetInt32(r.GetOrdinal("OlusturulanSiparisId"))
            });
        }
        return liste;
    }

    // Teklifi kabul/red olarak yanıtlar; kabul edilirse SP içinde sipariş oluşur ve @SonucMesaji Output ile döner
    public async Task<string> YanitlaAsync(int teklifId, int islemYapanId, string yeniDurum, CancellationToken iptal = default)
    {
        return await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_TeklifYanitla", islem);

            komut.Parameters.Add("@TeklifId", SqlDbType.Int).Value = teklifId;
            komut.Parameters.Add("@IslemYapanId", SqlDbType.Int).Value = islemYapanId;
            komut.Parameters.Add("@YeniDurum", SqlDbType.NVarChar, 20).Value = yeniDurum;

            var mesaj = new SqlParameter("@SonucMesaji", SqlDbType.NVarChar, 300) { Direction = ParameterDirection.Output };
            komut.Parameters.Add(mesaj);

            await komut.ExecuteNonQueryAsync(iptal);
            return mesaj.Value is string s && s.Length > 0 ? s : "Teklif yanıtlandı.";
        }, iptal);
    }

    // Pazarlık sürecinde yeni fiyatla karşı teklif gönderir ve sırayı karşı tarafa geçirir
    public async Task<string> KarsiTeklifAsync(
        int teklifId,
        int islemYapanId,
        decimal yeniTutar,
        string? aciklama,
        CancellationToken iptal = default)
    {
        return await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_TeklifKarsiTeklif", islem);

            komut.Parameters.Add("@TeklifId", SqlDbType.Int).Value = teklifId;
            komut.Parameters.Add("@IslemYapanId", SqlDbType.Int).Value = islemYapanId;
            komut.Parameters.Add("@YeniTutar", SqlDbType.Decimal).Value = yeniTutar;
            komut.Parameters.Add("@Aciklama", SqlDbType.NVarChar, 500).Value = (object?)aciklama ?? DBNull.Value;

            var mesaj = new SqlParameter("@SonucMesaji", SqlDbType.NVarChar, 300) { Direction = ParameterDirection.Output };
            komut.Parameters.Add(mesaj);

            await komut.ExecuteNonQueryAsync(iptal);
            return mesaj.Value is string s && s.Length > 0 ? s : "Karşı teklif gönderildi.";
        }, iptal);
    }

    // Satış ilanlarıyla bütçesi ve kategorisi uyuşan ihtiyaç ilanlarını sp_IlanEslesmeleriniBul ile getirir
    public async Task<IReadOnlyList<IlanEslesme>> EslesmeleriBulAsync(int? kullaniciId = null, CancellationToken iptal = default)
    {
        var liste = new List<IlanEslesme>();
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_IlanEslesmeleriniBul");
        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = (object?)kullaniciId ?? DBNull.Value;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            liste.Add(new IlanEslesme
            {
                IhtiyacIlanId = r.GetInt32(r.GetOrdinal("IhtiyacIlanId")),
                IhtiyacBaslik = r.GetString(r.GetOrdinal("IhtiyacBaslik")),
                MaksimumButce = r.GetDecimal(r.GetOrdinal("MaksimumButce")),
                ArayanKullaniciId = r.GetInt32(r.GetOrdinal("ArayanKullaniciId")),
                ArayanAdSoyad = r.GetString(r.GetOrdinal("ArayanAdSoyad")),
                SatisIlanId = r.GetInt32(r.GetOrdinal("SatisIlanId")),
                SatisBaslik = r.GetString(r.GetOrdinal("SatisBaslik")),
                SatisFiyat = r.GetDecimal(r.GetOrdinal("SatisFiyat")),
                SaticiKullaniciId = r.GetInt32(r.GetOrdinal("SaticiKullaniciId")),
                SaticiAdSoyad = r.GetString(r.GetOrdinal("SaticiAdSoyad")),
                KategoriAdi = r.GetString(r.GetOrdinal("KategoriAdi"))
            });
        }
        return liste;
    }
}
