using System.Data;
using MakuPazar.Core.Models;
using Microsoft.Data.SqlClient;

namespace MakuPazar.Core.DataAccess;

/// <summary>
/// <c>dbo.Kategoriler</c> tablosu için Stored Procedure tabanlı ADO.NET veri erişim sınıfı.
/// Aktif kategorilerin listelenmesi ve yönetici tarafından yeni kategori eklenmesi işlemlerini yürütür.
/// </summary>
public sealed class KategoriDeposu
{
    private readonly VeritabaniBaglantisi _veritabani;

    public KategoriDeposu(VeritabaniBaglantisi veritabani)
    {
        _veritabani = veritabani;
    }

    // Aktif kategorileri sp_KategorileriListele prosedürüyle SQL'den okuyup listeye doldurur
    public async Task<IReadOnlyList<Kategori>> ListeleAsync(bool sadeceAktifler = true, CancellationToken iptal = default)
    {
        var sonuc = new List<Kategori>();

        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
            baglanti, "dbo.sp_KategorileriListele");

        komut.Parameters.Add("@SadeceAktifler", SqlDbType.Bit).Value = sadeceAktifler;

        await using var okuyucu = await komut.ExecuteReaderAsync(iptal);
        while (await okuyucu.ReadAsync(iptal))
        {
            sonuc.Add(new Kategori
            {
                KategoriId = okuyucu.GetInt32(okuyucu.GetOrdinal("KategoriId")),
                KategoriAdi = okuyucu.GetString(okuyucu.GetOrdinal("KategoriAdi")),
                Aciklama = okuyucu.IsDBNull(okuyucu.GetOrdinal("Aciklama")) ? null : okuyucu.GetString(okuyucu.GetOrdinal("Aciklama")),
                IkonKodu = okuyucu.IsDBNull(okuyucu.GetOrdinal("IkonKodu")) ? null : okuyucu.GetString(okuyucu.GetOrdinal("IkonKodu")),
                AktifMi = okuyucu.GetBoolean(okuyucu.GetOrdinal("AktifMi")),
                OlusturmaTarihi = okuyucu.GetDateTime(okuyucu.GetOrdinal("OlusturmaTarihi"))
            });
        }

        return sonuc;
    }

    // Yönetici panelinden yeni kategoriyi sp_KategoriEkle prosedürüyle ekler ve yeni ID'yi döndürür
    public async Task<int> EkleAsync(string kategoriAdi, string? aciklama = null, string? ikonKodu = null, CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
            baglanti, "dbo.sp_KategoriEkle");

        komut.Parameters.Add("@KategoriAdi", SqlDbType.NVarChar, 80).Value = kategoriAdi;
        komut.Parameters.Add("@Aciklama", SqlDbType.NVarChar, 250).Value = (object?)aciklama ?? DBNull.Value;
        komut.Parameters.Add("@IkonKodu", SqlDbType.NVarChar, 40).Value = (object?)ikonKodu ?? DBNull.Value;

        var cikti = new SqlParameter("@YeniKategoriId", SqlDbType.Int)
        {
            Direction = ParameterDirection.Output
        };
        komut.Parameters.Add(cikti);

        await komut.ExecuteNonQueryAsync(iptal);
        return Convert.ToInt32(cikti.Value);
    }
}
